"""What the assistant can do to a plan. Each tool is a model of its arguments: the class docstring
and field descriptions are what the language model reads, `titles` is what the user sees."""

import math
from abc import abstractmethod
from typing import Any, ClassVar

from pydantic import BaseModel, Field

from floorplan.assistant.digest import beyond, room_view, sun_view, vastu_view
from floorplan.assistant.workbench import ToolError, Workbench, listed, ref
from floorplan.furniture.furnish import Beside, FurnishItem
from floorplan.geometry.build import build_walls
from floorplan.geometry.reshape import move_wall
from floorplan.geometry.vec import point, scale
from floorplan.models import (
    FixtureSpec,
    FixtureType,
    LevelSpec,
    OpeningSpec,
    OpeningType,
    Point,
    RoomSpec,
    RoomType,
)
from floorplan.names import label, room_name

OPENING_NAMES = {
    OpeningType.DOOR: "a door",
    OpeningType.SLIDING_DOOR: "a sliding door",
    OpeningType.WINDOW: "a window",
    OpeningType.OPENING: "an open doorway",
}
MAX_WALL_MOVE = 5.0
USE_REDRAW = "Its walls follow the room outlines, so use redraw_floor to move one."

Titles = tuple[str, str]
"""What a step says while it runs, and once it is done."""


class Tool(BaseModel):
    name: ClassVar[str]

    @abstractmethod
    def titles(self, bench: Workbench) -> Titles: ...

    @abstractmethod
    def run(self, bench: Workbench) -> str:
        """Does it, and says what happened for the language model."""


class LookAtRoom(Tool):
    """Measures one room: its walls with their index, side, length, doors and windows, and its
    furniture with positions. Use it before placing or moving anything in the room. Points are in
    metres from the room's own top-left corner, +x right and +y down. Walls have no fixed order."""

    name = "look_at_room"
    room: str = Field(description="Room id, such as 0:r1.")

    def titles(self, bench: Workbench) -> Titles:
        name = bench.name_of(self.room)
        return f"Measuring {name}", f"Measured {name}"

    def run(self, bench: Workbench) -> str:
        return room_view(bench, *bench.room(self.room)).model_dump_json()


class CheckVastu(Tool):
    """Checks the home against Vastu Shastra: the compass direction the main door opens to and each
    room lies in, whether that is good, fair or poor, and where each kind of room belongs. Use it
    for anything about Vastu or compass directions, and again after changing rooms for Vastu."""

    name = "check_vastu"

    def titles(self, bench: Workbench) -> Titles:
        return "Checking Vastu", "Checked Vastu"

    def run(self, bench: Workbench) -> str:
        return vastu_view(bench)


class CheckSunlight(Tool):
    """Works out when direct sun shines into each room, today or in another month, and how many
    hours of it each room gets through the year. Use it for anything about sun, shade, glare,
    heat from the sun or which rooms are bright, and again after changing windows for the sun."""

    name = "check_sunlight"
    month: int | None = Field(
        description="1 to 12 for a typical day of that month, or null for today.", ge=1, le=12
    )

    def titles(self, bench: Workbench) -> Titles:
        return "Following the sun", "Followed the sun"

    def run(self, bench: Workbench) -> str:
        return sun_view(bench, self.month)


class Placement(BaseModel):
    """One way of saying where a piece goes; the fields of the others are null."""

    wall: int | None = Field(description="Index of the wall its back goes against, or null.")
    along: float | None = Field(
        description="Where along that wall, or along the counter it is on: 0 to 1."
    )
    beside: str | None = Field(
        description="Id of a piece in the room it goes with, or '#1' for the first piece of this "
        "same call, '#2' for the second. Else null."
    )
    side: Beside | None = Field(
        description="Where it goes relative to that piece. 'on' sets a sink or stove into a "
        "counter. Else null."
    )
    centre: Point | None = Field(description="Centre of a free-standing piece, or null.")
    faces: int | None = Field(description="Index of the wall a free-standing piece faces, or null.")

    def item(
        self, kind: FixtureType, width: float | None, seats: int | None, others: list[str]
    ) -> FurnishItem:
        beside = None
        if self.beside is not None:
            if self.beside not in others:
                raise ToolError(f"There is no piece {self.beside} in this room.")
            beside = others.index(self.beside)
        fields = self.model_dump(include={"wall", "along", "side", "centre", "faces"})
        return FurnishItem(type=kind, beside=beside, width=width, seats=seats, **fields)


class NewPiece(Placement):
    type: FixtureType
    width: float | None = Field(description="Length in metres if it matters, or null.")
    seats: int | None = Field(description="Chairs around a dining table, else null.")


class AddFurniture(Tool):
    """Places new furniture in a room, most important piece first. Exact positions are worked out
    so that pieces clear doors, walkways and each other; what does not fit is left out and
    reported. Place each piece against a wall (wall, along), next to another (beside, side) or
    free-standing (centre, faces)."""

    name = "add_furniture"
    room: str
    pieces: list[NewPiece]

    def titles(self, bench: Workbench) -> Titles:
        name = bench.name_of(self.room)
        what = f"{listed([p.type for p in self.pieces])} in {name}"
        return f"Placing {what}", self._done(what, name)

    def _done(self, what: str, room: str) -> str:
        """Some of several pieces may have found no space, so only a single one is named."""
        return f"Placed {what}" if len(self.pieces) == 1 else f"Added furniture to {room}"

    def run(self, bench: Workbench) -> str:
        level, room = bench.room(self.room)
        others = [ref(level, f.id) for f in bench.furniture_in(level.floor, room)]
        items = []
        for number, piece in enumerate(self.pieces, start=1):
            items.append(piece.item(piece.type, piece.width, piece.seats, others))
            others.append(f"#{number}")
        placed, left_out = bench.place(level, room, items)
        if not placed:
            raise ToolError(f"There is no space for {listed(left_out)} there.")
        notes = bench.change(level, fixtures=[*level.floor.fixtures, *placed])
        report = "Placed " + ", ".join(f"{ref(level, f.id)} {f.type.value}" for f in placed) + "."
        if left_out:
            report += f" No space for {listed(left_out)}."
        return _with_notes(report, notes)


class MoveFurniture(Tool):
    """Moves one piece that is already there to another place in its room, given in the same way
    as for add_furniture."""

    name = "move_furniture"
    piece: str = Field(description="Furniture id, such as 0:s4.")
    to: Placement

    def titles(self, bench: Workbench) -> Titles:
        what = f"the {_spoken(bench.fixture(self.piece)[1])}"
        return f"Moving {what}", f"Moved {what}"

    def run(self, bench: Workbench) -> str:
        level, piece = bench.fixture(self.piece)
        room = _room_of(bench, level, piece)
        others = [
            ref(level, f.id) for f in bench.furniture_in(level.floor, room) if f.id != piece.id
        ]
        item = self.to.item(piece.type, piece.width, piece.seats, others)
        placed, _ = bench.place(level, room, [item], without=piece.id)
        if not placed:
            raise ToolError(f"The {_spoken(piece)} does not fit there. It stays where it was.")
        moved = placed[0].model_copy(update={"id": piece.id, "source": piece.source})
        fixtures = [moved if f.id == piece.id else f for f in level.floor.fixtures]
        return _with_notes(f"Moved {self.piece}.", bench.change(level, fixtures=fixtures))


class RemoveFurniture(Tool):
    """Takes furniture out."""

    name = "remove_furniture"
    pieces: list[str] = Field(description="Furniture ids, such as 0:s4.")

    def titles(self, bench: Workbench) -> Titles:
        found = [bench.fixture(piece)[1] for piece in self.pieces]
        what = f"the {_spoken(found[0])}" if len(found) == 1 else f"{len(found)} pieces"
        return f"Removing {what}", f"Removed {what}"

    def run(self, bench: Workbench) -> str:
        if not self.pieces:
            raise ToolError("Give at least one piece.")
        gone: dict[int, set[str]] = {}
        for piece in self.pieces:
            level, fixture = bench.fixture(piece)
            gone.setdefault(level.index, set()).add(fixture.id)
        for index, ids in gone.items():
            level = bench.level(index)
            bench.change(level, fixtures=[f for f in level.floor.fixtures if f.id not in ids])
        return "Removed."


class FurnishEmptyRooms(Tool):
    """Has an interior designer furnish every empty room of a level at once. Use it for whole
    homes or several rooms; use add_furniture for one room or for particular pieces."""

    name = "furnish_empty_rooms"
    level: int

    def titles(self, bench: Workbench) -> Titles:
        name = bench.level(self.level).floor.name.lower()
        return f"Furnishing the {name}", f"Furnished the {name}"

    def run(self, bench: Workbench) -> str:
        before = len(bench.level(self.level).floor.fixtures)
        plan = bench.service.furnish(bench.spec, self.level)
        bench.replace(plan)
        added = len(bench.level(self.level).floor.fixtures) - before
        if not added:
            raise ToolError("There are no empty rooms on this level.")
        return _with_notes(f"Added {added} pieces.", plan.warnings)


class AddOpening(Tool):
    """Puts a door, sliding door, window or open doorway into a room's wall. Look at the room
    first for its walls."""

    name = "add_opening"
    room: str
    type: OpeningType
    wall: int = Field(description="Index of the wall, from look_at_room.")
    along: float = Field(description="Centre along that wall, 0 to 1.")
    width: float = Field(description="Clear width in metres: doors 0.8 to 1.0, windows 0.6 to 2.4.")

    def titles(self, bench: Workbench) -> Titles:
        what = f"{OPENING_NAMES[self.type]} to {bench.name_of(self.room)}"
        return f"Adding {what}", f"Added {what}"

    def run(self, bench: Workbench) -> str:
        level, room = bench.room(self.room)
        sides = bench.shell(level, room).sides
        if not 0 <= self.wall < len(sides) or sides[self.wall].open:
            raise ToolError(f"{room_name(room.name)} has no wall {self.wall} to put it in.")
        side = sides[self.wall]
        share = min(max(self.along, 0.0), 1.0)
        taken = {o.id for o in level.floor.openings}
        opening = OpeningSpec(
            id=next(f"o{n}" for n in range(1, len(taken) + 2) if f"o{n}" not in taken),
            type=self.type,
            wall=None,
            rooms=[room.id, beyond(level, side, share)[0]],
            position=point(side.at(share * side.length)),
            width=self.width,
        )
        return _put_opening(bench, level, opening, [*level.floor.openings, opening], "Added")


class ChangeOpening(Tool):
    """Changes a door or window: its type, its width, or its place along its wall."""

    name = "change_opening"
    opening: str = Field(description="Door or window id, such as 0:o2.")
    type: OpeningType | None = Field(description="The new type, or null to keep it.")
    width: float | None = Field(description="The new clear width in metres, or null to keep it.")
    shift: float | None = Field(
        description="Metres to slide it along its wall, towards the right or the bottom of the "
        "plan; negative towards the left or the top. Null to keep it."
    )

    def titles(self, bench: Workbench) -> Titles:
        what = f"{OPENING_NAMES[bench.opening(self.opening)[1].type]}"
        return f"Changing {what}", f"Changed {what}"

    def run(self, bench: Workbench) -> str:
        level, opening = bench.opening(self.opening)
        changed = opening.model_copy(
            update={
                "type": self.type or opening.type,
                "width": self.width or opening.width,
                "position": _slid(level, opening, self.shift or 0.0),
            }
        )
        openings = [changed if o.id == opening.id else o for o in level.floor.openings]
        return _put_opening(bench, level, changed, openings, "Changed")


class RemoveOpening(Tool):
    """Closes up a door or window."""

    name = "remove_opening"
    opening: str = Field(description="Door or window id, such as 0:o2.")

    def titles(self, bench: Workbench) -> Titles:
        what = OPENING_NAMES[bench.opening(self.opening)[1].type]
        return f"Removing {what}", f"Removed {what}"

    def run(self, bench: Workbench) -> str:
        level, opening = bench.opening(self.opening)
        openings = [o for o in level.floor.openings if o.id != opening.id]
        return _with_notes("Removed.", bench.change(level, openings=openings))


class UpdateRoom(Tool):
    """Renames a room or changes what it is used for. The type decides its floor and colours."""

    name = "update_room"
    room: str
    new_name: str | None = Field(description="The new name, or null to keep it.")
    type: RoomType | None = Field(description="The new type, or null to keep it.")

    def titles(self, bench: Workbench) -> Titles:
        name = bench.name_of(self.room)
        if self.new_name:
            return f"Renaming {name}", f"Renamed {name} to {self.new_name}"
        return f"Updating {name}", f"Updated {name}"

    def run(self, bench: Workbench) -> str:
        level, room = bench.room(self.room)
        update = {"name": self.new_name or room.name, "type": self.type or room.type}
        rooms = [r.model_copy(update=update) if r.id == room.id else r for r in level.floor.rooms]
        return _with_notes("Updated.", bench.change(level, rooms=rooms))


class MoveWall(Tool):
    """Makes a room larger or smaller by moving one of its walls. The rooms on the other side and
    the walls that meet it follow. The whole straight wall moves, even past this room."""

    name = "move_wall"
    room: str
    wall: int = Field(description="Index of the wall, from look_at_room.")
    by: float = Field(description="Metres outwards, making the room larger; negative inwards.")

    def titles(self, bench: Workbench) -> Titles:
        what = f"a wall of {bench.name_of(self.room)}"
        return f"Moving {what}", f"Moved {what}"

    def run(self, bench: Workbench) -> str:
        level, room = bench.room(self.room)
        if level.floor.derive_walls:
            raise ToolError(USE_REDRAW)
        sides = bench.shell(level, room).sides
        if not 0 <= self.wall < len(sides) or sides[self.wall].open:
            raise ToolError(f"{room_name(room.name)} has no wall {self.wall}.")
        if not 0 < abs(self.by) <= MAX_WALL_MOVE:
            raise ToolError(f"A wall can move by up to {MAX_WALL_MOVE:.0f} m.")
        side = sides[self.wall]
        wall = _wall_behind(level, side.at(side.length / 2), side.inward)
        moved = move_wall(level.floor, wall, scale(side.inward, -self.by))
        notes = bench.change(
            level, walls=moved.walls, openings=moved.openings, fixtures=moved.fixtures
        )
        after = room_view(bench, *bench.room(self.room))
        return _with_notes(f"{room_name(room.name)} is now {after.area} m2.", notes)


class RedrawFloor(Tool):
    """Has an architect redraw a whole level from an instruction. It is slow, so keep it for what
    the other tools can't do: adding, removing, splitting or joining rooms and walls, and stairs."""

    name = "redraw_floor"
    level: int
    instruction: str = Field(
        description="Complete and precise: rooms by name, sizes in metres, what must not change."
    )

    def titles(self, bench: Workbench) -> Titles:
        name = bench.level(self.level).floor.name.lower()
        return f"Redrawing the {name}", f"Redrew the {name}"

    def run(self, bench: Workbench) -> str:
        plan = bench.service.edit(bench.spec, self.instruction, self.level)
        if plan.spec == bench.spec:
            raise ToolError("The plan came back unchanged.")
        bench.replace(plan)
        return _with_notes(bench.level(self.level).floor.notes or "Redrawn.", plan.warnings)


class AskUser(Tool):
    """Asks the user one short question and waits for the answer. Only when the request can't be
    met well without knowing, and a sensible choice would not do."""

    name = "ask_user"
    question: str
    options: list[str] = Field(description="Two to four short answers to choose from.")

    def titles(self, bench: Workbench) -> Titles:
        return "Asking", "Asked"

    def run(self, bench: Workbench) -> str:
        return "Asked."


TOOLS: list[type[Tool]] = [
    LookAtRoom,
    CheckVastu,
    CheckSunlight,
    AddFurniture,
    MoveFurniture,
    RemoveFurniture,
    FurnishEmptyRooms,
    AddOpening,
    ChangeOpening,
    RemoveOpening,
    UpdateRoom,
    MoveWall,
    RedrawFloor,
    AskUser,
]


def tool_named(name: str, arguments: dict[str, Any]) -> Tool:
    kind = next((t for t in TOOLS if t.name == name), None)
    if kind is None:
        raise ToolError(f"There is no tool {name}.")
    return kind.model_validate(arguments)


def _put_opening(
    bench: Workbench, level: LevelSpec, opening: OpeningSpec, openings: list[OpeningSpec], done: str
) -> str:
    """Saves the openings, unless the new one finds no space on a wall."""
    walls, _ = build_walls(level.floor.model_copy(update={"openings": openings}), level.roof)
    if not any(o.id == opening.id for w in walls for o in w.openings):
        raise ToolError("It does not fit there: the wall is too short or there is one already.")
    notes = bench.change(level, openings=openings)
    return _with_notes(f"{done} {ref(level, opening.id)}.", notes)


def _slid(level: LevelSpec, opening: OpeningSpec, shift: float) -> Point:
    for wall in build_walls(level.floor, level.roof)[0]:
        if any(o.id == opening.id for o in wall.openings):
            dx, dy = wall.end.x - wall.start.x, wall.end.y - wall.start.y
            span = math.hypot(dx, dy) * (1 if dx + dy > 0 else -1)
            x, y = opening.position.x + shift * dx / span, opening.position.y + shift * dy / span
            return point((x, y))
    return opening.position


def _wall_behind(level: LevelSpec, spot: tuple[float, float], inward: tuple[float, float]) -> str:
    """The wall nearest a point on a room's side, among those that run along that side."""

    def distance(wall) -> float:
        ax, ay = wall.end.x - wall.start.x, wall.end.y - wall.start.y
        span = math.hypot(ax, ay)
        if abs(ax * inward[0] + ay * inward[1]) > 0.2 * span:
            return math.inf
        t = ((spot[0] - wall.start.x) * ax + (spot[1] - wall.start.y) * ay) / span**2
        t = min(max(t, 0.0), 1.0)
        return math.dist(spot, (wall.start.x + ax * t, wall.start.y + ay * t))

    return min(level.floor.walls, key=distance).id


def _room_of(bench: Workbench, level: LevelSpec, piece: FixtureSpec) -> RoomSpec:
    for room in level.floor.rooms:
        if any(f.id == piece.id for f in bench.furniture_in(level.floor, room)):
            return room
    raise ToolError("That piece is not in any room.")


def _spoken(piece: FixtureSpec) -> str:
    name = label(piece.type)
    return name if name.startswith("TV") else name.lower()


def _with_notes(report: str, notes: list[str]) -> str:
    return " ".join([report, *(f"Note: {n}" for n in notes)])
