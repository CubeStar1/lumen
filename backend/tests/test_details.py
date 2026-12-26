import pytest
from factories import two_room_drawing
from PIL import Image
from test_building import Stages, drawing_on_sheet, sheet_reading
from test_service import NOTHING_TO_CORRECT, ScriptedModel

from floorplan.building import BuildingReader
from floorplan.details import (
    BuildingDetails,
    ScheduledOpening,
    StoreyHeights,
    opening_sizes,
    storey_heights,
)
from floorplan.service import PlanService
from floorplan.sheet import DrawingKind


def details(**changes):
    given = {
        "storeys": [
            StoreyHeights(level=0, ceiling=3.09, slab=0.13),
            StoreyHeights(level=1, ceiling=30.9, slab=None),
        ],
        "plinth": 0.63,
        "parapet": None,
        "roof_pitch": None,
        "schedule": [
            ScheduledOpening(tag="W1", size="122 X 152"),
            ScheduledOpening(tag="D1", size="91 x 213"),
        ],
        "notes": "",
    }
    return BuildingDetails(**(given | changes))


def test_the_schedule_gives_sizes_in_metres():
    assert opening_sizes(details()) == {
        "W1": pytest.approx((1.22, 1.52)),
        "D1": pytest.approx((0.91, 2.13)),
    }


def test_heights_that_cant_be_right_are_left_out():
    assert storey_heights(details(), 0) == (3.09, 0.13)
    assert storey_heights(details(), 1) == (None, None)
    assert storey_heights(details(), 2) == (None, None)


def tagged(*tags):
    reading = two_room_drawing()
    openings = [
        o.model_copy(update={"tag": tag}) for o, tag in zip(reading.openings, tags, strict=True)
    ]
    return reading.model_copy(update={"openings": openings})


def sheet_with_section():
    section = drawing_on_sheet(
        "SECTION", None, {"left": 0, "top": 300, "right": 400, "bottom": 600}
    )
    reading = sheet_reading()
    drawings = [*reading.drawings, section.model_copy(update={"kind": DrawingKind.SECTION})]
    return reading.model_copy(update={"drawings": drawings, "floor_to_floor": None, "slab": None})


def read(model):
    reader = BuildingReader(PlanService(model), 2048)
    return reader.from_sheet(Image.new("RGB", (1600, 600), "white"), Stages())


def test_a_sheets_section_and_schedule_shape_the_building():
    model = ScriptedModel(tagged("D1", "W1"), sheet=sheet_with_section(), details=details())

    result = read(model)

    levels = result.response.geometry.levels
    openings = {o.id: o for w in levels[0].walls for o in w.openings}
    assert levels[1].elevation == pytest.approx(3.22)
    assert (openings["o1"].width, openings["o1"].head) == (0.91, 2.13)
    assert openings["o2"].width == 1.22
    assert openings["o2"].head - openings["o2"].sill == pytest.approx(1.52)
    assert "schedule of openings lists" in model.hints[0]
    assert result.answers.details == details()


def test_floors_are_checked_until_nothing_is_corrected():
    fix = NOTHING_TO_CORRECT.model_copy(update={"openings": tagged("D1", "W1").openings})
    model = ScriptedModel(
        tagged(None, None), sheet=sheet_with_section(), details=details(), revisions=[fix, fix]
    )

    result = read(model)

    assert [o.tag for o in result.answers.floors[0].extraction.openings] == ["D1", "W1"]
    assert len(model.doubts) == 4
    assert any("has no tag" in d for d in model.doubts[0])
    assert not any("has no tag" in d for d in model.doubts[-1])


def test_corrections_that_break_a_floor_are_dropped():
    ruin = NOTHING_TO_CORRECT.model_copy(
        update={"removed": ["r1", "r2", "w1", "w2", "w3", "w4", "w5"]}
    )
    model = ScriptedModel(two_room_drawing(), sheet=sheet_with_section(), revisions=[ruin, ruin])

    result = read(model)

    assert all(len(f.extraction.rooms) == 2 for f in result.answers.floors)
