import threading
import time

import pytest
from factories import fixture, furnished, opening, plan, rect, wall
from test_service import ScriptedModel

from floorplan.assistant.agent import MAX_ROUNDS, Assistant
from floorplan.assistant.chat import (
    Chat,
    Message,
    MessageRequest,
    MessageState,
    Role,
    RoomRef,
    StepState,
)
from floorplan.assistant.conversation import Conversations
from floorplan.assistant.digest import overview, room_view
from floorplan.assistant.tools import tool_named
from floorplan.assistant.workbench import ToolError, Workbench
from floorplan.changes import Change, ChangeKind, RoomChanges, compare
from floorplan.errors import AssistantBusyError, ModelError
from floorplan.geometry.reshape import move_wall
from floorplan.llm.dialogue import ModelReply, ToolCall
from floorplan.models import FixtureType, OpeningType, WallKind
from floorplan.service import PlanService, from_spec, single_floor
from floorplan.store import PlanStore

NOWHERE = dict.fromkeys(("wall", "along", "beside", "side", "centre", "faces"))


class ScriptedChat:
    """Plays back replies and remembers what it was shown."""

    def __init__(self, *replies):
        self.replies = list(replies)
        self.shown = []
        self.hold = threading.Event()
        self.hold.set()

    def converse(self, instructions, transcript, tools, on_text, only_talk=False):
        self.shown.append(list(transcript))
        self.only_talk = only_talk
        self.hold.wait(5)
        reply = self.replies.pop(0) if len(self.replies) > 1 else self.replies[0]
        if isinstance(reply, Exception):
            raise reply
        if reply.text:
            on_text(reply.text)
        return reply


def says(text: str) -> ModelReply:
    return ModelReply(text, [], [{"role": "assistant", "content": text}])


def uses(name: str, **arguments) -> ModelReply:
    return ModelReply("", [ToolCall("c1", name, arguments)])


def rename(name: str) -> ModelReply:
    return uses("update_room", room="0:r1", new_name=name, type=None)


def bench_for(floor) -> Workbench:
    return Workbench(PlanService(ScriptedModel()), from_spec(single_floor(floor)))


def use(bench: Workbench, name: str, **arguments) -> str:
    return tool_named(name, arguments).run(bench)


def piece(kind: str, **place) -> dict:
    return {**NOWHERE, "type": kind, "width": None, "seats": None, **place}


def wall_on(bench: Workbench, side: str, room: str = "0:r1") -> int:
    return next(w.index for w in room_view(bench, *bench.room(room)).walls if w.side == side)


def walled_rooms():
    """r1 is 4 x 3 m and r2 is 3 x 3 m, with every wall listed: outer walls and one at x = 4."""
    outer = [((0, 0), (7, 0)), ((7, 0), (7, 3)), ((7, 3), (0, 3)), ((0, 3), (0, 0))]
    walls = [wall(f"w{i + 1}", a, b, WallKind.EXTERIOR) for i, (a, b) in enumerate(outer)]
    walls.append(wall("w5", (4, 0), (4, 3), WallKind.INTERIOR))
    door = opening("o1", OpeningType.DOOR, [], 4, 1.5)
    floor = plan([rect("r1", 0, 0, 4, 3), rect("r2", 4, 0, 7, 3)], [door], walls)
    return floor.model_copy(update={"derive_walls": False})


@pytest.fixture
def store(tmp_path):
    return PlanStore(tmp_path)


def start(store, floor, *replies):
    chat = ScriptedChat(*replies)
    record = store.create(from_spec(single_floor(floor)))
    return record.id, Conversations(store, Assistant(chat, PlanService(ScriptedModel()))), chat


def send(chats: Conversations, plan_id: str, text: str = "Please", new: bool = False, **where):
    """Sends a message in the latest conversation, or a new one, and waits for its answer."""
    latest = next(iter(chats.chats(plan_id)), None)
    chat_id = None if new or latest is None else latest.id
    sent = chats.send(plan_id, MessageRequest(text=text, **where), chat_id)
    answer = sent.messages[-1]
    for _ in range(500):
        answer = chats.message(plan_id, sent.id, answer.id)
        if answer.state != MessageState.RUNNING:
            return answer
        time.sleep(0.01)
    raise AssertionError("no answer")


def test_the_overview_names_what_doors_lead_to(two_rooms):
    text = overview(bench_for(two_rooms))

    assert "0:r1 R1 (other), 12.0 m2" in text
    assert "Doors: 0:o1 to R2. Windows: 0:o2." in text


def test_a_room_is_described_from_the_inside(two_rooms):
    bench = bench_for(two_rooms)
    view = room_view(bench, *bench.room("0:r1"))
    sides = {w.side: w for w in view.walls}

    assert view.area == 12.0
    assert sides["right"].beyond == "R2"
    assert [o.id for o in sides["right"].openings] == ["0:o1"]
    assert sides["left"].beyond == "outside"
    assert sides["top"].openings[0].centre == pytest.approx(0.5, abs=0.02)


def test_new_furniture_works_around_what_is_there(two_rooms):
    bed = fixture("f1", FixtureType.BED_DOUBLE, 1.1, 1.5, (1.65, 2.1), rotation=0)
    bench = bench_for(furnished(two_rooms, bed))
    left = wall_on(bench, "left")

    with pytest.raises(ToolError, match="no space for a wardrobe"):
        use(bench, "add_furniture", room="0:r1", pieces=[piece("wardrobe", wall=left, along=0.5)])
    report = use(
        bench,
        "add_furniture",
        room="0:r1",
        pieces=[piece("nightstand", beside="0:f1", side="left")],
    )

    assert "0:s1 nightstand" in report
    assert [f.type for f in bench.spec.levels[0].floor.fixtures] == ["bed_double", "nightstand"]


def test_only_walls_disturb_the_rest_of_the_floor(two_rooms):
    """Walls that would be tidied up if the floor were cleaned again."""
    crooked = wall("w9", (5, 1), (5.02, 2), WallKind.PARTITION)
    bench = bench_for(two_rooms)
    level = bench.level(0)
    bench.spec = single_floor(level.floor.model_copy(update={"walls": [crooked]}))

    pieces = [piece("sofa", wall=wall_on(bench, "bottom"), along=0.5)]
    use(bench, "add_furniture", room="0:r1", pieces=pieces)

    assert bench.level(0).floor.walls == [crooked]


def test_pieces_of_one_call_can_go_together(two_rooms):
    bench = bench_for(two_rooms)
    desk = piece("desk", wall=wall_on(bench, "bottom"), along=0.3)
    chair = piece("office_chair", beside="#1", side="front")

    assert "No space" not in use(bench, "add_furniture", room="0:r1", pieces=[desk, chair])


def test_moving_a_piece_keeps_it_the_same_piece(two_rooms):
    bench = bench_for(furnished(two_rooms, fixture("f1", FixtureType.SOFA, 2, 2.4, (2, 0.9), 270)))
    before = bench.result()
    top = {**NOWHERE, "wall": wall_on(bench, "top"), "along": 0.5}

    use(bench, "move_furniture", piece="0:f1", to=top)

    assert [f.id for f in bench.spec.levels[0].floor.fixtures] == ["f1"]
    assert [c.as_text() for c in compare(before, bench.result())] == ["R1: Sofa moved (changed)"]


def test_windows_can_be_added_changed_and_removed(two_rooms):
    bench = bench_for(two_rooms)
    before = bench.result()
    where = {"room": "0:r1", "wall": wall_on(bench, "left"), "along": 0.5}

    report = use(bench, "add_opening", type="window", width=1.2, **where)
    with pytest.raises(ToolError, match="does not fit"):
        use(bench, "add_opening", type="door", width=0.9, **where)
    use(bench, "change_opening", opening="0:o2", type=None, width=2.0, shift=None)
    use(bench, "remove_opening", opening="0:o1")

    assert report == "Added 0:o3."
    assert [c.as_text() for c in compare(before, bench.result())] == [
        "R1: Window 2.0 m wide (changed), Window (added), Door (removed)"
    ]


def test_moving_a_wall_takes_its_door_and_the_neighbours_along():
    bench = bench_for(walled_rooms())
    before = bench.result()

    report = use(bench, "move_wall", room="0:r1", wall=wall_on(bench, "right"), by=0.5)

    assert report == "R1 is now 13.5 m2."
    assert [round(r.area, 1) for r in bench.result().geometry.rooms] == [13.5, 7.5]
    assert [c.as_text() for c in compare(before, bench.result())] == [
        "R1: 12.0 → 13.5 m² (changed)",
        "R2: 9.0 → 7.5 m² (changed)",
    ]


def test_a_moved_wall_leaves_no_gap_to_the_wall_it_was_in_line_with():
    """A big room beside a kitchen over a hallway; only the kitchen's part of their wall moves."""
    outer = [((0, 0), (7, 0)), ((7, 0), (7, 5)), ((7, 5), (0, 5)), ((0, 5), (0, 0))]
    walls = [wall(f"w{i + 1}", a, b, WallKind.EXTERIOR) for i, (a, b) in enumerate(outer)]
    walls.append(wall("w5", (4, 0), (4, 3), WallKind.INTERIOR))
    walls.append(wall("w6", (4, 3), (4, 5), WallKind.INTERIOR))
    walls.append(wall("w7", (4, 3), (7, 3), WallKind.INTERIOR))
    rooms = [rect("r1", 0, 0, 4, 5), rect("r2", 4, 0, 7, 3), rect("r3", 4, 3, 7, 5)]
    floor = plan(rooms, walls=walls).model_copy(update={"derive_walls": False})

    for by, areas in ((0.5, [21.5, 7.5, 6.0]), (-0.5, [18.5, 10.5, 6.0])):
        moved = move_wall(floor, "w5", (by, 0))
        bench = bench_for(moved)

        assert [round(r.area, 1) for r in bench.result().geometry.rooms] == areas


def test_furniture_keeps_to_its_side_of_a_moved_wall():
    wardrobe = fixture("f1", FixtureType.WARDROBE, 3.6, 1.5, (1.6, 0.6), rotation=180)
    desk = fixture("f2", FixtureType.DESK, 4.4, 2.3, (1.2, 0.6), rotation=0)
    bed = fixture("f3", FixtureType.BED_SINGLE, 6.4, 1.1, (1.0, 2.05), rotation=90)
    floor = furnished(walled_rooms(), wardrobe, desk, bed)

    moved = move_wall(floor, "w5", (0.5, 0))

    assert [f.position.x for f in moved.fixtures] == [4.1, 4.9, 6.4]


def test_moving_an_outer_wall_stretches_the_walls_that_meet_it():
    bench = bench_for(walled_rooms())

    use(bench, "move_wall", room="0:r1", wall=wall_on(bench, "top"), by=1.0)

    assert [round(r.area, 1) for r in bench.result().geometry.rooms] == [16.0, 12.0]


def test_an_answer_saves_a_version_and_says_what_changed(store, two_rooms):
    plan_id, chats, model = start(store, two_rooms, rename("Studio"), says("It is a studio now."))

    answer = send(chats, plan_id, "Call it studio", level=0, room="r1")

    assert answer.state == MessageState.DONE
    assert answer.text == "It is a studio now."
    assert [(s.title, s.state) for s in answer.steps] == [("Renamed R1 to Studio", StepState.DONE)]
    assert [c.as_text() for c in answer.changes] == ["Studio: Was R1 (changed)"]
    assert (answer.base, answer.version) == (1, 2)
    assert store.get(plan_id).plan.geometry.rooms[0].name == "Studio"
    assert "(Pointing at 0:r1 R1)" in model.shown[0][-1]["content"]


def test_earlier_messages_are_remembered(store, two_rooms):
    plan_id, chats, model = start(
        store, two_rooms, rename("Studio"), says("Done."), says("It was R1.")
    )
    send(chats, plan_id, "Call it studio")
    store.undo(plan_id)

    send(chats, plan_id, "What was it called?")

    told = [m["content"] for m in model.shown[-1]]
    assert told[0] == "Call it studio"
    assert told[1].startswith("Done.\n(Changed Studio: Was R1 (changed))")
    assert "undone" in told[1]
    assert told[-1] == "What was it called?"
    assert [c.message_count for c in chats.chats(plan_id)] == [4]


def test_a_new_conversation_starts_with_a_clean_slate(store, two_rooms):
    plan_id, chats, model = start(store, two_rooms, says("Hello."))
    send(chats, plan_id, "First")

    send(chats, plan_id, "Second", new=True)
    told = [m["content"] for m in model.shown[-1]]
    latest, first = chats.chats(plan_id)

    assert told[-1] == "Second"
    assert "First" not in told
    assert (latest.title, first.title) == ("Second", "First")
    assert (latest.message_count, latest.is_working) == (2, False)

    chats.delete(plan_id, latest.id)

    assert [c.title for c in chats.chats(plan_id)] == ["First"]


def test_a_conversation_is_listed_with_what_came_of_it():
    kitchen = RoomRef(level=0, id="r2", name="Kitchen")
    window = Change(kind=ChangeKind.ADDED, label="Window")
    changes = [
        RoomChanges(title="Kitchen", level=0, room="r2", items=[window, window]),
        RoomChanges(title="Studio", level=0, room="r1", items=[window]),
        RoomChanges(title="Whole plan", level=0, items=[window]),
    ]
    chat = Chat(
        id="c1",
        messages=[
            Message(role=Role.USER, text="More light", room=kitchen),
            Message(role=Role.ASSISTANT, changes=changes),
            Message(role=Role.USER, text="Thanks"),
        ],
    )

    assert (chat.question_count, chat.change_count) == (2, 4)
    assert [room.name for room in chat.rooms] == ["Kitchen", "Studio"]


def test_the_one_conversation_a_plan_used_to_have_is_kept(store, two_rooms, tmp_path):
    plan_id, chats, _ = start(store, two_rooms, says("Hello."))
    old = Chat(id="", messages=[Message(role=Role.USER, text="Long ago")])
    (tmp_path / plan_id / "chat.json").write_text(old.model_dump_json(include={"messages"}))

    assert [c.title for c in chats.chats(plan_id)] == ["Long ago"]
    assert len(chats.chat(plan_id, chats.chats(plan_id)[0].id).messages) == 1
    assert not (tmp_path / plan_id / "chat.json").exists()


def test_a_question_waits_for_the_user(store, two_rooms):
    ask = uses("ask_user", question="Which wall?", options=["Left", "Top"])
    plan_id, chats, _ = start(store, two_rooms, ask)

    answer = send(chats, plan_id)

    assert (answer.text, answer.options) == ("Which wall?", ["Left", "Top"])
    assert answer.version is None
    assert store.versions(plan_id).current == 1


def test_a_failed_tool_is_explained_to_the_model(store, two_rooms):
    plan_id, chats, model = start(
        store, two_rooms, uses("remove_opening", opening="0:o9"), says("There is no such door.")
    )

    answer = send(chats, plan_id)

    assert model.shown[1][-1]["output"] == "Not done: There is no door or window 0:o9."
    assert answer.steps == []
    assert answer.changes == []


def test_stopping_throws_the_work_away(store, two_rooms):
    plan_id, chats, model = start(store, two_rooms, rename("Studio"), says("Done."))
    model.hold.clear()
    sent = chats.send(plan_id, MessageRequest(text="Call it studio"))
    running = sent.messages[-1]

    with pytest.raises(AssistantBusyError):
        chats.send(plan_id, MessageRequest(text="And another"))
    chats.stop(plan_id, sent.id)
    model.hold.set()

    assert chats.message(plan_id, sent.id, running.id).state == MessageState.STOPPED
    time.sleep(0.1)
    assert store.versions(plan_id).current == 1
    assert store.get(plan_id).plan.geometry.rooms[0].name == "R1"


def test_a_model_failure_leaves_the_plan_alone(store, two_rooms):
    plan_id, chats, _ = start(store, two_rooms, rename("Studio"), ModelError("No connection."))

    answer = send(chats, plan_id)

    assert (answer.state, answer.text) == (MessageState.FAILED, "No connection.")
    assert store.versions(plan_id).current == 1


def test_a_change_made_meanwhile_is_not_overwritten(store, two_rooms):
    plan_id, chats, model = start(store, two_rooms, rename("Studio"), says("Done."))
    model.hold.clear()
    sent = chats.send(plan_id, MessageRequest(text="Call it studio"))
    running = sent.messages[-1]
    time.sleep(0.05)
    store.replace_plan(plan_id, from_spec(single_floor(walled_rooms())), "Another change")
    model.hold.set()

    for _ in range(200):
        if chats.message(plan_id, sent.id, running.id).state != MessageState.RUNNING:
            break
        time.sleep(0.01)

    assert chats.message(plan_id, sent.id, running.id).state == MessageState.FAILED
    assert store.versions(plan_id).current == 2


def test_a_turn_has_a_limit(store, two_rooms):
    plan_id, chats, model = start(store, two_rooms, uses("look_at_room", room="0:r1"))

    send(chats, plan_id)

    assert len(model.shown) == MAX_ROUNDS
    assert model.only_talk
