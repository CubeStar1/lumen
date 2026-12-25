import io
import time

import pytest
from factories import two_room_drawing
from fastapi.testclient import TestClient
from PIL import Image
from test_assistant import ScriptedChat, rename, says
from test_service import ScriptedModel

from floorplan.assistant.agent import Assistant
from floorplan.assistant.conversation import Conversations
from floorplan.config import Settings, get_settings
from floorplan.furniture.furnish import FurnishPlan
from floorplan.main import app, get_conversations, get_service, get_store
from floorplan.service import PlanService, from_spec, single_floor
from floorplan.store import PlanStore


@pytest.fixture
def client(two_rooms, tmp_path):
    app.dependency_overrides[get_settings] = lambda: Settings(openai_api_key="test")
    app.dependency_overrides[get_service] = lambda: PlanService(ScriptedModel(two_room_drawing()))
    store = PlanStore(tmp_path)
    app.dependency_overrides[get_store] = lambda: store
    yield TestClient(app)
    app.dependency_overrides.clear()


def png_bytes() -> bytes:
    buffer = io.BytesIO()
    Image.new("RGB", (64, 48), "white").save(buffer, format="PNG")
    return buffer.getvalue()


def upload(client) -> dict:
    response = client.post("/plans/parse", files={"image": ("plan.png", png_bytes(), "image/png")})
    assert response.status_code == 200
    return response.json()


def finished(client, job: dict) -> dict:
    for _ in range(200):
        job = client.get(f"/jobs/{job['id']}").json()
        if job["state"] != "running":
            break
        time.sleep(0.01)
    return job


def test_health(client):
    assert client.get("/health").json()["status"] == "ok"


def test_parse_saves_and_returns_the_plan(client):
    record = upload(client)

    assert {"spec", "geometry", "warnings"} <= record["plan"].keys()
    assert len(record["plan"]["geometry"]["levels"][0]["walls"]) == 5
    assert record["kind"] == "floor"
    assert record["level_count"] == 1
    assert record["name"] == "2-room plan"
    assert record["room_count"] == 2
    assert record["has_image"]


def test_parse_rejects_non_images(client):
    response = client.post("/plans/parse", files={"image": ("plan.txt", b"hello", "text/plain")})

    assert response.status_code == 422


def test_saved_plans_are_listed_newest_first(client):
    first = upload(client)
    second = upload(client)

    listed = client.get("/plans").json()

    assert [p["id"] for p in listed] == [second["id"], first["id"]]
    assert "plan" not in listed[0]


def test_saved_plan_can_be_fetched_renamed_and_deleted(client):
    plan_id = upload(client)["id"]

    assert client.get(f"/plans/{plan_id}").json()["id"] == plan_id
    assert client.patch(f"/plans/{plan_id}", json={"name": " Flat "}).json()["name"] == "Flat"
    assert client.delete(f"/plans/{plan_id}").status_code == 204
    assert client.get(f"/plans/{plan_id}").status_code == 404


def test_plans_that_would_share_a_name_are_numbered(client):
    names = [upload(client)["name"] for _ in range(3)]

    assert names == [names[0], f"{names[0]} 2", f"{names[0]} 3"]


def test_renaming_keeps_a_plans_place_in_the_list(client):
    first = upload(client)
    second = upload(client)

    renamed = client.patch(f"/plans/{first['id']}", json={"name": "Flat"}).json()

    assert renamed["updated_at"] == first["updated_at"]
    assert [p["id"] for p in client.get("/plans").json()] == [second["id"], first["id"]]


def test_thumbnail_is_served(client):
    plan_id = upload(client)["id"]

    response = client.get(f"/plans/{plan_id}/thumbnail")

    assert response.status_code == 200
    assert response.headers["content-type"] == "image/jpeg"


def test_the_uploaded_image_is_served_for_any_level(client):
    record = upload(client)

    assert not record["has_level_images"]
    for query in ("", "?level=0", "?level=5"):
        response = client.get(f"/plans/{record['id']}/image{query}")
        assert response.status_code == 200
        assert Image.open(io.BytesIO(response.content)).size == (64, 48)


def test_each_level_keeps_the_photo_it_was_read_from(client, two_rooms, tmp_path):
    store = PlanStore(tmp_path)
    plan = from_spec(single_floor(two_rooms))
    saved = store.create(plan, image=b"whole", level_images=[b"ground", b"first"])

    assert store.replace_plan(saved.id, plan, "Changed").has_level_images
    images = [store.image_path(saved.id, level).read_bytes() for level in (0, 1, 2, None)]
    assert images == [b"ground", b"first", b"whole", b"whole"]


def test_a_photo_job_saves_every_photo(client):
    images = [("images", (f"{i}.png", png_bytes(), "image/png")) for i in range(2)]
    job = finished(client, client.post("/jobs", data={"kind": "photos"}, files=images).json())

    assert job["state"] == "done", job
    assert client.get(f"/plans/{job['plan_id']}").json()["has_level_images"]


def test_changes_are_kept_as_versions_that_can_be_gone_back_to(client):
    plan_id = upload(client)["id"]
    app.dependency_overrides[get_service] = shelf_service
    drawn = client.get(f"/plans/{plan_id}").json()
    furnished = client.post(f"/plans/{plan_id}/furnish", json={}).json()
    client.patch(f"/plans/{plan_id}", json={"name": "Flat"})

    undone = client.post(f"/plans/{plan_id}/undo").json()
    log = client.get(f"/plans/{plan_id}/versions").json()

    assert (drawn["can_undo"], furnished["can_undo"], undone["can_undo"]) == (False, True, False)
    assert undone["plan"] == drawn["plan"]
    assert undone["name"] == "Flat"
    assert client.post(f"/plans/{plan_id}/undo").status_code == 409
    assert log["current"] == 1
    assert [v["label"] for v in log["versions"]] == ["Original", "Furnished the empty rooms"]
    assert log["versions"][1]["changes"][0]["items"] == [{"kind": "added", "label": "Bookshelf"}]
    assert client.get(f"/plans/{plan_id}/versions/2").json() == furnished["plan"]
    assert client.get(f"/plans/{plan_id}/versions/9").status_code == 404

    restored = client.post(f"/plans/{plan_id}/versions/2/restore").json()

    assert (restored["version"], restored["can_undo"]) == (2, True)
    assert restored["plan"] == furnished["plan"]


def test_unknown_or_malformed_ids_are_not_found(client):
    assert client.get("/plans/0123456789ab").status_code == 404
    assert client.get("/plans/..%2Fsecret").status_code in (404, 422)


def test_a_plan_can_be_talked_about(client, tmp_path):
    chat = ScriptedChat(rename("Studio"), says("It is a studio now."))
    assistant = Assistant(chat, PlanService(ScriptedModel()))
    chats = Conversations(app.dependency_overrides[get_store](), assistant)
    app.dependency_overrides[get_conversations] = lambda: chats
    plan_id = upload(client)["id"]

    sent = client.post(f"/plans/{plan_id}/chats", json={"text": "Call it studio"})
    answer = sent.json()["messages"][1]
    chat = f"/plans/{plan_id}/chats/{sent.json()['id']}"
    for _ in range(200):
        answer = client.get(f"{chat}/{answer['id']}").json()
        if answer["state"] != "running":
            break
        time.sleep(0.01)

    assert sent.status_code == 202
    assert (answer["text"], answer["version"]) == ("It is a studio now.", 2)
    assert client.get(f"/plans/{plan_id}").json()["version"] == 2
    assert client.post(chat, json={"text": "Thanks"}).json()["id"] == sent.json()["id"]
    assert client.get(chat).json()["title"] == "Call it studio"
    assert client.get(f"{chat}/0123456789ab").status_code == 404
    assert client.delete(chat).status_code == 204
    assert client.get(chat).status_code == 404
    assert client.get(f"/plans/{plan_id}/chats").json() == []


def shelf_service() -> PlanService:
    """Suggests one bookshelf for the first room."""
    shelf = {"type": "bookshelf", "wall": 0, "along": 0.5}
    fields = ("beside", "side", "centre", "faces", "width", "seats")
    item = {**dict.fromkeys(fields), **shelf}
    layout = FurnishPlan.model_validate({"rooms": [{"room": "r1", "items": [item]}], "notes": ""})
    return PlanService(ScriptedModel(layout=layout))


def test_saved_plan_can_be_furnished_and_cleared(client):
    plan_id = upload(client)["id"]
    app.dependency_overrides[get_service] = shelf_service

    furnished = client.post(f"/plans/{plan_id}/furnish", json={}).json()
    cleared = client.delete(f"/plans/{plan_id}/suggestions").json()

    fixtures = furnished["plan"]["geometry"]["levels"][0]["fixtures"]
    assert [(f["type"], f["room"], f["source"]) for f in fixtures] == [
        ("bookshelf", "r1", "suggested")
    ]
    assert cleared["plan"]["geometry"]["levels"][0]["fixtures"] == []
    assert client.get(f"/plans/{plan_id}").json()["plan"] == cleared["plan"]


def test_the_sample_plan_can_be_saved(client, two_rooms):
    spec = single_floor(two_rooms).model_dump(mode="json")

    saved = client.post("/plans", json={"spec": spec, "name": "Sample plan"})

    assert saved.status_code == 201
    assert saved.json()["name"] == "Sample plan"
    assert not saved.json()["has_image"]
    assert client.get(f"/plans/{saved.json()['id']}").json()["plan"] == saved.json()["plan"]


def test_jobs_parse_in_the_background_and_save_the_plan(client):
    image = ("plan.png", png_bytes(), "image/png")
    response = client.post("/jobs", data={"kind": "floor"}, files=[("images", image)])

    assert response.status_code == 202
    job = finished(client, response.json())
    assert job["state"] == "done", job
    assert job["stages"] == [{"name": "Reading plan", "state": "done"}]
    assert client.get(f"/plans/{job['plan_id']}").json()["kind"] == "floor"


def test_a_floor_job_takes_one_image(client):
    image = ("plan.png", png_bytes(), "image/png")
    response = client.post("/jobs", data={"kind": "floor"}, files=[("images", image)] * 2)

    assert response.status_code == 422


def test_unknown_job_is_not_found(client):
    assert client.get("/jobs/0123456789ab").status_code == 404


def test_a_plan_is_checked_once_its_direction_is_set(client):
    url = f"/plans/{upload(client)['id']}"

    assert client.get(f"{url}/vastu").json()["top"] is None
    report = client.put(f"{url}/orientation", json={"top": 86.5}).json()

    assert report["top"] == 86.5
    assert client.get(f"{url}/vastu").json() == report
    assert client.get(url).json()["orientation"]["top"] == 86.5
    assert client.put(f"{url}/orientation", json={"top": 400}).status_code == 422


def test_the_sun_over_a_plan_follows_its_city_and_direction(client):
    url = f"/plans/{upload(client)['id']}"
    first = client.get(f"{url}/sunlight", params={"on": "2026-06-21"}).json()

    assert (first["city"]["id"], first["city_chosen"], first["rooms"]) == ("bengaluru", False, [])
    moved = client.put(f"{url}/city", params={"on": "2026-06-21"}, json={"city": "delhi"}).json()
    client.put(f"{url}/orientation", json={"top": 0})

    assert (moved["city"]["id"], moved["day"]) == ("delhi", "2026-06-21")
    assert moved["sunrise"] < first["sunrise"]
    assert client.get(f"{url}/sunlight").json()["rooms"]
    assert client.get(url).json()["city"] == "delhi"
    assert client.put(f"{url}/city", json={"city": "atlantis"}).status_code == 422
    assert {"id": "delhi", "name": "Delhi"}.items() <= client.get("/cities").json()[5].items()
