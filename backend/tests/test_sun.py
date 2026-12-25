from datetime import date

import pytest
from factories import opening, plan, rect
from test_assistant import bench_for

from floorplan.assistant.tools import TOOLS, CheckSunlight, tool_named
from floorplan.models import OpeningType, Orientation
from floorplan.service import from_spec, single_floor
from floorplan.sun.cities import CITIES, DEFAULT, city_of
from floorplan.sun.position import daytime, sun_at
from floorplan.sun.report import sunlight

DECEMBER, JUNE = date(2026, 12, 21), date(2026, 6, 21)


def window(window_id, room, x, y):
    return opening(window_id, OpeningType.WINDOW, [room, "exterior"], x, y, 1.5)


def home():
    """Two rooms with a window at each end, and one between them without."""
    rooms = [rect("left", 0, 0, 4, 4), rect("middle", 4, 0, 7, 4), rect("right", 7, 0, 11, 4)]
    return plan(rooms, [window("w1", "left", 0, 2), window("w2", "right", 11, 2)])


def geometry_of(floor):
    return from_spec(single_floor(floor)).geometry


def rooms_on(day, floor=None, top=0.0):
    report = sunlight(geometry_of(floor or home()), top, None, day)
    return {room.room: room for room in report.rooms}


@pytest.mark.parametrize(
    ("city", "day", "sunrise", "sunset"),
    [
        ("bengaluru", DECEMBER, "06:38", "17:59"),
        ("bengaluru", JUNE, "05:54", "18:48"),
        ("delhi", DECEMBER, "07:10", "17:29"),
    ],
)
def test_the_sun_keeps_to_the_almanac(city, day, sunrise, sunset):
    def minutes(clock):
        return int(clock[:2]) * 60 + int(clock[3:])

    rise, set_ = daytime(city_of(city), day)

    assert abs(rise - minutes(sunrise)) <= 3
    assert abs(set_ - minutes(sunset)) <= 3


def test_the_sun_passes_south_in_december_and_north_in_june():
    assert sun_at(DEFAULT, DECEMBER, 12 * 60 + 20).azimuth == pytest.approx(180, abs=2)
    assert sun_at(DEFAULT, JUNE, 12 * 60 + 20).azimuth < 20


def test_rooms_get_the_sun_from_the_side_their_windows_are_on():
    rooms = rooms_on(DECEMBER)

    assert (rooms["right"].faces, rooms["left"].faces) == (["east"], ["west"])
    assert rooms["right"].spans[-1].end < 12 * 60 + 20 < rooms["left"].spans[0].start
    assert (rooms["middle"].faces, rooms["middle"].spans) == ([], [])


def test_turning_the_home_swaps_morning_and_evening():
    rooms = rooms_on(DECEMBER, top=180.0)

    assert rooms["left"].spans[0].start < rooms["right"].spans[0].start


def test_a_south_window_has_sun_in_winter_only():
    room = rooms_on(DECEMBER, plan([rect("r", 0, 0, 4, 4)], [window("w", "r", 2, 4)]))["r"]

    assert room.faces == ["south"]
    assert room.december.hours > 9
    assert room.june.hours == room.months[5] == 0
    assert room.june.sun.minute == 12 * 60


def test_the_home_shades_itself():
    """A wing to the east keeps the morning sun from a window beside it."""
    wing = [rect("r", 0, 0, 4, 4), rect("wing", 4, 0, 6, 10)]
    openings = [window("w", "r", 2, 4)]
    alone = rooms_on(DECEMBER, plan(wing[:1], openings))["r"]
    shaded = rooms_on(DECEMBER, plan(wing, openings))["r"]

    assert shaded.spans[0].start > alone.spans[0].start + 60
    assert shaded.spans[-1].end == alone.spans[-1].end


def test_only_the_path_is_known_before_the_direction_is():
    report = sunlight(geometry_of(home()), None, "delhi", JUNE)

    assert report.rooms == []
    assert (report.city.name, report.city_chosen) == ("Delhi", True)
    assert report.path[0].minute < report.sunrise < report.sunset < report.path[-1].minute


def test_rooms_come_in_the_order_the_sun_reaches_them():
    report = sunlight(geometry_of(home()), 0.0, None, DECEMBER)

    assert [room.room for room in report.rooms] == ["right", "left", "middle"]


def test_cities_have_ids_of_their_own():
    assert len({city.id for city in CITIES}) == len(CITIES)


def test_the_assistant_can_follow_the_sun():
    bench = bench_for(home())
    unknown = tool_named(CheckSunlight.name, {"month": 12}).run(bench)
    bench.orientation = Orientation(top=0)
    known = tool_named(CheckSunlight.name, {"month": 12}).run(bench)

    assert CheckSunlight in TOOLS
    assert "Sunlight button" in unknown
    assert "Bengaluru on 21 December" in known
    assert "0:right Right: windows face east; direct sun 06:" in known
