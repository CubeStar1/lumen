"""Checks where a home's main door and rooms lie on the compass against the rules of Vastu."""

import math
import re
from collections.abc import Iterator

from pydantic import BaseModel

from floorplan.geometry.openings import rooms_beside
from floorplan.geometry.vec import vec
from floorplan.models import (
    BuildingGeometry,
    LevelGeometry,
    OpeningType,
    Orientation,
    Point,
    Room,
    RoomType,
    Wall,
)
from floorplan.names import room_name
from floorplan.vastu.rules import ELEMENTS, RULES, Rating, Subject, Zone, subject_of

COMPASS = [zone for zone in Zone if zone != Zone.CENTRE]
SECTOR = 360 / len(COMPASS)
CLOSE_CALL = 8
"""Degrees from a neighbouring direction within which a compass could be wrong about it."""
CENTRE_SHARE = 1 / 6
"""How far the centre reaches, as a share of the home's size: the middle square of nine."""
ENTRY_WIDTH = 0.7
WELCOMING = (RoomType.LIVING, RoomType.HALLWAY, RoomType.DINING, RoomType.OTHER)
PRIVATE = (RoomType.KITCHEN, RoomType.UTILITY, RoomType.BATHROOM, RoomType.TOILET, RoomType.STORE)
MAIN = re.compile(r"\b(main|master)\b", re.IGNORECASE)


class Entrance(BaseModel):
    """A door to the outside that could be the main one."""

    id: str
    name: str
    level: int
    position: Point
    facing: float
    """The way out, in degrees clockwise from the top of the drawing."""


class Neighbour(BaseModel):
    """A direction with another verdict that is almost as likely, for all a compass can tell."""

    zone: Zone
    name: str
    degrees: int
    rating: Rating


class Finding(BaseModel):
    title: str
    subject: Subject
    level: int
    room: str | None
    """The room's id, or None for the main door."""
    zone: Zone
    zone_name: str
    element: str | None
    rating: Rating
    reason: str
    good: list[str]
    fair: list[str]
    poor: list[str]
    close_call: Neighbour | None


class VastuReport(BaseModel):
    top: float | None
    """The compass bearing of the top of the drawing, or None until it is set."""
    centre: Point
    door: str | None
    bedroom: str | None
    entrances: list[Entrance]
    findings: list[Finding]
    """The main door and every room with a rule, those to look at first."""


def check(geometry: BuildingGeometry, orientation: Orientation | None) -> VastuReport:
    orientation = orientation or Orientation()
    low, high = _extent(geometry)
    centre = ((low[0] + high[0]) / 2, (low[1] + high[1]) / 2)
    entrances = _entrances(geometry)
    door = _chosen(entrances, orientation.door)
    bedroom = _main_bedroom(geometry, orientation.bedroom)
    findings: list[Finding] = []
    if orientation.top is not None:
        if door is not None:
            bearing = (door.facing + orientation.top) % 360
            findings.append(
                _finding("Main door", Subject.MAIN_DOOR, door.level, None, bearing, False)
            )
        for level, room, subject in _rated_rooms(geometry):
            if ref(level, room) == bedroom:
                subject = Subject.MAIN_BEDROOM
            across, up = room.centroid.x - centre[0], room.centroid.y - centre[1]
            in_centre = (
                abs(across) <= (high[0] - low[0]) * CENTRE_SHARE
                and abs(up) <= (high[1] - low[1]) * CENTRE_SHARE
            )
            bearing = (_clockwise(across, up) + orientation.top) % 360
            title = room_name(room.name)
            findings.append(_finding(title, subject, level.index, room.id, bearing, in_centre))
    worst_first = [Rating.POOR, Rating.FAIR, Rating.GOOD]
    return VastuReport(
        top=orientation.top,
        centre=Point(x=round(centre[0], 3), y=round(centre[1], 3)),
        door=door.id if door else None,
        bedroom=bedroom,
        entrances=entrances,
        findings=sorted(findings, key=lambda f: worst_first.index(f.rating)),
    )


def zone_at(bearing: float) -> Zone:
    return COMPASS[round(bearing / SECTOR) % len(COMPASS)]


def ref(level: LevelGeometry, item: Room) -> str:
    return f"{level.index}:{item.id}"


def _finding(
    title: str, subject: Subject, level: int, room: str | None, bearing: float, in_centre: bool
) -> Finding:
    rule = RULES[subject]
    zone = Zone.CENTRE if in_centre else zone_at(bearing)
    fair = [z for z in Zone if rule.rate(z) == Rating.FAIR]
    placed = {Rating.GOOD: rule.good, Rating.FAIR: fair, Rating.POOR: rule.poor}
    places = {rating: [z.spoken for z in zones] for rating, zones in placed.items()}
    if subject == Subject.MAIN_DOOR:
        places = {rating: [n for n in names if n != "centre"] for rating, names in places.items()}
    return Finding(
        title=title,
        subject=subject,
        level=level,
        room=room,
        zone=zone,
        zone_name=zone.spoken,
        element=ELEMENTS.get(zone),
        rating=rule.rate(zone),
        reason=rule.reason,
        good=places[Rating.GOOD],
        fair=places[Rating.FAIR],
        poor=places[Rating.POOR],
        close_call=None if in_centre else _neighbour(subject, bearing),
    )


def _neighbour(subject: Subject, bearing: float) -> Neighbour | None:
    """The next direction round, if it is close by and would change the verdict."""
    rule = RULES[subject]
    off = (bearing + SECTOR / 2) % SECTOR - SECTOR / 2
    degrees = SECTOR / 2 - abs(off)
    zone = zone_at(bearing + math.copysign(SECTOR, off))
    rating = rule.rate(zone)
    if degrees > CLOSE_CALL or rating == rule.rate(zone_at(bearing)):
        return None
    return Neighbour(zone=zone, name=zone.spoken, degrees=max(1, round(degrees)), rating=rating)


def _rated_rooms(geometry: BuildingGeometry) -> Iterator[tuple[LevelGeometry, Room, Subject]]:
    for level in geometry.levels:
        for room in level.rooms:
            subject = subject_of(room.type, room.name)
            if subject is not None and (not room.outdoor or subject == Subject.BALCONY):
                yield level, room, subject


def _extent(geometry: BuildingGeometry) -> tuple[tuple[float, float], tuple[float, float]]:
    """The corners of the box around the home, without its porches and terraces."""
    indoor = [room for room in geometry.rooms if not room.outdoor] or geometry.rooms
    points = [vec(p) for room in indoor for p in room.polygon]
    xs, ys = [x for x, _ in points], [y for _, y in points]
    return (min(xs), min(ys)), (max(xs), max(ys))


def _entrances(geometry: BuildingGeometry) -> list[Entrance]:
    """The doors out of the lowest floor that has any, the likeliest main door first."""
    for level in sorted(geometry.levels, key=lambda lv: (lv.index < 0, abs(lv.index))):
        found = sorted(_doors_out(level), key=lambda d: d[0], reverse=True)
        if found:
            return [entrance for _, entrance in found]
    return []


def _doors_out(level: LevelGeometry) -> Iterator[tuple[tuple[int, float], Entrance]]:
    rooms = {room.id: room for room in level.rooms}
    beside = rooms_beside(level.rooms, level.walls)
    for wall in level.walls:
        for opening in wall.openings:
            if opening.type == OpeningType.WINDOW or opening.width < ENTRY_WIDTH:
                continue
            sides = [rooms[r] for r in beside.get(opening.id, [])]
            inside = [room for room in sides if not room.outdoor]
            if len(inside) != 1:
                continue
            room = inside[0]
            onto = next((r for r in sides if r.outdoor), None)
            at = _along(wall, opening.offset)
            likely = 1 if room.type in WELCOMING else -1 if room.type in PRIVATE else 0
            likely += opening.type == OpeningType.DOOR
            likely += onto is not None and onto.type == RoomType.PORCH
            likely -= onto is not None and onto.type == RoomType.BALCONY
            entrance = Entrance(
                id=f"{level.index}:{opening.id}",
                name=f"{room_name(room.name)} door",
                level=level.index,
                position=Point(x=round(at[0], 3), y=round(at[1], 3)),
                facing=round(_way_out(wall, at, room), 1),
            )
            yield (likely, opening.width), entrance


def _along(wall: Wall, offset: float) -> tuple[float, float]:
    dx, dy = wall.end.x - wall.start.x, wall.end.y - wall.start.y
    share = offset / math.hypot(dx, dy)
    return wall.start.x + dx * share, wall.start.y + dy * share


def _way_out(wall: Wall, at: tuple[float, float], inside: Room) -> float:
    """The direction away from the room, square to the wall."""
    dx, dy = wall.end.x - wall.start.x, wall.end.y - wall.start.y
    across, up = -dy, dx
    if across * (inside.centroid.x - at[0]) + up * (inside.centroid.y - at[1]) > 0:
        across, up = -across, -up
    return _clockwise(across, up)


def _clockwise(across: float, up: float) -> float:
    return math.degrees(math.atan2(across, up)) % 360


def _chosen(entrances: list[Entrance], wanted: str | None) -> Entrance | None:
    likeliest = entrances[0] if entrances else None
    return next((e for e in entrances if e.id == wanted), likeliest)


def _main_bedroom(geometry: BuildingGeometry, wanted: str | None) -> str | None:
    """The bedroom that was chosen, or else the one called the main one, or the largest."""
    bedrooms = {
        ref(level, room): room
        for level, room, subject in _rated_rooms(geometry)
        if subject == Subject.BEDROOM
    }
    if wanted in bedrooms:
        return wanted
    return max(
        bedrooms,
        key=lambda r: (bool(MAIN.search(bedrooms[r].name)), bedrooms[r].area),
        default=None,
    )
