import math

import pytest
from shapely.geometry import Polygon, box

from floorplan.geometry.roofs import CLEARANCE, covered_level, pitched_roof
from floorplan.models import Point, RoofSpec

PITCH = 45.0


def roof(corners, eaves):
    outline = [Point(x=x, y=y) for x, y in corners]
    return RoofSpec(outline=outline, eaves=eaves, storeys_down=0)


def area(planes):
    return sum(Polygon([(c.x, c.y) for c in p.corners]).area for p in planes)


HOUSE = box(0.5, 0.5, 7.5, 5.5)
OUTLINE = [(0, 0), (8, 0), (8, 6), (0, 6)]


def test_a_hip_roof_meets_in_a_ridge():
    planes, posts = pitched_roof(roof(OUTLINE, [True] * 4), HOUSE, 3.0, PITCH)

    heights = {round(c.z - CLEARANCE, 3) for p in planes for c in p.corners}
    ridge = {(round(c.x, 2), round(c.y, 2)) for p in planes for c in p.corners if c.z > 5}
    assert len(planes) == 4 and posts == []
    assert heights == {2.5, 5.5}
    assert ridge == {(3, 3), (5, 3)}
    assert area(planes) == pytest.approx(48)


def test_a_side_against_a_wall_stays_high():
    planes, _ = pitched_roof(roof(OUTLINE, [True, True, False, True]), HOUSE, 3.0, PITCH)

    against = [c.z for p in planes for c in p.corners if c.y == 6]
    assert len(planes) == 3
    assert max(against) == pytest.approx(2.5 + 4 + CLEARANCE)


@pytest.mark.parametrize("corners", [OUTLINE, OUTLINE[::-1]])
def test_the_roof_clears_the_walls_whichever_way_it_was_traced(corners):
    planes, _ = pitched_roof(roof(corners, [True] * 4), HOUSE, 3.0, 20)

    low = min(c.z for p in planes for c in p.corners)
    assert low == pytest.approx(3.0 + CLEARANCE - 0.5 * math.tan(math.radians(20)), abs=1e-3)


def test_a_porch_roof_stands_on_a_post_and_ends_at_the_next_floor():
    porch = roof([(-3, 0), (0.5, 0), (0.5, 4), (-3, 4)], [True, False, False, True])

    planes, posts = pitched_roof(porch, HOUSE, 3.2, 17)

    assert len(planes) == 2
    assert max(c.z for p in planes for c in p.corners) == pytest.approx(3.2 + CLEARANCE)
    assert len(posts) == 1
    assert (posts[0].position.x, posts[0].position.y) == pytest.approx((-2.65, 0.35))


def test_a_roof_without_eaves_is_left_out():
    assert pitched_roof(roof(OUTLINE, [False] * 4), HOUSE, 3.0, None) == ([], [])


def test_a_roof_beside_a_storey_belongs_to_the_one_below():
    beside = roof([(8, 0), (11, 0), (11, 5), (8, 5)], [True, True, False, False])

    assert covered_level(roof(OUTLINE, [True] * 4), 2, [HOUSE, HOUSE]) == 1
    assert covered_level(beside, 2, [HOUSE, HOUSE]) == 0
