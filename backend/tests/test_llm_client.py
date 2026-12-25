"""The OpenAI client against a local stand-in for its streaming API."""

import json
import threading
from http.server import BaseHTTPRequestHandler, HTTPServer

import openai
import pytest

from floorplan.assistant.agent import SPECS
from floorplan.llm.client import OpenAIPlanModel

CALL = {
    "type": "function_call",
    "id": "fc_1",
    "call_id": "call_1",
    "name": "look_at_room",
    "arguments": '{"room":"0:r1"}',
    "status": "completed",
}
THOUGHT = {"type": "reasoning", "id": "rs_1", "summary": []}


def text_item(text: str) -> dict:
    content = [{"type": "output_text", "text": text, "annotations": []}]
    return {
        "type": "message",
        "id": "msg_1",
        "role": "assistant",
        "status": "completed",
        "content": content,
    }


def response(output: list[dict], status: str) -> dict:
    return {
        "id": "resp_1",
        "object": "response",
        "created_at": 0,
        "model": "test",
        "status": status,
        "output": output,
        "parallel_tool_calls": True,
        "tool_choice": "auto",
        "tools": [],
    }


def events(output: list[dict]) -> list[dict]:
    """What the API sends for a reply made of these items."""
    sent = [{"type": "response.created", "response": response([], "in_progress")}]
    for index, item in enumerate(output):
        where = {"output_index": index, "item_id": item["id"]}
        empty = {**item, "content": []} if item["type"] == "message" else item
        sent.append({"type": "response.output_item.added", "output_index": index, "item": empty})
        if item["type"] == "message":
            part = {"type": "output_text", "text": "", "annotations": []}
            sent.append(
                {"type": "response.content_part.added", "content_index": 0, "part": part, **where}
            )
            for word in item["content"][0]["text"].split(" "):
                delta = {"type": "response.output_text.delta", "content_index": 0, "delta": word}
                sent.append({**delta, "logprobs": [], **where})
        sent.append({"type": "response.output_item.done", "output_index": index, "item": item})
    sent.append({"type": "response.completed", "response": response(output, "completed")})
    return [{**event, "sequence_number": i} for i, event in enumerate(sent)]


@pytest.fixture
def api():
    """A server that answers with `server.output` and remembers what it was asked."""

    class Handler(BaseHTTPRequestHandler):
        def do_POST(self):
            body = self.rfile.read(int(self.headers["Content-Length"]))
            self.server.asked = json.loads(body)
            self.send_response(200)
            self.send_header("Content-Type", "text/event-stream")
            self.end_headers()
            for event in events(self.server.output):
                data = f"event: {event['type']}\ndata: {json.dumps(event)}\n\n"
                self.wfile.write(data.encode())

        def log_message(self, *_):
            pass

    server = HTTPServer(("127.0.0.1", 0), Handler)
    threading.Thread(target=server.serve_forever, daemon=True).start()
    yield server
    server.shutdown()


def converse(api, output, transcript, only_talk=False):
    api.output = output
    url = f"http://127.0.0.1:{api.server_port}/v1"
    model = OpenAIPlanModel(openai.OpenAI(api_key="test", base_url=url), "test")
    heard: list[str] = []
    return model.converse("Be kind.", transcript, SPECS, heard.append, only_talk), heard


def test_tool_calls_come_back_and_can_be_answered(api):
    question = {"role": "user", "content": "Hello"}
    reply, _ = converse(api, [THOUGHT, CALL], [question])

    assert [(c.id, c.name, c.arguments) for c in reply.calls] == [
        ("call_1", "look_at_room", {"room": "0:r1"})
    ]
    assert {t["name"] for t in api.asked["tools"]} >= {"add_furniture", "move_wall", "ask_user"}

    answer = {"type": "function_call_output", "call_id": "call_1", "output": "{}"}
    converse(api, [text_item("Done")], [question, *reply.transcript, answer], only_talk=True)

    assert api.asked["input"] == [question, THOUGHT, CALL, answer]
    assert api.asked["tool_choice"] == "none"


def test_text_is_passed_on_as_it_is_written(api):
    reply, heard = converse(api, [text_item("It fits")], [])

    assert heard == ["It", "Itfits"]
    assert reply.calls == []
    assert reply.transcript[0]["content"][0]["text"] == "It fits"
