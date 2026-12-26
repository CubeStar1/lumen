import json
from collections.abc import Callable, Sequence
from dataclasses import dataclass
from typing import Any

import openai
from openai.lib._pydantic import to_strict_json_schema
from openai.types.responses import FunctionToolParam, ResponseInputContentParam
from pydantic import BaseModel

from floorplan.details import BuildingDetails
from floorplan.errors import ModelError
from floorplan.extraction import FloorExtraction
from floorplan.furniture.extract import FixtureExtraction
from floorplan.furniture.furnish import FurnishPlan, RoomBrief
from floorplan.imaging import PreparedImage
from floorplan.llm.dialogue import ModelReply, ToolCall, ToolSpec
from floorplan.llm.prompts import (
    DETAIL_INSTRUCTIONS,
    EDIT_INSTRUCTIONS,
    EXTRACT_INSTRUCTIONS,
    FIXTURE_INSTRUCTIONS,
    FURNISH_INSTRUCTIONS,
    REPAIR_TEMPLATE,
    REVIEW_INSTRUCTIONS,
    REVIEW_TEMPLATE,
    SHEET_INSTRUCTIONS,
)
from floorplan.models import FloorSpec
from floorplan.review import FloorRevision
from floorplan.sheet import SheetReading


@dataclass(frozen=True)
class Feedback:
    previous: BaseModel
    problems: list[str]

    def as_text(self) -> str:
        return REPAIR_TEMPLATE.format(
            problems="\n".join(f"- {p}" for p in self.problems),
            previous=self.previous.model_dump_json(),
        )


class OpenAIPlanModel:
    def __init__(self, client: openai.OpenAI, model: str, reasoning_effort: str | None = None):
        self._client = client
        self._model = model
        self._reasoning = {"effort": reasoning_effort} if reasoning_effort else openai.omit

    def extract(
        self, image: PreparedImage, feedback: Feedback | None = None, hint: str | None = None
    ) -> FloorExtraction:
        size = f"The image is {image.width} x {image.height} pixels."
        context = f" {hint}" if hint else ""
        content: list[ResponseInputContentParam] = [
            {"type": "input_text", "text": f"Read this floor plan. {size}{context}"},
            {"type": "input_image", "image_url": image.url, "detail": "high"},
        ]
        return self._parse(EXTRACT_INSTRUCTIONS, content, feedback, FloorExtraction)

    def extract_fixtures(self, image: PreparedImage) -> FixtureExtraction:
        size = f"The image is {image.width} x {image.height} pixels."
        content: list[ResponseInputContentParam] = [
            {"type": "input_text", "text": f"List the furniture drawn on this plan. {size}"},
            {"type": "input_image", "image_url": image.url, "detail": "high"},
        ]
        return self._parse(FIXTURE_INSTRUCTIONS, content, None, FixtureExtraction)

    def furnish(self, rooms: list[RoomBrief], feedback: Feedback | None = None) -> FurnishPlan:
        listed = "\n".join(room.model_dump_json() for room in rooms)
        content: list[ResponseInputContentParam] = [
            {"type": "input_text", "text": f"Furnish these rooms:\n{listed}"}
        ]
        return self._parse(FURNISH_INSTRUCTIONS, content, feedback, FurnishPlan)

    def read_sheet(self, image: PreparedImage) -> SheetReading:
        size = f"The image is {image.width} x {image.height} pixels."
        content: list[ResponseInputContentParam] = [
            {"type": "input_text", "text": f"List the drawings on this sheet. {size}"},
            {"type": "input_image", "image_url": image.url, "detail": "high"},
        ]
        return self._parse(SHEET_INSTRUCTIONS, content, None, SheetReading)

    def read_details(self, drawings: list[tuple[str, PreparedImage]]) -> BuildingDetails:
        content: list[ResponseInputContentParam] = [
            {"type": "input_text", "text": "Report what these drawings say about the building."}
        ]
        for title, image in drawings:
            content += [
                {"type": "input_text", "text": title},
                {"type": "input_image", "image_url": image.url, "detail": "high"},
            ]
        return self._parse(DETAIL_INSTRUCTIONS, content, None, BuildingDetails)

    def review(
        self,
        drawing: PreparedImage,
        overlay: PreparedImage,
        reading: FloorExtraction,
        doubts: list[str],
        hint: str,
    ) -> FloorRevision:
        text = REVIEW_TEMPLATE.format(
            hint=hint,
            width=drawing.width,
            height=drawing.height,
            reading=reading.model_dump_json(),
            doubts="\n".join(f"- {d}" for d in doubts) or "- none",
        )
        content: list[ResponseInputContentParam] = [
            {"type": "input_text", "text": text},
            {"type": "input_image", "image_url": drawing.url, "detail": "high"},
            {"type": "input_image", "image_url": overlay.url, "detail": "high"},
        ]
        return self._parse(REVIEW_INSTRUCTIONS, content, None, FloorRevision)

    def edit(
        self, floor: FloorSpec, instruction: str, feedback: Feedback | None = None
    ) -> FloorSpec:
        content: list[ResponseInputContentParam] = [
            {"type": "input_text", "text": f"Current plan:\n{floor.model_dump_json()}"},
            {"type": "input_text", "text": f"Instruction: {instruction}"},
        ]
        return self._parse(EDIT_INSTRUCTIONS, content, feedback, FloorSpec)

    def converse(
        self,
        instructions: str,
        transcript: Sequence[Any],
        tools: Sequence[ToolSpec],
        on_text: Callable[[str], None],
        only_talk: bool = False,
    ) -> ModelReply:
        """One reply in a conversation, passing on its text as it is written."""
        text = ""
        try:
            with self._client.responses.stream(
                model=self._model,
                instructions=instructions,
                input=list(transcript),
                tools=[_function(tool) for tool in tools],
                tool_choice="none" if only_talk else "auto",
                reasoning=self._reasoning,
            ) as stream:
                for event in stream:
                    if event.type == "response.output_text.delta":
                        text += event.delta
                        on_text(text)
                response = stream.get_final_response()
        except openai.APIError as exc:
            raise ModelError(f"The language model request failed: {exc.message}") from exc
        calls = [
            ToolCall(item.call_id, item.name, json.loads(item.arguments))
            for item in response.output
            if item.type == "function_call"
        ]
        if not text and not calls:
            raise ModelError("The language model did not answer.")
        return ModelReply(text, calls, [_as_input(item) for item in response.output])

    def _parse[T: BaseModel](
        self,
        instructions: str,
        content: list[ResponseInputContentParam],
        feedback: Feedback | None,
        answer: type[T],
    ) -> T:
        if feedback:
            content = [*content, {"type": "input_text", "text": feedback.as_text()}]
        try:
            response = self._client.responses.parse(
                model=self._model,
                instructions=instructions,
                input=[{"role": "user", "content": content}],
                text_format=answer,
                reasoning=self._reasoning,
            )
        except openai.APIError as exc:
            raise ModelError(f"The language model request failed: {exc.message}") from exc

        if response.output_parsed is None:
            raise ModelError("The language model did not return a plan.")
        return response.output_parsed


def _function(tool: ToolSpec) -> FunctionToolParam:
    return {
        "type": "function",
        "name": tool.name,
        "description": tool.description,
        "parameters": to_strict_json_schema(tool.arguments),
        "strict": True,
    }


def _as_input(item: BaseModel) -> dict[str, Any]:
    """A piece of a reply in the form it is sent back in, without what the SDK added to it."""
    return item.model_dump(exclude_none=True, exclude={"parsed_arguments": True})
