from pathlib import Path

from floorplan.errors import PhotoNotFoundError
from floorplan.photos.photo import Photo
from floorplan.versions import write_json


class Album:
    """One plan's photos, in their own folder: each with the view of the model it was made from."""

    def __init__(self, folder: Path):
        self._folder = folder

    def photos(self) -> list[Photo]:
        """The latest first."""
        photos = [
            Photo.model_validate_json(path.read_text("utf-8"))
            for path in self._folder.glob("*.json")
        ]
        return sorted(photos, key=lambda photo: photo.created_at, reverse=True)

    def add(self, photo: Photo, picture: bytes, view: bytes) -> None:
        self._folder.mkdir(exist_ok=True)
        self._picture(photo.id).write_bytes(picture)
        self._view(photo.id).write_bytes(view)
        write_json(self._record(photo.id), photo)

    def picture_path(self, photo_id: str) -> Path:
        return self._existing(photo_id, self._picture(photo_id))

    def view_path(self, photo_id: str) -> Path:
        return self._existing(photo_id, self._view(photo_id))

    def delete(self, photo_id: str) -> None:
        for path in (self._record(photo_id), self._picture(photo_id), self._view(photo_id)):
            path.unlink(missing_ok=True)

    def _existing(self, photo_id: str, path: Path) -> Path:
        if not path.exists():
            raise PhotoNotFoundError(photo_id)
        return path

    def _record(self, photo_id: str) -> Path:
        return self._folder / f"{photo_id}.json"

    def _picture(self, photo_id: str) -> Path:
        return self._folder / f"{photo_id}.jpg"

    def _view(self, photo_id: str) -> Path:
        return self._folder / f"{photo_id}.view.jpg"
