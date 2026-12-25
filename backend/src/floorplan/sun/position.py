"""Where the sun stands, by NOAA's approximation: good to about half a degree."""

import math
from datetime import date
from typing import NamedTuple

from floorplan.sun.cities import UTC_OFFSET, City

HORIZON = -0.833
"""The altitude of the sun's centre as its edge touches the horizon, bent by the air."""


class Sun(NamedTuple):
    azimuth: float
    """Degrees clockwise from north."""
    altitude: float
    """Degrees above the horizon."""


def sun_at(city: City, day: date, minute: float) -> Sun:
    """The sun's place at a time of day, in minutes of local time since midnight."""
    turn = math.tau / 365 * (day.timetuple().tm_yday - 1 + (minute / 60 - 12) / 24)
    clock_lead = 229.18 * (
        0.000075
        + 0.001868 * math.cos(turn)
        - 0.032077 * math.sin(turn)
        - 0.014615 * math.cos(2 * turn)
        - 0.040849 * math.sin(2 * turn)
    )
    tilt = (
        0.006918
        - 0.399912 * math.cos(turn)
        + 0.070257 * math.sin(turn)
        - 0.006758 * math.cos(2 * turn)
        + 0.000907 * math.sin(2 * turn)
        - 0.002697 * math.cos(3 * turn)
        + 0.00148 * math.sin(3 * turn)
    )
    solar_minute = minute + clock_lead + 4 * city.longitude - 60 * UTC_OFFSET
    hour = math.radians(solar_minute / 4 - 180)
    latitude = math.radians(city.latitude)
    east = -math.sin(hour) * math.cos(tilt)
    north = math.sin(tilt) * math.cos(latitude) - math.cos(tilt) * math.sin(latitude) * math.cos(
        hour
    )
    up = math.sin(latitude) * math.sin(tilt) + math.cos(latitude) * math.cos(tilt) * math.cos(hour)
    return Sun(math.degrees(math.atan2(east, north)) % 360, math.degrees(math.asin(up)))


def daytime(city: City, day: date) -> tuple[int, int]:
    """Sunrise and sunset, in minutes since midnight."""
    up = [m for m in range(24 * 60) if sun_at(city, day, m).altitude > HORIZON]
    return up[0], up[-1]
