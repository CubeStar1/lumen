"""Runs the assistant in the background, one message at a time per plan. The app asks how an answer
is coming along, so it can leave and come back while the assistant works."""

import logging
import threading
from collections.abc import Callable
from concurrent.futures import ThreadPoolExecutor

from floorplan.assistant.agent import Assistant, Stopped
from floorplan.assistant.chat import (
    Chat,
    ChatSummary,
    Message,
    MessageRequest,
    MessageState,
    Role,
    RoomRef,
    StepState,
    new_id,
)
from floorplan.errors import AssistantBusyError, FloorPlanError, MessageNotFoundError
from floorplan.models import PlanRecord
from floorplan.names import room_name
from floorplan.store import PlanStore

logger = logging.getLogger(__name__)

WORKERS = 4
LABEL_LENGTH = 80
UNEXPECTED = "Something went wrong on the server."


class Turn:
    """An answer in the making. Whoever ends it first, by finishing or by stopping, decides how."""

    def __init__(self, chat_id: str) -> None:
        self.chat_id = chat_id
        self._message = Message(role=Role.ASSISTANT, state=MessageState.RUNNING)
        self._lock = threading.Lock()
        self._ended = False

    @property
    def message(self) -> Message:
        with self._lock:
            return self._message.model_copy(deep=True)

    def update(self, change: Callable[[Message], None]) -> None:
        with self._lock:
            if self._ended:
                raise Stopped()
            change(self._message)

    def end(self) -> bool:
        """Closes the turn to further updates. False if it had already ended."""
        with self._lock:
            ended, self._ended = self._ended, True
            return not ended

    def close(self, state: MessageState, **fields) -> Message:
        with self._lock:
            steps = [s for s in self._message.steps if s.state != StepState.RUNNING]
            self._message = self._message.model_copy(
                update={"state": state, "steps": steps, **fields}
            )
            return self._message.model_copy(deep=True)


class Conversations:
    def __init__(self, store: PlanStore, assistant: Assistant):
        self._store = store
        self._assistant = assistant
        self._turns: dict[str, Turn] = {}
        self._lock = threading.Lock()
        self._pool = ThreadPoolExecutor(max_workers=WORKERS)

    def chats(self, plan_id: str) -> list[ChatSummary]:
        turn = self._turns.get(plan_id)
        return [
            ChatSummary(
                id=chat.id,
                title=chat.title,
                updated_at=chat.updated_at,
                message_count=len(chat.messages),
                question_count=chat.question_count,
                change_count=chat.change_count,
                rooms=chat.rooms,
                is_working=turn is not None and turn.chat_id == chat.id,
            )
            for chat in self._store.chats(plan_id)
        ]

    def chat(self, plan_id: str, chat_id: str) -> Chat:
        """Everything said in one conversation, with an answer in the making last."""
        with self._lock:
            chat = self._store.chat(plan_id, chat_id)
            turn = self._turns.get(plan_id)
            if turn is not None and turn.chat_id == chat_id:
                chat.messages.append(turn.message)
        return chat

    def message(self, plan_id: str, chat_id: str, message_id: str) -> Message:
        messages = self.chat(plan_id, chat_id).messages
        found = next((m for m in messages if m.id == message_id), None)
        if found is None:
            raise MessageNotFoundError(message_id)
        return found

    def send(self, plan_id: str, request: MessageRequest, chat_id: str | None = None) -> Chat:
        """Starts answering a message, in a new conversation unless one is given. Returns only the
        message and the answer to follow."""
        record = self._store.get(plan_id)
        if chat_id is not None:
            self._store.chat(plan_id, chat_id)
        question = Message(
            role=Role.USER,
            text=request.text.strip(),
            room=_room(record, request),
            looking_at=_floor(record, request) if request.room is None else None,
        )
        turn = Turn(chat_id or new_id())
        with self._lock:
            if plan_id in self._turns:
                raise AssistantBusyError()
            self._turns[plan_id] = turn
            self._store.add_message(plan_id, turn.chat_id, question)
        self._pool.submit(self._run, record, question, turn)
        return Chat(id=turn.chat_id, messages=[question, turn.message])

    def stop(self, plan_id: str, chat_id: str) -> None:
        """Ends the running answer at once. Work already under way is thrown away."""
        turn = self._turns.get(plan_id)
        if turn is not None and turn.chat_id == chat_id and turn.end():
            self._close(plan_id, turn, MessageState.STOPPED)

    def delete(self, plan_id: str, chat_id: str) -> None:
        self.stop(plan_id, chat_id)
        self._store.delete_chat(plan_id, chat_id)

    def _run(self, record: PlanRecord, question: Message, turn: Turn) -> None:
        try:
            history = self._store.chat(record.id, turn.chat_id).messages
            log = self._store.versions(record.id)
            plan = self._assistant.answer(
                record.plan, history, log, turn, record.orientation, record.city
            )
            if not turn.end():
                return
            fields = {}
            if plan is not None:
                label = question.text[:LABEL_LENGTH]
                saved = self._store.replace_plan(record.id, plan, label, base=record.version)
                version = self._store.versions(record.id).find(saved.version)
                fields = {
                    "base": record.version,
                    "version": saved.version,
                    "changes": version.changes,
                }
            self._close(record.id, turn, MessageState.DONE, **fields)
        except Stopped:
            return
        except FloorPlanError as exc:
            self._fail(record.id, turn, str(exc))
        except Exception:
            logger.exception("The assistant failed on plan %s", record.id)
            self._fail(record.id, turn, UNEXPECTED)

    def _fail(self, plan_id: str, turn: Turn, reason: str) -> None:
        turn.end()
        self._close(plan_id, turn, MessageState.FAILED, text=reason)

    def _close(self, plan_id: str, turn: Turn, state: MessageState, **fields) -> None:
        with self._lock:
            if self._turns.get(plan_id) is not turn:
                return
            try:
                self._store.add_message(plan_id, turn.chat_id, turn.close(state, **fields))
            finally:
                del self._turns[plan_id]


def _room(record: PlanRecord, request: MessageRequest) -> RoomRef | None:
    for level in record.plan.geometry.levels:
        for room in level.rooms:
            if level.index == request.level and room.id == request.room:
                return RoomRef(level=level.index, id=room.id, name=room_name(room.name))
    return None


def _floor(record: PlanRecord, request: MessageRequest) -> str | None:
    levels = record.plan.geometry.levels
    level = next((lv for lv in levels if lv.index == request.level), None)
    return f"level {level.index}, {level.name}" if level and len(levels) > 1 else None
