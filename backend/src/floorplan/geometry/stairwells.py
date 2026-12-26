"""How the stairs of a building's levels meet: which shape each climb takes, the opening it needs
in the floor above, and the railing round that opening.

Every floor draws the stair through it, but often only up to where the plan is cut. When a stair is
drawn with too few or too many risers for its climb, it takes the shape of the stair right above or
below it, as a staircase usually repeats from floor to floor. A `down` stair with nothing drawn
below it gives its own shape to the climb that leads to it.

The opening is the stair itself within the room it arrives in, and beyond that room only as far as
a person's headroom asks for, along with the open areas drawn next to it. Where none are drawn, the
inside of the stair's turn is taken to be open in a staircase room.
"""

import math
from dataclasses import dataclass, field

from shapely import affinity
from shapely.geometry import LineString, Polygon, box
from shapely.ops import unary_union

from floorplan.geometry.stairs import (
    RISER_RANGE,
    STANDARD_RISER,
    build_stair,
    footprint,
    markers,
    outline,
    riser_count,
    riser_height,
    walled,
)
from floorplan.geometry.vec import Vec, vec
from floorplan.models import (
    Point,
    Point3,
    RoomSpec,
    RoomType,
    Stair,
    StairDirection,
    StairSpec,
    Wall,
)

SHORT_STAIR = 5
PAIR_OVERLAP = 0.2
HEADROOM = 2.1
MIN_EYE_AREA = 0.3
SEAM = 0.05
VOID_REACH = 0.15
RAIL_PIECE = 0.3
RAIL_REACH = 0.1
STEP_UP = 1.0


@dataclass(frozen=True)
class Storey:
    """One level as the stair pass sees it, in world coordinates."""

    stairs: list[StairSpec]
    walls: list[Wall]
    rise: float
    rooms: list[RoomSpec] = field(default_factory=list)
    voids: list[list[Point]] = field(default_factory=list)


@dataclass
class StoreyStairs:
    stairs: list[Stair] = field(default_factory=list)
    wells: list[Polygon] = field(default_factory=list)
    warnings: list[str] = field(default_factory=list)


def building_stairs(storeys: list[Storey]) -> list[StoreyStairs]:
    result = [StoreyStairs() for _ in storeys]
    drawn = [storey.stairs for storey in storeys]
    built_from = [climbs(drawn, i, storey.rise) for i, storey in enumerate(storeys)]
    arrived: set[tuple[int, str]] = set()
    for index, storey in enumerate(storeys):
        built = []
        for spec in built_from[index]:
            stair, warnings = build_stair(spec, storey.walls, storey.rise)
            built.append(stair)
            result[index].warnings += warnings
            if index + 1 == len(storeys):
                continue
            above = storeys[index + 1]
            partner = _overlapping(spec, above.stairs, StairDirection.DOWN)
            if partner:
                arrived.add((index + 1, partner.id))
            well = _opening(spec, stair, storey.rise, above)
            result[index + 1].wells.append(well)
            leaving = [build_stair(s, [], above.rise)[0] for s in built_from[index + 1]]
            result[index + 1].stairs.append(
                _well(partner.id if partner else spec.id, well, above.walls, stair, leaving)
            )
        result[index].stairs += built

    for index, storey in enumerate(storeys):
        for spec in storey.stairs:
            if (index, spec.id) in arrived or not spec.flights:
                continue
            if riser_count(spec) <= SHORT_STAIR:
                result[index].stairs.append(markers(spec))
            elif spec.direction == StairDirection.DOWN:
                shape = footprint(spec)
                result[index].wells.append(shape)
                arriving = build_stair(spec, [], storey.rise)[0]
                result[index].stairs.append(_well(spec.id, shape, storey.walls, arriving, []))
    return result


def climbs(stairs: list[list[StairSpec]], index: int, rise: float) -> list[StairSpec]:
    """The stairs to build from a level up to the next, given those drawn on every level, each in
    the shape that fits its climb."""
    drawn = [s for s in stairs[index] if s.direction == StairDirection.UP and _is_full(s)]
    above = stairs[index + 1] if index + 1 < len(stairs) else []
    below = stairs[index - 1] if index else []
    arriving = [
        s
        for s in above
        if s.direction == StairDirection.DOWN
        and _is_full(s)
        and _fits(s, rise)
        and not _overlapping(s, drawn)
    ]
    return [_fitting(s, [*above, *below], rise) for s in drawn] + arriving


def _fitting(spec: StairSpec, others: list[StairSpec], rise: float) -> StairSpec:
    if _fits(spec, rise):
        return spec
    shapes = [s for s in others if _is_full(s) and _fits(s, rise) and _overlap(spec, s)]
    if not shapes:
        return spec
    best = min(shapes, key=lambda s: abs(riser_height(s, rise) - STANDARD_RISER))
    return best.model_copy(update={"id": spec.id, "direction": StairDirection.UP})


def _is_full(spec: StairSpec) -> bool:
    return bool(spec.flights) and riser_count(spec) > SHORT_STAIR


def _fits(spec: StairSpec, rise: float) -> bool:
    return RISER_RANGE[0] <= riser_height(spec, rise) <= RISER_RANGE[1]


def _overlapping(
    spec: StairSpec, others: list[StairSpec], direction: StairDirection | None = None
) -> StairSpec | None:
    """The stair that shares the most ground with this one, if any shares enough."""
    found = [s for s in others if direction in (None, s.direction) and _overlap(spec, s)]
    return max(found, key=lambda s: _overlap(spec, s), default=None)


def _overlap(a: StairSpec, b: StairSpec) -> float:
    """The shared part of the smaller stair, or 0 if it is too little to be the same staircase."""
    one, other = footprint(a), footprint(b)
    smaller = min(one.area, other.area)
    share = one.intersection(other).area / smaller if smaller > 0 else 0.0
    return share if share > PAIR_OVERLAP else 0.0


def _opening(spec: StairSpec, stair: Stair, rise: float, above: Storey) -> Polygon:
    shape = footprint(spec)
    drawn = [_ring(void) for void in above.voids]
    drawn = [void for void in drawn if void.distance(shape) <= VOID_REACH]
    room = _arrival_room(shape, above.rooms)
    if room is None:
        return _joined([shape, *drawn])
    walls = _shape(room)
    lowest = rise - HEADROOM
    parts = [shape.intersection(walls)]
    parts += [_ring(step.corners) for step in stair.steps if step.top > lowest]
    parts += [_ring(landing.polygon) for landing in stair.landings if landing.height > lowest]
    if drawn:
        parts += drawn
    elif room.type == RoomType.STAIRCASE:
        parts += _eyes(spec, shape, walls)
    return _joined(parts)


def _joined(parts: list[Polygon]) -> Polygon:
    """One opening from its parts, closing the hairlines between them."""
    joined = unary_union([p.buffer(SEAM, join_style="mitre") for p in parts if not p.is_empty])
    opening = joined.buffer(-SEAM, join_style="mitre")
    largest = max(getattr(opening, "geoms", [opening]), key=lambda p: p.area)
    return Polygon(largest.exterior).simplify(0.01)


def _arrival_room(shape: Polygon, rooms: list[RoomSpec]) -> RoomSpec | None:
    indoor = [r for r in rooms if not r.outdoor and len(r.polygon) >= 3]
    room = max(indoor, key=lambda r: _shape(r).intersection(shape).area, default=None)
    return room if room and _shape(room).intersects(shape) else None


def _eyes(spec: StairSpec, shape: Polygon, walls: Polygon) -> list[Polygon]:
    """What a turning stair leaves open in the middle: its bounding box less the stair itself."""
    first = spec.flights[0]
    angle = math.atan2(first.end.y - first.start.y, first.end.x - first.start.x)
    level = affinity.rotate(shape, -angle, origin=(0, 0), use_radians=True)
    bounds = affinity.rotate(box(*level.bounds), angle, origin=(0, 0), use_radians=True)
    inside = bounds.difference(shape).intersection(walls)
    return [
        p
        for p in getattr(inside, "geoms", [inside])
        if isinstance(p, Polygon) and p.buffer(-SEAM).area > MIN_EYE_AREA
    ]


def _well(
    stair_id: str, shape: Polygon, walls: list[Wall], arriving: Stair, leaving: list[Stair]
) -> Stair:
    """A stair arriving from below: the railing round its opening, except where a wall is, where
    it arrives, and where the next stair leaves from the same spot."""
    gaps = [LineString([vec(c) for c in arriving.steps[-1].corners[2:]])]
    gaps += [
        _ring(step.corners) for stair in leaving for step in stair.steps if step.top <= STEP_UP
    ]
    return Stair(
        id=stair_id,
        direction=StairDirection.DOWN,
        riser=0,
        steps=[],
        landings=[],
        railings=[
            [Point3(x=round(x, 4), y=round(y, 4), z=0) for x, y in run]
            for run in _guarded(shape, walls, gaps)
        ],
        footprint=outline(shape),
    )


def _guarded(shape: Polygon, walls: list[Wall], gaps: list) -> list[list[Vec]]:
    """The stretches of the opening's edge that need a railing."""
    corners = list(shape.exterior.segmentize(RAIL_PIECE).coords)
    runs: list[list[Vec]] = []
    joined = False
    for a, b in zip(corners, corners[1:], strict=False):
        middle = LineString([a, b]).interpolate(0.5, normalized=True)
        if walled([a, b], walls) or any(gap.distance(middle) <= RAIL_REACH for gap in gaps):
            joined = False
            continue
        if joined:
            runs[-1].append(b)
        else:
            runs.append([a, b])
        joined = True
    if len(runs) > 1 and runs[0][0] == runs[-1][-1]:
        runs[0] = runs.pop()[:-1] + runs[0]
    return [list(LineString(run).simplify(0.005).coords) for run in runs]


def _shape(room: RoomSpec) -> Polygon:
    return _ring(room.polygon)


def _ring(points) -> Polygon:
    return Polygon([vec(p) for p in points]).buffer(0)
