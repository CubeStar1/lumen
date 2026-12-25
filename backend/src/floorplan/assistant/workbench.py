"""The plan while the assistant works on it: changes are checked, and kept to themselves until the
turn is over. Ids carry their level, since each floor numbers its own: "0:r3"."""

from collections.abc import Callable, Sequence

from shapely.geometry import Point as ShapelyPoint
from shapely.geometry import Polygon

from floorplan.furniture.furnish import FurnishItem, RoomSolver
from floorplan.furniture.shell import Shell, shell_of
from floorplan.geometry.build import build_walls
from floorplan.geometry.vec import vec
from floorplan.models import (
    BuildingSpec,
    FixtureSource,
    FixtureSpec,
    FixtureType,
    FloorSpec,
    LevelSpec,
    OpeningSpec,
    Orientation,
    PlanResponse,
    RoomSpec,
)
from floorplan.names import room_name, spoken
from floorplan.service import PlanService, assemble, prepare_floor, with_floors


class ToolError(Exception):
    """A request the plan can't meet, explained for the model."""


class Workbench:
    def __init__(
        self,
        service: PlanService,
        plan: PlanResponse,
        orientation: Orientation | None = None,
        city: str | None = None,
    ):
        self.service = service
        self.orientation = orientation
        self.city = city
        self.spec: BuildingSpec = plan.spec
        self._warnings = list(plan.warnings)
        self.changed = False

    def result(self) -> PlanResponse:
        return assemble(self.spec, self._warnings)

    def level(self, index: int) -> LevelSpec:
        match = next((level for level in self.spec.levels if level.index == index), None)
        if match is None:
            raise ToolError(f"There is no level {index}.")
        return match

    def room(self, ref: str) -> tuple[LevelSpec, RoomSpec]:
        return self._find(ref, "room", lambda floor: floor.rooms)

    def name_of(self, ref: str) -> str:
        return room_name(self.room(ref)[1].name)

    def opening(self, ref: str) -> tuple[LevelSpec, OpeningSpec]:
        return self._find(ref, "door or window", lambda floor: floor.openings)

    def fixture(self, ref: str) -> tuple[LevelSpec, FixtureSpec]:
        return self._find(ref, "piece of furniture", lambda floor: floor.fixtures)

    def shell(self, level: LevelSpec, room: RoomSpec) -> Shell:
        if len(room.polygon) < 3:
            raise ToolError(f"{room_name(room.name)} has no outline.")
        return shell_of(room, level.floor, build_walls(level.floor, level.roof)[0])

    def change(self, level: LevelSpec, **fields) -> list[str]:
        """Puts new values into a floor. Only different walls need cleaning up, which can touch
        every room; anything else leaves the rest exactly as it was. Returns what the clean-up had
        to say."""
        floor, warnings = level.floor.model_copy(update=fields), []
        if "walls" in fields:
            floor, report = prepare_floor(floor)
            if report.errors:
                raise ToolError("That would break the plan: " + " ".join(report.errors))
            warnings = report.warnings
        self.spec = with_floors(self.spec, {level.index: floor})
        self.changed = True
        return warnings

    def replace(self, plan: PlanResponse) -> None:
        """Takes over a plan that was reworked as a whole."""
        self.changed = self.changed or plan.spec != self.spec
        self.spec, self._warnings = plan.spec, plan.warnings

    def furniture_in(self, floor: FloorSpec, room: RoomSpec) -> list[FixtureSpec]:
        if len(room.polygon) < 3:
            return []
        outline = Polygon([vec(p) for p in room.polygon])
        return [f for f in floor.fixtures if outline.covers(ShapelyPoint(vec(f.position)))]

    def place(
        self,
        level: LevelSpec,
        room: RoomSpec,
        items: Sequence[FurnishItem],
        without: str | None = None,
        source: FixtureSource = FixtureSource.DRAWN,
    ) -> tuple[list[FixtureSpec], list[FixtureType]]:
        """New pieces for a room, placed around the furniture in it, and the kinds that found no
        space. `without` ignores one piece, to find it another place."""
        standing = [f for f in self.furniture_in(level.floor, room) if f.id != without]
        solver = RoomSolver(self.shell(level, room), standing)
        for item in items:
            solver.add(item)
        placed = solver.fixtures({f.id for f in level.floor.fixtures}, source)
        return placed, solver.left_out

    def _find[T: (RoomSpec, OpeningSpec, FixtureSpec)](
        self, ref: str, kind: str, items: Callable[[FloorSpec], list[T]]
    ) -> tuple[LevelSpec, T]:
        number, _, item_id = ref.partition(":")
        if not item_id or not number.lstrip("-").isdigit():
            raise ToolError(f"'{ref}' is not an id. Ids look like 0:r1.")
        level = self.level(int(number))
        match = next((item for item in items(level.floor) if item.id == item_id), None)
        if match is None:
            raise ToolError(f"There is no {kind} {ref}.")
        return level, match


def ref(level: LevelSpec, item_id: str) -> str:
    return f"{level.index}:{item_id}"


def listed(kinds: Sequence[FixtureType]) -> str:
    """ "a sofa, a rug and a plant" """
    names = [spoken(kind) for kind in kinds]
    return " and ".join(filter(None, [", ".join(names[:-1]), names[-1]])) if names else "nothing"
