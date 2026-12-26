import base64
import io
from collections.abc import Mapping

import openai
from PIL import Image

from floorplan.errors import ModelError
from floorplan.imaging import to_png
from floorplan.photos.photo import PhotoQuality

SECONDS = 240
AREA = 1024 * 1024
STEP = 16
WIDEST = 3.0


class OpenAIPainter:
    """Makes a picture out of another one. A request is never repeated by itself, as each one is
    paid for."""

    def __init__(self, client: openai.OpenAI, model: str, qualities: Mapping[PhotoQuality, str]):
        self._client = client.with_options(max_retries=0, timeout=SECONDS)
        self._model = model
        self._qualities = qualities

    def paint(self, view: Image.Image, prompt: str, quality: PhotoQuality) -> bytes:
        """The picture as a JPEG, in the shape of the view."""
        width, height = canvas(view.width, view.height)
        source = io.BytesIO(to_png(view.resize((width, height), Image.Resampling.LANCZOS)))
        source.name = "view.png"
        try:
            answer = self._client.images.edit(
                model=self._model,
                image=source,
                prompt=prompt,
                size=f"{width}x{height}",
                quality=self._qualities[quality],
                output_format="jpeg",
            )
        except openai.APIError as exc:
            raise ModelError(f"The photo could not be made: {exc.message}") from exc
        if not answer.data or not answer.data[0].b64_json:
            raise ModelError("The photo could not be made: nothing came back.")
        return base64.b64decode(answer.data[0].b64_json)


def canvas(width: int, height: int) -> tuple[int, int]:
    """The nearest shape to a view's that the model can paint, at about a million pixels."""
    ratio = min(max(width / height, 1 / WIDEST), WIDEST)
    tall = (AREA / ratio) ** 0.5
    across, down = round(tall * ratio / STEP) * STEP, round(tall / STEP) * STEP
    return min(across, int(down * WIDEST)), min(down, int(across * WIDEST))
