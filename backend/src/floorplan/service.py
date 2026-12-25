from collections.abc import Callable
from concurrent.futures import ThreadPoolExecutor
from dataclasses import dataclass
from typing import Protocol

from pydantic import BaseModel

from floorplan.errors import LevelNotFoundError, ModelError, PlanRejectedError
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
from floorplan.models import BuildingKind, BuildingSpec, FloorSpec, LevelSpec, PlanResponse
from floorplan.sheet import SheetReading


class PlanModel(Protocol):
    def extract(
        self, image: PreparedImage, feedback: Feedback | None = None, hint: str | None = None
    ) -> FloorExtraction: ...

    def extract_fixtures(self, image: PreparedImage) -> FixtureExtraction: ...

    def furnish(self, rooms: list[RoomBrief]) -> FurnishPlan: ...

    def read_sheet(self, image: PreparedImage) -> SheetReading: ...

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

    def read_floor(self, image: PreparedImage, hint: str | None = None) -> "FloorRead":
        """Reads the walls and the furniture side by side. A plan whose furniture can't be read is
        still a plan, so that only costs a warning."""
        with ThreadPoolExecutor(max_workers=1) as pool:
            pending = pool.submit(self._read_furniture, image)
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
        return assemble(_with_floors(spec, {level: floor}), report.warnings)

    def furnish(
        self, spec: BuildingSpec, level: int | None = None, replace_suggested: bool = False
    ) -> PlanResponse:
        """Fills the empty rooms of one level, or of every level."""
        chosen = spec.levels if level is None else [_level(spec, level)]
        with ThreadPoolExecutor(max_workers=max(len(chosen), 1)) as pool:
            results = pool.map(lambda lv: self._furnish_floor(lv.floor, replace_suggested), chosen)
            furnished = dict(zip([lv.index for lv in chosen], results, strict=True))
        return assemble(
            _with_floors(spec, {index: floor for index, (floor, _) in furnished.items()}),
            [w for _, warnings in furnished.values() for w in warnings],
        )

    def _furnish_floor(
        self, floor: FloorSpec, replace_suggested: bool
    ) -> tuple[FloorSpec, list[str]]:
        if replace_suggested:
            floor = without_suggestions(floor)
        shells = empty_rooms(floor)
        if not shells:
            return floor, []
        return furnish(floor, shells, self._model.furnish(describe(shells)))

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
class FloorRead:
    """A floor as read: the checked plan, its warnings and the model's answer it came from."""

    floor: FloorSpec
    warnings: list[str]
    answer: FloorExtraction
    furniture: FixtureExtraction | None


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
    return assemble(_with_floors(spec, floors), [])


def _with_floors(spec: BuildingSpec, floors: dict[int, FloorSpec]) -> BuildingSpec:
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
