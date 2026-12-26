"""What the other drawings on a sheet say about the whole building: heights from the sections and
elevations, and the exact sizes behind the door and window tags from the schedule of openings."""

import re

from PIL import Image
from pydantic import BaseModel, Field

from floorplan.extraction import FloorExtraction
from floorplan.geometry.scale import bare_unit, parse_length
from floorplan.models import FloorSpec
from floorplan.sheet import DrawingKind, SheetReading, crop

DETAIL_KINDS = (DrawingKind.SECTION, DrawingKind.ELEVATION, DrawingKind.SCHEDULE)
CEILING_RANGE = (2.0, 6.0)
SLAB_RANGE = (0.08, 0.6)
SAME_WIDTH = 0.35
"""How far a drawn width may be from the schedule's before the tag is taken for misread."""


class StoreyHeights(BaseModel):
    level: int = Field(description="0 for the ground floor, 1 for the first, and so on upwards.")
    ceiling: float | None = Field(description="Floor to ceiling in metres, or null.")
    slab: float | None = Field(description="Thickness of the slab above it in metres, or null.")


class ScheduledOpening(BaseModel):
    tag: str = Field(description="The tag exactly as printed, e.g. D1, W5, V2.")
    size: str = Field(description="Its size exactly as printed, width first, e.g. 91 x 213.")


class BuildingDetails(BaseModel):
    storeys: list[StoreyHeights]
    plinth: float | None = Field(
        description="Height of the ground floor above the ground outside, in metres, or null."
    )
    parapet: float | None = Field(description="Height of the terrace parapet in metres, or null.")
    roof_pitch: float | None = Field(
        description="Slope of the pitched roofs in degrees, measured off the elevation, or null."
    )
    schedule: list[ScheduledOpening]
    notes: str


def detail_drawings(
    sheet: Image.Image, reading: SheetReading, seen: tuple[int, int]
) -> list[tuple[str, Image.Image]]:
    return [
        (f"{d.kind.value}: {d.title}", crop(sheet, d.box, seen, d.rotation))
        for d in reading.drawings
        if d.kind in DETAIL_KINDS
    ]


def opening_sizes(details: BuildingDetails) -> dict[str, tuple[float, float]]:
    """Width and height in metres of each tag in the schedule."""
    split = {_plain(o.tag): re.split(r"\s*[xX×*]\s*", o.size.strip()) for o in details.schedule}
    pairs = {tag: parts for tag, parts in split.items() if len(parts) == 2}
    unit = bare_unit([part for parts in pairs.values() for part in parts])
    sizes = {tag: [parse_length(part, unit) for part in parts] for tag, parts in pairs.items()}
    return {tag: (w, h) for tag, (w, h) in sizes.items() if w and h}


def scheduled_size(
    tag: str | None, sizes: dict[str, tuple[float, float]]
) -> tuple[float, float] | None:
    return sizes.get(_plain(tag)) if tag else None


def with_scheduled_sizes(
    floor: FloorSpec, extraction: FloorExtraction, sizes: dict[str, tuple[float, float]]
) -> FloorSpec:
    """The floor with its tagged openings at the size the schedule gives, where the drawing
    bears it out."""
    tags = {o.id: o.tag for o in extraction.openings}

    def sized(opening):
        size = scheduled_size(tags.get(opening.id), sizes)
        if size is None or abs(opening.width / size[0] - 1) > SAME_WIDTH:
            return opening
        return opening.model_copy(update={"width": size[0], "height": size[1]})

    return floor.model_copy(update={"openings": [sized(o) for o in floor.openings]})


def storey_heights(details: BuildingDetails, level: int) -> tuple[float | None, float | None]:
    """Ceiling height and slab thickness of a level, leaving out readings that can't be right."""
    storey = next((s for s in details.storeys if s.level == level), None)
    if storey is None:
        return None, None
    return _within(storey.ceiling, CEILING_RANGE), _within(storey.slab, SLAB_RANGE)


def _within(value: float | None, bounds: tuple[float, float]) -> float | None:
    return value if value is not None and bounds[0] <= value <= bounds[1] else None


def _plain(tag: str) -> str:
    return re.sub(r"[^A-Z0-9]", "", tag.upper())
