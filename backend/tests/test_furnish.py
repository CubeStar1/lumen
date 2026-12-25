"""Auto-furnishing: how rooms are described and where the solver puts the pieces."""

import pytest
from factories import fixture, furnished, opening, plan, rect, wall
from shapely.geometry import box
from test_service import ScriptedModel

from floorplan.errors import FurnishingError
from floorplan.furniture.footprint import footprint_of
from floorplan.furniture.furnish import (
    Beside,
    FurnishItem,
    FurnishPlan,
    RoomLayout,
    describe,
    empty_rooms,
    furnish,
    without_suggestions,
)
from floorplan.models import FixtureSource, FixtureType, OpeningType, Point, WallKind
from floorplan.service import PlanService, clear_suggestions, prepare_floor, single_floor

T = FixtureType
HALF_WALL = 0.1


def item(kind, **fields) -> FurnishItem:
    blank = dict.fromkeys(FurnishItem.model_fields)
    return FurnishItem(**{**blank, "type": kind, **fields})


def a_room(width=4.0, depth=4.0, openings=()):
    return plan([rect("r1", 0, 0, width, depth)], list(openings))


def wall_index(floor, x, y) -> int:
    """The side of r1 whose middle is nearest a point."""
    sides = empty_rooms(floor)[0].sides
    middles = [side.at(side.length / 2) for side in sides]
    return min(range(len(sides)), key=lambda i: (middles[i][0] - x) ** 2 + (middles[i][1] - y) ** 2)


def layout(*items) -> FurnishPlan:
    return FurnishPlan(rooms=[RoomLayout(room="r1", items=list(items))], notes="")


def solve(floor, *items):
    result, warnings = furnish(floor, empty_rooms(floor), layout(*items))
    return result.fixtures, warnings


def test_rooms_are_described_with_their_doors_and_windows():
    door = opening("o1", OpeningType.DOOR, ["r1", "exterior"], 1.0, 4.0)
    window = opening("o2", OpeningType.WINDOW, ["r1", "exterior"], 2.0, 0.0, width=1.2)
    floor = a_room(openings=[door, window])

    (brief,) = describe(empty_rooms(floor))

    bottom, top = brief.walls[wall_index(floor, 2, 4)], brief.walls[wall_index(floor, 2, 0)]
    assert len(brief.walls) == 4
    assert top.length == pytest.approx(3.8, abs=0.02)
    assert len(bottom.doors) == 1 and not bottom.windows
    assert (top.windows[0].start + top.windows[0].end) / 2 == pytest.approx(0.5, abs=0.02)
    door_centre = (bottom.doors[0].start + bottom.doors[0].end) / 2
    x = bottom.start.x + (bottom.end.x - bottom.start.x) * door_centre
    assert x == pytest.approx(1.0, abs=0.05)


def test_open_sides_are_marked_and_take_no_furniture():
    rooms = [rect("r1", 0, 0, 4, 4), rect("r2", 4, 0, 8, 4)]
    corners = [(0, 0), (8, 0), (8, 4), (0, 4)]
    walls = [
        wall(f"w{i}", a, b, WallKind.EXTERIOR)
        for i, (a, b) in enumerate(zip(corners, corners[1:] + corners[:1], strict=True))
    ]
    floor = plan(rooms, walls=walls).model_copy(update={"derive_walls": False})
    index = wall_index(floor, 4, 2)

    assert empty_rooms(floor)[0].sides[index].open
    fixtures, warnings = solve(floor, item(T.SOFA, wall=index, along=0.5))
    assert fixtures == []
    assert warnings == ["R1: no space for sofa."]


def test_hallways_outdoor_and_furnished_rooms_are_left_alone():
    hall = rect("r2", 4, 0, 6, 4).model_copy(update={"type": "hallway"})
    porch = rect("r3", 6, 0, 8, 4, outdoor=True)
    floor = plan([rect("r1", 0, 0, 4, 4), hall, porch])

    assert [s.room.id for s in empty_rooms(floor)] == ["r1"]
    assert empty_rooms(furnished(floor, fixture("f1", T.PLANT, 2, 2, (0.5, 0.5)))) == []


def test_a_bed_stands_flush_against_its_wall():
    floor = a_room()

    fixtures, warnings = solve(floor, item(T.BED_DOUBLE, wall=wall_index(floor, 2, 0), along=0.5))

    (bed,) = fixtures
    assert warnings == []
    assert bed.source == FixtureSource.SUGGESTED
    assert bed.rotation == 90
    assert bed.position.x == pytest.approx(2.0, abs=0.01)
    assert bed.position.y - bed.depth / 2 == pytest.approx(HALF_WALL, abs=0.01)


def test_nightstands_go_either_side_of_the_bed():
    floor = a_room()

    fixtures, _ = solve(
        floor,
        item(T.BED_DOUBLE, wall=wall_index(floor, 2, 0), along=0.5),
        item(T.NIGHTSTAND, beside=0, side=Beside.LEFT),
        item(T.NIGHTSTAND, beside=0, side=Beside.RIGHT),
    )

    bed, left, right = fixtures
    assert (left.position.x - bed.position.x) * (right.position.x - bed.position.x) < 0
    assert left.position.y - left.depth / 2 == pytest.approx(HALF_WALL, abs=0.01)


def test_a_wardrobe_slides_clear_of_a_door():
    door = opening("o1", OpeningType.DOOR, ["r1", "exterior"], 2.0, 0.0)
    floor = a_room(width=5, openings=[door])

    (wardrobe,), _ = solve(floor, item(T.WARDROBE, wall=wall_index(floor, 2, 0), along=0.4))

    assert not footprint_of(wardrobe).shape.buffer(-0.03).intersects(box(1.55, 0, 2.45, 0.9))


def test_tall_pieces_avoid_windows_and_low_ones_do_not():
    window = opening("o1", OpeningType.WINDOW, ["r1", "exterior"], 2.5, 0.0, width=1.2)
    floor = a_room(width=5, openings=[window])
    top = wall_index(floor, 2.5, 0)

    (shelf,), _ = solve(floor, item(T.BOOKSHELF, wall=top, along=0.5))
    (dresser,), _ = solve(floor, item(T.DRESSER, wall=top, along=0.5))

    assert abs(shelf.position.x - 2.5) > 0.9
    assert dresser.position.x == pytest.approx(2.5, abs=0.01)


def test_a_tight_room_gets_a_smaller_piece_and_a_tiny_one_none():
    snug, tiny = a_room(1.75, 3.2), a_room(1.5, 1.6)

    (bed,), _ = solve(snug, item(T.BED_DOUBLE, wall=wall_index(snug, 0.9, 0), along=0.5))
    nothing, warnings = solve(tiny, item(T.BED_DOUBLE, wall=0, along=0.5))

    assert bed.width < 1.6
    assert nothing == []
    assert warnings == ["R1: no space for bed double."]


def test_what_goes_with_a_missing_piece_is_left_out_too():
    tiny = a_room(1.5, 1.6)

    fixtures, warnings = solve(
        tiny, item(T.BED_DOUBLE, wall=0), item(T.NIGHTSTAND, beside=0, side=Beside.LEFT)
    )

    assert fixtures == []
    assert warnings == ["R1: no space for bed double, nightstand."]


def test_a_living_room_group_fits_together():
    floor = a_room(5, 5)

    fixtures, warnings = solve(
        floor,
        item(T.SOFA, wall=wall_index(floor, 2.5, 5), along=0.5),
        item(T.TV_UNIT, wall=wall_index(floor, 2.5, 0), along=0.5),
        item(T.RUG, centre=Point(x=2.5, y=3.2), faces=wall_index(floor, 2.5, 0)),
        item(T.COFFEE_TABLE, beside=0, side=Beside.FRONT),
    )

    assert warnings == []
    sofa, tv, _, table = fixtures
    assert sofa.rotation == 270 and tv.rotation == 90
    assert tv.position.y < table.position.y < sofa.position.y


def test_an_l_shaped_kitchen_turns_the_corner():
    floor = a_room(3.2, 3.2)

    fixtures, warnings = solve(
        floor,
        item(T.KITCHEN_COUNTER, wall=wall_index(floor, 1.6, 0), along=0.5, width=3.0),
        item(T.KITCHEN_COUNTER, wall=wall_index(floor, 3.2, 1.6), along=0.4, width=1.6),
        item(T.SINK, beside=0, side=Beside.ON, along=0.3),
        item(T.STOVE, beside=0, side=Beside.ON, along=0.35),
    )

    first, second, sink = fixtures
    assert first.width == pytest.approx(3.0)
    assert footprint_of(first).shape.intersection(footprint_of(second).shape).area < 0.02
    assert footprint_of(first).shape.buffer(0.01).covers(footprint_of(sink).shape)
    assert warnings == ["R1: no space for stove."]


def test_a_table_goes_against_the_wall_of_a_room_too_small_to_walk_around_it():
    floor = a_room(1.5, 3.0)

    centred, _ = solve(floor, item(T.DINING_TABLE, centre=Point(x=0.9, y=1.5), seats=4))
    walled, _ = solve(floor, item(T.DINING_TABLE, wall=wall_index(floor, 0, 1.5), seats=4))

    assert centred == []
    assert len(walled) == 1


def test_a_desk_chair_faces_the_desk():
    window = opening("o1", OpeningType.WINDOW, ["r1", "exterior"], 2.0, 0.0, width=1.2)
    floor = a_room(openings=[window])

    (desk, chair), _ = solve(
        floor,
        item(T.DESK, wall=wall_index(floor, 2, 0), along=0.5),
        item(T.OFFICE_CHAIR, beside=0, side=Beside.FRONT),
    )

    assert abs(desk.rotation - chair.rotation) == 180
    assert chair.position.y > desk.position.y


def test_suggestions_survive_the_edit_pipeline_unmoved():
    floor = a_room(5, 5)
    result, _ = furnish(
        floor,
        empty_rooms(floor),
        layout(
            item(T.SOFA, wall=0, along=0.5),
            item(T.TV_UNIT, wall=2, along=0.5),
            item(T.PLANT, wall=1, along=0.02),
        ),
    )

    refitted, _ = prepare_floor(result)

    for before, after in zip(result.fixtures, refitted.fixtures, strict=True):
        assert after.position.x == pytest.approx(before.position.x, abs=0.01)
        assert after.position.y == pytest.approx(before.position.y, abs=0.01)


def test_service_furnishes_only_empty_rooms_and_can_undo(two_rooms):
    floor = furnished(two_rooms, fixture("f1", T.SOFA, 5.5, 1.5, (2, 0.9)))
    model = ScriptedModel(layout=layout(item(T.DRESSER, wall=0, along=0.5)))

    response = PlanService(model).furnish(single_floor(floor))

    assert [room.id for room in model.briefs[0]] == ["r1"]
    sources = [f.source for f in response.spec.levels[0].floor.fixtures]
    assert sources == [FixtureSource.DRAWN, FixtureSource.SUGGESTED]
    cleared = clear_suggestions(response.spec)
    assert [f.id for f in cleared.spec.levels[0].floor.fixtures] == ["f1"]


def test_replacing_suggestions_furnishes_the_room_again(two_rooms):
    old = fixture("s1", T.PLANT, 2, 1.5, (0.5, 0.5), source=FixtureSource.SUGGESTED)
    floor = furnished(two_rooms, old)
    model = ScriptedModel(layout=layout(item(T.DRESSER, wall=0, along=0.5)))

    response = PlanService(model).furnish(single_floor(floor), replace_suggested=True)

    assert T.PLANT not in [f.type for f in response.spec.levels[0].floor.fixtures]
    assert without_suggestions(floor).fixtures == []


def test_a_fully_furnished_plan_makes_no_model_call(two_rooms):
    pieces = [fixture(f"f{i}", T.PLANT, x, 1.5, (0.5, 0.5)) for i, x in enumerate((2, 5.5))]
    model = ScriptedModel()

    PlanService(model).furnish(single_floor(furnished(two_rooms, *pieces)))

    assert model.briefs == []


@pytest.mark.parametrize("label", ["r1", "R1", " living ROOM "])
def test_rooms_are_recognised_by_id_or_name(label):
    floor = a_room()
    room = floor.rooms[0].model_copy(update={"name": "Living room"})
    floor = floor.model_copy(update={"rooms": [room]})
    answer = FurnishPlan(
        rooms=[RoomLayout(room=label, items=[item(T.DRESSER, wall=0, along=0.5)])], notes=""
    )

    result, warnings = furnish(floor, empty_rooms(floor), answer)

    assert [f.type for f in result.fixtures] == [T.DRESSER]
    assert warnings == []


def test_an_answer_that_places_nothing_is_asked_for_again(two_rooms):
    nothing = FurnishPlan(rooms=[], notes="")
    model = ScriptedModel(layout=[nothing, layout(item(T.DRESSER, wall=0, along=0.5))])

    response = PlanService(model).furnish(single_floor(two_rooms))

    assert [f.type for f in response.spec.levels[0].floor.fixtures] == [T.DRESSER]
    assert model.feedback[0] is None
    assert "r1, r2" in model.feedback[1].as_text()


def test_furnishing_that_places_nothing_twice_is_an_error(two_rooms):
    with pytest.raises(FurnishingError):
        PlanService(ScriptedModel()).furnish(single_floor(two_rooms))


def test_earlier_suggestions_do_not_hide_a_failed_attempt(two_rooms):
    old = fixture("s1", T.PLANT, 2, 1.5, (0.5, 0.5), source=FixtureSource.SUGGESTED)

    with pytest.raises(FurnishingError):
        PlanService(ScriptedModel()).furnish(single_floor(furnished(two_rooms, old)))
