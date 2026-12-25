"""Every version of a plan. A change is saved as a new version made from the one being shown, so
going back never loses anything: the versions form a tree, and `current` points into it."""

import json
from datetime import UTC, datetime
from pathlib import Path

from pydantic import BaseModel

from floorplan.changes import RoomChanges, compare
from floorplan.errors import VersionNotFoundError
from floorplan.legacy import upgrade_plan
from floorplan.models import PlanRecord, PlanResponse

LOG = "log.json"
ORIGINAL = "Original"


class PlanVersion(BaseModel):
    id: int
    parent: int | None = None
    created_at: datetime
    label: str
    changes: list[RoomChanges] = []


class VersionLog(BaseModel):
    current: int
    versions: list[PlanVersion]

    @property
    def parent(self) -> int | None:
        return self.find(self.current).parent

    def find(self, version: int) -> PlanVersion:
        match = next((v for v in self.versions if v.id == version), None)
        if match is None:
            raise VersionNotFoundError(version)
        return match

    def includes(self, version: int) -> bool:
        """Whether the current plan was built on this version."""
        step: int | None = self.current
        while step is not None:
            if step == version:
                return True
            step = self.find(step).parent
        return False


class PlanVersions:
    """One plan's versions, in their own folder. Nothing is written until the first change."""

    def __init__(self, folder: Path):
        self._folder = folder

    def log(self, record: PlanRecord) -> VersionLog:
        path = self._folder / LOG
        if path.exists():
            return VersionLog.model_validate_json(path.read_text("utf-8"))
        original = PlanVersion(id=1, created_at=record.created_at, label=ORIGINAL)
        return VersionLog(current=1, versions=[original])

    def plan(self, record: PlanRecord, version: int) -> PlanResponse:
        log = self.log(record)
        log.find(version)
        if version == log.current:
            return record.plan
        return PlanResponse.model_validate(
            upgrade_plan(json.loads(self._file(version).read_text("utf-8")))
        )

    def add(self, record: PlanRecord, plan: PlanResponse, label: str) -> VersionLog:
        log = self.log(record)
        self._folder.mkdir(exist_ok=True)
        if not self._file(log.current).exists():
            write_json(self._file(log.current), record.plan)
        version = PlanVersion(
            id=max(v.id for v in log.versions) + 1,
            parent=log.current,
            created_at=datetime.now(UTC),
            label=label,
            changes=compare(record.plan, plan),
        )
        write_json(self._file(version.id), plan)
        return self._save(VersionLog(current=version.id, versions=[*log.versions, version]))

    def go_to(self, record: PlanRecord, version: int) -> VersionLog:
        log = self.log(record)
        log.find(version)
        return self._save(log.model_copy(update={"current": version}))

    def _save(self, log: VersionLog) -> VersionLog:
        self._folder.mkdir(exist_ok=True)
        write_json(self._folder / LOG, log)
        return log

    def _file(self, version: int) -> Path:
        return self._folder / f"{version}.json"


def write_json(path: Path, content: BaseModel) -> None:
    temporary = path.with_suffix(".tmp")
    temporary.write_text(content.model_dump_json(), "utf-8")
    temporary.replace(path)
