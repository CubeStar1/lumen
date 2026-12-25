import pytest
from factories import opening, plan, rect
from test_assistant import bench_for, says, send, start, use, uses

from floorplan.models import OpeningType, Orientation, RoomType
from floorplan.service import from_spec, single_floor
from floorplan.store import PlanStore
from floorplan.vastu.report import check, zone_at
from floorplan.vastu.rules import RULES, Rating, Subject, Zone, subject_of


def room(room_id, kind, x0, y0, x1, y1, name=None):
    return rect(room_id, x0, y0, x1, y1).model_copy(update={"type": kind, "name": name or kind})


def corners(door_at=(4.5, 9)):
    """A 9 x 9 m home with a room in each corner around a hall, and its door at the bottom."""
    door = opening("o1", OpeningType.DOOR, ["r5", "exterior"], *door_at)
    rooms = [
        room("r1", RoomType.BEDROOM, 0, 0, 3, 3),
        room("r2", RoomType.KITCHEN, 6, 0, 9, 3),
        room("r3", RoomType.BATHROOM, 6, 6, 9, 9),
        room("r4", RoomType.BEDROOM, 0, 6, 3, 9, "Master bedroom"),
        room("r5", RoomType.HALLWAY, 3, 0, 6, 9),
    ]
    return plan(rooms, [door])


def report(floor, **orientation):
    return check(from_spec(single_floor(floor)).geometry, Orientation(**orientation))


def by_subject(result):
    return {f.subject: f for f in result.findings}


@pytest.mark.parametrize(
    ("bearing", "zone"), [(0, "N"), (22, "N"), (23, "NE"), (180, "S"), (337, "NW"), (359, "N")]
)
def test_bearings_fall_into_eight_directions(bearing, zone):
    assert zone_at(bearing) == zone


def test_nothing_is_judged_before_the_direction_is_known():
    result = report(corners())

    assert result.findings == []
    assert result.door == "0:o1"
    assert result.entrances[0].facing == 180


def test_rooms_are_judged_by_where_they_lie():
    found = by_subject(report(corners(), top=0))

    assert found[Subject.KITCHEN].zone == Zone.NORTH_EAST
    assert found[Subject.KITCHEN].rating == Rating.POOR
    assert found[Subject.MAIN_BEDROOM].zone == Zone.SOUTH_WEST
    assert found[Subject.MAIN_BEDROOM].rating == Rating.GOOD
    assert found[Subject.MAIN_DOOR].zone == Zone.SOUTH


def test_turning_the_home_changes_the_verdict():
    found = by_subject(report(corners(), top=90))

    assert found[Subject.KITCHEN].zone == Zone.SOUTH_EAST
    assert found[Subject.KITCHEN].rating == Rating.GOOD
    assert found[Subject.MAIN_DOOR].zone == Zone.WEST


def test_rooms_to_look_at_come_first():
    ratings = [f.rating for f in report(corners(), top=0).findings]

    assert ratings == sorted(ratings, key=["poor", "fair", "good"].index)


def test_a_room_near_another_direction_is_a_close_call():
    kitchen = by_subject(report(corners(), top=68))[Subject.KITCHEN]
    sure = by_subject(report(corners(), top=90))[Subject.KITCHEN]

    assert kitchen.zone == Zone.SOUTH_EAST
    assert kitchen.close_call.zone == Zone.EAST
    assert kitchen.close_call.degrees == 1
    assert sure.close_call is None


def test_the_middle_of_the_home_is_its_own_place():
    floor = plan([rect("r1", 0, 0, 9, 3), room("r2", RoomType.TOILET, 3, 3, 6, 6)])
    floor.rooms.append(rect("r3", 0, 6, 9, 9))

    found = by_subject(report(floor, top=10))[Subject.BATHROOM]

    assert found.zone == Zone.CENTRE
    assert found.rating == Rating.POOR


def test_the_main_bedroom_can_be_chosen():
    result = report(corners(), top=0, bedroom="0:r1")

    assert result.bedroom == "0:r1"
    assert by_subject(result)[Subject.MAIN_BEDROOM].room == "r1"


def test_a_choice_that_is_gone_gives_way_to_the_likeliest():
    result = report(corners(), top=0, bedroom="0:r9", door="0:o9")

    assert result.bedroom == "0:r4"
    assert result.door == "0:o1"


def test_a_home_without_a_drawn_door_is_still_judged():
    floor = corners().model_copy(update={"openings": []})

    result = report(floor, top=0)

    assert result.door is None
    assert Subject.MAIN_DOOR not in by_subject(result)
    assert Subject.KITCHEN in by_subject(result)


def test_porches_do_not_shift_the_centre():
    with_porch = corners()
    with_porch.rooms.append(rect("p1", 3, 9, 6, 15, outdoor=True))

    before, after = report(corners(), top=0), report(with_porch, top=0)

    assert {f.room: f.zone for f in before.findings} == {f.room: f.zone for f in after.findings}


def test_names_can_say_more_than_types():
    assert subject_of(RoomType.OTHER, "POOJA") == Subject.PRAYER
    assert subject_of(RoomType.BEDROOM, "Study") == Subject.STUDY
    assert subject_of(RoomType.HALLWAY, "Hall") is None


def test_no_rule_contradicts_itself():
    for rule in RULES.values():
        assert not set(rule.good) & set(rule.poor)


def test_the_direction_outlives_changes_to_the_plan(tmp_path):
    store = PlanStore(tmp_path)
    record = store.create(from_spec(single_floor(corners())))
    store.orient(record.id, Orientation(top=90))
    saved = store.replace_plan(record.id, record.plan, "Same again")

    assert saved.orientation.top == 90
    assert store.undo(record.id).orientation.top == 90
    assert store.get(record.id).orientation.top == 90


def test_the_assistant_sees_the_plan_as_it_is_being_changed():
    bench = bench_for(corners())
    bench.orientation = Orientation(top=0)

    before = use(bench, "check_vastu")
    use(bench, "update_room", room="0:r2", new_name="Pooja", type="other")
    after = use(bench, "check_vastu")

    assert "Kitchen (kitchen) is in the north-east: poor." in before
    assert "Pooja (pooja room) is in the north-east: good." in after


def test_the_assistant_is_told_when_the_direction_is_missing():
    assert "not known yet" in use(bench_for(corners()), "check_vastu")


def test_the_saved_direction_reaches_the_assistant(tmp_path):
    store = PlanStore(tmp_path)
    plan_id, chats, chat = start(store, corners(), uses("check_vastu"), says("Done."))
    store.orient(plan_id, Orientation(top=0))

    answer = send(chats, plan_id)

    assert answer.steps[0].title == "Checked Vastu"
    assert "points north" in chat.shown[-1][-1]["output"]
