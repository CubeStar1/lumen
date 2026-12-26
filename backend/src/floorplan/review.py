"""Checks a floor's reading against its drawing and corrects it.

The reading is drawn over the drawing and shown to the model next to the drawing itself, with what
the pipeline found suspicious. The model answers with corrections only. A wall it adds or moves is
kept only if the drawing has ink along both its faces, and a wall that is plainly drawn can't be
removed, so a round can't make a good reading worse.
"""

import math
from collections.abc import Sequence
from dataclasses import dataclass

import numpy as np
from PIL import Image, ImageDraw, ImageFont
from pydantic import BaseModel, Field

from floorplan.extraction import (
    FloorExtraction,
    PixelOpening,
    PixelRoof,
    PixelRoom,
    PixelStair,
    PixelWall,
)
from floorplan.geometry.vec import Vec, vec
from floorplan.models import Point

DARK = 150
SAMPLE_EVERY = 4
FACE_SLACK = 5
END_SHARE = 0.06
DRAWN = 0.55
PLAINLY_DRAWN = 0.85
SLIPPED = 0.05
DEFAULT_THICKNESS = 16.0
WALL_REACH = 1.5
WALL_COLOUR, OPENING_COLOUR = (220, 30, 30), (20, 80, 230)
STAIR_COLOUR, VOID_COLOUR, ROOM_COLOUR = (0, 140, 60), (150, 40, 190), (170, 100, 0)


class FloorRevision(BaseModel):
    walls: list[PixelWall] = Field(
        description="Walls to add under new ids, and corrected walls under their present id."
    )
    openings: list[PixelOpening] = Field(description="The same for openings.")
    rooms: list[PixelRoom] = Field(description="The same for rooms.")
    stairs: list[PixelStair] = Field(description="The same for stairs.")
    removed: list[str] = Field(description="Ids of walls, openings, rooms and stairs to delete.")
    voids: list[list[Point]] | None = Field(description="All voids if they change, else null.")
    roofs: list[PixelRoof] | None = Field(description="All roofs if they change, else null.")
    notes: str = Field(description="What was wrong, in a sentence or two.")

    @property
    def is_empty(self) -> bool:
        items = (self.walls, self.openings, self.rooms, self.stairs, self.removed)
        return not any(items) and self.voids is None and self.roofs is None


@dataclass(frozen=True)
class Ink:
    """The dark pixels of a drawing."""

    dark: np.ndarray

    @staticmethod
    def of(image: Image.Image) -> "Ink":
        return Ink(np.asarray(image.convert("L")) < DARK)

    def along(self, wall: PixelWall, openings: Sequence[PixelOpening] = ()) -> float:
        """The share of a wall's length that has ink on both sides of its centre line, as the two
        faces of a drawn wall do. Its `openings` interrupt the faces, so they count as drawn."""
        a, b = np.array(vec(wall.start)), np.array(vec(wall.end))
        span = float(np.linalg.norm(b - a))
        if span < SAMPLE_EVERY:
            return 0.0
        along = (b - a) / span
        across = np.array([-along[1], along[0]])
        count = max(3, int(span * (1 - 2 * END_SHARE) / SAMPLE_EVERY))
        spots = a + np.linspace(END_SHARE, 1 - END_SHARE, count)[:, None] * (b - a)
        reach = np.arange(0, (wall.thickness or DEFAULT_THICKNESS) / 2 + FACE_SLACK)
        faces = [
            self._any_dark(spots[:, None, :] + side * reach[None, :, None] * across)
            for side in (1, -1)
        ]
        drawn = faces[0] & faces[1]
        for opening in openings:
            drawn |= np.linalg.norm(spots - vec(opening.position), axis=1) <= opening.width / 2
        return float(np.mean(drawn))

    def _any_dark(self, points: np.ndarray) -> np.ndarray:
        xs = np.clip(np.rint(points[..., 0]).astype(int), 0, self.dark.shape[1] - 1)
        ys = np.clip(np.rint(points[..., 1]).astype(int), 0, self.dark.shape[0] - 1)
        return self.dark[ys, xs].any(axis=1)


def revise(
    reading: FloorExtraction, revision: FloorRevision, ink: Ink
) -> tuple[FloorExtraction, list[str]]:
    """The reading with the corrections the drawing bears out, and what was turned down."""
    refused: list[str] = []
    before = {w.id: w for w in reading.walls}

    walls = dict(before)
    for wall in revision.walls:
        old = before.get(wall.id)
        needed = min(DRAWN, ink.along(old) - SLIPPED) if old else DRAWN
        joins = _joins(wall, [w for i, w in {**before, **walls}.items() if i != wall.id])
        inside = [o for o in revision.openings if o.wall == wall.id] if joins else []
        if ink.along(wall, inside) >= needed:
            walls[wall.id] = wall
        else:
            refused.append(f"wall {wall.id}: there is no wall drawn there")
    for wall_id in [i for i in revision.removed if i in before]:
        rest = [w for i, w in walls.items() if i != wall_id]
        if ink.along(before[wall_id]) >= PLAINLY_DRAWN and not _covered(before[wall_id], rest):
            refused.append(f"removing wall {wall_id}: it is plainly drawn")
        else:
            walls.pop(wall_id, None)

    openings = _merged(reading.openings, revision.openings, revision.removed)
    kept = [o for o in openings if any(_beside(o, w) for w in walls.values())]
    refused += [f"opening {o.id}: it is on no wall" for o in openings if o not in kept]
    updated = {
        "walls": list(walls.values()),
        "openings": kept,
        "rooms": _merged(reading.rooms, revision.rooms, revision.removed),
        "stairs": _merged(reading.stairs, revision.stairs, revision.removed),
    }
    if revision.voids is not None:
        updated["voids"] = revision.voids
    if revision.roofs is not None:
        updated["roofs"] = revision.roofs
    return reading.model_copy(update=updated), refused


def suspicions(reading: FloorExtraction, ink: Ink) -> list[str]:
    """Walls the drawing hardly shows, and openings that are on no wall."""
    found = [
        f"Wall {w.id} has little ink under it: a door swing, a dimension line, or out of place?"
        for w in reading.walls
        if ink.along(w) < DRAWN
    ]
    return found + [
        f"Opening {o.id} is on no wall."
        for o in reading.openings
        if not any(_beside(o, w) for w in reading.walls)
    ]


def overlay(image: Image.Image, reading: FloorExtraction) -> Image.Image:
    """The drawing, paled, with the reading and its ids over it."""
    drawn = Image.blend(image.convert("RGB"), Image.new("RGB", image.size, "white"), 0.45)
    pen = ImageDraw.Draw(drawn)
    font = ImageFont.load_default(size=max(14, round(max(image.size) / 90)))

    def label(at: Vec, text: str, colour: tuple[int, int, int]) -> None:
        pen.text(at, text, fill=colour, font=font, stroke_width=3, stroke_fill="white")

    for void in reading.voids:
        if len(void) >= 3:
            pen.polygon([vec(p) for p in void], outline=VOID_COLOUR, width=3)
            label(vec(void[0]), "void", VOID_COLOUR)
    for wall in reading.walls:
        a, b = vec(wall.start), vec(wall.end)
        pen.line([a, b], fill=WALL_COLOUR, width=3)
        label(((a[0] + b[0]) / 2 + 4, (a[1] + b[1]) / 2 + 2), wall.id, WALL_COLOUR)
    for stair in reading.stairs:
        for flight in stair.flights:
            a, b = vec(flight.start), vec(flight.end)
            pen.line([a, b], fill=STAIR_COLOUR, width=4)
            pen.ellipse([b[0] - 7, b[1] - 7, b[0] + 7, b[1] + 7], fill=STAIR_COLOUR)
        if stair.flights:
            text = f"{stair.id} {stair.direction.value}"
            label(vec(stair.flights[0].start), text, STAIR_COLOUR)
    for opening in reading.openings:
        x, y = vec(opening.position)
        pen.ellipse([x - 8, y - 8, x + 8, y + 8], outline=OPENING_COLOUR, width=4)
        label((x + 10, y - 10), f"{opening.id} {opening.tag or '?'}", OPENING_COLOUR)
    for room in reading.rooms:
        label(vec(room.label), f"{room.id} {room.name}", ROOM_COLOUR)
    return drawn


def _joins(wall: PixelWall, others: list[PixelWall]) -> bool:
    """Whether both ends of a wall meet other walls."""
    reach = DEFAULT_THICKNESS * WALL_REACH
    return all(any(_distance(vec(p), w) <= reach for w in others) for p in (wall.start, wall.end))


def _merged[T: PixelOpening | PixelRoom | PixelStair](
    old: list[T], new: list[T], removed: list[str]
) -> list[T]:
    items = {item.id: item for item in [*old, *new]}
    return [item for item in items.values() if item.id not in removed]


def _beside(opening: PixelOpening, wall: PixelWall) -> bool:
    reach = max(wall.thickness or DEFAULT_THICKNESS, DEFAULT_THICKNESS) * WALL_REACH
    return _distance(vec(opening.position), wall) <= reach


def _covered(wall: PixelWall, others: list[PixelWall]) -> bool:
    """Whether other walls run where this one does."""
    a, b = vec(wall.start), vec(wall.end)
    spots = [
        (a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t) for t in (0.1, 0.3, 0.5, 0.7, 0.9)
    ]
    return all(
        any(_distance(s, w) <= DEFAULT_THICKNESS and _parallel(wall, w) for w in others)
        for s in spots
    )


def _parallel(one: PixelWall, other: PixelWall) -> bool:
    turn = _angle(one) - _angle(other)
    return abs(math.sin(turn)) < 0.1


def _angle(wall: PixelWall) -> float:
    return math.atan2(wall.end.y - wall.start.y, wall.end.x - wall.start.x)


def _distance(spot: Vec, wall: PixelWall) -> float:
    (ax, ay), (bx, by) = vec(wall.start), vec(wall.end)
    dx, dy = bx - ax, by - ay
    square = dx * dx + dy * dy
    share = ((spot[0] - ax) * dx + (spot[1] - ay) * dy) / square if square else 0.0
    share = min(max(share, 0.0), 1.0)
    return math.dist(spot, (ax + share * dx, ay + share * dy))
