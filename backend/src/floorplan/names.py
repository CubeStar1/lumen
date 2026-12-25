"""How things are called when talking to the user."""

from string import capwords

from floorplan.models import FixtureType

SPECIAL = {
    FixtureType.TV_UNIT: "TV unit",
    FixtureType.BED_SINGLE: "Single bed",
    FixtureType.BED_DOUBLE: "Double bed",
    FixtureType.NIGHTSTAND: "Bedside table",
    FixtureType.OTHER: "Other piece",
}


def label(kind: FixtureType) -> str:
    """A piece's name as people say it, such as "Coffee table"."""
    return SPECIAL.get(kind) or kind.replace("_", " ").capitalize()


def spoken(kind: FixtureType) -> str:
    """The name inside a sentence, with its article: "a coffee table"."""
    name = label(kind)
    name = name if name.startswith("TV") else name.lower()
    return f"{'an' if name[0] in 'aeiou' else 'a'} {name}"


def room_name(name: str) -> str:
    """A room's name as the app shows it, however it is printed on the drawing."""
    return capwords(name)
