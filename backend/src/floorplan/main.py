from datetime import date
from enum import StrEnum
from functools import lru_cache
from typing import Annotated

import openai
from fastapi import (
    Depends,
    FastAPI,
    File,
    Form,
    HTTPException,
    Path,
    Query,
    Request,
    Response,
    UploadFile,
)
from fastapi.responses import FileResponse, JSONResponse

from floorplan.assistant.agent import Assistant
from floorplan.assistant.chat import Chat, ChatSummary, Message, MessageRequest
from floorplan.assistant.conversation import Conversations
from floorplan.building import BuildingReader
from floorplan.config import Settings, get_settings
from floorplan.errors import (
    AssistantBusyError,
    ChatNotFoundError,
    FurnishingError,
    InvalidImageError,
    JobNotFoundError,
    LevelNotFoundError,
    MessageNotFoundError,
    ModelError,
    NothingToUndoError,
    PhotoBusyError,
    PhotoNotFoundError,
    PlanChangedError,
    PlanNotFoundError,
    PlanRejectedError,
    VersionNotFoundError,
)
from floorplan.imaging import load_image, prepare, to_jpeg
from floorplan.jobs import Job, JobBoard, JobProgress
from floorplan.llm.client import OpenAIPlanModel
from floorplan.llm.painter import OpenAIPainter
from floorplan.models import (
    CityChoice,
    FurnishRequest,
    Orientation,
    PlanRecord,
    PlanResponse,
    PlanSummary,
    RenameRequest,
    SaveRequest,
)
from floorplan.photos.photo import (
    Photo,
    PhotoLight,
    PhotoQuality,
    PhotoRequest,
    PhotoStyle,
    PhotoView,
)
from floorplan.photos.studio import Studio
from floorplan.service import PlanService, clear_suggestions, from_spec
from floorplan.store import PlanStore
from floorplan.sun.cities import CITIES, City
from floorplan.sun.report import SunReport, sunlight
from floorplan.vastu.report import VastuReport, check
from floorplan.versions import VersionLog

app = FastAPI(title="Floor Plan API")

READING_PLAN = "Reading plan"


def openai_client(settings: Settings) -> openai.OpenAI:
    return openai.OpenAI(api_key=settings.openai_api_key.get_secret_value())


def plan_model(settings: Settings) -> OpenAIPlanModel:
    return OpenAIPlanModel(
        openai_client(settings), settings.openai_model, settings.openai_reasoning_effort
    )


@lru_cache
def get_service() -> PlanService:
    return PlanService(plan_model(get_settings()))


@lru_cache
def get_store() -> PlanStore:
    return PlanStore(get_settings().data_dir)


@lru_cache
def get_jobs() -> JobBoard:
    return JobBoard()


@lru_cache
def get_conversations() -> Conversations:
    return Conversations(get_store(), Assistant(plan_model(get_settings()), get_service()))


@lru_cache
def get_studio() -> Studio:
    settings = get_settings()
    qualities = {
        PhotoQuality.STANDARD: settings.openai_image_quality,
        PhotoQuality.BEST: settings.openai_image_best_quality,
    }
    painter = OpenAIPainter(openai_client(settings), settings.openai_image_model, qualities)
    return Studio(get_store(), painter)


class ParseKind(StrEnum):
    FLOOR = "floor"
    SHEET = "sheet"
    PHOTOS = "photos"


SettingsDep = Annotated[Settings, Depends(get_settings)]
ServiceDep = Annotated[PlanService, Depends(get_service)]
StoreDep = Annotated[PlanStore, Depends(get_store)]
JobsDep = Annotated[JobBoard, Depends(get_jobs)]
ChatsDep = Annotated[Conversations, Depends(get_conversations)]
StudioDep = Annotated[Studio, Depends(get_studio)]
PlanId = Annotated[str, Path(pattern=r"^[0-9a-f]{12}$")]
JobId = Annotated[str, Path(pattern=r"^[0-9a-f]{12}$")]
ChatId = Annotated[str, Path(pattern=r"^[0-9a-f]{12}$")]
MessageId = Annotated[str, Path(pattern=r"^[0-9a-f]{12}$")]
PhotoId = Annotated[str, Path(pattern=r"^[0-9a-f]{12}$")]


@app.exception_handler(InvalidImageError)
def invalid_image(_: Request, exc: InvalidImageError) -> JSONResponse:
    return JSONResponse(status_code=422, content={"detail": str(exc)})


@app.exception_handler(PlanNotFoundError)
@app.exception_handler(LevelNotFoundError)
@app.exception_handler(JobNotFoundError)
@app.exception_handler(ChatNotFoundError)
@app.exception_handler(MessageNotFoundError)
@app.exception_handler(VersionNotFoundError)
@app.exception_handler(PhotoNotFoundError)
def plan_not_found(_: Request, exc: PlanNotFoundError) -> JSONResponse:
    return JSONResponse(status_code=404, content={"detail": str(exc)})


@app.exception_handler(NothingToUndoError)
@app.exception_handler(PlanChangedError)
@app.exception_handler(AssistantBusyError)
@app.exception_handler(PhotoBusyError)
def not_now(_: Request, exc: Exception) -> JSONResponse:
    return JSONResponse(status_code=409, content={"detail": str(exc)})


@app.exception_handler(ModelError)
@app.exception_handler(PlanRejectedError)
@app.exception_handler(FurnishingError)
def unusable_plan(_: Request, exc: Exception) -> JSONResponse:
    return JSONResponse(status_code=502, content={"detail": str(exc)})


@app.get("/health")
def health(settings: SettingsDep) -> dict[str, str]:
    return {"status": "ok", "model": settings.openai_model}


@app.post("/plans/parse")
def parse_plan(
    image: Annotated[UploadFile, File()],
    service: ServiceDep,
    store: StoreDep,
    settings: SettingsDep,
) -> PlanRecord:
    picture = _read_upload(image, settings)
    plan = service.parse(prepare(picture, settings.max_image_side))
    return store.create(
        plan,
        image=to_jpeg(picture, settings.stored_image_side),
        thumbnail=to_jpeg(picture, settings.thumbnail_side),
    )


@app.post("/jobs", status_code=202)
def start_job(
    kind: Annotated[ParseKind, Form()],
    images: Annotated[list[UploadFile], File()],
    service: ServiceDep,
    store: StoreDep,
    settings: SettingsDep,
    jobs: JobsDep,
) -> Job:
    """Starts reading a floor plan, a sheet of a building's plans, or a photo per floor."""
    if kind != ParseKind.PHOTOS and len(images) != 1:
        raise HTTPException(status_code=422, detail="Send exactly one image.")
    if len(images) > settings.max_photos:
        raise HTTPException(status_code=422, detail=f"Send at most {settings.max_photos} photos.")
    pictures = [_read_upload(upload, settings) for upload in images]
    reader = BuildingReader(service, settings.max_image_side)
    stored_side = (
        settings.stored_sheet_side if kind == ParseKind.SHEET else settings.stored_image_side
    )

    def work(progress: JobProgress) -> str:
        answers = None
        photos: list[bytes] = []
        if kind == ParseKind.FLOOR:
            progress.plan([READING_PLAN])
            progress.start(READING_PLAN)
            plan = service.parse(prepare(pictures[0], settings.max_image_side))
        else:
            read = (
                reader.from_sheet(pictures[0], progress)
                if kind == ParseKind.SHEET
                else reader.from_photos(pictures, progress)
            )
            plan, answers = read.response, read.answers.model_dump_json()
            photos = [to_jpeg(pictures[i], stored_side) for i in read.photo_order]
        record = store.create(
            plan,
            image=to_jpeg(pictures[0], stored_side),
            thumbnail=to_jpeg(pictures[0], settings.thumbnail_side),
            answers=answers,
            level_images=photos,
        )
        return record.id

    return jobs.submit(work)


@app.get("/jobs/{job_id}")
def get_job(job_id: JobId, jobs: JobsDep) -> Job:
    return jobs.get(job_id)


@app.post("/plans", status_code=201)
def save_plan(request: SaveRequest, store: StoreDep) -> PlanRecord:
    """Saves a plan that came with the app, so it can be changed like any other."""
    return store.create(from_spec(request.spec), name=request.name)


@app.get("/plans")
def list_plans(store: StoreDep) -> list[PlanSummary]:
    return store.summaries()


@app.get("/plans/{plan_id}")
def get_plan(plan_id: PlanId, store: StoreDep) -> PlanRecord:
    return store.get(plan_id)


@app.patch("/plans/{plan_id}")
def rename_plan(plan_id: PlanId, request: RenameRequest, store: StoreDep) -> PlanRecord:
    return store.rename(plan_id, request.name)


@app.delete("/plans/{plan_id}", status_code=204)
def delete_plan(plan_id: PlanId, store: StoreDep) -> Response:
    store.delete(plan_id)
    return Response(status_code=204)


@app.get("/plans/{plan_id}/chats")
def list_chats(plan_id: PlanId, chats: ChatsDep) -> list[ChatSummary]:
    """The conversations about the plan, the latest first."""
    return chats.chats(plan_id)


@app.post("/plans/{plan_id}/chats", status_code=202)
def start_chat(plan_id: PlanId, request: MessageRequest, chats: ChatsDep) -> Chat:
    """Starts a conversation with a message. Returns the message and the answer to follow."""
    return chats.send(plan_id, request)


@app.get("/plans/{plan_id}/chats/{chat_id}")
def get_chat(plan_id: PlanId, chat_id: ChatId, chats: ChatsDep) -> Chat:
    """What was said in a conversation, with an answer in the making last."""
    return chats.chat(plan_id, chat_id)


@app.post("/plans/{plan_id}/chats/{chat_id}", status_code=202)
def send_message(
    plan_id: PlanId, chat_id: ChatId, request: MessageRequest, chats: ChatsDep
) -> Chat:
    """Carries a conversation on. Returns the message and the answer to follow."""
    return chats.send(plan_id, request, chat_id)


@app.delete("/plans/{plan_id}/chats/{chat_id}", status_code=204)
def delete_chat(plan_id: PlanId, chat_id: ChatId, chats: ChatsDep) -> Response:
    chats.delete(plan_id, chat_id)
    return Response(status_code=204)


@app.post("/plans/{plan_id}/chats/{chat_id}/stop")
def stop_answer(plan_id: PlanId, chat_id: ChatId, chats: ChatsDep) -> Chat:
    chats.stop(plan_id, chat_id)
    return chats.chat(plan_id, chat_id)


@app.get("/plans/{plan_id}/chats/{chat_id}/{message_id}")
def get_message(
    plan_id: PlanId, chat_id: ChatId, message_id: MessageId, chats: ChatsDep
) -> Message:
    return chats.message(plan_id, chat_id, message_id)


@app.get("/plans/{plan_id}/versions")
def list_versions(plan_id: PlanId, store: StoreDep) -> VersionLog:
    return store.versions(plan_id)


@app.get("/plans/{plan_id}/versions/{version}")
def get_version(plan_id: PlanId, version: int, store: StoreDep) -> PlanResponse:
    return store.version(plan_id, version)


@app.post("/plans/{plan_id}/versions/{version}/restore")
def restore_version(plan_id: PlanId, version: int, store: StoreDep) -> PlanRecord:
    return store.restore(plan_id, version)


@app.get("/cities")
def list_cities() -> list[City]:
    return CITIES


@app.get("/plans/{plan_id}/sunlight")
def get_sunlight(plan_id: PlanId, store: StoreDep, on: date | None = None) -> SunReport:
    """The sun over the plan on a day, or today, and when it shines into each room."""
    return _sunlight(store.get(plan_id), on)


@app.put("/plans/{plan_id}/city")
def settle_plan(
    plan_id: PlanId, choice: CityChoice, store: StoreDep, on: date | None = None
) -> SunReport:
    return _sunlight(store.settle(plan_id, choice.city), on)


def _sunlight(record: PlanRecord, on: date | None) -> SunReport:
    top = record.orientation.top if record.orientation else None
    return sunlight(record.plan.geometry, top, record.city, on or date.today())


@app.get("/plans/{plan_id}/vastu")
def get_vastu(plan_id: PlanId, store: StoreDep) -> VastuReport:
    """How the plan's main door and rooms fare by Vastu, once its direction is known."""
    record = store.get(plan_id)
    return check(record.plan.geometry, record.orientation)


@app.put("/plans/{plan_id}/orientation")
def orient_plan(plan_id: PlanId, orientation: Orientation, store: StoreDep) -> VastuReport:
    record = store.orient(plan_id, orientation)
    return check(record.plan.geometry, record.orientation)


@app.get("/plans/{plan_id}/photos")
def list_photos(plan_id: PlanId, studio: StudioDep) -> list[Photo]:
    """The photos made of the plan, the latest first, with one in the making among them."""
    return studio.photos(plan_id)


@app.post("/plans/{plan_id}/photos", status_code=202)
def take_photo(
    plan_id: PlanId,
    image: Annotated[UploadFile, File()],
    view: Annotated[PhotoView, Form()],
    studio: StudioDep,
    settings: SettingsDep,
    style: Annotated[PhotoStyle, Form()] = PhotoStyle.AS_DESIGNED,
    light: Annotated[PhotoLight, Form()] = PhotoLight.DAY,
    quality: Annotated[PhotoQuality, Form()] = PhotoQuality.STANDARD,
    wishes: Annotated[str | None, Form(max_length=500)] = None,
    level: Annotated[int | None, Form()] = None,
    room: Annotated[str | None, Form()] = None,
    roofed: Annotated[bool, Form()] = False,
) -> Photo:
    """Starts making a photo from a view of the plan's 3D model. This is what costs money."""
    request = PhotoRequest(
        view=view,
        style=style,
        light=light,
        quality=quality,
        wishes=(wishes or "").strip() or None,
        level=level,
        room=room,
        roofed=roofed,
    )
    return studio.take(plan_id, request, _read_upload(image, settings))


@app.get("/plans/{plan_id}/photos/{photo_id}")
def get_photo(plan_id: PlanId, photo_id: PhotoId, studio: StudioDep) -> Photo:
    return studio.photo(plan_id, photo_id)


@app.get("/plans/{plan_id}/photos/{photo_id}/image")
def photo_image(plan_id: PlanId, photo_id: PhotoId, store: StoreDep) -> FileResponse:
    return FileResponse(store.album(plan_id).picture_path(photo_id), media_type="image/jpeg")


@app.get("/plans/{plan_id}/photos/{photo_id}/view")
def photo_view(plan_id: PlanId, photo_id: PhotoId, store: StoreDep) -> FileResponse:
    """The view of the 3D model that the photo was made from."""
    return FileResponse(store.album(plan_id).view_path(photo_id), media_type="image/jpeg")


@app.delete("/plans/{plan_id}/photos/{photo_id}", status_code=204)
def delete_photo(plan_id: PlanId, photo_id: PhotoId, store: StoreDep) -> Response:
    store.album(plan_id).delete(photo_id)
    return Response(status_code=204)


@app.post("/plans/{plan_id}/furnish")
def furnish_plan(
    plan_id: PlanId, request: FurnishRequest, service: ServiceDep, store: StoreDep
) -> PlanRecord:
    """Fills the plan's empty rooms with suggested furniture."""
    current = store.get(plan_id).plan
    furnished = service.furnish(current.spec, request.level, request.replace_suggested)
    return store.replace_plan(plan_id, furnished, "Furnished the empty rooms")


@app.delete("/plans/{plan_id}/suggestions")
def remove_suggestions(plan_id: PlanId, store: StoreDep) -> PlanRecord:
    """Takes the suggested furniture out again, leaving what was drawn or asked for."""
    cleared = clear_suggestions(store.get(plan_id).plan.spec)
    return store.replace_plan(plan_id, cleared, "Removed the suggested furniture")


@app.post("/plans/{plan_id}/undo")
def undo_change(plan_id: PlanId, store: StoreDep) -> PlanRecord:
    """Goes back to the version the current one was made from."""
    return store.undo(plan_id)


@app.get("/plans/{plan_id}/image")
def plan_image(
    plan_id: PlanId, store: StoreDep, level: Annotated[int | None, Query(ge=0)] = None
) -> FileResponse:
    """The uploaded drawing, or the photo of one level when each was photographed on its own."""
    return FileResponse(store.image_path(plan_id, level), media_type="image/jpeg")


def _read_upload(upload: UploadFile, settings: Settings):
    data = upload.file.read(settings.max_upload_bytes + 1)
    if len(data) > settings.max_upload_bytes:
        raise HTTPException(status_code=413, detail="Image is too large.")
    return load_image(data)


@app.get("/plans/{plan_id}/thumbnail")
def plan_thumbnail(plan_id: PlanId, store: StoreDep) -> FileResponse:
    return FileResponse(store.thumbnail_path(plan_id), media_type="image/jpeg")
