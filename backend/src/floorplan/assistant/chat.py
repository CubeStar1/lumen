"""What is said about a plan: the messages, the steps behind them and what each one changed."""

from datetime import UTC, datetime
from enum import StrEnum
from uuid import uuid4

from pydantic import BaseModel, Field, computed_field

from floorplan.changes import RoomChanges

TITLE_LENGTH = 80


def new_id() -> str:
    return uuid4().hex[:12]


class Role(StrEnum):
    USER = "user"
    ASSISTANT = "assistant"


class MessageState(StrEnum):
    RUNNING = "running"
    DONE = "done"
    STOPPED = "stopped"
    FAILED = "failed"


class StepState(StrEnum):
    RUNNING = "running"
    DONE = "done"
    FAILED = "failed"


class RoomRef(BaseModel):
    level: int
    id: str
    name: str


class Step(BaseModel):
    title: str
    state: StepState = StepState.RUNNING


class Message(BaseModel):
    id: str = Field(default_factory=new_id)
    role: Role
    created_at: datetime = Field(default_factory=lambda: datetime.now(UTC))
    text: str = ""
    state: MessageState = MessageState.DONE
    room: RoomRef | None = None
    """The room the user was pointing at."""
    looking_at: str | None = None
    """The floor of a building the user was looking at, when not at a room."""
    steps: list[Step] = []
    options: list[str] = []
    """Answers to choose from, when the message asks something."""
    changes: list[RoomChanges] = []
    base: int | None = None
    """The version of the plan before the changes."""
    version: int | None = None
    """The version of the plan with the changes."""


class Chat(BaseModel):
    """One conversation about a plan. A plan can have many, and each only knows its own past."""

    id: str
    messages: list[Message] = []

    @computed_field
    @property
    def title(self) -> str:
        """What it was started with."""
        return self.messages[0].text[:TITLE_LENGTH] if self.messages else ""

    @property
    def updated_at(self) -> datetime:
        return self.messages[-1].created_at


class ChatSummary(BaseModel):
    id: str
    title: str
    updated_at: datetime
    message_count: int
    is_working: bool


class MessageRequest(BaseModel):
    text: str = Field(min_length=1, max_length=2000)
    level: int | None = None
    room: str | None = None
