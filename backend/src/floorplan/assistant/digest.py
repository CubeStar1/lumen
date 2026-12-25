"""Describes a plan to the assistant: the whole home in brief, or one room in detail."""

from datetime import date

from pydantic import BaseModel
from shapely.geometry import Point as ShapelyPoint
from shapely.geometry import Polygon

from floorplan.assistant.workbench import Workbench, ref
from floorplan.furniture.furnish import describe
from floorplan.furniture.shell import Side
from floorplan.geometry.build import build_walls
from floorplan.geometry.openings import rooms_beside
from floorplan.geometry.vec import Vec, sub, vec
from floorplan.models import EXTERIOR, LevelSpec, OpeningType, Point, RoomSpec
from floorplan.names import room_name
from floorplan.sun.report import TYPICAL_DAY, sunlight
from floorplan.vastu.report import check, zone_at
from floorplan.vastu.rules import RULES

OUTSIDE = "outside"
PROBE = 0.35


class OpeningView(BaseModel):
    id: str
    type: OpeningType
    centre: float
    """Share of the wall, from its start."""
    width: float


class WallView(BaseModel):
    index: int
    side: str
    length: float
    open: bool
    beyond: str
    start: Point
    end: Point
    openings: list[OpeningView]


class PieceView(BaseModel):
    id: str
    type: str
    centre: Point
    width: float
    depth: float
    faces: str


class RoomView(BaseModel):
    """A room up close, in metres from its own top-left corner."""

    id: str
    name: str
    type: str
    area: float
    walls: list[WallView]
    furniture: list[PieceView]


def overview(bench: Workbench) -> str:
    return "\n".join(_level_lines(bench, level) for level in bench.spec.levels)


def _level_lines(bench: Workbench, level: LevelSpec) -> str:
    floor = level.floor
    names = {r.id: room_name(r.name) for r in floor.rooms}
    beside = rooms_beside(floor.rooms, build_walls(floor, level.roof)[0])
    lines = [f'Level {level.index}, "{floor.name}", ceiling {floor.height:.1f} m:']
    for room in floor.rooms:
        if len(room.polygon) < 3:
            continue
        shape = Polygon([vec(p) for p in room.polygon])
        x0, y0, x1, y1 = shape.bounds
        doors, windows = [], []
        for opening in floor.openings:
            if room.id not in beside.get(opening.id, []):
                continue
            if opening.type == OpeningType.WINDOW:
                windows.append(ref(level, opening.id))
            else:
                other = next((names[r] for r in beside[opening.id] if r != room.id), OUTSIDE)
                doors.append(f"{ref(level, opening.id)} to {other}")
        pieces = [
            f"{ref(level, f.id)} {f.type.value}" for f in bench.furniture_in(level.floor, room)
        ]
        lines.append(
            f"- {ref(level, room.id)} {room_name(room.name)} ({room.type.value}"
            f"{', outdoor' if room.outdoor else ''}), {shape.area:.1f} m2, "
            f"x {x0:.1f} to {x1:.1f}, y {y0:.1f} to {y1:.1f}. "
            f"Doors: {_joined(doors)}. Windows: {_joined(windows)}. Furniture: {_joined(pieces)}."
        )
    if floor.stairs:
        lines.append(f"- {len(floor.stairs)} staircase(s)")
    return "\n".join(lines)


def _joined(parts: list[str]) -> str:
    return ", ".join(parts) or "none"


def room_view(bench: Workbench, level: LevelSpec, room: RoomSpec) -> RoomView:
    shell = bench.shell(level, room)
    brief = describe([shell])[0]
    positions = {o.id: vec(o.position) for o in level.floor.openings}
    built = [o for w in build_walls(level.floor, level.roof)[0] for o in w.openings]
    walls = []
    for index, side in enumerate(shell.sides):
        openings = [
            OpeningView(
                id=ref(level, o.id),
                type=o.type,
                centre=round(_along(side, positions[o.id]) / side.length, 2),
                width=round(o.width, 2),
            )
            for o in built
            if _is_on(side, positions[o.id])
        ]
        walls.append(
            WallView(
                index=index,
                side=_side_name(side.inward, outward=True),
                length=brief.walls[index].length,
                open=side.open,
                beyond=beyond(level, side, 0.5)[1],
                start=brief.walls[index].start,
                end=brief.walls[index].end,
                openings=openings,
            )
        )
    furniture = []
    for piece in bench.furniture_in(level.floor, room):
        x, y = sub(vec(piece.position), shell.origin)
        furniture.append(
            PieceView(
                id=ref(level, piece.id),
                type=piece.type,
                centre=Point(x=round(x, 2), y=round(y, 2)),
                width=round(piece.width, 2),
                depth=round(piece.depth, 2),
                faces=FACINGS[round(piece.rotation / 90) % 4],
            )
        )
    return RoomView(
        id=ref(level, room.id),
        name=room_name(room.name),
        type=room.type,
        area=round(Polygon([vec(p) for p in room.polygon]).area, 1),
        walls=walls,
        furniture=furniture,
    )


FACINGS = ("right", "bottom", "left", "top")


def vastu_view(bench: Workbench) -> str:
    """The home as it is now against the rules of Vastu, and the rules themselves."""
    report = check(bench.result().geometry, bench.orientation)
    lines = []
    if report.top is None:
        lines.append(
            "The compass direction of this home is not known yet, so nothing can be checked. The "
            "user can set it with the Vastu button under the model."
        )
    else:
        top, right = zone_at(report.top), zone_at((report.top + 90) % 360)
        lines.append(f"The top of the drawing points {top.spoken}, its right {right.spoken}.")
    for found in report.findings:
        name = f"{found.level}:{found.room} {found.title}" if found.room else found.title
        verb = "opens" if found.room is None else "is in the"
        line = f"- {name} ({found.subject}) {verb} {found.zone_name}: {found.rating}."
        if found.close_call is not None:
            near = found.close_call
            line += f" Only {near.degrees} degrees from the {near.name}, which is {near.rating}."
        lines.append(line)
    lines.append("Where things belong; any other direction is acceptable:")
    for subject, rule in RULES.items():
        good, poor = (", ".join(z.spoken for z in zones) for zones in (rule.good, rule.poor))
        lines.append(f"- {subject}: best {good}; avoid {poor}.")
    return "\n".join(lines)


def sun_view(bench: Workbench, month: int | None) -> str:
    """When the sun shines into the rooms of the home as it is now."""
    today = date.today()
    day = date(today.year, month, TYPICAL_DAY) if month else today
    top = bench.orientation.top if bench.orientation else None
    report = sunlight(bench.result().geometry, top, bench.city, day)
    lines = [
        f"In {report.city.name} on {day.day} {day:%B} the sun is up "
        f"from {_clock(report.sunrise)} to {_clock(report.sunset)}."
    ]
    if report.top is None:
        lines.append(
            "The compass direction of this home is not known yet, so nothing more can be said. The "
            "user can set it with the Sunlight button under the model."
        )
        return "\n".join(lines)
    for room in report.rooms:
        faces = f"windows face {', '.join(room.faces)}" if room.faces else "no outside window"
        times = ", ".join(f"{_clock(s.start)} to {_clock(s.end)}" for s in room.spans)
        hours = " ".join(f"{h:g}" for h in room.months)
        lines.append(
            f"- {room.level}:{room.room} {room.name}: {faces}; "
            f"direct sun {times or 'never that day'}; hours a day January to December: {hours}."
        )
    lines.append("Other buildings, trees and the shade of balconies are not counted.")
    return "\n".join(lines)


def _clock(minute: int) -> str:
    return f"{minute // 60:02d}:{minute % 60:02d}"


def beyond(level: LevelSpec, side: Side, along: float) -> tuple[str, str]:
    """The id and name of what lies behind a side at a share of its length."""
    spot = ShapelyPoint(side.at(along * side.length, -PROBE))
    for room in level.floor.rooms:
        if len(room.polygon) >= 3 and Polygon([vec(p) for p in room.polygon]).covers(spot):
            return (EXTERIOR if room.outdoor else room.id), room_name(room.name)
    return EXTERIOR, OUTSIDE


def _side_name(direction: Vec, outward: bool = False) -> str:
    x, y = (-direction[0], -direction[1]) if outward else direction
    if abs(x) >= abs(y):
        return "right" if x > 0 else "left"
    return "bottom" if y > 0 else "top"


def _along(side: Side, position: Vec) -> float:
    offset, axis = sub(position, side.start), sub(side.end, side.start)
    return (offset[0] * axis[0] + offset[1] * axis[1]) / side.length


def _is_on(side: Side, position: Vec) -> bool:
    offset = sub(position, side.start)
    aside = abs(offset[0] * side.inward[0] + offset[1] * side.inward[1])
    return aside <= PROBE and 0 <= _along(side, position) <= side.length
