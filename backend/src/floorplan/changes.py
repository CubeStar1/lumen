"""What is different between two versions of a plan, room by room and in plain words."""

import math
from collections import Counter
from collections.abc import Iterator
from enum import StrEnum

from pydantic import BaseModel

from floorplan.geometry.openings import rooms_beside
from floorplan.models import (
    FixtureSpec,
    LevelGeometry,
    OpeningSpec,
    OpeningType,
    PlanResponse,
    Room,
)
from floorplan.names import label, room_name

MOVED = 0.15
RESIZED = 0.1
TURNED = 5
WHOLE_PLAN = "Whole plan"
OPENING_NAMES = {
    OpeningType.DOOR: "Door",
    OpeningType.SLIDING_DOOR: "Sliding door",
    OpeningType.WINDOW: "Window",
    OpeningType.OPENING: "Open doorway",
}


class ChangeKind(StrEnum):
    ADDED = "added"
    REMOVED = "removed"
    CHANGED = "changed"


class Change(BaseModel):
    kind: ChangeKind
    label: str


class RoomChanges(BaseModel):
    title: str
    level: int
    room: str | None = None
    """The room's id, or None if it is gone or the changes belong to no room."""
    items: list[Change]

    def as_text(self) -> str:
        return f"{self.title}: " + ", ".join(f"{i.label} ({i.kind})" for i in self.items)


def compare(before: PlanResponse, after: PlanResponse) -> list[RoomChanges]:
    old = {level.index: i for i, level in enumerate(before.spec.levels)}
    changes: list[RoomChanges] = []
    for index, level in enumerate(after.spec.levels):
        if level.index in old:
            changes += _level_changes(before, old[level.index], after, index)
    if not changes and after.spec != before.spec:
        layout = Change(kind=ChangeKind.CHANGED, label="Walls and layout")
        changes = [RoomChanges(title=WHOLE_PLAN, level=after.spec.levels[0].index, items=[layout])]
    return changes


def _level_changes(
    before: PlanResponse, old_index: int, after: PlanResponse, new_index: int
) -> list[RoomChanges]:
    old, new = before.geometry.levels[old_index], after.geometry.levels[new_index]
    old_floor = before.spec.levels[old_index].floor
    new_floor = after.spec.levels[new_index].floor
    old_rooms, new_rooms = _by_id(old.rooms), _by_id(new.rooms)

    found: dict[str | None, list[Change]] = {r.id: [] for r in new.rooms}
    found |= {room_id: [] for room_id in old_rooms if room_id not in new_rooms}
    found[None] = []
    for room_id, room in new_rooms.items():
        found[room_id] += _room_changes(old_rooms.get(room_id), room)
    for room_id in [r for r in old_rooms if r not in new_rooms]:
        found[room_id].append(Change(kind=ChangeKind.REMOVED, label="Room"))

    resized = {
        room_id
        for room_id, room in new_rooms.items()
        if room_id not in old_rooms or abs(old_rooms[room_id].area - room.area) >= RESIZED
    }
    for room_id, change in _opening_changes(
        _placed_openings(old, old_floor.openings), _placed_openings(new, new_floor.openings)
    ):
        if change.kind != ChangeKind.CHANGED or room_id not in resized:
            found[room_id if room_id in found else None].append(change)
    for room_id, change in _fixture_changes(
        _placed_fixtures(old, old_floor.fixtures), _placed_fixtures(new, new_floor.fixtures)
    ):
        found[room_id if room_id in found else None].append(change)

    names = {r.id: room_name(r.name) for r in [*old.rooms, *new.rooms]}
    return [
        RoomChanges(
            title=names.get(room_id, WHOLE_PLAN),
            level=new.index,
            room=room_id if room_id in new_rooms else None,
            items=_counted(items),
        )
        for room_id, items in found.items()
        if items
    ]


def _room_changes(old: Room | None, new: Room) -> Iterator[Change]:
    if old is None:
        yield Change(kind=ChangeKind.ADDED, label="Room")
        return
    if old.name != new.name:
        yield Change(kind=ChangeKind.CHANGED, label=f"Was {room_name(old.name)}")
    if old.type != new.type:
        yield Change(kind=ChangeKind.CHANGED, label=f"Type: {new.type.value}")
    if abs(old.area - new.area) >= RESIZED:
        yield Change(kind=ChangeKind.CHANGED, label=f"{old.area:.1f} → {new.area:.1f} m²")


Placed = dict[str, tuple[str | None, OpeningSpec | FixtureSpec]]


def _opening_changes(old: Placed, new: Placed) -> Iterator[tuple[str | None, Change]]:
    for item_id, (room, opening) in new.items():
        name = OPENING_NAMES[opening.type]
        if item_id not in old:
            yield room, Change(kind=ChangeKind.ADDED, label=name)
            continue
        before = old[item_id][1]
        if before.type != opening.type:
            yield room, Change(kind=ChangeKind.CHANGED, label=f"{name} instead")
        elif abs(before.width - opening.width) >= RESIZED:
            yield room, Change(kind=ChangeKind.CHANGED, label=f"{name} {opening.width:.1f} m wide")
        elif _has_moved(before, opening):
            yield room, Change(kind=ChangeKind.CHANGED, label=f"{name} moved")
    for room, opening in [item for item_id, item in old.items() if item_id not in new]:
        yield room, Change(kind=ChangeKind.REMOVED, label=OPENING_NAMES[opening.type])


def _fixture_changes(old: Placed, new: Placed) -> Iterator[tuple[str | None, Change]]:
    for item_id, (room, piece) in new.items():
        before = old.get(item_id)
        if before is None or before[1].type != piece.type:
            yield room, Change(kind=ChangeKind.ADDED, label=label(piece.type))
        elif _has_moved(before[1], piece) or _has_turned(before[1], piece):
            yield room, Change(kind=ChangeKind.CHANGED, label=f"{label(piece.type)} moved")
    for item_id, (room, piece) in old.items():
        if item_id not in new or new[item_id][1].type != piece.type:
            yield room, Change(kind=ChangeKind.REMOVED, label=label(piece.type))


def _has_moved(before: OpeningSpec | FixtureSpec, after: OpeningSpec | FixtureSpec) -> bool:
    a, b = before.position, after.position
    return math.hypot(a.x - b.x, a.y - b.y) >= MOVED


def _has_turned(before: FixtureSpec, after: FixtureSpec) -> bool:
    return abs((after.rotation - before.rotation + 180) % 360 - 180) >= TURNED


def _placed_openings(level: LevelGeometry, openings: list[OpeningSpec]) -> Placed:
    """The openings that made it onto a wall, each under the first room it belongs to."""
    beside = rooms_beside(level.rooms, level.walls)
    return {o.id: (next(iter(beside[o.id]), None), o) for o in openings if o.id in beside}


def _placed_fixtures(level: LevelGeometry, fixtures: list[FixtureSpec]) -> Placed:
    rooms = {f.id: f.room for f in level.fixtures}
    return {f.id: (rooms.get(f.id), f) for f in fixtures}


def _by_id(rooms: list[Room]) -> dict[str, Room]:
    return {room.id: room for room in rooms}


def _counted(items: list[Change]) -> list[Change]:
    """The changes with repeats folded together: "Nightstand × 2"."""
    counts = Counter((item.kind, item.label) for item in items)
    return [
        Change(kind=kind, label=f"{text} × {n}" if n > 1 else text)
        for (kind, text), n in counts.items()
    ]
