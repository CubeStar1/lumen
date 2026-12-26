import base64
import io
from dataclasses import dataclass

from PIL import Image, ImageOps, UnidentifiedImageError

from floorplan.errors import InvalidImageError

MAX_ENLARGEMENT = 6.0


def load_image(data: bytes) -> Image.Image:
    try:
        image = Image.open(io.BytesIO(data))
        return ImageOps.exif_transpose(image).convert("RGB")
    except (UnidentifiedImageError, OSError) as exc:
        raise InvalidImageError("The uploaded file is not a readable image.") from exc


@dataclass(frozen=True)
class PreparedImage:
    """An image as sent to the model: a data URL and its pixel size."""

    url: str
    width: int
    height: int


def prepare(image: Image.Image, max_side: int) -> PreparedImage:
    resized = image.copy()
    resized.thumbnail((max_side, max_side))
    encoded = base64.b64encode(_encode(resized, max_side, "PNG")).decode("ascii")
    return PreparedImage(f"data:image/png;base64,{encoded}", resized.width, resized.height)


def enlarged(image: Image.Image, side: int) -> Image.Image:
    """A small drawing blown up so its longer side is `side`, for its fine print and thin lines to
    be made out. Larger ones are left alone."""
    factor = min(side / max(image.size), MAX_ENLARGEMENT)
    if factor <= 1:
        return image
    size = (round(image.width * factor), round(image.height * factor))
    return image.resize(size, Image.Resampling.LANCZOS)


def to_jpeg(image: Image.Image, max_side: int) -> bytes:
    return _encode(image, max_side, "JPEG")


def to_png(image: Image.Image) -> bytes:
    return _encode(image, max(image.size), "PNG")


def _encode(image: Image.Image, max_side: int, fmt: str) -> bytes:
    resized = image.copy()
    resized.thumbnail((max_side, max_side))
    buffer = io.BytesIO()
    options = {"optimize": True} if fmt == "PNG" else {"quality": 85}
    resized.save(buffer, format=fmt, **options)
    return buffer.getvalue()
