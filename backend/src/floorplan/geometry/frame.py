"""Converts specs from image convention (origin top-left, +y down) to the world frame used by
the geometry and by Unity: +y up, with the whole building's footprint centred on the origin."""

import math
from collections.abc import Callable
from dataclasses import dataclass

from shapely.geometry import Polygon
from shapely.geometry.polygon import orient

from floorplan.models import BuildingSpec, FixtureSpec, FloorSpec, LandingSpec, Point


@dataclass(frozen=True)
class Frame:
    centre_x: float
    centre_y: float

    def convert(self, p: Point, offset: Point) -> Point:
        return Point(
            x=round(p.x + offset.x - self.centre_x, 4), y=round(self.centre_y - p.y - offset.y, 4)
        )


def building_frame(spec: BuildingSpec) -> Frame:
    points = [
        (p.x + level.offset.x, p.y + level.offset.y)
        for level in spec.levels
        for room in level.floor.rooms
        for p in room.polygon
    ]
    xs, ys = [x for x, _ in points], [y for _, y in points]
    return Frame((min(xs) + max(xs)) / 2, (min(ys) + max(ys)) / 2)


def to_world(floor: FloorSpec, frame: Frame, offset: Point) -> FloorSpec:
    moved = map_floor(floor, lambda p: frame.convert(p, offset))
    rooms = [r.model_copy(update={"polygon": counter_clockwise(r.polygon)}) for r in moved.rooms]
    return moved.model_copy(update={"rooms": rooms})


def map_floor(floor: FloorSpec, move: Callable[[Point], Point], lengths: float = 1.0) -> FloorSpec:
    """The floor with every point moved by `move` and every width multiplied by `lengths`."""

    def size(value: float) -> float:
        return round(value * lengths, 4)

    rooms = [
        r.model_copy(
            update={
                "polygon": [move(p) for p in r.polygon],
                "label": move(r.label) if r.label else None,
            }
        )
        for r in floor.rooms
    ]
    walls = [
        w.model_copy(
            update={
                "start": move(w.start),
                "end": move(w.end),
                "thickness": size(w.thickness) if w.thickness else None,
            }
        )
        for w in floor.walls
    ]
    openings = [
        o.model_copy(
            update={
                "position": move(o.position),
                "width": size(o.width) if o.height is None else o.width,
            }
        )
        for o in floor.openings
    ]
    stairs = [
        s.model_copy(
            update={
                "flights": [
                    f.model_copy(
                        update={
                            "start": move(f.start),
                            "end": move(f.end),
                            "via": move(f.via) if f.via else None,
                            "width": size(f.width),
                        }
                    )
                    for f in s.flights
                ],
                "landings": [
                    LandingSpec(polygon=[move(p) for p in landing.polygon])
                    for landing in s.landings
                ],
            }
        )
        for s in floor.stairs
    ]
    columns = [
        c.model_copy(update={"position": move(c.position), "size": size(c.size)})
        for c in floor.columns
    ]
    return floor.model_copy(
        update={
            "rooms": rooms,
            "walls": walls,
            "openings": openings,
            "stairs": stairs,
            "columns": columns,
            "fixtures": [_map_fixture(f, move, lengths) for f in floor.fixtures],
            "voids": [[move(p) for p in void] for void in floor.voids],
            "roofs": [
                r.model_copy(update={"outline": [move(p) for p in r.outline]}) for r in floor.roofs
            ],
        }
    )


def _map_fixture(
    fixture: FixtureSpec, move: Callable[[Point], Point], lengths: float
) -> FixtureSpec:
    """The direction is carried over by moving a point far in front, so turns and flips work."""
    angle, reach = math.radians(fixture.rotation), 100.0
    position = move(fixture.position)
    ahead = move(
        Point(
            x=fixture.position.x + reach * math.cos(angle),
            y=fixture.position.y + reach * math.sin(angle),
        )
    )
    rotation = math.degrees(math.atan2(ahead.y - position.y, ahead.x - position.x))
    return fixture.model_copy(
        update={
            "position": position,
            "width": round(fixture.width * lengths, 4),
            "depth": round(fixture.depth * lengths, 4),
            "rotation": round(rotation, 2) % 360,
        }
    )


def counter_clockwise(polygon: list[Point]) -> list[Point]:
    oriented = orient(Polygon([(p.x, p.y) for p in polygon]), sign=1.0)
    return [Point(x=x, y=y) for x, y in oriented.exterior.coords[:-1]]
