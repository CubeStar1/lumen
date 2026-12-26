"""Keeps staircases clear of walls that can't be there.

A door's swing next to a staircase is easily misread as a slanted wall cutting across it. No wall
runs through a stair, so a slanted one that does is replaced by the square corner it cuts off.
"""

import math
from collections.abc import Sequence

from shapely.geometry import LineString, Polygon
from shapely.geometry import Point as ShapelyPoint
from shapely.ops import unary_union

from floorplan.geometry.frame import map_floor
from floorplan.geometry.stairs import footprint
from floorplan.geometry.stairwells import climbs
from floorplan.geometry.vec import point, vec
from floorplan.models import (
    FloorSpec,
    LevelSpec,
    OpeningSpec,
    Point,
    RoomSpec,
    StairSpec,
    WallSpec,
)

MIN_SLANT = math.radians(10)
MIN_CUT = 0.3
SAME_POINT = 0.05
ALREADY_THERE = 0.1


def clear_stairways(levels: list[LevelSpec]) -> list[LevelSpec]:
    placed = [_stairs_in_place(level) for level in levels]
    cleared = []
    for index, level in enumerate(levels):
        stairs = climbs(placed, index, level_rise(levels, index))
        shift = level.offset
        floor = map_floor(level.floor, lambda p, s=shift: _moved(p, s.x, s.y))
        floor = _cleared(floor, [footprint(s) for s in stairs])
        back = map_floor(floor, lambda p, s=shift: _moved(p, -s.x, -s.y))
        cleared.append(level.model_copy(update={"floor": back}))
    return cleared


def level_rise(levels: Sequence[LevelSpec], index: int) -> float:
    """Height a stair on this level climbs: to the next level's floor, or to the ceiling."""
    if index + 1 < len(levels):
        return levels[index + 1].elevation - levels[index].elevation
    return levels[index].floor.height


def _stairs_in_place(level: LevelSpec) -> list[StairSpec]:
    shift = level.offset
    return map_floor(level.floor, lambda p: _moved(p, shift.x, shift.y)).stairs


def _moved(p: Point, dx: float, dy: float) -> Point:
    return Point(x=round(p.x + dx, 4), y=round(p.y + dy, 4))


def _cleared(floor: FloorSpec, stairs: list[Polygon]) -> FloorSpec:
    for stair in stairs:
        for wall in [w for w in floor.walls if _cuts(w, stair)]:
            floor = _squared_off(floor, wall, stair)
    return floor


def _cuts(wall: WallSpec, stair: Polygon) -> bool:
    (ax, ay), (bx, by) = vec(wall.start), vec(wall.end)
    slant = math.atan2(abs(by - ay), abs(bx - ax))
    slanted = MIN_SLANT < slant < math.pi / 2 - MIN_SLANT
    return slanted and _line(wall).intersection(stair).length > MIN_CUT


def _squared_off(floor: FloorSpec, wall: WallSpec, stair: Polygon) -> FloorSpec:
    a, b = wall.start, wall.end
    corner = min(
        (Point(x=b.x, y=a.y), Point(x=a.x, y=b.y)),
        key=lambda c: LineString([vec(a), vec(c), vec(b)]).intersection(stair).length,
    )
    others = [w for w in floor.walls if w.id != wall.id]
    standing = unary_union([_line(w).buffer(ALREADY_THERE) for w in others])
    legs = [
        wall.model_copy(update={"id": f"{wall.id}{suffix}", "start": start, "end": end})
        for suffix, start, end in (("a", a, corner), ("b", corner, b))
    ]
    legs = [leg for leg in legs if not standing.contains(_line(leg))]
    openings = [
        o.model_copy(
            update={
                "wall": (nearest := min(legs, key=lambda leg: _line(leg).distance(_spot(o)))).id,
                "position": _onto(nearest, o),
            }
        )
        if o.wall == wall.id and legs
        else o
        for o in floor.openings
    ]
    rooms = [_with_corner(room, a, b, corner) for room in floor.rooms]
    return floor.model_copy(
        update={"walls": [*others, *legs], "openings": openings, "rooms": rooms}
    )


def _with_corner(room: RoomSpec, a: Point, b: Point, corner: Point) -> RoomSpec:
    """The room with the corner put in where its outline ran along the slanted wall."""
    outline: list[Point] = []
    for p, q in zip(room.polygon, room.polygon[1:] + room.polygon[:1], strict=True):
        outline.append(p)
        if (_same(p, a) and _same(q, b)) or (_same(p, b) and _same(q, a)):
            outline.append(corner)
    return room.model_copy(update={"polygon": outline})


def _same(p: Point, q: Point) -> bool:
    return math.dist(vec(p), vec(q)) <= SAME_POINT


def _spot(opening: OpeningSpec) -> ShapelyPoint:
    return ShapelyPoint(vec(opening.position))


def _onto(wall: WallSpec, opening: OpeningSpec) -> Point:
    line = _line(wall)
    spot = line.interpolate(line.project(_spot(opening)))
    return point((spot.x, spot.y))


def _line(wall: WallSpec) -> LineString:
    return LineString([vec(wall.start), vec(wall.end)])
