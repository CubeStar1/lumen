import pytest
from factories import drawing, pixel_wall, px
from PIL import Image, ImageDraw
from test_service import NOTHING_TO_CORRECT

from floorplan.extraction import PixelOpening
from floorplan.models import OpeningType
from floorplan.review import Ink, overlay, revise, suspicions


def drawn_wall(pen, a, b, half=8):
    """Two parallel lines, as a wall is drawn."""
    (x0, y0), (x1, y1) = a, b
    dx, dy = (0, half) if y0 == y1 else (half, 0)
    for side in (1, -1):
        pen.line([x0 + side * dx, y0 + side * dy, x1 + side * dx, y1 + side * dy], fill="black")


@pytest.fixture
def plan_image():
    """A wall along the top, one down the middle, and a door's swing below."""
    image = Image.new("RGB", (400, 400), "white")
    pen = ImageDraw.Draw(image)
    drawn_wall(pen, (50, 50), (350, 50))
    drawn_wall(pen, (200, 50), (200, 350))
    pen.line([220, 340, 300, 260], fill="black")
    return image


TOP, MIDDLE = pixel_wall("w1", (50, 50), (350, 50)), pixel_wall("w2", (200, 50), (200, 350))


def window(opening_id, x, y, tag=None):
    return PixelOpening(
        id=opening_id, type=OpeningType.WINDOW, wall="w1", position=px(x, y), width=60, tag=tag
    )


def revision(**changes):
    return NOTHING_TO_CORRECT.model_copy(update=changes)


def test_ink_tells_walls_from_single_lines(plan_image):
    ink = Ink.of(plan_image)

    assert ink.along(TOP) > 0.95 and ink.along(MIDDLE) > 0.95
    assert ink.along(pixel_wall("w9", (50, 200), (150, 200))) == 0


def test_a_wall_is_added_only_where_one_is_drawn(plan_image):
    nowhere = pixel_wall("w8", (50, 200), (150, 200))

    fixed, refused = revise(drawing([TOP]), revision(walls=[MIDDLE, nowhere]), Ink.of(plan_image))

    assert [w.id for w in fixed.walls] == ["w1", "w2"]
    assert refused == ["wall w8: there is no wall drawn there"]


def test_a_wall_is_not_moved_off_its_ink(plan_image):
    moved = pixel_wall("w2", (150, 50), (150, 350))

    fixed, _ = revise(drawing([TOP, MIDDLE]), revision(walls=[moved]), Ink.of(plan_image))

    assert fixed.walls[1] == MIDDLE


def test_false_walls_go_and_drawn_ones_stay(plan_image):
    fixed, refused = revise(
        drawing([TOP, MIDDLE, pixel_wall("w3", (60, 200), (160, 300))]),
        revision(removed=["w3", "w2"]),
        Ink.of(plan_image),
    )

    assert [w.id for w in fixed.walls] == ["w1", "w2"]
    assert refused == ["removing wall w2: it is plainly drawn"]


def test_openings_are_corrected_added_and_removed(plan_image):
    reading = drawing([TOP], openings=[window("o1", 100, 50), window("o2", 160, 50)])
    changes = revision(
        openings=[window("o1", 110, 50, "W1"), window("o3", 300, 52), window("o4", 300, 300)],
        removed=["o2"],
    )

    fixed, refused = revise(reading, changes, Ink.of(plan_image))

    assert [(o.id, o.position.x, o.tag) for o in fixed.openings] == [
        ("o1", 110, "W1"),
        ("o3", 300, None),
    ]
    assert refused == ["opening o4: it is on no wall"]


def test_doubtful_walls_and_loose_openings_are_pointed_out(plan_image):
    reading = drawing(
        [TOP, pixel_wall("w3", (60, 200), (160, 300))], openings=[window("o1", 100, 300)]
    )

    notes = suspicions(reading, Ink.of(plan_image))

    assert [n.split()[1] for n in notes] == ["w3", "o1"]


def test_the_overlay_keeps_the_drawings_size(plan_image):
    assert overlay(plan_image, drawing([TOP, MIDDLE])).size == plan_image.size


def test_a_wall_that_is_nearly_all_door_is_accepted_with_its_door(plan_image):
    short = pixel_wall("w5", (320, 50), (320, 120))
    rail = pixel_wall("w4", (200, 120), (350, 120))
    door = window("o5", 320, 85).model_copy(update={"wall": "w5", "width": 66})
    reading = drawing([TOP, MIDDLE, rail])

    bare, _ = revise(reading, revision(walls=[short]), Ink.of(plan_image))
    fixed, _ = revise(reading, revision(walls=[short], openings=[door]), Ink.of(plan_image))

    assert "w5" not in [w.id for w in bare.walls]
    assert "w5" in [w.id for w in fixed.walls] and fixed.openings == [door]
