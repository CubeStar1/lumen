import json
import re
import shutil
import threading
from collections.abc import Collection, Sequence
from datetime import UTC, datetime
from itertools import count
from pathlib import Path

from floorplan.assistant.chat import Chat, Message, new_id
from floorplan.errors import (
    ChatNotFoundError,
    NothingToUndoError,
    PlanChangedError,
    PlanNotFoundError,
)
from floorplan.legacy import upgrade_record
from floorplan.models import (
    BuildingKind,
    Orientation,
    PlanRecord,
    PlanResponse,
    PlanSummary,
    RoomType,
)
from floorplan.photos.album import Album
from floorplan.versions import PlanVersions, VersionLog, write_json

RECORD = "record.json"
CHATS = "chats"
ONLY_CHAT = "chat.json"
VERSIONS = "versions"
PHOTOS = "photos"
IMAGE = "image.jpg"
THUMBNAIL = "thumbnail.jpg"
ANSWERS = "answers.json"

_ID_PATTERN = re.compile(r"^[0-9a-f]{12}$")


class PlanStore:
    """Keeps each saved plan in its own folder: the record JSON plus the uploaded image."""

    def __init__(self, root: Path):
        self._root = root
        self._lock = threading.Lock()

    def create(
        self,
        plan: PlanResponse,
        image: bytes | None = None,
        thumbnail: bytes | None = None,
        answers: str | None = None,
        level_images: Sequence[bytes] = (),
        name: str | None = None,
    ) -> PlanRecord:
        """Saves a new plan. `answers` is the model's raw reading, kept so the plan can be
        rebuilt later without asking the model again. `level_images` holds the photo each level
        was read from, when they were photographed one by one."""
        now = datetime.now(UTC)
        plan_id = new_id()
        with self._lock:
            name = distinct_name(name or default_name(plan), {s.name for s in self.summaries()})
            record = _record(plan_id, name, now, now, image is not None, bool(level_images), plan)
            folder = self._root / plan_id
            folder.mkdir(parents=True)
            if image is not None:
                (folder / IMAGE).write_bytes(image)
            if thumbnail is not None:
                (folder / THUMBNAIL).write_bytes(thumbnail)
            for level, level_image in enumerate(level_images):
                (folder / _level_image(level)).write_bytes(level_image)
            if answers is not None:
                (folder / ANSWERS).write_text(answers, "utf-8")
            write_json(folder / RECORD, record)
        return record

    def summaries(self) -> list[PlanSummary]:
        if not self._root.exists():
            return []
        records = [
            self._read(folder.name) for folder in self._root.iterdir() if (folder / RECORD).exists()
        ]
        summaries = [PlanSummary.model_validate(r.model_dump(exclude={"plan"})) for r in records]
        return sorted(summaries, key=lambda s: s.updated_at, reverse=True)

    def get(self, plan_id: str) -> PlanRecord:
        return self._read(plan_id)

    def replace_plan(
        self, plan_id: str, plan: PlanResponse, label: str, base: int | None = None
    ) -> PlanRecord:
        """Saves a changed plan as a new version. With `base`, only if that is still the current
        version."""
        with self._lock:
            current = self._read(plan_id)
            versions = self._versions(plan_id)
            log = versions.log(current)
            if base is not None and base != log.current:
                raise PlanChangedError()
            log = versions.add(current, plan, label)
            return self._show(current, plan, log)

    def undo(self, plan_id: str) -> PlanRecord:
        """Goes back to the version the current one was made from."""
        with self._lock:
            current = self._read(plan_id)
            parent = self._versions(plan_id).log(current).parent
            if parent is None:
                raise NothingToUndoError()
            return self._go_to(current, parent)

    def restore(self, plan_id: str, version: int) -> PlanRecord:
        with self._lock:
            return self._go_to(self._read(plan_id), version)

    def versions(self, plan_id: str) -> VersionLog:
        return self._versions(plan_id).log(self._read(plan_id))

    def version(self, plan_id: str, version: int) -> PlanResponse:
        return self._versions(plan_id).plan(self._read(plan_id), version)

    def chats(self, plan_id: str) -> list[Chat]:
        """The plan's conversations, the latest first."""
        with self._lock:
            chats = [_load_chat(path) for path in self._chats(plan_id).glob("*.json")]
        return sorted(chats, key=lambda chat: chat.updated_at, reverse=True)

    def chat(self, plan_id: str, chat_id: str) -> Chat:
        with self._lock:
            path = self._chats(plan_id) / f"{chat_id}.json"
            if not path.exists():
                raise ChatNotFoundError(chat_id)
            return _load_chat(path)

    def add_message(self, plan_id: str, chat_id: str, message: Message) -> None:
        """Adds to a conversation, which starts with its first message."""
        with self._lock:
            path = self._chats(plan_id) / f"{chat_id}.json"
            chat = _load_chat(path) if path.exists() else Chat(id=chat_id)
            chat.messages.append(message)
            path.parent.mkdir(exist_ok=True)
            write_json(path, chat)

    def delete_chat(self, plan_id: str, chat_id: str) -> None:
        with self._lock:
            (self._chats(plan_id) / f"{chat_id}.json").unlink(missing_ok=True)

    def _chats(self, plan_id: str) -> Path:
        """The folder of a plan's conversations. A plan used to have only one, in a file of its
        own, which becomes the first of them."""
        plan = self._folder(plan_id)
        folder = plan / CHATS
        if (plan / ONLY_CHAT).exists():
            folder.mkdir(exist_ok=True)
            (plan / ONLY_CHAT).replace(folder / f"{new_id()}.json")
        return folder

    def _go_to(self, current: PlanRecord, version: int) -> PlanRecord:
        versions = self._versions(current.id)
        plan = versions.plan(current, version)
        return self._show(current, plan, versions.go_to(current, version))

    def _show(self, current: PlanRecord, plan: PlanResponse, log: VersionLog) -> PlanRecord:
        record = _with_plan(current, plan).model_copy(
            update={
                "version": log.current,
                "can_undo": log.parent is not None,
                "orientation": current.orientation,
                "city": current.city,
            }
        )
        write_json(self._folder(current.id) / RECORD, record)
        return record

    def _versions(self, plan_id: str) -> PlanVersions:
        return PlanVersions(self._folder(plan_id) / VERSIONS)

    def album(self, plan_id: str) -> Album:
        return Album(self._folder(plan_id) / PHOTOS)

    def rename(self, plan_id: str, name: str) -> PlanRecord:
        """Changes the name only: the plan itself is no newer, so it keeps its place in the list."""
        return self._update(plan_id, lambda r: r.model_copy(update={"name": name.strip()}))

    def orient(self, plan_id: str, orientation: Orientation) -> PlanRecord:
        """Notes how the home lies on the compass, which holds for every version of the plan."""
        return self._update(plan_id, lambda r: r.model_copy(update={"orientation": orientation}))

    def settle(self, plan_id: str, city: str) -> PlanRecord:
        """Notes the city the home stands in, which holds for every version of the plan."""
        return self._update(plan_id, lambda r: r.model_copy(update={"city": city}))

    def delete(self, plan_id: str) -> None:
        with self._lock:
            shutil.rmtree(self._folder(plan_id))

    def image_path(self, plan_id: str, level: int | None = None) -> Path:
        """The upload a plan was read from: the level's own photo if it has one, otherwise the
        image that shows the whole plan."""
        if level is not None:
            path = self._folder(plan_id) / _level_image(level)
            if path.exists():
                return path
        return self._file(plan_id, IMAGE)

    def thumbnail_path(self, plan_id: str) -> Path:
        return self._file(plan_id, THUMBNAIL)

    def _file(self, plan_id: str, name: str) -> Path:
        path = self._folder(plan_id) / name
        if not path.exists():
            raise PlanNotFoundError(plan_id)
        return path

    def _update(self, plan_id: str, change) -> PlanRecord:
        with self._lock:
            record = change(self._read(plan_id))
            write_json(self._folder(plan_id) / RECORD, record)
        return record

    def _read(self, plan_id: str) -> PlanRecord:
        return _load(self._folder(plan_id) / RECORD)

    def _folder(self, plan_id: str) -> Path:
        folder = self._root / plan_id
        if not _ID_PATTERN.match(plan_id) or not (folder / RECORD).exists():
            raise PlanNotFoundError(plan_id)
        return folder


def _level_image(level: int) -> str:
    return f"level_{level}.jpg"


def default_name(plan: PlanResponse) -> str:
    if plan.spec.kind == BuildingKind.BUILDING:
        floors = sum(not level.roof for level in plan.spec.levels)
        terrace = " with terrace" if floors < len(plan.spec.levels) else ""
        return f"{floors}-floor building{terrace}"
    rooms = [room for room in plan.geometry.rooms if not room.outdoor]
    bedrooms = sum(1 for room in rooms if room.type == RoomType.BEDROOM)
    return f"{bedrooms}-bedroom plan" if bedrooms else f"{len(rooms)}-room plan"


def distinct_name(name: str, taken: Collection[str]) -> str:
    """The name, numbered if another plan already has it: "2-bedroom plan 2"."""
    if name not in taken:
        return name
    return next(numbered for n in count(2) if (numbered := f"{name} {n}") not in taken)


def _record(
    plan_id: str,
    name: str,
    created: datetime,
    updated: datetime,
    has_image: bool,
    has_level_images: bool,
    plan: PlanResponse,
) -> PlanRecord:
    bounds = plan.geometry.bounds
    indoor = [room for room in plan.geometry.rooms if not room.outdoor]
    return PlanRecord(
        id=plan_id,
        name=name,
        created_at=created,
        updated_at=updated,
        has_image=has_image,
        has_level_images=has_level_images,
        kind=plan.spec.kind,
        level_count=len(plan.spec.levels),
        room_count=len(indoor),
        area=round(sum(room.area for room in indoor), 1),
        width=round(bounds.max.x - bounds.min.x, 2),
        depth=round(bounds.max.y - bounds.min.y, 2),
        plan=plan,
    )


def _with_plan(record: PlanRecord, plan: PlanResponse) -> PlanRecord:
    return _record(
        record.id,
        record.name,
        record.created_at,
        _now(),
        record.has_image,
        record.has_level_images,
        plan,
    )


def _load_chat(path: Path) -> Chat:
    return Chat.model_validate({**json.loads(path.read_text("utf-8")), "id": path.stem})


def _load(path: Path) -> PlanRecord:
    return PlanRecord.model_validate(upgrade_record(json.loads(path.read_text("utf-8"))))


def _now() -> datetime:
    return datetime.now(UTC)
