import pytest
from factories import drawing, pixel_fixture, two_room_drawing

from floorplan.errors import ModelError, PlanRejectedError
from floorplan.furniture.extract import FixtureExtraction
from floorplan.furniture.furnish import FurnishPlan
from floorplan.imaging import PreparedImage
from floorplan.llm.client import Feedback
from floorplan.models import FixtureType, FloorSpec
from floorplan.review import FloorRevision
from floorplan.service import PlanService, single_floor

IMAGE = PreparedImage("data:", 800, 400)


NOTHING_TO_CORRECT = FloorRevision(
    walls=[], openings=[], rooms=[], stairs=[], removed=[], voids=None, roofs=None, notes=""
)


class ScriptedModel:
    """Answers extractions from a script; edits return the plan unchanged."""

    def __init__(self, *answers, sheet=None, furniture=None, layout=None, **extra):
        self.answers = list(answers)
        self.furniture = furniture or FixtureExtraction(fixtures=[], notes="")
        self.layout = layout or FurnishPlan(rooms=[], notes="")
        self.briefs = []
        self.sheet = sheet
        self.details = extra.get("details")
        self.revisions = list(extra.get("revisions", []))
        self.doubts: list[list[str]] = []
        self.feedback: list[Feedback | None] = []
        self.hints: list[str | None] = []

    def extract(self, image: PreparedImage, feedback: Feedback | None = None, hint=None):
        self.feedback.append(feedback)
        self.hints.append(hint)
        return self.answers.pop(0) if len(self.answers) > 1 else self.answers[0]

    def extract_fixtures(self, image: PreparedImage):
        if isinstance(self.furniture, Exception):
            raise self.furniture
        return self.furniture

    def furnish(self, rooms, feedback: Feedback | None = None):
        self.briefs.append(rooms)
        self.feedback.append(feedback)
        return self.layout.pop(0) if isinstance(self.layout, list) else self.layout

    def read_sheet(self, image: PreparedImage):
        return self.sheet

    def read_details(self, drawings):
        return self.details

    def review(self, drawing, overlay, reading, doubts, hint):
        self.doubts.append(doubts)
        return self.revisions.pop(0) if self.revisions else NOTHING_TO_CORRECT

    def edit(
        self, floor: FloorSpec, instruction: str, feedback: Feedback | None = None
    ) -> FloorSpec:
        return floor


def test_drawing_becomes_a_wall_first_plan_in_metres():
    response = PlanService(ScriptedModel(two_room_drawing())).parse(IMAGE)

    floor = response.spec.levels[0].floor
    assert not floor.derive_walls
    assert "Scale from 1 printed dimension" in floor.notes
    assert sorted(round(r.area) for r in response.geometry.rooms) == [9, 12]


def test_invalid_answer_is_retried_with_feedback_in_the_models_own_format():
    model = ScriptedModel(drawing(), two_room_drawing())

    response = PlanService(model).parse(IMAGE)

    assert model.feedback[1].problems == ["No rooms were found."]
    assert model.feedback[1].previous == drawing()
    assert len(response.geometry.rooms) == 2


def test_repeated_invalid_answer_is_rejected():
    with pytest.raises(PlanRejectedError):
        PlanService(ScriptedModel(drawing())).parse(IMAGE)


def test_edit_goes_through_the_same_pipeline(two_rooms):
    response = PlanService(ScriptedModel(drawing())).edit(single_floor(two_rooms), "bigger")

    assert response.spec.levels[0].floor.rooms[0].id == "r1"


def test_drawn_furniture_is_read_at_the_plans_scale():
    bed = pixel_fixture("f1", FixtureType.BED_DOUBLE, (10, 70), (10, 230), (215, 150))
    furniture = FixtureExtraction(fixtures=[bed], notes="")

    response = PlanService(ScriptedModel(two_room_drawing(), furniture=furniture)).parse(IMAGE)

    fixture = response.spec.levels[0].floor.fixtures[0]
    assert (fixture.width, fixture.depth, fixture.rotation) == (1.6, 2.05, 0)
    assert response.geometry.levels[0].fixtures[0].room == "r1"


def test_a_plan_survives_unreadable_furniture():
    model = ScriptedModel(two_room_drawing(), furniture=ModelError("busy"))

    response = PlanService(model).parse(IMAGE)

    assert len(response.geometry.rooms) == 2
    assert response.warnings == ["The furniture could not be read: busy"]
