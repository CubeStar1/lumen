"""Where rooms belong by Vastu Shastra. Sources differ on the details; these are the placements most
of them share. Every direction that is not listed for a kind of room is acceptable."""

import re
from dataclasses import dataclass
from enum import StrEnum

from floorplan.models import RoomType


class Zone(StrEnum):
    NORTH = "N"
    NORTH_EAST = "NE"
    EAST = "E"
    SOUTH_EAST = "SE"
    SOUTH = "S"
    SOUTH_WEST = "SW"
    WEST = "W"
    NORTH_WEST = "NW"
    CENTRE = "C"

    @property
    def spoken(self) -> str:
        return ZONE_NAMES[self]


ZONE_NAMES = {
    Zone.NORTH: "north",
    Zone.NORTH_EAST: "north-east",
    Zone.EAST: "east",
    Zone.SOUTH_EAST: "south-east",
    Zone.SOUTH: "south",
    Zone.SOUTH_WEST: "south-west",
    Zone.WEST: "west",
    Zone.NORTH_WEST: "north-west",
    Zone.CENTRE: "centre",
}
ELEMENTS = {
    Zone.NORTH_EAST: "water",
    Zone.SOUTH_EAST: "fire",
    Zone.SOUTH_WEST: "earth",
    Zone.NORTH_WEST: "air",
    Zone.CENTRE: "space",
}


class Rating(StrEnum):
    GOOD = "good"
    FAIR = "fair"
    POOR = "poor"


class Subject(StrEnum):
    """What a rule is about. Finer than a room's type: the main bedroom has a place of its own."""

    MAIN_DOOR = "main door"
    MAIN_BEDROOM = "main bedroom"
    BEDROOM = "bedroom"
    KITCHEN = "kitchen"
    LIVING = "living room"
    DINING = "dining room"
    BATHROOM = "bathroom"
    PRAYER = "pooja room"
    STUDY = "study"
    STAIRCASE = "staircase"
    STORE = "store"
    UTILITY = "utility room"
    GARAGE = "garage"
    BALCONY = "balcony"


@dataclass(frozen=True)
class Rule:
    good: tuple[Zone, ...]
    poor: tuple[Zone, ...]
    reason: str

    def rate(self, zone: Zone) -> Rating:
        if zone in self.good:
            return Rating.GOOD
        return Rating.POOR if zone in self.poor else Rating.FAIR


def _rule(good: str, poor: str, reason: str) -> Rule:
    return Rule(tuple(map(Zone, good.split())), tuple(map(Zone, poor.split())), reason)


RULES = {
    Subject.MAIN_DOOR: _rule(
        "N NE E", "S SW", "A main door that opens to the north or east lets in the morning light."
    ),
    Subject.MAIN_BEDROOM: _rule(
        "SW",
        "NE SE C",
        "The south-west stands for earth and stability, which suits the main bedroom.",
    ),
    Subject.BEDROOM: _rule(
        "S W NW", "NE SE C", "Bedrooms suit the calmer south, west and north-west."
    ),
    Subject.KITCHEN: _rule(
        "SE", "N NE SW C", "The south-east belongs to fire, so it is the place for cooking."
    ),
    Subject.LIVING: _rule("N NE E", "SW", "Living rooms suit the open, bright north and east."),
    Subject.DINING: _rule("W E", "SW", "Dining rooms suit the west, or the east."),
    Subject.BATHROOM: _rule(
        "W NW",
        "N NE SW C",
        "Bathrooms suit the west and north-west, away from the north-east and the centre.",
    ),
    Subject.PRAYER: _rule(
        "NE", "S SE SW", "The north-east is the most sacred direction, kept for prayer."
    ),
    Subject.STUDY: _rule("N NE E W", "C", "Studies suit the north, east and west."),
    Subject.STAIRCASE: _rule(
        "S SW W", "NE C", "Stairs are heavy, so they suit the south and west, never the centre."
    ),
    Subject.STORE: _rule("SW W NW", "NE C", "Heavy storage suits the south-west and west."),
    Subject.UTILITY: _rule("NW SE", "NE SW C", "Washing and machines suit the north-west."),
    Subject.GARAGE: _rule("NW SE", "NE SW C", "Garages suit the north-west and south-east."),
    Subject.BALCONY: _rule("N NE E", "S SW", "Balconies suit the north and east, for the light."),
}

BY_TYPE = {
    RoomType.BEDROOM: Subject.BEDROOM,
    RoomType.KITCHEN: Subject.KITCHEN,
    RoomType.LIVING: Subject.LIVING,
    RoomType.DINING: Subject.DINING,
    RoomType.BATHROOM: Subject.BATHROOM,
    RoomType.TOILET: Subject.BATHROOM,
    RoomType.STAIRCASE: Subject.STAIRCASE,
    RoomType.STORE: Subject.STORE,
    RoomType.UTILITY: Subject.UTILITY,
    RoomType.GARAGE: Subject.GARAGE,
    RoomType.BALCONY: Subject.BALCONY,
}
BY_NAME = {
    Subject.PRAYER: re.compile(r"\b(pooja|puja|prayer|mandir|temple)\b", re.IGNORECASE),
    Subject.STUDY: re.compile(r"\b(study|office|library)\b", re.IGNORECASE),
}


def subject_of(kind: RoomType, name: str) -> Subject | None:
    """The rule a room falls under, or None for one that Vastu has no fixed place for."""
    by_name = next((s for s, pattern in BY_NAME.items() if pattern.search(name)), None)
    return by_name or BY_TYPE.get(kind)
