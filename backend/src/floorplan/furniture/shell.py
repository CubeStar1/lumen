"""An empty room as the furnishing solver and the language model see it: its free floor, its walls
with their doors and windows, and the areas that must stay clear."""

import math
from dataclasses import dataclass

from shapely.geometry import LineString, Polygon, box
from shapely.ops import unary_union

from floorplan.geometry.orient import angle_between, angle_of
from floorplan.geometry.stairs import footprint as stair_footprint
from floorplan.geometry.vec import Vec, add, dot, length, normalized, scale, sub, vec
from floorplan.models import FloorSpec, Opening, OpeningType, RoomSpec, Wall

PARALLEL = math.radians(3)
ON_LINE = 0.1
WALLED_SHARE = 0.6
DOOR_ZONE = 0.9
WINDOW_ZONE = 0.5
STAIR_MARGIN = 0.6


@dataclass(frozen=True)
class Gap:
    """A door or window, as distances along the side it is on."""

    start: float
    end: float
    sill: float


@dataclass(frozen=True)
class Side:
    """One side of a room, along the inner face of its wall."""

    start: Vec
    end: Vec
    inward: Vec
    open: bool
    doors: tuple[Gap, ...]
    windows: tuple[Gap, ...]

    @property
    def length(self) -> float:
        return length(sub(self.end, self.start))

    def at(self, distance: float, inside: float = 0.0) -> Vec:
        along = normalized(sub(self.end, self.start))
        return add(self.start, add(scale(along, distance), scale(self.inward, inside)))

    def strip(self, gap: Gap, depth: float) -> Polygon:
        """The floor just inside a door or window."""
        return Polygon(
            [
                self.at(gap.start),
                self.at(gap.end),
                self.at(gap.end, depth),
                self.at(gap.start, depth),
            ]
        )


@dataclass(frozen=True)
class Shell:
    room: RoomSpec
    floor: Polygon
    sides: tuple[Side, ...]
    keep_clear: Polygon

    @property
    def origin(self) -> Vec:
        return (min(p.x for p in self.room.polygon), min(p.y for p in self.room.polygon))

    def window_zone(self, height: float) -> Polygon:
        """Floor where a piece this tall would cover a window."""
        return unary_union(
            [
                side.strip(window, WINDOW_ZONE)
                for side in self.sides
                for window in side.windows
                if height > window.sill
            ]
        )


def shell_of(room: RoomSpec, floor: FloorSpec, walls: list[Wall]) -> Shell:
    outline = Polygon([vec(p) for p in room.polygon])
    solid = [
        LineString([vec(w.start), vec(w.end)]).buffer(w.thickness / 2, cap_style="square")
        for w in walls
    ]
    solid += [
        box(
            c.position.x - c.size / 2,
            c.position.y - c.size / 2,
            c.position.x + c.size / 2,
            c.position.y + c.size / 2,
        )
        for c in floor.columns
    ]
    free = _largest(outline.difference(unary_union(solid)))
    sides = tuple(s for s in (_side(a, b, free, walls) for a, b in _edges(outline)) if s)
    doors = [side.strip(d, min(d.end - d.start, DOOR_ZONE)) for side in sides for d in side.doors]
    stairs = [stair_footprint(s).buffer(STAIR_MARGIN, join_style="mitre") for s in floor.stairs]
    return Shell(room, free, sides, unary_union(doors + stairs))


def _side(start: Vec, end: Vec, free: Polygon, walls: list[Wall]) -> Side | None:
    """The side along one edge of the (counter-clockwise) outline, or None if it is all corner."""
    along = normalized(sub(end, start))
    inward = (-along[1], along[0])
    span = length(sub(end, start))
    backing = [
        (wall, _span(wall, start, along)) for wall in walls if _on_edge(wall, start, end, inward)
    ]
    covered = unary_union(
        [LineString([(max(a, 0.0), 0), (min(b, span), 0)]) for _, (a, b) in backing if b > a]
    )
    thickness = max((wall.thickness for wall, _ in backing), default=0.0)

    face = [add(p, scale(inward, thickness / 2 + 0.005)) for p in (start, end)]
    clear = LineString(face).intersection(free)
    parts = [g for g in getattr(clear, "geoms", [clear]) if g.length > 0]
    if not parts:
        return None
    ends = sorted(
        max(parts, key=lambda g: g.length).coords, key=lambda p: dot(sub(p, start), along)
    )
    first, last = (add(p, scale(inward, -0.005)) for p in (ends[0], ends[-1]))
    shift = dot(sub(first, start), along)
    reach = length(sub(last, first))

    def gaps(include) -> tuple[Gap, ...]:
        found = []
        for wall, (a, b) in backing:
            forwards = dot(sub(vec(wall.end), vec(wall.start)), along) > 0
            for opening in filter(include, wall.openings):
                centre = (a + opening.offset if forwards else b - opening.offset) - shift
                low = max(centre - opening.width / 2, 0.0)
                high = min(centre + opening.width / 2, reach)
                if high > low:
                    found.append(Gap(low, high, opening.sill))
        return tuple(sorted(found, key=lambda g: g.start))

    return Side(
        start=first,
        end=last,
        inward=inward,
        open=covered.length < WALLED_SHARE * span,
        doors=gaps(lambda o: not _is_window(o)),
        windows=gaps(_is_window),
    )


def _is_window(opening: Opening) -> bool:
    return opening.type == OpeningType.WINDOW


def _on_edge(wall: Wall, start: Vec, end: Vec, normal: Vec) -> bool:
    a, b = vec(wall.start), vec(wall.end)
    if angle_between(angle_of((a, b)), angle_of((start, end))) > PARALLEL:
        return False
    if abs(dot(sub(a, start), normal)) > ON_LINE or abs(dot(sub(b, start), normal)) > ON_LINE:
        return False
    low, high = _span(wall, start, normalized(sub(end, start)))
    return min(high, length(sub(end, start))) - max(low, 0.0) > 0


def _span(wall: Wall, origin: Vec, along: Vec) -> tuple[float, float]:
    low, high = sorted(dot(sub(vec(p), origin), along) for p in (wall.start, wall.end))
    return low, high


def _edges(outline: Polygon) -> list[tuple[Vec, Vec]]:
    """The outline's straight edges, counter-clockwise, with corners on a straight run dropped."""
    ring = outline.simplify(0.01).normalize().exterior
    coords = list(ring.coords)[:-1]
    if not ring.is_ccw:
        coords.reverse()
    return list(zip(coords, coords[1:] + coords[:1], strict=True))


def _largest(shape) -> Polygon:
    parts = [g for g in getattr(shape, "geoms", [shape]) if isinstance(g, Polygon)]
    return max(parts, key=lambda g: g.area) if parts else Polygon()
