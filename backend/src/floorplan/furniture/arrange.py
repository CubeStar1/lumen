"""The furniture as it is drawn in 3D: each piece with its height and room, and chairs set
around the dining tables."""

import math

from shapely.geometry import LineString, Polygon
from shapely.geometry import Point as ShapelyPoint
from shapely.ops import unary_union

from floorplan.furniture.catalog import CATALOG, default_seats
from floorplan.furniture.footprint import Footprint, degrees, footprint_of
from floorplan.geometry.vec import Vec, point, scale, vec
from floorplan.models import Fixture, FixtureSpec, FixtureType, FloorSpec, Wall

SEAT_SPACING = 0.6
TUCK = 0.2
TOUCH = 0.02


def arrange(floor: FloorSpec, walls: list[Wall]) -> list[Fixture]:
    rooms = {r.id: Polygon([vec(p) for p in r.polygon]) for r in floor.rooms if len(r.polygon) >= 3}
    fixtures = [_fixture(spec, footprint_of(spec), spec.type, spec.id) for spec in floor.fixtures]
    solid = unary_union(
        [
            LineString([vec(w.start), vec(w.end)]).buffer(w.thickness / 2, cap_style="flat")
            for w in walls
        ]
    )
    for table in [s for s in floor.fixtures if s.type == FixtureType.DINING_TABLE]:
        taken = unary_union(
            [solid]
            + [
                footprint_of(other).shape
                for other in floor.fixtures
                if other.id != table.id and other.type != FixtureType.RUG
            ]
        )
        count, places = _seating(table)
        free = [p for p in places if not p.shape.buffer(-TOUCH).intersects(taken)]
        fixtures += [
            _fixture(table, seat, FixtureType.CHAIR, f"{table.id}-seat{i + 1}")
            for i, seat in enumerate(free[:count])
        ]
    return [f.model_copy(update={"room": _room(f, rooms)}) for f in fixtures]


def _fixture(
    spec: FixtureSpec, footprint: Footprint, kind: FixtureType, fixture_id: str
) -> Fixture:
    return Fixture(
        id=fixture_id,
        type=kind,
        room=None,
        position=point(footprint.centre),
        width=round(footprint.width, 4),
        depth=round(footprint.depth, 4),
        height=CATALOG[kind].height,
        rotation=degrees(footprint.front),
        source=spec.source,
    )


def _room(fixture: Fixture, rooms: dict[str, Polygon]) -> str | None:
    centre = ShapelyPoint(vec(fixture.position))
    return next((room_id for room_id, shape in rooms.items() if shape.covers(centre)), None)


def _seating(table: FixtureSpec) -> tuple[int, list[Footprint]]:
    """How many chairs a table takes, and the places for them in order of preference: along its
    two long sides, then at its ends."""
    top = footprint_of(table)
    if top.width < top.depth:
        top = Footprint(top.centre, top.depth, top.width, top.side)
    count = table.seats if table.seats is not None else default_seats(top.width)
    per_side = min(math.ceil(count / 2), max(1, int(top.width / SEAT_SPACING)))

    places: list[tuple[Vec, Vec]] = []
    for i in range(per_side):
        along = top.width * ((i + 0.5) / per_side - 0.5)
        places += [(top.at(along, s * top.depth / 2), scale(top.front, -s)) for s in (1, -1)]
    places += [(top.at(s * top.width / 2, 0.0), scale(top.side, -s)) for s in (1, -1)]
    return count, [_chair(edge, facing) for edge, facing in places]


def _chair(edge: Vec, facing: Vec) -> Footprint:
    """A chair pushed partly under the table at a point on its edge."""
    width, depth, _ = CATALOG[FixtureType.CHAIR].size
    return Footprint(edge, width, depth, facing).moved(scale(facing, TUCK - depth / 2))
