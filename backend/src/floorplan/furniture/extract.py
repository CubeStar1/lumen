"""The furniture the model reads off a drawing, in pixels, and what it says about the scale.

The model points at a piece's back edge and the middle of its front; the size and direction follow
from those, which is more reliable than asking for an angle.
"""

import math
from statistics import median

from pydantic import BaseModel, Field

from floorplan.furniture.footprint import degrees
from floorplan.geometry.vec import Vec, add, dot, length, point, scale, sub, vec
from floorplan.models import FixtureSource, FixtureSpec, FixtureType, Point

MIN_PIXELS = 2.0
MIN_SCALE_SAMPLES = 3

STANDARD_LENGTHS: dict[FixtureType, float] = {
    FixtureType.BED_SINGLE: 2.05,
    FixtureType.BED_DOUBLE: 2.05,
    FixtureType.KITCHEN_COUNTER: 0.62,
    FixtureType.WARDROBE: 0.6,
    FixtureType.SOFA: 0.9,
    FixtureType.TOILET: 0.7,
    FixtureType.STOVE: 0.6,
}
"""Depths that vary little between homes, in metres."""


class PixelEdge(BaseModel):
    start: Point
    end: Point


class PixelFixture(BaseModel):
    id: str
    type: FixtureType
    back: PixelEdge = Field(
        description="The edge that goes against a wall: headboard, sofa back, cistern."
    )
    front: Point = Field(description="Centre of the opposite edge.")
    seats: int | None = Field(description="Chairs drawn around a dining table, else null.")


class FixtureExtraction(BaseModel):
    fixtures: list[PixelFixture]
    notes: str = Field(description="Anything uncertain about the furniture.")


def to_fixtures(extraction: FixtureExtraction, metres_per_pixel: float) -> list[FixtureSpec]:
    fixtures = []
    for item in extraction.fixtures:
        measured = _measure(item)
        if measured is None:
            continue
        centre, width, depth, front = measured
        fixtures.append(
            FixtureSpec(
                id=item.id,
                type=item.type,
                position=point(scale(centre, metres_per_pixel)),
                width=round(width * metres_per_pixel, 4),
                depth=round(depth * metres_per_pixel, 4),
                rotation=degrees(front),
                seats=item.seats,
                source=FixtureSource.DRAWN,
            )
        )
    return fixtures


def furniture_scale(extraction: FixtureExtraction) -> tuple[float, int] | None:
    """Metres per pixel from pieces of standard depth, and how many were used."""
    samples = [
        STANDARD_LENGTHS[item.type] / measured[2]
        for item in extraction.fixtures
        if item.type in STANDARD_LENGTHS and (measured := _measure(item)) is not None
    ]
    return (median(samples), len(samples)) if len(samples) >= MIN_SCALE_SAMPLES else None


def _measure(item: PixelFixture) -> tuple[Vec, float, float, Vec] | None:
    """Centre, width, depth and front direction in pixels; None if the piece has no area."""
    start, end = vec(item.back.start), vec(item.back.end)
    width = length(sub(end, start))
    if width < MIN_PIXELS:
        return None
    along = scale(sub(end, start), 1 / width)
    front = (-along[1], along[0])
    middle = scale(add(start, end), 0.5)
    depth = dot(sub(vec(item.front), middle), front)
    if depth < 0:
        front, depth = scale(front, -1), -depth
    if depth < MIN_PIXELS or not math.isfinite(depth):
        return None
    return add(middle, scale(front, depth / 2)), width, depth, front
