"""Reads a whole building: from one sheet holding every floor plan, or from a photo per floor.

A sheet is read once to find its drawings; each floor plan is then cut out and read on its own,
the floors in parallel. What the model answered is kept (`BuildingAnswers`), and the building is
built from those answers, so a saved building can be rebuilt with a newer pipeline for free.

Floors cut from one sheet are drawn at one scale, so their printed sizes are pooled into a single
scale. The floors are then stacked lowest first, each placed over the floor below it (see
`geometry.align`); between photos, which may be taken from different distances, the placement may
also correct the scale.

The other drawings on a sheet give the heights and the sizes of the doors and windows (`details`).
Once the floors are stacked, each is checked against its drawing and corrected, in a few rounds
(`review`), with the help of what the other floors show (`crosscheck`).
"""

import logging
from concurrent.futures import ThreadPoolExecutor
from dataclasses import dataclass, replace
from enum import StrEnum
from typing import Protocol

from PIL import Image
from pydantic import BaseModel

from floorplan.crosscheck import doubts
from floorplan.details import (
    BuildingDetails,
    detail_drawings,
    opening_sizes,
    storey_heights,
    with_scheduled_sizes,
)
from floorplan.errors import ModelError, PlanRejectedError
from floorplan.extraction import (
    FloorExtraction,
    Scale,
    drawing_scale,
    scale_from_sizes,
    size_samples,
    to_floor,
)
from floorplan.furniture.extract import FixtureExtraction
from floorplan.geometry.align import Alignment, align, place
from floorplan.geometry.cohere import cohere
from floorplan.geometry.scale import Dimension, estimate_scale
from floorplan.geometry.stairways import clear_stairways
from floorplan.imaging import enlarged, prepare
from floorplan.models import BuildingKind, BuildingSpec, FloorSpec, LevelSpec, PlanResponse, Point
from floorplan.review import Ink, overlay, revise, suspicions
from floorplan.service import FloorRead, PlanService, assemble, prepare_floor
from floorplan.sheet import SheetReading, floor_drawings, is_roof, level_from_title

logger = logging.getLogger(__name__)

DEFAULT_SLAB = 0.15
DRAWING_SIDE = 1600
"""Small drawings are enlarged to this many pixels before they are read."""
READING_SHEET = "Reading sheet"
READING_DETAILS = "Reading heights and sizes"
CHECKING = "Checking against the drawings"
REVIEW_ROUNDS = 2
STACKING = "Stacking floors"
FLOOR_WORKERS = 4
OWN_SCALE_LINES = 3
OWN_SCALE_GAP = 0.15


class Progress(Protocol):
    def plan(self, stages: list[str]) -> None: ...

    def start(self, stage: str) -> None: ...

    def finish(self, stage: str) -> None: ...


class BuildingSource(StrEnum):
    SHEET = "sheet"
    PHOTOS = "photos"


class FloorAnswer(BaseModel):
    name: str
    roof: bool
    image_scale: float
    """Pixels of the image the model saw per pixel of the upload (or of the sheet)."""
    extraction: FloorExtraction
    furniture: FixtureExtraction | None = None


class BuildingAnswers(BaseModel):
    """Everything the model said about a building, lowest floor first."""

    source: BuildingSource
    sheet: SheetReading | None
    floors: list[FloorAnswer]
    details: BuildingDetails | None = None


@dataclass(frozen=True)
class BuildingRead:
    response: PlanResponse
    answers: BuildingAnswers
    photo_order: tuple[int, ...] = ()
    """Which photo shows each level, lowest first. Empty when every level is on one sheet."""


class BuildingReader:
    def __init__(self, service: PlanService, max_side: int):
        self._service = service
        self._max_side = max_side

    def from_sheet(self, sheet: Image.Image, progress: Progress) -> BuildingRead:
        progress.plan([READING_SHEET])
        progress.start(READING_SHEET)
        shown = prepare(enlarged(sheet, self._max_side), self._max_side)
        reading = self._service.model.read_sheet(shown)
        seen = (shown.width, shown.height)
        drawings = floor_drawings(sheet, reading, seen)
        if not drawings:
            raise PlanRejectedError(["No floor plans were found on the sheet."])
        progress.finish(READING_SHEET)
        details = self._read_details(detail_drawings(sheet, reading, seen), progress)

        names = [level_name(d.title, i) for i, d in enumerate(drawings)]
        images = [self._shown(d.image) for d in drawings]
        schedule = _schedule_hint(details)
        reads = self._read_floors(
            images, names, progress, schedule, [d.furnished for d in drawings]
        )
        floors = [
            FloorAnswer(
                name=name,
                roof=is_roof(d.title),
                image_scale=image.width / d.image.width,
                extraction=r.answer,
                furniture=r.furniture,
            )
            for name, d, image, r in zip(names, drawings, images, reads, strict=True)
        ]
        answers = BuildingAnswers(
            source=BuildingSource.SHEET, sheet=reading, floors=floors, details=details
        )
        return self._build(self._checked(answers, images, schedule, progress), progress)

    def _shown(self, image: Image.Image) -> Image.Image:
        """A drawing at the size the model is shown it."""
        shown = enlarged(image, min(DRAWING_SIDE, self._max_side))
        shown.thumbnail((self._max_side, self._max_side))
        return shown

    def _read_details(
        self, drawings: list[tuple[str, Image.Image]], progress: Progress
    ) -> BuildingDetails | None:
        """What the sections, elevations and schedules say. A building can do without them."""
        if not drawings:
            return None
        progress.plan([READING_DETAILS])
        progress.start(READING_DETAILS)
        shown = [(title, prepare(self._shown(image), self._max_side)) for title, image in drawings]
        try:
            return self._service.model.read_details(shown)
        except ModelError as exc:
            logger.warning("The details could not be read: %s", exc)
            return None
        finally:
            progress.finish(READING_DETAILS)

    def _checked(
        self,
        answers: BuildingAnswers,
        images: list[Image.Image],
        schedule: str,
        progress: Progress,
    ) -> BuildingAnswers:
        """The answers after a few rounds of holding each floor against its drawing."""
        progress.plan([CHECKING])
        progress.start(CHECKING)
        inks = [Ink.of(image) for image in images]
        open_floors = set(range(len(images)))
        for _ in range(REVIEW_ROUNDS):
            notes = _doubts(answers)

            def check(index: int, answers=answers, notes=notes) -> FloorAnswer:
                floor = answers.floors[index]
                about = suspicions(floor.extraction, inks[index]) + notes[index]
                hint = _hint(floor.name) + schedule
                return self._review(floor, images[index], inks[index], about, hint)

            with ThreadPoolExecutor(max_workers=FLOOR_WORKERS) as pool:
                checked = dict(zip(open_floors, pool.map(check, open_floors), strict=True))
            open_floors = {i for i, floor in checked.items() if floor != answers.floors[i]}
            for index in sorted(open_floors):
                answers = _accepted(answers, index, checked[index])
            if not open_floors:
                break
        progress.finish(CHECKING)
        return answers

    def _review(
        self, floor: FloorAnswer, image: Image.Image, ink: Ink, about: list[str], hint: str
    ) -> FloorAnswer:
        try:
            revision = self._service.model.review(
                prepare(image, self._max_side),
                prepare(overlay(image, floor.extraction), self._max_side),
                floor.extraction,
                about,
                hint,
            )
        except ModelError as exc:
            logger.warning("%s could not be checked: %s", floor.name, exc)
            return floor
        extraction, refused = revise(floor.extraction, revision, ink)
        logger.info("%s: %s Refused: %s", floor.name, revision.notes, refused or "nothing")
        return floor.model_copy(update={"extraction": extraction})

    def from_photos(self, photos: list[Image.Image], progress: Progress) -> BuildingRead:
        names = [f"Photo {i + 1}" for i in range(len(photos))]
        images = [self._shown(photo) for photo in photos]
        reads = self._read_floors(images, names, progress)
        order = sorted(range(len(reads)), key=lambda i: (_named_level(reads[i].floor.name, i), i))
        floors = [
            FloorAnswer(
                name=reads[i].floor.name,
                roof=is_roof(reads[i].floor.name),
                image_scale=images[i].width / photos[i].width,
                extraction=reads[i].answer,
                furniture=reads[i].furniture,
            )
            for i in order
        ]
        answers = BuildingAnswers(source=BuildingSource.PHOTOS, sheet=None, floors=floors)
        return replace(self._build(answers, progress), photo_order=tuple(order))

    def _read_floors(
        self,
        images: list[Image.Image],
        names: list[str],
        progress: Progress,
        more: str = "",
        furnished: list[bool] | None = None,
    ) -> list[FloorRead]:
        progress.plan([*names, STACKING])

        def read(index: int) -> FloorRead:
            progress.start(names[index])
            result = self._service.read_floor(
                prepare(images[index], self._max_side),
                _hint(names[index]) + more,
                furnished[index] if furnished else True,
            )
            progress.finish(names[index])
            return result

        with ThreadPoolExecutor(max_workers=FLOOR_WORKERS) as pool:
            return list(pool.map(read, range(len(images))))

    def _build(self, answers: BuildingAnswers, progress: Progress) -> BuildingRead:
        progress.start(STACKING)
        response = rebuild(answers)
        progress.finish(STACKING)
        return BuildingRead(response, answers)


def _hint(name: str) -> str:
    return f"It is one floor of a building: {name}."


def _schedule_hint(details: BuildingDetails | None) -> str:
    if details is None or not details.schedule:
        return ""
    listed = ", ".join(f"{o.tag} {o.size}" for o in details.schedule)
    return f" Its schedule of openings lists these tags and sizes: {listed}."


def _doubts(answers: BuildingAnswers) -> list[list[str]]:
    return doubts(
        [floor.extraction for floor in answers.floors],
        [floor.name for floor in answers.floors],
        [scale for scale, _ in _scales(answers)],
        opening_sizes(answers.details) if answers.details else {},
        rebuild(answers),
    )


def _accepted(answers: BuildingAnswers, index: int, floor: FloorAnswer) -> BuildingAnswers:
    """The answers with one floor replaced, unless no building can be made of them then."""
    floors = [floor if i == index else f for i, f in enumerate(answers.floors)]
    changed = answers.model_copy(update={"floors": floors})
    try:
        rebuild(changed)
    except PlanRejectedError as exc:
        logger.warning("Corrections to %s were dropped: %s", floor.name, exc)
        return answers
    return changed


def rebuild(answers: BuildingAnswers) -> PlanResponse:
    """The building from the model's answers, with the current pipeline."""
    details, sheet = answers.details, answers.sheet
    sizes = opening_sizes(details) if details else {}
    floors, slab = [], sheet.slab if sheet else None
    for index, (answer, (scale, warnings)) in enumerate(
        zip(answers.floors, _scale_choices(answers), strict=True)
    ):
        floor, found = _floor(answer, scale, sizes)
        ceiling, above = storey_heights(details, index) if details else (None, None)
        if ceiling:
            floor = floor.model_copy(update={"height": ceiling})
        slab = slab or above
        floors.append((floor, warnings + found))
    return stack(
        floors,
        [answer.roof for answer in answers.floors],
        sheet.floor_to_floor if sheet else None,
        slab,
        fit_scale=answers.source == BuildingSource.PHOTOS,
        roof_pitch=details.roof_pitch if details else None,
    )


def shared_scale(floors: list[FloorAnswer]) -> Scale | None:
    """Metres per sheet pixel from the printed sizes on every floor of the sheet."""
    pooled = tuple(
        [
            Dimension(d.text, d.length / floor.image_scale)
            for floor in floors
            for d in size_samples(floor.extraction)[source]
        ]
        for source in (0, 1)
    )
    return scale_from_sizes(pooled, " across every floor on the sheet")


def _scales(answers: BuildingAnswers) -> list[Scale]:
    """Metres per pixel of each floor's drawing."""
    return [
        scale or drawing_scale(answer.extraction, answer.furniture)
        for answer, (scale, _) in zip(answers.floors, _scale_choices(answers), strict=True)
    ]


def _scale_choices(answers: BuildingAnswers) -> list[tuple[Scale | None, list[str]]]:
    """For each floor, the sheet's shared scale, or None with a warning if its own dimensions
    clearly show that it was drawn at another."""
    shared = shared_scale(answers.floors) if answers.source == BuildingSource.SHEET else None
    if shared is None:
        return [(None, []) for _ in answers.floors]
    choices = []
    for answer in answers.floors:
        metres = shared[0] / answer.image_scale
        own = estimate_scale(size_samples(answer.extraction)[0])
        differs = own and abs(own.metres_per_unit / metres - 1) > OWN_SCALE_GAP
        if differs and own.used >= OWN_SCALE_LINES:
            note = "its dimensions show a different scale from the rest of the sheet."
            choices.append((None, [note]))
        else:
            choices.append(((metres, shared[1]), []))
    return choices


def _floor(
    answer: FloorAnswer, scale: Scale | None, sizes: dict[str, tuple[float, float]]
) -> tuple[FloorSpec, list[str]]:
    """One floor in metres, at the given scale or else, or if that fails, at its own."""

    def prepared(given: Scale | None):
        floor = to_floor(answer.extraction, given, answer.furniture)
        return prepare_floor(with_scheduled_sizes(floor, answer.extraction, sizes))

    floor, report = prepared(scale)
    if report.errors and scale is not None:
        floor, report = prepared(None)
    if report.errors:
        raise PlanRejectedError(report.errors)
    return floor.model_copy(update={"name": answer.name}), report.warnings


def stack(
    floors: list[tuple[FloorSpec, list[str]]],
    roofs: list[bool],
    floor_to_floor: float | None = None,
    slab: float | None = None,
    fit_scale: bool = False,
    roof_pitch: float | None = None,
) -> PlanResponse:
    """Puts the floors, lowest first, one above the other."""
    slab = slab or DEFAULT_SLAB
    levels: list[LevelSpec] = []
    warnings: list[str] = []
    elevation, offset = 0.0, Point(x=0, y=0)
    for index, ((floor, floor_warnings), roof) in enumerate(zip(floors, roofs, strict=True)):
        if floor_to_floor and not roof:
            floor = floor.model_copy(update={"height": round(floor_to_floor - slab, 3)})
        if levels:
            fit = align(levels[-1].floor, floor, fit_scale)
            floor = place(floor, fit)
            offset = Point(x=round(offset.x + fit.offset.x, 3), y=round(offset.y + fit.offset.y, 3))
            warnings += _placement_notes(floor.name, fit)
        warnings += [f"{floor.name}: {w}" for w in floor_warnings]
        levels.append(
            LevelSpec(
                index=index,
                elevation=round(elevation, 3),
                slab=slab,
                offset=offset,
                roof=roof,
                floor=floor,
            )
        )
        elevation += floor_to_floor or floor.height + slab
    levels = clear_stairways(cohere(levels))
    spec = BuildingSpec(kind=BuildingKind.BUILDING, levels=levels, roof_pitch=roof_pitch)
    return assemble(spec, warnings)


def _placement_notes(name: str, fit: Alignment) -> list[str]:
    if not fit.confident:
        return [
            f"{name}: only {fit.score:.0%} of it lines up with the floor below, so it is centred "
            "over it instead."
        ]
    notes = []
    if fit.rotation:
        notes.append(f"{name}: turned {fit.rotation}° to line up with the floor below.")
    if fit.scale != 1.0:
        notes.append(f"{name}: rescaled by {fit.scale:.0%} to match the floor below.")
    return notes


def level_name(title: str, index: int) -> str:
    """A tidy level name from a drawing title: 'FIRST FLOOR PLAN' becomes 'First floor'."""
    words = [w for w in title.replace("-", " ").split() if w.lower() not in ("plan", "layout")]
    name = " ".join(words).strip(" :.").capitalize()
    return name or f"Level {index}"


def _named_level(name: str, fallback: int) -> int:
    level = level_from_title(name)
    return fallback if level is None else level
