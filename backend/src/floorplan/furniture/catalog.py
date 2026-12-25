"""Real-world sizes of furniture and fittings, in metres.

Plans never print a sofa's size and never draw heights, so what is drawn is held to a plausible
range, and suggested pieces take their size from here.
"""

from dataclasses import dataclass

from floorplan.models import FixtureType


@dataclass(frozen=True)
class Item:
    size: tuple[float, float, float]
    """Default width, depth and height."""
    widths: tuple[float, float]
    depths: tuple[float, float]
    against_wall: bool = False
    clearance: float = 0.0
    """Free floor needed in front to use the piece."""
    surround: float = 0.0
    """Free floor needed on every side, for tables with chairs."""

    @property
    def height(self) -> float:
        return self.size[2]


T = FixtureType

CATALOG: dict[FixtureType, Item] = {
    T.BED_SINGLE: Item((1.0, 2.05, 1.0), (0.85, 1.25), (1.85, 2.2), True, clearance=0.5),
    T.BED_DOUBLE: Item((1.65, 2.1, 1.1), (1.35, 2.05), (1.9, 2.25), True, clearance=0.5),
    T.WARDROBE: Item((1.6, 0.6, 2.1), (0.8, 3.6), (0.45, 0.75), True, clearance=0.6),
    T.NIGHTSTAND: Item((0.45, 0.4, 0.85), (0.3, 0.6), (0.3, 0.5), True),
    T.DRESSER: Item((1.2, 0.45, 0.8), (0.7, 1.8), (0.35, 0.6), True, clearance=0.5),
    T.SOFA: Item((2.1, 0.9, 0.8), (1.3, 3.2), (0.75, 1.1), True, clearance=0.4),
    T.ARMCHAIR: Item((0.85, 0.85, 0.8), (0.65, 1.05), (0.65, 1.0), clearance=0.3),
    T.COFFEE_TABLE: Item((1.1, 0.6, 0.4), (0.6, 1.5), (0.45, 1.0)),
    T.TV_UNIT: Item((1.7, 0.4, 1.25), (1.0, 2.6), (0.3, 0.55), True, clearance=0.6),
    T.BOOKSHELF: Item((0.9, 0.32, 1.9), (0.5, 2.4), (0.22, 0.45), True, clearance=0.5),
    T.RUG: Item((2.4, 1.7, 0.015), (1.0, 4.0), (0.8, 3.2)),
    T.DINING_TABLE: Item((1.6, 0.9, 0.75), (0.8, 2.8), (0.7, 1.3), surround=0.45),
    T.CHAIR: Item((0.45, 0.5, 0.85), (0.4, 0.55), (0.4, 0.6)),
    T.DESK: Item((1.3, 0.6, 0.9), (0.9, 2.0), (0.5, 0.9), True, clearance=0.7),
    T.OFFICE_CHAIR: Item((0.62, 0.62, 1.05), (0.5, 0.7), (0.5, 0.7)),
    T.KITCHEN_COUNTER: Item((2.4, 0.6, 0.9), (0.4, 6.0), (0.5, 0.75), True, clearance=0.9),
    T.KITCHEN_ISLAND: Item((1.8, 0.9, 0.9), (1.0, 3.0), (0.6, 1.2), surround=0.8),
    T.FRIDGE: Item((0.75, 0.7, 1.8), (0.55, 1.0), (0.55, 0.8), True, clearance=0.7),
    T.STOVE: Item((0.6, 0.6, 0.92), (0.5, 0.95), (0.5, 0.7), True, clearance=0.8),
    T.SINK: Item((0.6, 0.45, 1.15), (0.4, 1.0), (0.35, 0.6), True, clearance=0.6),
    T.TOILET: Item((0.38, 0.68, 0.8), (0.34, 0.5), (0.55, 0.78), True, clearance=0.5),
    T.WASHBASIN: Item((0.6, 0.46, 1.05), (0.4, 1.6), (0.35, 0.6), True, clearance=0.55),
    T.BATHTUB: Item((1.7, 0.75, 0.75), (1.4, 1.9), (0.65, 0.95), True, clearance=0.5),
    T.SHOWER: Item((0.9, 0.9, 2.1), (0.7, 1.6), (0.7, 1.2), True, clearance=0.4),
    T.WASHING_MACHINE: Item((0.6, 0.6, 0.85), (0.5, 0.7), (0.5, 0.7), True, clearance=0.6),
    T.CAR: Item((1.8, 4.4, 1.45), (1.6, 2.0), (3.6, 5.0)),
    T.PLANT: Item((0.5, 0.5, 1.2), (0.25, 1.0), (0.25, 1.0)),
    T.OTHER: Item((0.6, 0.5, 0.6), (0.2, 3.0), (0.2, 2.0)),
}

COUNTERS = (T.KITCHEN_COUNTER, T.KITCHEN_ISLAND)
INSETS = (T.SINK, T.STOVE)
KITCHEN_RUN = (T.KITCHEN_COUNTER, T.FRIDGE, T.STOVE, T.SINK, T.WASHING_MACHINE)


def default_seats(width: float) -> int:
    return 4 if width < 1.5 else 6 if width < 2.1 else 8
