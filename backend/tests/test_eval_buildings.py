import pytest
from test_building import L_SHAPE, ring_floor
from test_stairs import flight, stair

from floorplan.building import stack
from floorplan.evaluation.buildings import BuildingReference, score_building


def reference(floor_to_floor=3.15):
    level = {
        "offset": {"x": 0, "y": 0},
        "walls": [
            {"start": {"x": a[0], "y": a[1]}, "end": {"x": b[0], "y": b[1]}}
            for a, b in zip(L_SHAPE, L_SHAPE[1:] + L_SHAPE[:1], strict=True)
        ],
        "rooms": [
            {"name": "R", "type": "other", "polygon": [{"x": x, "y": y} for x, y in L_SHAPE]}
        ],
    }
    return BuildingReference.model_validate(
        {"metres_per_unit": 1, "floor_to_floor": floor_to_floor, "levels": [level, level]}
    )


def house(risers):
    ground, first = ring_floor(L_SHAPE), ring_floor(L_SHAPE)
    ground.stairs.append(stair(flight((1, 5), (1, 9), risers=risers)))
    return stack([(ground, []), (first, [])], [False, False])


def test_a_building_like_its_reference_scores_full():
    result = score_building(house(18), reference())

    assert [s.wall_f1 for s in result.levels] == [1.0, 1.0]
    assert [s.room_iou for s in result.levels] == [pytest.approx(1.0)] * 2
    assert result.stairs_complete == "1/1"
    assert result.stacking_error < 0.02 and result.height_error == 0


def test_short_stairs_and_wrong_heights_show():
    result = score_building(house(10), reference(3.4))

    assert result.stairs_complete == "0/1"
    assert result.height_error == pytest.approx(0.25)
