"""The windows of a home, and when the sun shines in through each."""

import math
from collections.abc import Iterator
from dataclasses import dataclass, field

from shapely.geometry import LineString, Polygon
from shapely.geometry.base import BaseGeometry
from shapely.ops import unary_union

from floorplan.geometry.openings import rooms_beside
from floorplan.geometry.vec import vec
from floorplan.models import BuildingGeometry, LevelGeometry, OpeningType, Room
from floorplan.sun.position import Sun

LOWEST = 1.0
"""Degrees above the horizon from which sunlight counts."""
WIDTH_SHARE = 0.8
"""How much of a window's width its own reveal may shade before no sun to speak of is left."""
STEP = 3
"""Degrees between the directions a window's view of the sky is looked into."""
SIGHT = 60.0
CLEARANCE = 0.4
GLAZED = (OpeningType.WINDOW, OpeningType.SLIDING_DOOR)


@dataclass(frozen=True)
class Block:
    """One floor of the home, as something that can stand in the light."""

    outline: BaseGeometry
    top: float


@dataclass(frozen=True)
class Window:
    level: int
    room: str
    facing: float
    """The way out, in degrees clockwise from the top of the drawing."""
    width: float
    height: float
    depth: float
    skyline: list[float] = field(repr=False)
    """How high the rest of the home reaches in the way, from hard left to hard right."""

    def is_sunlit(self, sun: Sun, top: float) -> bool:
        aside = (sun.azimuth - top - self.facing + 180) % 360 - 180
        if sun.altitude < LOWEST or abs(aside) >= 90:
            return False
        if sun.altitude < self.skyline[round((aside + 90) / STEP)]:
            return False
        slant = math.radians(aside)
        across = self.depth * abs(math.tan(slant))
        down = self.depth * math.tan(math.radians(sun.altitude)) / math.cos(slant)
        return across < self.width * WIDTH_SHARE and down < self.height * WIDTH_SHARE


def windows_of(geometry: BuildingGeometry) -> list[Window]:
    blocks = [
        Block(
            unary_union([_outline(room) for room in level.rooms if not room.outdoor]),
            level.elevation + level.height,
        )
        for level in geometry.levels
    ]
    return [window for level in geometry.levels for window in _of_level(level, blocks)]


def _outline(room: Room) -> Polygon:
    return Polygon([vec(p) for p in room.polygon])


def _of_level(level: LevelGeometry, blocks: list[Block]) -> Iterator[Window]:
    rooms = {room.id: room for room in level.rooms}
    beside = rooms_beside(level.rooms, level.walls)
    for wall in level.walls:
        dx, dy = wall.end.x - wall.start.x, wall.end.y - wall.start.y
        length = math.hypot(dx, dy)
        for opening in wall.openings:
            inside = [rooms[r] for r in beside.get(opening.id, []) if not rooms[r].outdoor]
            if opening.type not in GLAZED or len(inside) != 1:
                continue
            share = opening.offset / length
            at = (wall.start.x + dx * share, wall.start.y + dy * share)
            facing = _way_out(at, (-dy / length, dx / length), inside[0])
            middle = level.elevation + (opening.sill + opening.head) / 2
            yield Window(
                level=level.index,
                room=inside[0].id,
                facing=facing,
                width=opening.width,
                height=opening.head - opening.sill,
                depth=wall.thickness,
                skyline=_skyline(at, facing, middle, blocks),
            )


def _way_out(at: tuple[float, float], normal: tuple[float, float], inside: Room) -> float:
    towards_room = (inside.centroid.x - at[0]) * normal[0] + (inside.centroid.y - at[1]) * normal[1]
    x, y = normal if towards_room < 0 else (-normal[0], -normal[1])
    return math.degrees(math.atan2(x, y)) % 360


def _skyline(
    at: tuple[float, float], facing: float, height: float, blocks: list[Block]
) -> list[float]:
    """The altitude below which the home's own walls hide the sky, for each direction."""
    skyline = []
    start = _towards(at, facing, CLEARANCE)
    for aside in range(-90, 91, STEP):
        ray = LineString([start, _towards(start, facing + aside, SIGHT)])
        hidden = 0.0
        for block in blocks:
            if block.top <= height:
                continue
            met = ray.intersection(block.outline)
            if not met.is_empty:
                distance = max(met.distance(ray.interpolate(0)), CLEARANCE)
                hidden = max(hidden, math.degrees(math.atan2(block.top - height, distance)))
        skyline.append(hidden)
    return skyline


def _towards(at: tuple[float, float], bearing: float, distance: float) -> tuple[float, float]:
    way = math.radians(bearing)
    return at[0] + math.sin(way) * distance, at[1] + math.cos(way) * distance
