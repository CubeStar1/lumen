"""Scores a whole building against its hand-traced reference: each floor as in the single-floor
eval, how well the floors sit over each other, and whether the stairs climb all the way.

    uv run eval-building house_two_floors data/<id>

The building is one that was saved with the model's answers, which are rebuilt with the current
pipeline, or any plan response JSON, which is scored as it is. No model calls are made.
"""

import argparse
import json
import math
from dataclasses import replace
from pathlib import Path

from pydantic import BaseModel
from shapely.geometry import Polygon

from floorplan.building import BuildingAnswers, rebuild
from floorplan.evaluation.metrics import Score, score
from floorplan.evaluation.reference import Reference
from floorplan.evaluation.report import markdown, overlay
from floorplan.evaluation.snapshot import (
    Snapshot,
    SnapshotRoom,
    from_geometry,
    from_reference,
    room_category,
)
from floorplan.geometry.frame import building_frame, to_world
from floorplan.geometry.vec import Vec, vec
from floorplan.models import PlanResponse, Point
from floorplan.store import ANSWERS, RECORD

REACHES_FLOOR = 0.03


class ReferenceLevel(Reference):
    offset: Point
    """Added to the level's points to put it over the lowest one, in drawing units."""


class BuildingReference(BaseModel):
    metres_per_unit: float
    floor_to_floor: float
    levels: list[ReferenceLevel]
    notes: str = ""


class BuildingScore(BaseModel):
    levels: list[Score]
    stacking_error: float
    """How far, at worst, a floor lies from its place over the lowest one, in metres."""
    height_error: float
    stairs_complete: str


def load_building(path: Path) -> BuildingReference:
    data = json.loads(path.read_text(encoding="utf-8"))
    for level in data["levels"]:
        level["metres_per_unit"] = data["metres_per_unit"]
    return BuildingReference.model_validate(data)


def score_building(response: PlanResponse, reference: BuildingReference) -> BuildingScore:
    truths = [_truth(level) for level in reference.levels]
    scores = [score(s, t) for s, t in zip(snapshots(response), truths, strict=False)]
    levels = response.geometry.levels
    rises = [b.elevation - a.elevation for a, b in zip(levels, levels[1:], strict=False)]
    climbed = [
        any(s.steps and s.steps[-1].top >= rise - REACHES_FLOOR for s in level.stairs)
        for level, rise in zip(levels, rises, strict=False)
    ]
    return BuildingScore(
        levels=scores,
        stacking_error=round(
            max(math.dist(s.offset, scores[0].offset) for s in scores) if scores else 0.0, 3
        ),
        height_error=round(max((abs(r - reference.floor_to_floor) for r in rises), default=0.0), 3),
        stairs_complete=f"{sum(climbed)}/{len(reference.levels) - 1}",
    )


def snapshots(response: PlanResponse) -> list[Snapshot]:
    """Each level, with whole rooms: the geometry's have the stair openings cut out."""
    frame = building_frame(response.spec)
    result = []
    for level, geometry in zip(response.spec.levels, response.geometry.levels, strict=True):
        rooms = to_world(level.floor, frame, level.offset).rooms
        whole = [
            SnapshotRoom(room_category(r.type), Polygon([vec(p) for p in r.polygon])) for r in rooms
        ]
        result.append(replace(from_geometry(geometry), rooms=whole))
    return result


def _truth(level: ReferenceLevel) -> Snapshot:
    shift: Vec = (
        level.offset.x * level.metres_per_unit,
        -level.offset.y * level.metres_per_unit,
    )
    return from_reference(level).translated(shift)


def _load(path: Path) -> PlanResponse:
    if path.is_dir() and (path / ANSWERS).exists():
        return rebuild(BuildingAnswers.model_validate_json((path / ANSWERS).read_text("utf-8")))
    data = json.loads((path / RECORD if path.is_dir() else path).read_text(encoding="utf-8"))
    return PlanResponse.model_validate(data.get("plan", data))


def main() -> None:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("case", help="folder name in eval/buildings")
    parser.add_argument("plan", type=Path, help="a saved plan's folder, or a plan response JSON")
    parser.add_argument("--root", type=Path, default=Path("eval/buildings"))
    parser.add_argument("--overlays", type=Path, help="folder to draw each floor's comparison in")
    args = parser.parse_args()

    reference = load_building(args.root / args.case / "reference.json")
    response = _load(args.plan)
    result = score_building(response, reference)
    names = [level.floor.name for level in response.spec.levels]
    title = f"{args.case} - {args.plan}"
    print(markdown(title, dict(zip(names, result.levels, strict=False)), {}))
    print(f"Stairs that reach the next floor: {result.stairs_complete}")
    print(f"Worst floor placement: {result.stacking_error:.2f} m off")
    print(f"Floor-to-floor height: {result.height_error:.2f} m off")
    if args.overlays:
        args.overlays.mkdir(parents=True, exist_ok=True)
        drawn = zip(names, snapshots(response), reference.levels, result.levels, strict=False)
        for name, snapshot, level, found in drawn:
            overlay(snapshot, _truth(level), found.offset, args.overlays / f"{name}.png")


if __name__ == "__main__":
    main()
