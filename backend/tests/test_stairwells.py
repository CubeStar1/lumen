import pytest
from factories import rect
from shapely.geometry import Point as ShapelyPoint
from shapely.geometry import Polygon
from test_building import ring_floor
from test_stairs import flight, solid_wall, stair

from floorplan.building import stack
from floorplan.geometry.stairs import build_stair
from floorplan.geometry.stairwells import Storey, building_stairs
from floorplan.models import RoomType, StairDirection

RISE = 3.15


def turning_stair(first=10, second=10, stair_id="s1", x=0.0):
    """Climbs 2.5 m along +x, turns on a landing and climbs 2.5 m along +y."""
    return stair(
        flight((x, 0.5), (x + 2.5, 0.5), risers=first),
        flight((x + 3, 1), (x + 3, 3.5), risers=second),
        landings=[[(x + 2.5, 0), (x + 3.5, 0), (x + 3.5, 1), (x + 2.5, 1)]],
        stair_id=stair_id,
    )


def staircase_room(x0=-2.0, y0=0.0, x1=3.5, y1=6.0):
    return rect("r1", x0, y0, x1, y1).model_copy(update={"type": RoomType.STAIRCASE})


def covers(well, x, y):
    return well.contains(ShapelyPoint(x, y))


def test_a_stair_cut_by_the_plan_takes_the_shape_drawn_on_the_floor_above():
    ground = Storey([turning_stair(7, 6, x=-0.4)], [], RISE)
    first = Storey([turning_stair()], [], RISE)

    below, above = building_stairs([ground, first])

    assert len(below.stairs[0].steps) == 20
    assert below.stairs[0].steps[-1].top == pytest.approx(RISE)
    assert below.warnings == []
    climbing = next(s for s in above.stairs if s.steps)
    assert below.stairs[0].steps[0].corners == climbing.steps[0].corners


def test_a_stair_that_fits_its_climb_keeps_its_own_shape():
    ground = Storey([turning_stair(9, 9, x=-0.4)], [], RISE)

    below, _ = building_stairs([ground, Storey([turning_stair()], [], RISE)])

    assert len(below.stairs[0].steps) == 18


def test_a_down_stair_gives_its_shape_to_a_climb_missing_from_the_floor_below():
    down = turning_stair().model_copy(update={"direction": StairDirection.DOWN})

    below, above = building_stairs([Storey([], [], RISE), Storey([down], [], RISE)])

    assert below.stairs[0].steps[-1].top == pytest.approx(RISE)
    assert len(above.wells) == 1 and len(above.stairs) == 1


def test_upper_steps_leave_room_to_walk_under_them():
    built, _ = build_stair(turning_stair(), [], RISE)

    assert built.steps[0].bottom == 0
    assert built.steps[-1].bottom_back == pytest.approx(RISE - 0.15)
    assert built.landings[0].bottom == pytest.approx(RISE / 2 - 0.15)


def test_the_inside_of_the_turn_is_open_in_a_staircase_room_only():
    room = staircase_room()
    hall = room.model_copy(update={"type": RoomType.HALLWAY})

    _, stairs = building_stairs([Storey([turning_stair()], [], RISE), Storey([], [], 3.0, [room])])
    _, plain = building_stairs([Storey([turning_stair()], [], RISE), Storey([], [], 3.0, [hall])])

    assert covers(stairs.wells[0], 1.2, 2.2)
    assert not covers(plain.wells[0], 1.2, 2.2)


def test_beyond_the_arrival_room_only_headroom_is_opened():
    room = staircase_room(x0=2.2)

    _, above = building_stairs([Storey([turning_stair()], [], RISE), Storey([], [], 3.0, [room])])

    assert not covers(above.wells[0], 0.3, 0.5)
    assert covers(above.wells[0], 1.9, 0.5)
    assert covers(above.wells[0], 3.0, 2.0)


def test_the_way_onto_the_next_stair_and_off_the_last_one_stays_clear():
    room = staircase_room()
    walls = [solid_wall((-2, 0), (3.5, 0)), solid_wall((3.5, 0), (3.5, 6))]
    storeys = [Storey([turning_stair()], walls, RISE, [room]) for _ in range(2)]

    _, above = building_stairs(storeys)

    railings = next(s for s in above.stairs if not s.steps).railings
    points = [(p.x, p.y) for run in railings for p in run]
    assert railings
    assert not any(abs(x) < 0.05 and 0.2 < y < 0.8 for x, y in points)
    assert not any(abs(y - 3.5) < 0.05 and x > 2.7 for x, y in points)


def test_no_hairline_floor_is_left_between_an_opening_and_the_walls():
    corners = [(-2, -0.05), (3.54, -0.05), (3.54, 6), (-2, 6)]
    floors = [ring_floor(corners) for _ in range(2)]
    for floor in floors:
        floor.stairs.append(turning_stair())
        floor.rooms[0] = floor.rooms[0].model_copy(update={"type": RoomType.STAIRCASE})

    levels = stack([(floor, []) for floor in floors], [False, False]).geometry.levels

    outline = Polygon([(p.x, p.y) for p in levels[1].rooms[0].polygon])
    assert outline.is_valid
    assert outline.buffer(-0.05).buffer(0.05, join_style="mitre").area == pytest.approx(
        outline.area, rel=0.01
    )


def test_a_room_that_is_all_stair_keeps_no_floor_over_the_opening():
    floors = [ring_floor([(-0.05, -0.05), (3.55, -0.05), (3.55, 3.55), (-0.05, 3.55)])] * 2
    room = floors[0].rooms[0].model_copy(update={"type": RoomType.STAIRCASE})
    floors = [f.model_copy(update={"rooms": [room], "stairs": [turning_stair()]}) for f in floors]

    upper = stack([(floor, []) for floor in floors], [False, False]).geometry.levels[1]

    room = upper.rooms[0]
    outline = Polygon(
        [(p.x, p.y) for p in room.polygon], [[(p.x, p.y) for p in h] for h in room.holes]
    )
    opening = Polygon([(p.x, p.y) for p in upper.slabs[0].holes[0]])
    assert outline.is_valid
    assert outline.intersection(opening).area < 0.05
