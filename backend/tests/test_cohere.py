import pytest
from test_building import ring_floor

from floorplan.building import stack
from floorplan.geometry.cohere import cohere
from floorplan.models import LevelSpec, Point, WallKind

HOUSE = [(0, 0), (10, 0), (10, 8), (0, 8)]


def level(index, corners, offset=(0, 0), kind=WallKind.EXTERIOR, thickness=0.2):
    floor = ring_floor(corners, kind)
    walls = [w.model_copy(update={"thickness": thickness}) for w in floor.walls]
    return LevelSpec(
        index=index,
        elevation=index * 3.15,
        offset=Point(x=offset[0], y=offset[1]),
        floor=floor.model_copy(update={"walls": walls}),
    )


def corners_of(level):
    return [(w.start.x + level.offset.x, w.start.y + level.offset.y) for w in level.floor.walls]


def test_outer_walls_line_up_from_floor_to_floor():
    askew = [(0.1, 0.2), (9.9, 0), (10.1, 8.1), (0.1, 7.9)]
    shifted = [(x - 5, y - 5) for x, y in askew]

    ground, first = cohere([level(0, HOUSE), level(1, shifted, offset=(5, 5), thickness=0.15)])

    assert corners_of(first) == [pytest.approx(c) for c in corners_of(ground)]
    assert {w.thickness for w in ground.floor.walls + first.floor.walls} == {0.2}
    assert [(p.x + 5, p.y + 5) for p in first.floor.rooms[0].polygon] == [
        pytest.approx(c) for c in HOUSE
    ]


def test_a_setback_is_left_alone():
    setback = [(0, 0), (10, 0), (10, 7), (0, 7)]

    _, first = cohere([level(0, HOUSE), level(1, setback)])

    assert corners_of(first) == [pytest.approx(c) for c in setback]


def test_a_parapet_follows_the_walls_below_even_if_it_is_longer():
    wide = [(-0.2, 0), (10.2, 0), (10.2, 9), (-0.2, 9)]

    ground, terrace = cohere([level(0, HOUSE), level(1, wide, kind=WallKind.PARAPET)])

    assert corners_of(ground) == [pytest.approx(c) for c in HOUSE]
    assert corners_of(terrace)[1] == pytest.approx((10, 0))


def test_rooms_with_nothing_above_get_a_roof():
    half = [(0, 0), (6, 0), (6, 8), (0, 8)]

    levels = stack(
        [(ring_floor(HOUSE), []), (ring_floor(half), [])], [False, False]
    ).geometry.levels

    assert len(levels[0].roofs) == len(levels[1].roofs) == 1
    xs = [p.x for p in levels[0].roofs[0].outline]
    assert max(xs) - min(xs) == pytest.approx(4, abs=0.15)
