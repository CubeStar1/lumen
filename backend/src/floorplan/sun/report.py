"""How the sun moves over a home on a day, and when it shines into each room."""

from datetime import date

from pydantic import BaseModel

from floorplan.models import BuildingGeometry
from floorplan.names import room_name
from floorplan.sun.cities import City, city_of
from floorplan.sun.position import Sun, daytime, sun_at
from floorplan.sun.windows import Window, windows_of
from floorplan.vastu.report import zone_at

PATH_STEP = 10
SPAN_STEP = 5
YEAR_STEP = 10
TWILIGHT = 30
"""Minutes before sunrise and after sunset that the path runs on for."""
JUNE, DECEMBER = 6, 12
TYPICAL_DAY = 21
"""The day that stands for its month: in June and December, when the sun turns back."""
NOON = 12 * 60


class SunPoint(BaseModel):
    minute: int
    """Local time, since midnight."""
    azimuth: float
    altitude: float


class SunSpan(BaseModel):
    start: int
    end: int


class Season(BaseModel):
    """A room at one end of the year."""

    hours: float
    sun: SunPoint
    """The sun when it is halfway through shining into the room, or else at noon."""


class RoomSun(BaseModel):
    level: int
    room: str
    name: str
    faces: list[str]
    """The directions its windows look in."""
    spans: list[SunSpan]
    """When direct sun comes in on the day asked about."""
    months: list[float]
    """Hours of direct sun a day, from January to December."""
    june: Season
    december: Season


class SunReport(BaseModel):
    top: float | None
    """The compass bearing of the top of the drawing, or None until it is set."""
    city: City
    city_chosen: bool
    day: date
    sunrise: int
    sunset: int
    path: list[SunPoint]
    rooms: list[RoomSun]
    """Every indoor room, the first to get the sun first. Empty until the direction is set."""


def sunlight(
    geometry: BuildingGeometry, top: float | None, city_id: str | None, day: date
) -> SunReport:
    city = city_of(city_id)
    sunrise, sunset = daytime(city, day)
    first, last = sunrise - TWILIGHT, sunset + TWILIGHT
    return SunReport(
        top=top,
        city=city,
        city_chosen=city_id is not None,
        day=day,
        sunrise=sunrise,
        sunset=sunset,
        path=[_point(city, day, minute) for minute in [*range(first, last, PATH_STEP), last]],
        rooms=[] if top is None else _rooms(geometry, top, city, day),
    )


def _rooms(geometry: BuildingGeometry, top: float, city: City, day: date) -> list[RoomSun]:
    windows = windows_of(geometry)
    today = _sky(city, day, SPAN_STEP)
    year = [date(day.year, month, TYPICAL_DAY) for month in range(1, 13)]
    skies = [_sky(city, typical, YEAR_STEP) for typical in year]
    rooms = []
    for level in geometry.levels:
        for room in level.rooms:
            if room.outdoor:
                continue
            own = [w for w in windows if (w.level, w.room) == (level.index, room.id)]
            months = [_spans(own, sky, top, YEAR_STEP) for sky in skies]
            june, december = (
                Season(hours=_hours(months[m - 1]), sun=_best(city, year[m - 1], months[m - 1]))
                for m in (JUNE, DECEMBER)
            )
            rooms.append(
                RoomSun(
                    level=level.index,
                    room=room.id,
                    name=room_name(room.name),
                    faces=_faces(own, top),
                    spans=_spans(own, today, top, SPAN_STEP),
                    months=[_hours(spans) for spans in months],
                    june=june,
                    december=december,
                )
            )
    return sorted(rooms, key=_turn)


def _turn(room: RoomSun) -> tuple[bool, int, int]:
    """Sorts rooms by when the sun reaches them, with those it never does at the end."""
    if not room.spans:
        return True, 0, 0
    return False, room.spans[0].start, room.spans[-1].end


def _best(city: City, day: date, spans: list[SunSpan]) -> SunPoint:
    longest = max(spans, key=lambda s: s.end - s.start, default=None)
    return _point(city, day, (longest.start + longest.end) // 2 if longest else NOON)


def _point(city: City, day: date, minute: int) -> SunPoint:
    sun = sun_at(city, day, minute)
    return SunPoint(minute=minute, azimuth=round(sun.azimuth, 2), altitude=round(sun.altitude, 2))


def _sky(city: City, day: date, step: int) -> list[tuple[int, Sun]]:
    sunrise, sunset = daytime(city, day)
    return [(m, sun_at(city, day, m)) for m in range(sunrise, sunset + 1, step)]


def _spans(
    windows: list[Window], sky: list[tuple[int, Sun]], top: float, step: int
) -> list[SunSpan]:
    spans: list[SunSpan] = []
    for minute, sun in sky:
        if not any(window.is_sunlit(sun, top) for window in windows):
            continue
        if spans and minute - spans[-1].end <= step:
            spans[-1].end = minute
        else:
            spans.append(SunSpan(start=minute, end=minute))
    return [span for span in spans if span.end > span.start]


def _hours(spans: list[SunSpan]) -> float:
    return round(sum(span.end - span.start for span in spans) / 60, 1)


def _faces(windows: list[Window], top: float) -> list[str]:
    zones = [zone_at((window.facing + top) % 360).spoken for window in windows]
    return list(dict.fromkeys(zones))
