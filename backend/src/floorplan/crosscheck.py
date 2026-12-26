"""Doubts about each floor of a building that the drawing alone doesn't show: what the other floors,
the schedule of openings and the pipeline have to say about its reading."""

import math
from collections.abc import Sequence

from floorplan.details import scheduled_size
from floorplan.extraction import FloorExtraction, PixelStair
from floorplan.geometry.stairs import RISER_RANGE
from floorplan.geometry.stairways import level_rise
from floorplan.models import LevelSpec, PlanResponse, Point, StairDirection

SAME_SPOT = 0.3
WRONG_WIDTH = 0.2


def doubts(
    readings: Sequence[FloorExtraction],
    names: Sequence[str],
    scales: Sequence[float],
    sizes: dict[str, tuple[float, float]],
    response: PlanResponse,
) -> list[list[str]]:
    """For each floor, lowest first. `scales` are metres per pixel of each floor's drawing."""
    levels = response.spec.levels
    found = []
    for index, reading in enumerate(readings):
        prefix = f"{names[index]}: "
        notes = [w.removeprefix(prefix) for w in response.warnings if w.startswith(prefix)]
        notes += _about_openings(reading, scales[index], sizes)
        notes += _about_risers(reading, level_rise(levels, index), index + 1 == len(levels))
        for other in (index - 1, index + 1):
            if 0 <= other < len(readings):
                here, there = (_Place(levels[i], scales[i]) for i in (index, other))
                notes += _about_stairs(reading, here, readings[other], there, names[other])
        found.append(notes)
    return found


class _Place:
    """Where a floor's drawing lies in the building."""

    def __init__(self, level: LevelSpec, scale: float):
        self._offset, self._scale = level.offset, scale

    def to_building(self, p: Point) -> Point:
        return Point(x=p.x * self._scale + self._offset.x, y=p.y * self._scale + self._offset.y)

    def to_drawing(self, p: Point) -> Point:
        return Point(
            x=round((p.x - self._offset.x) / self._scale),
            y=round((p.y - self._offset.y) / self._scale),
        )


def _about_openings(
    reading: FloorExtraction, scale: float, sizes: dict[str, tuple[float, float]]
) -> list[str]:
    if not sizes:
        return []
    notes = []
    for opening in reading.openings:
        size = scheduled_size(opening.tag, sizes)
        if not opening.tag:
            notes.append(f"Opening {opening.id} has no tag; the drawing prints one by each.")
        elif size is None:
            notes.append(f"Opening {opening.id} has the tag {opening.tag}, which isn't scheduled.")
        elif abs(opening.width * scale / size[0] - 1) > WRONG_WIDTH:
            notes.append(
                f"Opening {opening.id} is read {opening.width * scale:.2f} m wide, but its tag "
                f"{opening.tag} is {size[0]:.2f} m, which is {size[0] / scale:.0f} pixels."
            )
    return notes


def _about_risers(reading: FloorExtraction, rise: float, is_top: bool) -> list[str]:
    if is_top:
        return []
    fewest, most = math.ceil(rise / RISER_RANGE[1]), math.floor(rise / RISER_RANGE[0])
    return [
        f"Stair {stair.id} has {_risers(stair)} risers, but climbing the {rise:.2f} m to the next "
        f"floor takes {fewest} to {most}."
        for stair in reading.stairs
        if stair.direction == StairDirection.UP and not fewest <= _risers(stair) <= most
    ]


def _about_stairs(
    reading: FloorExtraction, here: _Place, other: FloorExtraction, there: _Place, name: str
) -> list[str]:
    """Stairs of the floor above or below, in this drawing's pixels, that aren't here alike."""
    own = [here.to_building(p) for stair in reading.stairs for p in _ends(stair)]
    notes = []
    for stair in other.stairs:
        ends = [there.to_building(p) for p in _ends(stair)]
        if own and all(
            any(math.dist((p.x, p.y), (q.x, q.y)) < SAME_SPOT for q in own) for p in ends
        ):
            continue
        spots = [here.to_drawing(p) for p in ends]
        flights = ", ".join(
            f"({a.x:.0f}, {a.y:.0f}) to ({b.x:.0f}, {b.y:.0f}) with {flight.risers} risers"
            for a, b, flight in zip(spots[::2], spots[1::2], stair.flights, strict=True)
        )
        notes.append(
            f"The {name.lower()} plan has a stair going {stair.direction.value} whose flights "
            f"would lie here at {flights}. A staircase usually runs straight up through a house."
        )
    return notes


def _ends(stair: PixelStair) -> list[Point]:
    return [p for flight in stair.flights for p in (flight.start, flight.end)]


def _risers(stair: PixelStair) -> int:
    return sum(flight.risers for flight in stair.flights)
