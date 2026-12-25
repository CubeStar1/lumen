"""Moves a wall of a wall-first floor sideways, taking along the walls that meet it and the
furniture that stands against it or in its way."""

import math
from itertools import count

from floorplan.furniture.footprint import Footprint, footprint_of
from floorplan.geometry.orient import angle_between, angle_of
from floorplan.geometry.vec import Vec, add, dot, length, normalized, point, scale, sub, vec
from floorplan.models import FloorSpec, OpeningSpec, WallSpec

TOUCHING = 0.12
AGAINST = 0.3
PARALLEL = math.radians(10)


def move_wall(floor: FloorSpec, wall_id: str, by: Vec) -> FloorSpec:
    """The floor with one wall shifted by `by`, which must be square to it. Walls that end on it
    are stretched or shortened to follow. One that carries on in the same line stays where it is,
    and a short return closes the gap to it."""
    moved = next(w for w in floor.walls if w.id == wall_id)
    start, end = vec(moved.start), vec(moved.end)
    shifted = moved.model_copy(update={"start": point(add(start, by)), "end": point(add(end, by))})

    walls: list[WallSpec] = []
    for wall in floor.walls:
        if wall.id == wall_id:
            walls.append(shifted)
            continue
        if _parallel(wall, moved):
            walls.append(wall)
            continue
        updates = {}
        for name in ("start", "end"):
            tip = vec(getattr(wall, name))
            if _touches(tip, start, end):
                updates[name] = point(_follow(tip, wall, by))
        walls.append(wall.model_copy(update=updates))

    taken = {w.id for w in floor.walls}
    ids = (name for n in count(1) if (name := f"w{n}") not in taken)
    for corner in (start, end):
        carries_on = any(
            _parallel(w, moved)
            and w.id != wall_id
            and min(math.dist(corner, vec(w.start)), math.dist(corner, vec(w.end))) <= TOUCHING
            for w in floor.walls
        )
        gap = scale(by, 0.5)
        if carries_on and not any(
            _touches(add(corner, gap), vec(w.start), vec(w.end)) for w in walls
        ):
            ends = {"start": point(corner), "end": point(add(corner, by))}
            walls.append(moved.model_copy(update={"id": next(ids), **ends}))

    openings = [_carried(o, wall_id, start, end, by) for o in floor.openings]
    fixtures = [
        f.model_copy(update={"position": point(add(vec(f.position), by))})
        if _is_pushed(footprint_of(f), start, end, by)
        else f
        for f in floor.fixtures
    ]
    return floor.model_copy(update={"walls": walls, "openings": openings, "fixtures": fixtures})


def _parallel(a: WallSpec, b: WallSpec) -> bool:
    lines = ((vec(w.start), vec(w.end)) for w in (a, b))
    return angle_between(*(angle_of(line) for line in lines)) < PARALLEL


def _touches(p: Vec, start: Vec, end: Vec) -> bool:
    along = normalized(sub(end, start))
    offset = sub(p, start)
    position = dot(offset, along)
    aside = abs(offset[0] * along[1] - offset[1] * along[0])
    return aside <= TOUCHING and -TOUCHING <= position <= length(sub(end, start)) + TOUCHING


def _follow(tip: Vec, wall: WallSpec, by: Vec) -> Vec:
    """Slides a wall's end along the wall until it has moved as far across as `by`."""
    along = normalized(sub(vec(wall.end), vec(wall.start)))
    distance = length(by)
    across = dot(along, scale(by, 1 / distance))
    return add(tip, scale(along, distance / across))


def _is_pushed(piece: Footprint, start: Vec, end: Vec, by: Vec) -> bool:
    """Whether a piece stands against the wall, on either side, or where the wall is going."""
    along = normalized(sub(end, start))
    offset = sub(piece.centre, start)
    if not 0 <= dot(offset, along) <= length(sub(end, start)):
        return False
    ahead = normalized(by)
    distance, reach = dot(offset, ahead), piece.reach(ahead)
    return abs(distance) - reach <= AGAINST or 0 < distance < length(by) + reach


def _carried(opening: OpeningSpec, wall_id: str, start: Vec, end: Vec, by: Vec) -> OpeningSpec:
    on_wall = opening.wall == wall_id or (
        opening.wall is None and _touches(vec(opening.position), start, end)
    )
    if not on_wall:
        return opening
    return opening.model_copy(update={"position": point(add(vec(opening.position), by))})
