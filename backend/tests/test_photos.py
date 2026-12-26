import io
import threading
import time

import pytest
from factories import opening, plan, rect
from fastapi.testclient import TestClient
from PIL import Image

from floorplan.config import Settings, get_settings
from floorplan.errors import ModelError
from floorplan.llm.painter import canvas
from floorplan.main import app, get_store, get_studio
from floorplan.models import (
    FixtureSource,
    FixtureSpec,
    FixtureType,
    OpeningType,
    Point,
    RoomType,
)
from floorplan.photos.photo import PhotoLight, PhotoRequest, PhotoStyle, PhotoView
from floorplan.photos.prompt import KEEP, KEEP_FURNITURE, REDESIGN, STYLES, describe, title
from floorplan.photos.studio import Studio
from floorplan.service import from_spec, single_floor
from floorplan.store import PlanStore


class ScriptedPainter:
    def __init__(self):
        self.prompts = []
        self.qualities = []
        self.failure = None
        self.free = threading.Event()
        self.free.set()

    def paint(self, view, prompt, quality):
        self.prompts.append(prompt)
        self.qualities.append(quality)
        self.free.wait(5)
        if self.failure:
            raise self.failure
        buffer = io.BytesIO()
        Image.new("RGB", view.size, "red").save(buffer, "JPEG")
        return buffer.getvalue()


def home():
    living = rect("r1", 0, 0, 4, 3).model_copy(update={"type": RoomType.LIVING, "name": "LIVING"})
    bedroom = rect("r2", 4, 0, 7, 3).model_copy(update={"type": RoomType.BEDROOM, "name": "BED 1"})
    floor = plan([living, bedroom], [opening("o1", OpeningType.DOOR, ["r1", "r2"], 4, 1.5)])
    sofa = FixtureSpec(
        id="f1",
        type=FixtureType.SOFA,
        position=Point(x=2, y=0.6),
        width=1.8,
        depth=0.8,
        rotation=90,
        seats=None,
        source=FixtureSource.DRAWN,
    )
    return from_spec(single_floor(floor.model_copy(update={"fixtures": [sofa]})))


@pytest.fixture
def painter():
    return ScriptedPainter()


@pytest.fixture
def store(tmp_path):
    return PlanStore(tmp_path)


@pytest.fixture
def client(store, painter):
    studio = Studio(store, painter)
    app.dependency_overrides[get_settings] = lambda: Settings(openai_api_key="test")
    app.dependency_overrides[get_store] = lambda: store
    app.dependency_overrides[get_studio] = lambda: studio
    yield TestClient(app)
    painter.free.set()
    app.dependency_overrides.clear()


def view_file():
    buffer = io.BytesIO()
    Image.new("RGB", (90, 60), "blue").save(buffer, "JPEG")
    return {"image": ("view.jpg", buffer.getvalue(), "image/jpeg")}


def take(client, plan_id, **fields):
    data = {"view": "inside", "level": "0", "room": "r1", **fields}
    return client.post(f"/plans/{plan_id}/photos", files=view_file(), data=data)


def settled(client, plan_id, photo_id):
    for _ in range(200):
        photo = client.get(f"/plans/{plan_id}/photos/{photo_id}").json()
        if photo["state"] != "running":
            return photo
        time.sleep(0.01)
    raise AssertionError("The photo was never finished.")


def test_a_photo_is_made_and_kept_with_the_view_it_came_from(client, store, painter):
    plan_id = store.create(home()).id

    started = take(client, plan_id, style="japandi", light="evening")
    photo = settled(client, plan_id, started.json()["id"])

    assert started.status_code == 202
    assert (photo["state"], photo["title"], photo["style"]) == ("done", "Living", "japandi")
    assert [p["id"] for p in client.get(f"/plans/{plan_id}/photos").json()] == [photo["id"]]
    for part, colour in (("image", (254, 0, 0)), ("view", (0, 0, 254))):
        file = client.get(f"/plans/{plan_id}/photos/{photo['id']}/{part}")
        assert Image.open(io.BytesIO(file.content)).getpixel((5, 5)) == colour


def test_nothing_is_made_by_looking(client, store, painter):
    plan_id = store.create(home()).id

    client.get(f"/plans/{plan_id}")
    client.get(f"/plans/{plan_id}/photos")

    assert painter.prompts == []


def test_only_one_photo_of_a_plan_is_made_at_a_time(client, store, painter):
    plan_id = store.create(home()).id
    painter.free.clear()

    first = take(client, plan_id).json()
    second = take(client, plan_id)
    listed = client.get(f"/plans/{plan_id}/photos").json()
    painter.free.set()
    settled(client, plan_id, first["id"])

    assert second.status_code == 409
    assert [p["state"] for p in listed] == ["running"]
    assert len(painter.prompts) == 1


def test_a_failed_photo_says_why_and_is_not_tried_again(client, store, painter):
    plan_id = store.create(home()).id
    painter.failure = ModelError("Out of credit.")

    photo = settled(client, plan_id, take(client, plan_id).json()["id"])

    assert (photo["state"], photo["error"]) == ("failed", "Out of credit.")
    assert client.get(f"/plans/{plan_id}/photos").json() == []
    assert len(painter.prompts) == 1
    assert take(client, plan_id).status_code == 202


def test_photos_are_marked_once_the_plan_has_changed(client, store):
    plan_id = store.create(home()).id
    photo_id = take(client, plan_id).json()["id"]

    before = settled(client, plan_id, photo_id)
    store.replace_plan(plan_id, home(), "Changed")
    after = client.get(f"/plans/{plan_id}/photos").json()[0]
    store.undo(plan_id)
    undone = client.get(f"/plans/{plan_id}/photos").json()[0]

    assert (before["is_current"], after["is_current"], undone["is_current"]) == (True, False, True)


def test_a_photo_can_be_deleted(client, store):
    plan_id = store.create(home()).id
    photo_id = settled(client, plan_id, take(client, plan_id).json()["id"])["id"]

    assert client.delete(f"/plans/{plan_id}/photos/{photo_id}").status_code == 204
    assert client.get(f"/plans/{plan_id}/photos").json() == []
    assert client.get(f"/plans/{plan_id}/photos/{photo_id}/image").status_code == 404


def test_the_prompt_names_what_is_in_the_room():
    geometry = home().geometry
    inside = PhotoRequest(view=PhotoView.INSIDE, level=0, room="r1", style=PhotoStyle.KERALA)

    said = describe(geometry, inside)

    assert "standing in the living room" in said and "1 x sofa" in said
    assert STYLES[PhotoStyle.KERALA] in said
    assert "unfurnished" in describe(geometry, inside.model_copy(update={"room": "r2"}))


def test_only_the_modern_style_changes_the_furniture():
    geometry = home().geometry
    plain = PhotoRequest(view=PhotoView.INSIDE, level=0, room="r2")
    modern = plain.model_copy(update={"style": PhotoStyle.MODERN})

    assert KEEP_FURNITURE in describe(geometry, plain)
    assert "leave it empty" in describe(geometry, plain)
    assert REDESIGN in describe(geometry, modern) and KEEP in describe(geometry, modern)
    assert "furnish it to suit" in describe(geometry, modern)


def test_wishes_and_quality_reach_the_painter(client, store, painter):
    plan_id = store.create(home()).id

    started = take(client, plan_id, wishes="  green velvet sofa ", quality="best").json()
    photo = settled(client, plan_id, started["id"])
    too_long = take(client, plan_id, wishes="x" * 501)

    assert '"green velvet sofa"' in painter.prompts[0]
    assert painter.qualities == ["best"]
    assert (photo["wishes"], photo["quality"]) == ("green velvet sofa", "best")
    assert too_long.status_code == 422


def test_the_prompt_for_a_view_from_above_depends_on_the_roof():
    geometry = home().geometry
    above = PhotoRequest(view=PhotoView.ABOVE, light=PhotoLight.EVENING)

    assert "1 x living room, 1 x bedroom" in describe(geometry, above)
    assert "roof on" in describe(geometry, above.model_copy(update={"roofed": True}))
    assert title(geometry, above) == "Whole home"
    assert title(geometry, PhotoRequest(view=PhotoView.INSIDE, level=0)) == "Outside"


@pytest.mark.parametrize("size", [(803, 820), (390, 422), (1536, 1024), (4000, 500), (300, 3000)])
def test_pictures_are_painted_in_the_shape_of_the_view(size):
    width, height = canvas(*size)

    assert width % 16 == height % 16 == 0
    assert 655_360 <= width * height <= 8_294_400
    assert max(width, height) / min(width, height) <= 3
    if max(size) / min(size) < 3:
        assert width / height == pytest.approx(size[0] / size[1], rel=0.02)
