# Floor Plan API

Turns a floor plan image into 3D-ready geometry for the AR app.

## Setup

```
uv sync
cp .env.example .env        # then set OPENAI_API_KEY
```

## Run

```
uv run uvicorn floorplan.main:app --host 0.0.0.0 --port 8000
```

The phone connects to `http://<laptop-lan-ip>:8000`.

| Endpoint | Body | Returns |
|---|---|---|
| `GET /health` | — | status and model name |
| `POST /plans/parse` | multipart `image` | `PlanRecord` (the plan, saved) |
| `POST /jobs` | multipart `kind` (`floor`, `sheet` or `photos`) and `images` | `202 Job` |
| `GET /jobs/{id}` | — | `Job`: `state`, `stages`, `stage`, `progress`, `plan_id` or `error` |
| `GET /plans` | — | `PlanSummary[]`, newest first |
| `GET /plans/{id}` | — | `PlanRecord` |
| `PATCH /plans/{id}` | `{ "name": "..." }` | `PlanRecord` |
| `DELETE /plans/{id}` | — | 204 |
| `POST /plans` | `{ "spec": BuildingSpec, "name": "..." }` | `201 PlanRecord` (gives the app's sample plan a place) |
| `GET /plans/{id}/chats` | — | `ChatSummary[]`: the plan's conversations, latest first |
| `POST /plans/{id}/chats` | `{ "text": "...", "level": 0, "room": "r1" }` (the last two may be null) | `202 Chat`: starts a conversation; its id, the message and the answer to follow |
| `GET /plans/{id}/chats/{chat}` | — | `Chat`: every message, with an answer still in the making last |
| `POST /plans/{id}/chats/{chat}` | as above | `202 Chat`: carries that conversation on |
| `GET /plans/{id}/chats/{chat}/{message}` | — | `Message` as far as it has got: `state`, `steps`, `text`, then `changes` and `version` |
| `POST /plans/{id}/chats/{chat}/stop` | — | `Chat`; the running answer ends and the plan stays as it was |
| `DELETE /plans/{id}/chats/{chat}` | — | 204; the versions are kept |
| `GET /plans/{id}/versions` | — | `VersionLog`: which version is on show, and each one's label and changes |
| `GET /plans/{id}/versions/{n}` | — | `PlanResponse` |
| `POST /plans/{id}/versions/{n}/restore`, `/plans/{id}/undo` | — | `PlanRecord` showing that version, or the one before |
| `GET /plans/{id}/vastu` | – | `VastuReport`: the main door and rooms by Vastu, once the direction is set |
| `PUT /plans/{id}/orientation` | `Orientation`: bearing of the drawing's top, main door, main bedroom | `VastuReport` |
| `GET /plans/{id}/sunlight?on=2026-12-25` | – | `SunReport`: the sun's path that day (today by default) and when it shines into each room |
| `GET /plans/{id}/photos` | – | `[Photo]`, the latest first, with one in the making among them |
| `POST /plans/{id}/photos` | multipart: `image` (a view of the 3D model), `view`, `style`, `light`, `quality`, `wishes`, `level`, `room`, `roofed` | `Photo`, still being made. The only call that pays for an image |
| `GET /plans/{id}/photos/{photo}` | – | `Photo`, as far as it has got |
| `GET /plans/{id}/photos/{photo}/image`, `/view` | – | The photo, or the view it was made from |
| `DELETE /plans/{id}/photos/{photo}` | – | – |
| `PUT /plans/{id}/city?on=…` | `CityChoice`: the id of a city | `SunReport` |
| `GET /cities` | – | `City[]`: the cities a home can be in |
| `POST /plans/{id}/furnish` | `{ "level": 0 }` (null for every level), `"replace_suggested": false` | `PlanRecord` with its empty rooms furnished |
| `DELETE /plans/{id}/suggestions` | — | `PlanRecord` without the suggested furniture |
| `GET /plans/{id}/image`, `/thumbnail` | — | JPEG of the uploaded plan |

Saved plans live in `data/<id>/` (`record.json`, `image.jpg`, `thumbnail.jpg`, and
`chats/` and `versions/` once the plan has been talked about or changed). Set `DATA_DIR` to store them elsewhere.
Records saved before multi-level support are upgraded when read (`legacy.py`).

A plan is a `BuildingSpec` of one or more levels, each holding a `FloorSpec` (rooms, extra walls,
openings, stairs, columns, furniture). Its geometry is a `BuildingGeometry` with one `LevelGeometry` per level.
A single floor plan is a building with one level.

The assistant (`assistant/`) answers a message in up to 8 model calls. It works on a copy of the plan with
the tools in `tools.py` (measure a room, place furniture, move a wall, add a window, redraw a floor...); each
result is worked out and checked in code. The copy is saved as a new version only when the answer is finished, and only if
nothing else changed the plan meanwhile. The model sees the plan as it is now and
the earlier messages of the same conversation, not those of others. One answer is worked on at a time per plan.

Jobs run in the background (a building is several model calls). `sheet` reads one image holding
every floor's plan; `photos` reads one image per floor (up to 8). Jobs live in memory; the plan
they produce is saved like any other.

## Try a plan from the command line

```
uv run try-plan samples/two_bedroom.png         # through the language model
uv run try-plan samples/two_bedroom.spec.json   # skip the model, geometry only
uv run try-plan samples/real/building_sheet.png --sheet   # a whole building on one sheet
uv run try-plan ground.jpg first.jpg            # a photo per floor
```

Writes `out/<name>.json` and a preview `out/<name>.png`.

## Test

```
uv run pytest
uv run ruff check . && uv run ruff format --check .
```

## Pipeline

1. `llm/` sends the image (and its pixel size) and gets back a `FloorExtraction` in pixels: every
   wall, openings on their walls, a label point per room (outlines only for outdoor and open-plan
   rooms), stairs, columns and the printed dimensions with their end points.
2. `extraction.py` computes the scale from those dimensions (`geometry/scale`; door widths and then
   the model's own guess as fallbacks) and converts everything to a metric `FloorSpec`.
3. `geometry/normalize` fits walls and outlines onto shared lines along the plan's dominant
   directions (`geometry/orient`), so corners meet exactly and angled walls keep their angle.
4. `geometry/layout` joins the walls into a graph (`geometry/wallgraph`), merges walls the model
   stopped at a door, and finds each room as the face of the graph around its label point
   (`geometry/regions`). Open-plan faces are split along the traced room outlines.
5. `geometry/validate` reports errors (retried once with feedback, in the model's own format) and
   warnings.
6. `geometry/build` converts every level to one shared world frame (+y up, centred on the building),
   decides exterior or interior from the rooms on each side of a wall, and attaches openings.
7. `geometry/stairs` turns stairs into step blocks, landings and railings climbing to the next floor.
   An `up` stair is paired with the `down` stair above it, which becomes a well cut out of that
   floor's rooms and slab. Stairs cut off by the drawing keep ordinary risers; a few steps are only
   marked on the floor.

Buildings (`building.py`): one call lists a sheet's drawings with their boxes and rotation
(`sheet.py`); each floor plan is cut from the full-resolution upload, turned upright and read in
parallel. Floors are stacked lowest first, each shifted onto the one below (`geometry/align`: the
placement where its outline, walls and stairs land most on the floor below, searched over every
overlapping shift and quarter turn; between photos the scale is fitted too), and a terrace or roof
level gets parapets. Floors on one sheet share one scale, pooled from all their printed sizes.
The model's answers are saved with the plan (`data/<id>/answers.json`); `uv run try-plan data/<id>`
rebuilds the building from them with the current pipeline, without calling the model.

Specs with `derive_walls: true` (older plans and the hand-written sample) instead derive walls from
room outlines, plus their extra stub and low walls.

## Evaluate

```
uv run eval --repeat 2                  # all cases in eval/cases, mean of 2 parses each
uv run eval bungalow_2bhk --model gpt-6-luna
uv run eval --rescore <run>             # rescore saved predictions without calling the model
uv run eval --rebuild <run>             # rerun saved raw model answers through the current geometry
```

`eval/` holds the hand-traced references and run outputs. It is kept locally and not committed.
