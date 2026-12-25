"""Cleans up drawn furniture: squares it to the walls, holds it to real sizes, stands it against
its wall and keeps it inside the room.

Drawn pieces are never moved to clear a door: what is drawn is what the architect intended.
"""

import math
from dataclasses import dataclass

from shapely.geometry import Point as ShapelyPoint
from shapely.geometry import Polygon

from floorplan.furniture.catalog import CATALOG, COUNTERS, INSETS
from floorplan.furniture.footprint import Footprint, footprint_of, with_footprint
from floorplan.geometry.build import build_walls
from floorplan.geometry.orient import dominant_angles
from floorplan.geometry.stairs import footprint as stair_footprint
from floorplan.geometry.vec import Vec, dot, length, normalized, scale, sub, vec
from floorplan.models import FixtureSpec, FloorSpec, Wall

SNAP_ANGLE = math.radians(12)
WALL_PULL = 0.25
MAX_PUSH = 0.6
PASSES = 3
TOUCH = 0.05
SETTLED = 0.002
SAME_DIRECTION = math.cos(math.radians(5))
LARGE_CLAMP = 0.3
DUPLICATE_OVERLAP = 0.5


@dataclass(frozen=True)
class WallSide:
    """A wall as a piece on one side of it sees it."""

    normal: Vec
    """Unit vector from the wall towards the piece."""
    gap: float
    """Free distance between the wall's face and the piece; negative where they overlap."""
    push: Vec
    """The shortest move that takes the piece off the wall."""
    beside: bool
    """Whether the piece stands alongside the wall rather than past its end."""


def fit_fixtures(floor: FloorSpec) -> tuple[FloorSpec, list[str]]:
    if not floor.fixtures:
        return floor, []
    walls, _ = build_walls(floor)
    angles = dominant_angles([(vec(w.start), vec(w.end)) for w in walls])

    resized: list[str] = []
    fitted: list[tuple[FixtureSpec, Footprint]] = []
    for spec in floor.fixtures:
        footprint = _square_up(footprint_of(spec), angles)
        held, changed = _hold_to_size(spec, footprint)
        if changed:
            resized.append(_name(spec))
        fitted.append((spec, _stand(spec, held, walls)))

    fixtures = [with_footprint(s, f) for s, f in _settle_insets(fitted)]
    fixtures, warnings = _placed(floor, fixtures)
    if resized:
        warnings.append(
            f"Furniture drawn at an unlikely size was corrected ({', '.join(resized)}); "
            "the plan's scale may be off."
        )
    return floor.model_copy(update={"fixtures": _without_duplicates(fixtures)}), warnings


def wall_side(footprint: Footprint, wall: Wall) -> WallSide:
    start, end = vec(wall.start), vec(wall.end)
    along = normalized(sub(end, start))
    span = length(sub(end, start))
    offset = sub(footprint.centre, start)
    normal = (-along[1], along[0])
    distance = dot(offset, normal)
    if distance < 0:
        normal, distance = scale(normal, -1), -distance

    half = wall.thickness / 2
    position, reach = dot(offset, along), footprint.reach(along)
    gap = distance - footprint.reach(normal) - half
    past_end = span + half - (position - reach)
    past_start = position + reach + half
    pushes = [scale(normal, -gap), scale(along, past_end), scale(along, -past_start)]
    return WallSide(
        normal=normal,
        gap=gap,
        push=min(pushes, key=length),
        beside=min(past_end, past_start) > TOUCH + half,
    )


def _square_up(footprint: Footprint, angles: list[float]) -> Footprint:
    facing = math.atan2(footprint.front[1], footprint.front[0])
    quarter = math.pi / 2
    turns = [
        (angle - facing + quarter / 2) % quarter - quarter / 2 for angle in angles
    ]  # to the nearest direction parallel or perpendicular to each wall angle
    turn = min(turns, key=abs, default=0.0)
    if abs(turn) > SNAP_ANGLE:
        return footprint
    facing += turn
    front = (round(math.cos(facing), 9), round(math.sin(facing), 9))
    return Footprint(footprint.centre, footprint.width, footprint.depth, front)


def _hold_to_size(spec: FixtureSpec, footprint: Footprint) -> tuple[Footprint, bool]:
    item = CATALOG[spec.type]
    width = min(max(footprint.width, item.widths[0]), item.widths[1])
    depth = min(max(footprint.depth, item.depths[0]), item.depths[1])
    large = any(
        abs(held / drawn - 1) > LARGE_CLAMP
        for held, drawn in ((width, footprint.width), (depth, footprint.depth))
    )
    return footprint.resized(width, depth, keep_back=item.against_wall), large


def _stand(spec: FixtureSpec, footprint: Footprint, walls: list[Wall]) -> Footprint:
    """The piece flush with the wall behind it, if there is one, and clear of every other."""
    if CATALOG[spec.type].against_wall:
        behind = [
            side
            for side in (wall_side(footprint, w) for w in walls)
            if side.beside
            and dot(side.normal, footprint.front) > SAME_DIRECTION
            and 0 < side.gap <= WALL_PULL
        ]
        if behind:
            nearest = min(behind, key=lambda s: s.gap)
            footprint = footprint.moved(scale(nearest.normal, -nearest.gap))

    for _ in range(PASSES):
        for wall in walls:
            side = wall_side(footprint, wall)
            if side.beside and side.gap < -SETTLED and length(side.push) <= MAX_PUSH:
                footprint = footprint.moved(side.push)
    return _narrowed(spec, footprint, walls)


def _narrowed(spec: FixtureSpec, footprint: Footprint, walls: list[Wall]) -> Footprint:
    """Trims a piece still caught between two walls, like a counter run drawn a little long."""
    for wall in walls:
        side = wall_side(footprint, wall)
        sideways = abs(dot(side.normal, footprint.side)) > SAME_DIRECTION
        width = footprint.width + side.gap
        if not (side.beside and sideways and side.gap < -SETTLED and -side.gap <= MAX_PUSH):
            continue
        if width >= CATALOG[spec.type].widths[0]:
            trimmed = footprint.resized(width, footprint.depth, keep_back=True)
            footprint = trimmed.moved(scale(side.normal, -side.gap / 2))
    return footprint


def _settle_insets(
    fitted: list[tuple[FixtureSpec, Footprint]],
) -> list[tuple[FixtureSpec, Footprint]]:
    """Lines sinks and hobs up with the counter they are set into."""
    counters = [f for spec, f in fitted if spec.type in COUNTERS]
    return [
        (spec, _inset(footprint, counters) if spec.type in INSETS else footprint)
        for spec, footprint in fitted
    ]


def _inset(footprint: Footprint, counters: list[Footprint]) -> Footprint:
    host = next((c for c in counters if c.contains(footprint.centre)), None)
    return set_into(host, footprint.width, footprint.depth, footprint.centre) if host else footprint


def set_into(host: Footprint, width: float, depth: float, near: Vec) -> Footprint:
    """A sink or hob in the middle of the counter's depth, as close to `near` as it fits."""
    margin = 0.05
    width = min(width, host.width - 2 * margin)
    depth = min(depth, host.depth - 2 * margin)
    room = (host.width - width) / 2 - margin
    along = min(max(host.local(near)[0], -room), room)
    return Footprint(host.at(along, 0.0), width, depth, host.front)


def _placed(floor: FloorSpec, fixtures: list[FixtureSpec]) -> tuple[list[FixtureSpec], list[str]]:
    rooms = [Polygon([vec(p) for p in r.polygon]) for r in floor.rooms if len(r.polygon) >= 3]
    stairs = [stair_footprint(s) for s in floor.stairs]
    kept, warnings = [], []
    for fixture in fixtures:
        centre = ShapelyPoint(vec(fixture.position))
        if not any(room.covers(centre) for room in rooms):
            warnings.append(f"{_name(fixture).capitalize()} is outside every room; dropped.")
        elif any(stair.covers(centre) for stair in stairs):
            warnings.append(f"{_name(fixture).capitalize()} is on the stairs; dropped.")
        else:
            kept.append(fixture)
    return kept, warnings


def _without_duplicates(fixtures: list[FixtureSpec]) -> list[FixtureSpec]:
    """The larger of any two pieces of one type that mostly overlap, in the original order."""
    shapes = {f.id: footprint_of(f).shape for f in fixtures}
    kept: list[FixtureSpec] = []
    for fixture in sorted(fixtures, key=lambda f: -shapes[f.id].area):
        shape = shapes[fixture.id]
        if not any(
            other.type == fixture.type
            and shape.intersection(shapes[other.id]).area > DUPLICATE_OVERLAP * shape.area
            for other in kept
        ):
            kept.append(fixture)
    ids = {f.id for f in kept}
    return [f for f in fixtures if f.id in ids]


def _name(fixture: FixtureSpec) -> str:
    return fixture.type.replace("_", " ")
