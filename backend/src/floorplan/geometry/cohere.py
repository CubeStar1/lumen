"""Makes the floors of a building agree with each other once they are stacked.

Each floor is read from its own drawing, so an outer wall that runs straight up the building comes
out a few centimetres apart from floor to floor, sometimes slightly askew, and with a different
thickness. Outer walls that lie over a longer one on another level are moved onto its line, along
with everything that touches them, and walls of one kind get one thickness throughout.
"""

import math
from collections import defaultdict
from dataclasses import dataclass

from shapely.geometry import LineString
from shapely.geometry import Point as ShapelyPoint

from floorplan.geometry.frame import map_floor
from floorplan.geometry.vec import vec
from floorplan.models import LevelSpec, Point, WallKind, WallSpec

SAME_LINE = 0.25
MAX_SKEW = math.radians(5)
MIN_LENGTH = 0.8
MIN_SHARED = 0.3
TOUCHING = 0.04
OUTER = (WallKind.EXTERIOR, WallKind.PARAPET)
ONE_THICKNESS = (WallKind.EXTERIOR, WallKind.INTERIOR)


@dataclass(frozen=True)
class _Line:
    """An outer wall along x (axis 0) or y (axis 1), in the coordinates all levels share."""

    level: int
    axis: int
    encloses: bool
    at: float
    start: float
    end: float
    skew: float
    segment: LineString
    """The wall in its own level's coordinates."""

    @property
    def length(self) -> float:
        return self.end - self.start

    @property
    def standing(self) -> tuple[bool, float]:
        """How much it counts as the true line: walls of rooms lead parapets, then long and
        straight ones lead."""
        return self.encloses, self.length * (1 - self.skew / MAX_SKEW)

    def lies_over(self, other: "_Line") -> bool:
        shared = min(self.end, other.end) - max(self.start, other.start)
        return (
            self.level != other.level
            and self.axis == other.axis
            and abs(self.at - other.at) <= SAME_LINE
            and shared >= MIN_SHARED * min(self.length, other.length)
        )


def cohere(levels: list[LevelSpec]) -> list[LevelSpec]:
    if len(levels) < 2:
        return levels
    moves = _moves([line for i, level in enumerate(levels) for line in _lines(i, level)])
    thickness = _thickness(levels)
    return [_settled(level, moves[i], thickness) for i, level in enumerate(levels)]


def _lines(index: int, level: LevelSpec) -> list[_Line]:
    lines = []
    for wall in level.floor.walls:
        a, b = vec(wall.start), vec(wall.end)
        spans = [abs(b[0] - a[0]), abs(b[1] - a[1])]
        axis = 0 if spans[0] >= spans[1] else 1
        skew = math.atan2(spans[1 - axis], spans[axis])
        if wall.kind not in OUTER or spans[axis] < MIN_LENGTH or skew >= MAX_SKEW:
            continue
        shift = vec(level.offset)
        ends = sorted((a[axis] + shift[axis], b[axis] + shift[axis]))
        at = (a[1 - axis] + b[1 - axis]) / 2 + shift[1 - axis]
        encloses = wall.kind == WallKind.EXTERIOR
        lines.append(_Line(index, axis, encloses, at, *ends, skew, LineString([a, b])))
    return lines


def _moves(lines: list[_Line]) -> dict[int, list[tuple[_Line, float]]]:
    """For each level, its walls that move and the line each one moves to."""
    leaders: list[_Line] = []
    moves = defaultdict(list)
    for line in sorted(lines, key=lambda line: line.standing, reverse=True):
        leader = next((other for other in leaders if line.lies_over(other)), None)
        if leader is None:
            leaders.append(line)
        else:
            moves[line.level].append((line, leader.at))
    return moves


def _thickness(levels: list[LevelSpec]) -> dict[WallKind, float]:
    """The thickness that most of the length of each kind of wall is drawn with."""
    lengths: dict[WallKind, dict[float, float]] = defaultdict(lambda: defaultdict(float))
    for wall in (w for level in levels for w in level.floor.walls):
        if wall.kind in ONE_THICKNESS and wall.thickness:
            lengths[wall.kind][wall.thickness] += math.dist(vec(wall.start), vec(wall.end))
    return {kind: max(found, key=found.get) for kind, found in lengths.items()}


def _settled(
    level: LevelSpec, moves: list[tuple[_Line, float]], thickness: dict[WallKind, float]
) -> LevelSpec:
    shift = vec(level.offset)

    def move(p: Point) -> Point:
        to = [p.x, p.y]
        for line, at in moves:
            if line.segment.distance(ShapelyPoint(p.x, p.y)) <= TOUCHING:
                to[1 - line.axis] = round(at - shift[1 - line.axis], 4)
        return Point(x=to[0], y=to[1])

    def thick(wall: WallSpec) -> WallSpec:
        return wall.model_copy(update={"thickness": thickness.get(wall.kind, wall.thickness)})

    floor = map_floor(level.floor, move)
    walls = [thick(w) for w in floor.walls]
    return level.model_copy(update={"floor": floor.model_copy(update={"walls": walls})})
