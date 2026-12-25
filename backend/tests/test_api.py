import io
import time

import pytest
from factories import two_room_drawing
from fastapi.testclient import TestClient
from PIL import Image
from test_service import ScriptedModel

from floorplan.config import Settings, get_settings
from floorplan.furniture.furnish import FurnishPlan
from floorplan.main import app, get_service, get_store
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

    assert store.replace_plan(saved.id, plan).has_level_images
    images = [store.image_path(saved.id, level).read_bytes() for level in (0, 1, 2, None)]
    assert images == [b"ground", b"first", b"whole", b"whole"]


def test_a_photo_job_saves_every_photo(client):
    images = [("images", (f"{i}.png", png_bytes(), "image/png")) for i in range(2)]
    job = finished(client, client.post("/jobs", data={"kind": "photos"}, files=images).json())

    assert job["state"] == "done", job
    assert client.get(f"/plans/{job['plan_id']}").json()["has_level_images"]


def test_the_last_change_can_be_undone_once(client):
    plan_id = upload(client)["id"]
    app.dependency_overrides[get_service] = shelf_service
    drawn = client.get(f"/plans/{plan_id}").json()["plan"]
    furnished = client.post(f"/plans/{plan_id}/furnish", json={}).json()["plan"]
    client.patch(f"/plans/{plan_id}", json={"name": "Flat"})

    undone = client.post(f"/plans/{plan_id}/undo").json()

    assert furnished != drawn
    assert undone["plan"] == drawn
    assert undone["name"] == "Flat"
    assert client.get(f"/plans/{plan_id}").json()["plan"] == drawn
    assert client.post(f"/plans/{plan_id}/undo").status_code == 409


def test_unknown_or_malformed_ids_are_not_found(client):
    assert client.get("/plans/0123456789ab").status_code == 404
    assert client.get("/plans/..%2Fsecret").status_code in (404, 422)


def test_edit_saved_plan_updates_it(client):
    plan_id = upload(client)["id"]

    response = client.post(f"/plans/{plan_id}/edit", json={"instruction": "add a window"})

    assert response.status_code == 200
    assert response.json()["id"] == plan_id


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


def test_edit_unsaved_plan_round_trips_the_spec(client, two_rooms):
    payload = {
        "spec": single_floor(two_rooms).model_dump(mode="json"),
        "instruction": "add a window",
    }

    response = client.post("/plans/edit", json=payload)

    assert response.status_code == 200
    assert response.json()["spec"]["levels"][0]["floor"]["rooms"][0]["id"] == "r1"


def test_edit_of_a_missing_level_is_not_found(client, two_rooms):
    payload = {
        "spec": single_floor(two_rooms).model_dump(mode="json"),
        "instruction": "add a window",
        "level": 3,
    }

    assert client.post("/plans/edit", json=payload).status_code == 404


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
