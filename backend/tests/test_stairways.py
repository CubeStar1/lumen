import pytest
from factories import opening, wall
from test_building import ring_floor
from test_stairs import flight, stair

from floorplan.building import stack
from floorplan.geometry.stairways import clear_stairways
from floorplan.models import LevelSpec, OpeningType, Point, WallKind

CUT_CORNER = [(0, 0), (6, 0), (6, 4), (5, 5), (0, 5)]


def level_with(stairs, openings=()):
    floor = ring_floor(CUT_CORNER)
    floor = floor.model_copy(update={"stairs": stairs, "openings": list(openings)})
    return LevelSpec(index=0, elevation=0, offset=Point(x=1, y=0), floor=floor)


def test_a_slanted_wall_through_a_stair_becomes_the_corner_it_cuts_off():
    door = opening("o1", OpeningType.DOOR, [], 5.6, 4.4).model_copy(update={"wall": "w3"})
    in_the_corner = stair(flight((5.45, 1), (5.45, 4.95), risers=18))

    (level,) = clear_stairways([level_with([in_the_corner], [door])])

    floor = level.floor
    assert not any(w.id == "w3" for w in floor.walls)
    assert (6, 5) in {(p.x, p.y) for p in floor.rooms[0].polygon}
    assert floor.openings[0].wall in {w.id for w in floor.walls}
    assert max(floor.openings[0].position.x - 6, floor.openings[0].position.y - 5) == pytest.approx(
        0
    )


def test_a_slanted_wall_away_from_the_stairs_stays():
    (level,) = clear_stairways([level_with([stair(flight((1, 0.5), (1, 4.5), risers=18))])])

    assert [w.id for w in level.floor.walls] == ["w1", "w2", "w3", "w4", "w5"]


def test_stacking_clears_the_stairways():
    ground = ring_floor(CUT_CORNER)
    ground.stairs.append(stair(flight((5.45, 1), (5.45, 4.95), risers=18)))
    first = ring_floor([(0, 0), (6, 0), (6, 5), (0, 5)])
    first.walls.append(wall("w9", (3, 0), (3, 5), WallKind.INTERIOR))

    levels = stack([(ground, []), (first, [])], [False, False]).spec.levels

    outline = [(p.x, p.y) for p in levels[0].floor.rooms[0].polygon]
    assert any(corner == pytest.approx((6, 5), abs=0.03) for corner in outline)
