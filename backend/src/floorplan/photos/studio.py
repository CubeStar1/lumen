"""Makes photos in the background, one at a time per plan. Every photo costs money, so none is made
unless it is asked for, and a failed one is not tried again."""

import logging
import threading
from concurrent.futures import ThreadPoolExecutor
from typing import Protocol

from PIL import Image

from floorplan.errors import FloorPlanError, PhotoBusyError, PhotoNotFoundError
from floorplan.imaging import to_jpeg
from floorplan.photos.photo import Photo, PhotoQuality, PhotoRequest, PhotoState
from floorplan.photos.prompt import describe, title
from floorplan.store import PlanStore

logger = logging.getLogger(__name__)

WORKERS = 2
VIEW_SIDE = 1600
UNEXPECTED = "Something went wrong on the server."


class Painter(Protocol):
    def paint(self, view: Image.Image, prompt: str, quality: PhotoQuality) -> bytes: ...


class Studio:
    def __init__(self, store: PlanStore, painter: Painter):
        self._store = store
        self._painter = painter
        self._latest: dict[str, Photo] = {}
        """The photo each plan is waiting for, or the last one if it failed."""
        self._lock = threading.Lock()
        self._pool = ThreadPoolExecutor(max_workers=WORKERS)

    def photos(self, plan_id: str) -> list[Photo]:
        """The plan's photos, the latest first, with one in the making among them."""
        version = self._store.get(plan_id).version
        with self._lock:
            latest = self._latest.get(plan_id)
            kept = self._store.album(plan_id).photos()
        if latest is not None and latest.state == PhotoState.RUNNING:
            kept.insert(0, latest)
        return [_against(photo, version) for photo in kept]

    def photo(self, plan_id: str, photo_id: str) -> Photo:
        """One photo as far as it has got. One that failed can still be asked about."""
        latest = self._latest.get(plan_id)
        photos = self.photos(plan_id) + ([latest] if latest is not None else [])
        found = next((photo for photo in photos if photo.id == photo_id), None)
        if found is None:
            raise PhotoNotFoundError(photo_id)
        return found

    def take(self, plan_id: str, request: PhotoRequest, view: Image.Image) -> Photo:
        """Starts making a photo of a view of the plan's model."""
        record = self._store.get(plan_id)
        geometry = record.plan.geometry
        photo = Photo(
            title=title(geometry, request),
            view=request.view,
            style=request.style,
            light=request.light,
            quality=request.quality,
            wishes=request.wishes,
            version=record.version,
        )
        with self._lock:
            latest = self._latest.get(plan_id)
            if latest is not None and latest.state == PhotoState.RUNNING:
                raise PhotoBusyError()
            self._latest[plan_id] = photo
        self._pool.submit(self._make, plan_id, photo, view, describe(geometry, request))
        return photo

    def _make(self, plan_id: str, photo: Photo, view: Image.Image, prompt: str) -> None:
        try:
            picture = self._painter.paint(view, prompt, photo.quality)
            done = photo.model_copy(update={"state": PhotoState.DONE})
            with self._lock:
                self._store.album(plan_id).add(done, picture, to_jpeg(view, VIEW_SIDE))
                del self._latest[plan_id]
        except FloorPlanError as exc:
            self._fail(plan_id, photo, str(exc))
        except Exception:
            logger.exception("No photo could be made of plan %s", plan_id)
            self._fail(plan_id, photo, UNEXPECTED)

    def _fail(self, plan_id: str, photo: Photo, reason: str) -> None:
        with self._lock:
            self._latest[plan_id] = photo.model_copy(
                update={"state": PhotoState.FAILED, "error": reason}
            )


def _against(photo: Photo, version: int) -> Photo:
    return photo.model_copy(update={"is_current": photo.version == version})
