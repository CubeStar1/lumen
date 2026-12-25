"""Furnishes empty rooms. The language model picks the pieces and roughly where they go; this
module describes the rooms to it and works out exact positions.

Pieces are placed in the order given. One that collides slides along its wall, then shrinks, and
is left out with a warning if it still doesn't fit.
"""

import math
from collections.abc import Collection, Iterator, Sequence
from dataclasses import dataclass
from enum import StrEnum
from itertools import count, product

from pydantic import BaseModel, Field
from shapely.geometry import Point as ShapelyPoint
from shapely.geometry import Polygon

from floorplan.furniture.catalog import CATALOG, COUNTERS, INSETS, KITCHEN_RUN, Item
from floorplan.furniture.fit import set_into
from floorplan.furniture.footprint import Footprint, degrees, footprint_of
from floorplan.furniture.shell import Gap, Shell, Side, shell_of
from floorplan.geometry.build import build_walls, can_furnish
from floorplan.geometry.vec import Vec, add, dot, point, scale, sub, vec
from floorplan.models import FixtureSource, FixtureSpec, FixtureType, FloorSpec, Point

SLIDE_STEP = 0.05
SEARCH_STEP = 0.15
SEARCH_REACH = 1.2
BESIDE_GAP = 0.04
FRONT_GAPS = {FixtureType.COFFEE_TABLE: 0.4, FixtureType.OFFICE_CHAIR: -0.25}
DEFAULT_FRONT_GAP = 0.3
SLACK = 0.02
SAME_WAY = 0.5


class Beside(StrEnum):
    LEFT = "left"
    RIGHT = "right"
    FRONT = "front"
    ON = "on"


class FurnishItem(BaseModel):
    type: FixtureType
    wall: int | None = Field(description="Index of the wall its back goes against, or null.")
    along: float | None = Field(
        description="Where along that wall (or along the counter it is on), from 0 to 1."
    )
    beside: int | None = Field(
        description="Position in this list of an earlier item it goes with, or null."
    )
    side: Beside | None = Field(description="Where it goes relative to that item, or null.")
    centre: Point | None = Field(description="Centre of a free-standing piece, or null.")
    faces: int | None = Field(description="Wall a free-standing piece faces, or null.")
    width: float | None = Field(description="Length in metres if it matters, or null.")
    seats: int | None = Field(description="Chairs for a dining table, else null.")


class RoomLayout(BaseModel):
    room: str = Field(description="The room's id, copied exactly from the list, such as r1.")
    items: list[FurnishItem]


class FurnishPlan(BaseModel):
    rooms: list[RoomLayout]
    notes: str


class GapBrief(BaseModel):
    start: float
    end: float


class WallBrief(BaseModel):
    index: int
    start: Point
    end: Point
    length: float
    open: bool
    doors: list[GapBrief]
    windows: list[GapBrief]


class RoomBrief(BaseModel):
    id: str
    name: str
    type: str
    area: float
    walls: list[WallBrief]


def empty_rooms(floor: FloorSpec) -> list[Shell]:
    """The living spaces with no furniture in them."""
    walls, _ = build_walls(floor)
    shells = [shell_of(r, floor, walls) for r in floor.rooms if can_furnish(r)]
    pieces = [vec(f.position) for f in floor.fixtures]
    outlines = [Polygon([vec(p) for p in s.room.polygon]) for s in shells]
    return [
        shell
        for shell, outline in zip(shells, outlines, strict=True)
        if not shell.floor.is_empty and not any(outline.covers(ShapelyPoint(p)) for p in pieces)
    ]


def describe(shells: list[Shell]) -> list[RoomBrief]:
    """The rooms for the language model, each in metres from its own top-left corner."""
    return [
        RoomBrief(
            id=shell.room.id,
            name=shell.room.name,
            type=shell.room.type,
            area=round(shell.floor.area, 1),
            walls=[_wall_brief(i, side, shell.origin) for i, side in enumerate(shell.sides)],
        )
        for shell in shells
    ]


def furnish(
    floor: FloorSpec, shells: list[Shell], plan: FurnishPlan
) -> tuple[FloorSpec, list[str]]:
    """The floor with the plan's pieces placed in its empty rooms."""
    waiting = list(shells)
    taken = {f.id for f in floor.fixtures}
    fixtures = list(floor.fixtures)
    warnings: list[str] = []
    for layout in plan.rooms:
        shell = _claim(waiting, layout.room)
        if shell is None:
            warnings.append(f"Furniture was suggested for an unknown room, {layout.room}.")
            continue
        solver = RoomSolver(shell)
        for item in layout.items:
            solver.add(item)
        fixtures += solver.fixtures(taken, FixtureSource.SUGGESTED)
        taken = {f.id for f in fixtures}
        if solver.left_out:
            names = ", ".join(t.replace("_", " ") for t in solver.left_out)
            warnings.append(f"{shell.room.name}: no space for {names}.")
    return floor.model_copy(update={"fixtures": fixtures}), warnings


def _claim(waiting: list[Shell], label: str) -> Shell | None:
    """Takes the room an answer refers to off the list. Models sometimes give its name instead of
    its id."""
    wanted = label.strip().casefold()
    for key in ("id", "name"):
        for shell in waiting:
            if getattr(shell.room, key).strip().casefold() == wanted:
                waiting.remove(shell)
                return shell
    return None


def without_suggestions(floor: FloorSpec) -> FloorSpec:
    drawn = [f for f in floor.fixtures if f.source != FixtureSource.SUGGESTED]
    return floor.model_copy(update={"fixtures": drawn})


@dataclass(frozen=True)
class _Piece:
    item: FurnishItem
    footprint: Footprint
    host: "_Piece | None" = None

    @property
    def type(self) -> FixtureType:
        return self.item.type

    @property
    def catalog(self) -> Item:
        return CATALOG[self.type]

    @property
    def working_area(self) -> Polygon:
        """The piece plus the floor needed to use it."""
        shape, item = self.footprint.shape, self.catalog
        if item.surround:
            return shape.buffer(item.surround, join_style="mitre")
        return shape.union(self.footprint.ahead(item.clearance)) if item.clearance else shape


class RoomSolver:
    """Finds places in one room for new pieces, around any that already stand in it."""

    def __init__(self, shell: Shell, standing: Sequence[FixtureSpec] = ()):
        self._shell = shell
        self._room = shell.floor.buffer(SLACK, join_style="mitre")
        self._standing = len(standing)
        self.pieces: list[_Piece | None] = _standing_pieces(standing)
        """The standing pieces, then one entry per item, None where it was left out, so `beside`
        indices stay valid."""
        self.left_out: list[FixtureType] = []

    def add(self, item: FurnishItem) -> bool:
        piece = next((p for p in self._options(item) if self._fits(p)), None)
        self.pieces.append(piece)
        if piece is None:
            self.left_out.append(item.type)
        return piece is not None

    def fixtures(self, taken: Collection[str], source: FixtureSource) -> list[FixtureSpec]:
        """The pieces that were added, with ids that are not taken yet."""
        ids = (name for n in count(1) if (name := f"s{n}") not in taken)
        added = filter(None, self.pieces[self._standing :])
        return [
            _fixture(fixture_id, piece, source)
            for piece, fixture_id in zip(added, ids, strict=False)
        ]

    def _options(self, item: FurnishItem) -> Iterator[_Piece]:
        host = self._host(item)
        if item.beside is not None and host is None:
            return
        for width, depth in _sizes(item):
            if host is not None:
                yield from self._with_host(item, host, width, depth)
            elif item.wall is not None and 0 <= item.wall < len(self._shell.sides):
                yield from self._on_wall(item, self._shell.sides[item.wall], width, depth)
            elif item.centre is not None:
                yield from self._free_standing(item, width, depth)

    def _host(self, item: FurnishItem) -> _Piece | None:
        index = item.beside
        return self.pieces[index] if index is not None and 0 <= index < len(self.pieces) else None

    def _on_wall(
        self, item: FurnishItem, side: Side, width: float, depth: float
    ) -> Iterator[_Piece]:
        travel = side.length - width
        if side.open or travel < -SLACK:
            return
        wanted = _share(item.along) * side.length - width / 2
        for offset in _outwards(min(max(wanted, 0.0), max(travel, 0.0)), max(travel, 0.0)):
            centre = side.at(offset + width / 2, depth / 2)
            yield _Piece(item, Footprint(centre, width, depth, side.inward))

    def _with_host(
        self, item: FurnishItem, host: _Piece, width: float, depth: float
    ) -> Iterator[_Piece]:
        base = host.footprint
        if item.side == Beside.ON:
            if host.type in COUNTERS and item.type in INSETS:
                near = base.at((_share(item.along) - 0.5) * base.width, 0.0)
                yield _Piece(item, set_into(base, width, depth, near), host)
            return
        if item.side == Beside.FRONT:
            gap = FRONT_GAPS.get(item.type, DEFAULT_FRONT_GAP)
            centre = base.at(0.0, base.depth / 2 + gap + depth / 2)
            yield _Piece(item, Footprint(centre, width, depth, scale(base.front, -1)), host)
            return
        reach = (base.width + width) / 2 + BESIDE_GAP
        first = 1 if item.side == Beside.LEFT else -1
        for direction in (first, -first):
            centre = base.at(direction * reach, (depth - base.depth) / 2)
            yield _Piece(item, Footprint(centre, width, depth, base.front), host)

    def _free_standing(self, item: FurnishItem, width: float, depth: float) -> Iterator[_Piece]:
        wanted = add(self._shell.origin, vec(item.centre))
        front = self._facing(item)
        steps = range(-round(SEARCH_REACH / SEARCH_STEP), round(SEARCH_REACH / SEARCH_STEP) + 1)
        shifts = [(x * SEARCH_STEP, y * SEARCH_STEP) for x, y in product(steps, steps)]
        for shift in sorted(shifts, key=lambda s: math.hypot(*s)):
            yield _Piece(item, Footprint(add(wanted, shift), width, depth, front))

    def _facing(self, item: FurnishItem) -> Vec:
        """Towards the wall it is told to face, or else lengthwise along the room."""
        sides = self._shell.sides
        if item.faces is not None and 0 <= item.faces < len(sides):
            return scale(sides[item.faces].inward, -1)
        return max(sides, key=lambda s: s.length).inward

    def _fits(self, piece: _Piece) -> bool:
        body = piece.footprint.shape.buffer(-SLACK, join_style="mitre")
        if piece.item.side == Beside.ON:
            return not any(
                other.host is piece.host and other.footprint.shape.intersects(body)
                for other in filter(None, self.pieces)
                if other.item.side == Beside.ON
            )
        if not self._room.covers(body):
            return False
        if piece.type == FixtureType.RUG:
            return True
        if body.intersects(self._shell.keep_clear):
            return False
        entry = piece.catalog
        if entry.against_wall and body.intersects(self._shell.window_zone(entry.height)):
            return False
        area = piece.working_area.buffer(-SLACK, join_style="mitre")
        against_wall = piece.catalog.surround and piece.item.wall is not None
        if not against_wall and not self._room.covers(area):
            return False
        return not any(_clash(piece, body, area, other) for other in filter(None, self.pieces))


def _standing_pieces(fixtures: Sequence[FixtureSpec]) -> list[_Piece | None]:
    """Furniture already in the room as the solver sees it, with sinks and hobs set into their
    counter."""
    fields = dict.fromkeys(FurnishItem.model_fields)
    pieces = [
        _Piece(FurnishItem(**{**fields, "type": f.type, "seats": f.seats}), footprint_of(f))
        for f in fixtures
    ]
    counters = [p for p in pieces if p.type in COUNTERS]
    result: list[_Piece | None] = []
    for piece in pieces:
        centre = piece.footprint.centre
        host = next((c for c in counters if c.footprint.contains(centre)), None)
        if piece.type in INSETS and host is not None:
            piece = _Piece(piece.item.model_copy(update={"side": Beside.ON}), piece.footprint, host)
        result.append(piece)
    return result


def _clash(piece: _Piece, body: Polygon, area: Polygon, other: _Piece) -> bool:
    if other.type == FixtureType.RUG or other.item.side == Beside.ON:
        return False
    together = piece.host is other
    tucked_in = together and piece.type == FixtureType.OFFICE_CHAIR
    if not tucked_in and body.intersects(other.footprint.shape):
        return True
    if together or _shares_floor(piece, other):
        return False
    return area.intersects(other.footprint.shape) or body.intersects(other.working_area)


def _shares_floor(a: _Piece, b: _Piece) -> bool:
    """Pieces that may stand in each other's clearance: low tables, and kitchen units that turn a
    corner rather than facing each other."""
    if FixtureType.COFFEE_TABLE in (a.type, b.type):
        return True
    turning = dot(a.footprint.front, b.footprint.front) > -SAME_WAY
    return a.type in KITCHEN_RUN and b.type in KITCHEN_RUN and turning


def _sizes(item: FurnishItem) -> list[tuple[float, float]]:
    """The size asked for, then smaller ones down to the smallest that exists."""
    entry = CATALOG[item.type]
    width = min(max(item.width or entry.size[0], entry.widths[0]), entry.widths[1])
    depth = entry.size[1]
    smallest = entry.widths[0], min(entry.depths[0], depth)
    return [
        (width + (smallest[0] - width) * t, depth + (smallest[1] - depth) * t)
        for t in (0.0, 0.25, 0.5, 0.75, 1.0)
    ]


def _outwards(start: float, limit: float) -> Iterator[float]:
    """`start`, then positions ever further to either side of it within [0, limit]."""
    yield start
    for i in range(1, math.ceil(limit / SLIDE_STEP) + 1):
        for offset in (start - i * SLIDE_STEP, start + i * SLIDE_STEP):
            if 0 <= offset <= limit:
                yield offset


def _share(value: float | None) -> float:
    return 0.5 if value is None else min(max(value, 0.0), 1.0)


def _wall_brief(index: int, side: Side, origin: Vec) -> WallBrief:
    def share(gap: Gap) -> GapBrief:
        return GapBrief(
            start=round(gap.start / side.length, 2), end=round(gap.end / side.length, 2)
        )

    return WallBrief(
        index=index,
        start=_local(side.start, origin),
        end=_local(side.end, origin),
        length=round(side.length, 2),
        open=side.open,
        doors=[share(d) for d in side.doors],
        windows=[share(w) for w in side.windows],
    )


def _local(p: Vec, origin: Vec) -> Point:
    x, y = sub(p, origin)
    return Point(x=round(x, 2), y=round(y, 2))


def _fixture(fixture_id: str, piece: _Piece, source: FixtureSource) -> FixtureSpec:
    return FixtureSpec(
        id=fixture_id,
        type=piece.type,
        position=point(piece.footprint.centre),
        width=round(piece.footprint.width, 4),
        depth=round(piece.footprint.depth, 4),
        rotation=degrees(piece.footprint.front),
        seats=piece.item.seats,
        source=source,
    )
