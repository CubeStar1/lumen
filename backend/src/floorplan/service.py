import logging
from collections.abc import Callable
from concurrent.futures import ThreadPoolExecutor
from dataclasses import dataclass
from typing import Protocol

from pydantic import BaseModel

from floorplan.details import BuildingDetails
from floorplan.errors import (
    FurnishingError,
    LevelNotFoundError,
    ModelError,
    PlanRejectedError,
)
from floorplan.extraction import FloorExtraction, to_floor
from floorplan.furniture.extract import FixtureExtraction
from floorplan.furniture.fit import fit_fixtures
from floorplan.furniture.furnish import (
    FurnishPlan,
    RoomBrief,
    describe,
    empty_rooms,
    furnish,
    without_suggestions,
)
from floorplan.geometry.build import build_building
from floorplan.geometry.layout import complete
from floorplan.geometry.normalize import normalize
from floorplan.geometry.validate import ValidationReport, validate
from floorplan.imaging import PreparedImage
from floorplan.llm.client import Feedback
from floorplan.models import (
    BuildingKind,
    BuildingSpec,
    FloorSpec,
    LevelSpec,
    PlanResponse,
)
from floorplan.review import FloorRevision
from floorplan.sheet import SheetReading

logger = logging.getLogger(__name__)


class PlanModel(Protocol):
    def extract(
        self, image: PreparedImage, feedback: Feedback | None = None, hint: str | None = None
    ) -> FloorExtraction: ...

    def extract_fixtures(self, image: PreparedImage) -> FixtureExtraction: ...

    def furnish(self, rooms: list[RoomBrief], feedback: Feedback | None = None) -> FurnishPlan: ...

    def read_sheet(self, image: PreparedImage) -> SheetReading: ...

    def read_details(self, drawings: list[tuple[str, PreparedImage]]) -> BuildingDetails: ...

    def review(
        self,
        drawing: PreparedImage,
        overlay: PreparedImage,
        reading: FloorExtraction,
        doubts: list[str],
        hint: str,
    ) -> FloorRevision: ...

    def edit(
        self, floor: FloorSpec, instruction: str, feedback: Feedback | None = None
    ) -> FloorSpec: ...


class PlanService:
    def __init__(self, model: PlanModel):
        self._model = model

    @property
    def model(self) -> PlanModel:
        return self._model

    def parse(self, image: PreparedImage) -> PlanResponse:
        read = self.read_floor(image)
        return assemble(single_floor(read.floor), read.warnings)

    def read_floor(
        self, image: PreparedImage, hint: str | None = None, furnished: bool = True
    ) -> "FloorRead":
        """Reads the walls and the furniture side by side. A plan whose furniture can't be read is
        still a plan, so that only costs a warning."""
        with ThreadPoolExecutor(max_workers=1) as pool:
            pending = pool.submit(self._read_furniture if furnished else _no_furniture, image)
            answer, floor, report = self._resolve(
                lambda feedback: self._model.extract(image, feedback, hint),
                lambda answer: to_floor(answer, furniture=pending.result()[0]),
            )
        furniture, problems = pending.result()
        return FloorRead(floor, problems + report.warnings, answer, furniture)

    def _read_furniture(self, image: PreparedImage) -> tuple[FixtureExtraction | None, list[str]]:
        try:
            return self._model.extract_fixtures(image), []
        except ModelError as exc:
            return None, [f"The furniture could not be read: {exc}"]

    def edit(self, spec: BuildingSpec, instruction: str, level: int = 0) -> PlanResponse:
        target = _level(spec, level)
        _, floor, report = self._resolve(
            lambda feedback: self._model.edit(target.floor, instruction, feedback),
            lambda floor: floor,
        )
        return assemble(with_floors(spec, {level: floor}), report.warnings)

    def furnish(
        self, spec: BuildingSpec, level: int | None = None, replace_suggested: bool = False
    ) -> PlanResponse:
        """Fills the empty rooms of one level, or of every level. Raises if there were empty rooms
        and nothing could be placed in any of them."""
        chosen = spec.levels if level is None else [_level(spec, level)]
        with ThreadPoolExecutor(max_workers=max(len(chosen), 1)) as pool:
            results = pool.map(lambda lv: self._furnish_floor(lv.floor, replace_suggested), chosen)
            furnished = dict(zip([lv.index for lv in chosen], results, strict=True))
        tried = [result for result in furnished.values() if result.placed is not None]
        if tried and not any(result.placed for result in tried):
            raise FurnishingError
        return assemble(
            with_floors(spec, {index: result.floor for index, result in furnished.items()}),
            [w for result in furnished.values() for w in result.warnings],
        )

    def _furnish_floor(self, floor: FloorSpec, replace_suggested: bool) -> "FurnishedFloor":
        if replace_suggested:
            floor = without_suggestions(floor)
        shells = empty_rooms(floor)
        if not shells:
            return FurnishedFloor(floor, [], None)
        rooms = describe(shells)
        answer = self._model.furnish(rooms)
        result, warnings = furnish(floor, shells, answer)
        if len(result.fixtures) == len(floor.fixtures):
            logger.warning("Nothing placed from this answer: %s", answer.model_dump_json())
            ids = ", ".join(room.id for room in rooms)
            problems = [f"No furniture could be placed. Give items for each of these rooms: {ids}."]
            answer = self._model.furnish(rooms, Feedback(answer, problems + warnings))
            result, warnings = furnish(floor, shells, answer)
        return FurnishedFloor(result, warnings, len(result.fixtures) - len(floor.fixtures))

    def _resolve[A: BaseModel](
        self, ask: Callable[[Feedback | None], A], convert: Callable[[A], FloorSpec]
    ) -> tuple[A, FloorSpec, ValidationReport]:
        """Asks the model, retrying once with the problems found in its first answer."""
        answer = ask(None)
        floor, report = prepare_floor(convert(answer))
        if report.errors:
            answer = ask(Feedback(answer, report.errors))
            floor, report = prepare_floor(convert(answer))
        if report.errors:
            raise PlanRejectedError(report.errors)
        return answer, floor, report


@dataclass(frozen=True)
class FurnishedFloor:
    floor: FloorSpec
    warnings: list[str]
    placed: int | None
    """How many pieces were added, or None if no room was empty."""


@dataclass(frozen=True)
class FloorRead:
    """A floor as read: the checked plan, its warnings and the model's answer it came from."""

    floor: FloorSpec
    warnings: list[str]
    answer: FloorExtraction
    furniture: FixtureExtraction | None


def _no_furniture(_: PreparedImage) -> tuple[None, list[str]]:
    return None, []


def single_floor(floor: FloorSpec) -> BuildingSpec:
    return BuildingSpec(
        kind=BuildingKind.FLOOR, levels=[LevelSpec(index=0, elevation=0.0, floor=floor)]
    )


def from_spec(spec: BuildingSpec) -> PlanResponse:
    levels, warnings = [], []
    for level in spec.levels:
        floor, report = prepare_floor(level.floor)
        if report.errors:
            raise PlanRejectedError(report.errors)
        levels.append(level.model_copy(update={"floor": floor}))
        warnings += report.warnings
    return assemble(spec.model_copy(update={"levels": levels}), warnings)


def clear_suggestions(spec: BuildingSpec) -> PlanResponse:
    """The building without the furniture that auto-furnish added."""
    floors = {level.index: without_suggestions(level.floor) for level in spec.levels}
    return assemble(with_floors(spec, floors), [])


def with_floors(spec: BuildingSpec, floors: dict[int, FloorSpec]) -> BuildingSpec:
    levels = [
        lv.model_copy(update={"floor": floors[lv.index]}) if lv.index in floors else lv
        for lv in spec.levels
    ]
    return spec.model_copy(update={"levels": levels})


def _level(spec: BuildingSpec, index: int) -> LevelSpec:
    match = next((level for level in spec.levels if level.index == index), None)
    if match is None:
        raise LevelNotFoundError(index)
    return match


def prepare_floor(floor: FloorSpec) -> tuple[FloorSpec, ValidationReport]:
    """Cleans a floor up, completes its rooms from its walls, checks it and fits its furniture."""
    cleaned, warnings = complete(normalize(floor))
    report = validate(cleaned)
    report.warnings[:0] = warnings
    if not report.errors:
        cleaned, fixture_warnings = fit_fixtures(cleaned)
        report.warnings += fixture_warnings
    return cleaned, report


def assemble(spec: BuildingSpec, warnings: list[str]) -> PlanResponse:
    geometry, build_warnings = build_building(spec)
    return PlanResponse(spec=spec, geometry=geometry, warnings=warnings + build_warnings)
