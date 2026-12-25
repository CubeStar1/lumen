"""Answers one message: the language model looks at the plan, uses tools on it and replies."""

from collections.abc import Callable, Sequence
from inspect import cleandoc
from typing import Any, Protocol

from pydantic import ValidationError

from floorplan.assistant.chat import Message, MessageState, Role, Step, StepState
from floorplan.assistant.digest import overview
from floorplan.assistant.tools import TOOLS, AskUser, tool_named
from floorplan.assistant.workbench import ToolError, Workbench
from floorplan.errors import FloorPlanError
from floorplan.llm.dialogue import ModelReply, ToolCall, ToolSpec
from floorplan.llm.prompts import ASSISTANT_INSTRUCTIONS
from floorplan.models import Orientation, PlanResponse
from floorplan.service import PlanService
from floorplan.versions import VersionLog

MAX_ROUNDS = 8
"""Model calls per message. The last one can only talk."""
REMEMBERED = 24
SPECS = [ToolSpec(t.name, cleandoc(t.__doc__ or ""), t) for t in TOOLS]
STOPPED_NOTE = "(The user stopped this before it was finished. Nothing was changed.)"
UNDONE_NOTE = "(The user has since undone this.)"


class Stopped(Exception):
    """The user asked for the turn to end."""


class ChatModel(Protocol):
    def converse(
        self,
        instructions: str,
        transcript: Sequence[Any],
        tools: Sequence[ToolSpec],
        on_text: Callable[[str], None],
        only_talk: bool = False,
    ) -> ModelReply: ...


class Reporter(Protocol):
    """Shows a turn's progress as it happens. `update` raises Stopped if the user wants out."""

    def update(self, change: Callable[[Message], None]) -> None: ...


class Assistant:
    def __init__(self, model: ChatModel, service: PlanService):
        self._model = model
        self._service = service

    def answer(
        self,
        plan: PlanResponse,
        history: Sequence[Message],
        log: VersionLog,
        report: Reporter,
        orientation: Orientation | None = None,
        city: str | None = None,
    ) -> PlanResponse | None:
        """Answers the last message of `history`. Returns the changed plan, or None if it is
        still the same."""
        bench = Workbench(self._service, plan, orientation, city)
        transcript = _transcript(history, log)
        transcript.insert(-1, _said("user", f"The plan as it is now:\n{overview(bench)}"))
        for round_number in range(1, MAX_ROUNDS + 1):
            reply = self._converse(transcript, round_number == MAX_ROUNDS, report)
            transcript += reply.transcript
            if not reply.calls:
                break
            question = next((c for c in reply.calls if c.name == AskUser.name), None)
            for call in reply.calls:
                if call is not question:
                    transcript.append(_output(call, self._use(call, bench, report)))
            if question is not None and _ask(question, report):
                break
            if question is not None:
                transcript.append(_output(question, "Give a question and its options."))
        return bench.result() if bench.changed else None

    def _converse(self, transcript: list[Any], only_talk: bool, report: Reporter) -> ModelReply:
        """One round. What the model says before using tools is replaced by what it says after."""

        def show(text: str) -> None:
            report.update(lambda message: setattr(message, "text", text))

        return self._model.converse(ASSISTANT_INSTRUCTIONS, transcript, SPECS, show, only_talk)

    def _use(self, call: ToolCall, bench: Workbench, report: Reporter) -> str:
        step: Step | None = None

        def finish(state: StepState, title: str | None = None) -> None:
            if step is not None:
                report.update(lambda _: _set(step, state, title))

        try:
            tool = tool_named(call.name, call.arguments)
            doing, done = tool.titles(bench)
            step = Step(title=doing)
            report.update(lambda message: message.steps.append(step))
            result = tool.run(bench)
        except ValidationError as exc:
            return f"Those arguments are not valid: {exc}"
        except (ToolError, FloorPlanError) as exc:
            finish(StepState.FAILED)
            return f"Not done: {exc}"
        finish(StepState.DONE, done)
        return result


def _set(step: Step, state: StepState, title: str | None) -> None:
    step.state = state
    step.title = title or step.title


def _ask(call: ToolCall, report: Reporter) -> bool:
    try:
        question = AskUser.model_validate(call.arguments)
    except ValidationError:
        return False

    def show(message: Message) -> None:
        message.text = question.question
        message.options = question.options

    report.update(show)
    return True


def _transcript(history: Sequence[Message], log: VersionLog) -> list[Any]:
    return [
        _said(message.role.value, _as_told(message, log))
        for message in history[-REMEMBERED:]
        if message.state != MessageState.FAILED
    ]


def _as_told(message: Message, log: VersionLog) -> str:
    """A message as the model is reminded of it, with what the user could see around it."""
    if message.role == Role.USER:
        if message.room is not None:
            room = f"{message.room.level}:{message.room.id} {message.room.name}"
            return f"(Pointing at {room})\n{message.text}"
        if message.looking_at is not None:
            return f"(Looking at {message.looking_at})\n{message.text}"
        return message.text
    parts = [message.text]
    if message.options:
        parts.append(f"(Offered: {'; '.join(message.options)})")
    if message.changes:
        parts.append(f"(Changed {'. '.join(c.as_text() for c in message.changes)})")
    if message.version is not None and not log.includes(message.version):
        parts.append(UNDONE_NOTE)
    if message.state == MessageState.STOPPED:
        parts.append(STOPPED_NOTE)
    return "\n".join(filter(None, parts)) or "(No answer.)"


def _said(role: str, text: str) -> dict[str, str]:
    return {"role": role, "content": text}


def _output(call: ToolCall, result: str) -> dict[str, str]:
    return {"type": "function_call_output", "call_id": call.id, "output": result}
