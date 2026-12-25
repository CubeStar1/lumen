"""How a conversation with tools is passed to a language model and back."""

from dataclasses import dataclass, field
from typing import Any

from pydantic import BaseModel


@dataclass(frozen=True)
class ToolSpec:
    name: str
    description: str
    arguments: type[BaseModel]


@dataclass(frozen=True)
class ToolCall:
    id: str
    name: str
    arguments: dict[str, Any]


@dataclass
class ModelReply:
    text: str
    calls: list[ToolCall]
    transcript: list[Any] = field(default_factory=list)
    """The reply as the model's own API needs to be shown it in the next round."""
