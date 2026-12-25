"""Drawn furniture: measuring it, fitting it to the walls and arranging it in 3D."""

import math

import pytest
from factories import (
    drawing,
    fixture,
    furnished,
    pixel_fixture,
    plan,
    rect,
    two_room_drawing,
)

from floorplan.extraction import to_floor
from floorplan.furniture.catalog import CATALOG
from floorplan.furniture.extract import FixtureExtraction, furniture_scale, to_fixtures
from floorplan.furniture.fit import fit_fixtures
from floorplan.furniture.footprint import footprint_of
from floorplan.geometry.build import build_building
from floorplan.geometry.frame import map_floor
from floorplan.models import FixtureType, FloorSpec, Point
from floorplan.service import prepare_floor, single_floor

T = FixtureType
HALF_WALL = 0.1  # exterior walls are 0.2 m thick


def room() -> FloorSpec:
    return plan([rect("r1", 0, 0, 5, 4)])


def fit_one(spec) -> tuple:
    floor, warnings = fit_fixtures(furnished(room(), spec))
    return (floor.fixtures[0] if floor.fixtures else None), warnings


def reading(*fixtures) -> FixtureExtraction:
    return FixtureExtraction(fixtures=list(fixtures), notes="")


@pytest.mark.parametrize(
    ("back", "front", "rotation"),
    [
        (((100, 0), (260, 0)), (180, 205), 90),
        (((260, 0), (100, 0)), (180, 205), 90),
        (((0, 100), (0, 260)), (205, 180), 0),
        (((400, 100), (400, 260)), (195, 180), 180),
    ],
)
def test_back_edge_and_front_give_size_and_direction(back, front, rotation):
    (spec,) = to_fixtures(reading(pixel_fixture("f1", T.BED_DOUBLE, *back, front)), 0.01)

    assert (spec.width, spec.depth, spec.rotation) == (1.6, 2.05, rotation)


def test_a_piece_with_no_area_is_ignored():
    flat = pixel_fixture("f1", T.SOFA, (0, 0), (100, 0), (50, 0))

    assert to_fixtures(reading(flat), 0.01) == []


def test_furniture_gives_the_scale_when_no_sizes_are_printed():
    beds = [
        pixel_fixture(f"f{i}", T.BED_DOUBLE, (0, 0), (160, 0), (80, depth))
        for i, depth in enumerate((205, 205, 410))
    ]
    undimensioned = two_room_drawing().model_copy(update={"dimensions": []})

    assert furniture_scale(reading(*beds[:2])) is None
    floor = to_floor(undimensioned, furniture=reading(*beds))
    assert "Scale from the usual size of 3 pieces" in floor.notes
    assert max(w.end.x for w in floor.walls) == pytest.approx(7.0)


def test_printed_dimensions_win_over_furniture():
    beds = [pixel_fixture(f"f{i}", T.BED_DOUBLE, (0, 0), (9, 0), (4, 9)) for i in range(3)]

    floor = to_floor(two_room_drawing(), furniture=reading(*beds))

    assert "printed dimension" in floor.notes


def test_nearly_straight_pieces_are_squared_up_and_diagonal_ones_kept():
    sofa, _ = fit_one(fixture("f1", T.SOFA, 2.5, 2, (2, 0.9), rotation=83))
    armchair, _ = fit_one(fixture("f1", T.ARMCHAIR, 2.5, 2, (0.8, 0.8), rotation=45))

    assert sofa.rotation == 90
    assert armchair.rotation == 45


def test_impossible_sizes_are_corrected_with_a_warning():
    bed, warnings = fit_one(fixture("f1", T.BED_DOUBLE, 2.5, 2, (3.0, 4.0)))

    item = CATALOG[T.BED_DOUBLE]
    assert (bed.width, bed.depth) == (item.widths[1], item.depths[1])
    assert "bed double" in warnings[0]


def test_a_bed_just_off_its_wall_is_pulled_flush():
    bed, _ = fit_one(fixture("f1", T.BED_DOUBLE, 2.5, HALF_WALL + 0.15 + 1.0, (1.6, 2.0)))

    assert bed.position.y == pytest.approx(HALF_WALL + 1.0)


def test_a_piece_well_clear_of_the_wall_stays_put():
    sofa, _ = fit_one(fixture("f1", T.SOFA, 2.5, 2.0, (2.0, 0.9)))

    assert (sofa.position.x, sofa.position.y) == (2.5, 2.0)


def test_a_piece_poking_through_a_wall_is_moved_inside():
    sofa, _ = fit_one(fixture("f1", T.SOFA, 0.9, 2.0, (2.0, 0.9)))

    assert sofa.position.x == pytest.approx(HALF_WALL + 1.0)


def test_a_counter_drawn_too_long_for_its_wall_is_trimmed():
    counter, _ = fit_one(fixture("f1", T.KITCHEN_COUNTER, 2.5, 0.4, (5.2, 0.6)))

    shape = footprint_of(counter).shape
    assert shape.bounds[0] == pytest.approx(HALF_WALL, abs=0.01)
    assert shape.bounds[2] == pytest.approx(5 - HALF_WALL, abs=0.01)


def test_pieces_outside_every_room_are_dropped():
    piece, warnings = fit_one(fixture("f1", T.PLANT, 9, 9, (0.5, 0.5)))

    assert piece is None
    assert warnings == ["Plant is outside every room; dropped."]


def test_the_larger_of_two_overlapping_duplicates_is_kept():
    small = fixture("f1", T.BED_DOUBLE, 2.5, 2, (1.5, 2.0))
    large = fixture("f2", T.BED_DOUBLE, 2.5, 2, (1.8, 2.0))

    floor, _ = fit_fixtures(furnished(room(), small, large))

    assert [f.id for f in floor.fixtures] == ["f2"]


def test_a_sink_lines_up_with_its_counter():
    counter = fixture("f1", T.KITCHEN_COUNTER, 2.5, 0.4, (3, 0.6))
    sink = fixture("f2", T.SINK, 2.0, 0.55, (0.6, 0.4), rotation=0)

    floor, _ = fit_fixtures(furnished(room(), counter, sink))

    assert (floor.fixtures[1].position.x, floor.fixtures[1].position.y) == (2.0, 0.4)
    assert floor.fixtures[1].rotation == 90


def test_fitting_twice_changes_nothing():
    pieces = [
        fixture("f1", T.BED_DOUBLE, 1.2, 1.3, (1.6, 2.0), rotation=85),
        fixture("f2", T.WARDROBE, 4.7, 2.2, (2.0, 0.6), rotation=180),
        fixture("f3", T.ARMCHAIR, 3.0, 3.0, (0.8, 0.8), rotation=40),
    ]

    once, _ = prepare_floor(furnished(room(), *pieces))
    twice, _ = prepare_floor(once)

    assert twice.fixtures == once.fixtures


def test_direction_follows_turns_and_flips():
    floor = furnished(room(), fixture("f1", T.SOFA, 1, 1, (2, 0.9), rotation=30))

    turned = map_floor(floor, lambda p: Point(x=-p.y, y=p.x))
    flipped = map_floor(floor, lambda p: Point(x=p.x, y=-p.y))

    assert turned.fixtures[0].rotation == pytest.approx(120)
    assert flipped.fixtures[0].rotation == pytest.approx(330)


def geometry_of(*pieces):
    building, _ = build_building(single_floor(furnished(room(), *pieces)))
    return building.levels[0]


def test_geometry_has_the_height_room_and_world_position():
    (bed,) = geometry_of(fixture("f1", T.BED_DOUBLE, 1.5, 1.1, (1.6, 2.0))).fixtures

    assert bed.room == "r1"
    assert bed.height == CATALOG[T.BED_DOUBLE].height
    assert (bed.position.x, bed.position.y) == (pytest.approx(-1.0), pytest.approx(0.9))
    assert bed.rotation == 270


def test_a_furnished_room_is_not_offered_for_furnishing():
    assert geometry_of().rooms[0].furnishable
    assert not geometry_of(fixture("f1", T.PLANT, 2, 2, (0.5, 0.5))).rooms[0].furnishable


@pytest.mark.parametrize("seats", [2, 4, 6, 8])
def test_chairs_are_set_around_a_table_facing_it(seats):
    table = fixture("f1", T.DINING_TABLE, 2.5, 2.0, (1.8, 0.9), seats=seats)

    fixtures = geometry_of(table).fixtures
    chairs = [f for f in fixtures if f.type == T.CHAIR]
    centre = fixtures[0].position

    assert len(chairs) == seats
    for chair in chairs:
        facing = math.radians(chair.rotation)
        towards = (centre.x - chair.position.x, centre.y - chair.position.y)
        assert towards[0] * math.cos(facing) + towards[1] * math.sin(facing) > 0


def test_chairs_that_would_stand_in_a_wall_go_to_the_ends_instead():
    table = fixture("f1", T.DINING_TABLE, 2.5, HALF_WALL + 0.5, (1.6, 0.9), seats=6)

    chairs = [f for f in geometry_of(table).fixtures if f.type == T.CHAIR]

    assert sorted(c.rotation for c in chairs) == [0, 90, 90, 180]


def test_an_unfurnished_drawing_has_no_fixtures():
    assert to_floor(drawing(), furniture=reading()).fixtures == []
