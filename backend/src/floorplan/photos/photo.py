from datetime import UTC, datetime
from enum import StrEnum

from pydantic import BaseModel, Field

from floorplan.assistant.chat import new_id


class PhotoView(StrEnum):
    ABOVE = "above"
    """The model seen from outside, as it stands on the plan's page."""
    INSIDE = "inside"
    """What someone standing in the home sees."""


class PhotoStyle(StrEnum):
    AS_DESIGNED = "as_designed"
    MODERN = "modern"
    """Unlike the others it also changes the furniture and adds decor."""
    SCANDINAVIAN = "scandinavian"
    JAPANDI = "japandi"
    KERALA = "kerala"


class PhotoLight(StrEnum):
    DAY = "day"
    EVENING = "evening"


class PhotoQuality(StrEnum):
    STANDARD = "standard"
    BEST = "best"
    """Finer detail, at a higher price."""


class PhotoState(StrEnum):
    RUNNING = "running"
    DONE = "done"
    FAILED = "failed"


class PhotoRequest(BaseModel):
    view: PhotoView
    style: PhotoStyle = PhotoStyle.AS_DESIGNED
    light: PhotoLight = PhotoLight.DAY
    quality: PhotoQuality = PhotoQuality.STANDARD
    wishes: str | None = None
    """What the user asks for in their own words."""
    level: int | None = None
    """The level the viewer stands on, or the only one on show. None for the whole building."""
    room: str | None = None
    roofed: bool = False


class Photo(BaseModel):
    id: str = Field(default_factory=new_id)
    created_at: datetime = Field(default_factory=lambda: datetime.now(UTC))
    title: str
    view: PhotoView
    style: PhotoStyle
    light: PhotoLight
    quality: PhotoQuality = PhotoQuality.STANDARD
    wishes: str | None = None
    version: int
    """The version of the plan it shows."""
    is_current: bool = True
    """Whether the plan is still at that version."""
    state: PhotoState = PhotoState.RUNNING
    error: str | None = None
