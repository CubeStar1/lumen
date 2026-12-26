from datetime import datetime
from enum import StrEnum

from pydantic import BaseModel, Field, field_validator

from floorplan.sun.cities import CITIES

EXTERIOR = "exterior"


class RoomType(StrEnum):
    LIVING = "living"
    BEDROOM = "bedroom"
    KITCHEN = "kitchen"
    BATHROOM = "bathroom"
    TOILET = "toilet"
    DINING = "dining"
    HALLWAY = "hallway"
    STAIRCASE = "staircase"
    BALCONY = "balcony"
    PORCH = "porch"
    TERRACE = "terrace"
    UTILITY = "utility"
    STORE = "store"
    GARAGE = "garage"
    OTHER = "other"


class OpeningType(StrEnum):
    DOOR = "door"
    SLIDING_DOOR = "sliding_door"
    WINDOW = "window"
    OPENING = "opening"


class WallKind(StrEnum):
    EXTERIOR = "exterior"
    INTERIOR = "interior"
    PARTITION = "partition"
    LOW = "low"
    PARAPET = "parapet"


class StairDirection(StrEnum):
    UP = "up"
    DOWN = "down"


class FixtureType(StrEnum):
    BED_SINGLE = "bed_single"
    BED_DOUBLE = "bed_double"
    WARDROBE = "wardrobe"
    NIGHTSTAND = "nightstand"
    DRESSER = "dresser"
    SOFA = "sofa"
    ARMCHAIR = "armchair"
    COFFEE_TABLE = "coffee_table"
    TV_UNIT = "tv_unit"
    BOOKSHELF = "bookshelf"
    RUG = "rug"
    DINING_TABLE = "dining_table"
    CHAIR = "chair"
    DESK = "desk"
    OFFICE_CHAIR = "office_chair"
    KITCHEN_COUNTER = "kitchen_counter"
    KITCHEN_ISLAND = "kitchen_island"
    FRIDGE = "fridge"
    STOVE = "stove"
    SINK = "sink"
    TOILET = "toilet"
    WASHBASIN = "washbasin"
    BATHTUB = "bathtub"
    SHOWER = "shower"
    WASHING_MACHINE = "washing_machine"
    CAR = "car"
    PLANT = "plant"
    OTHER = "other"


class FixtureSource(StrEnum):
    DRAWN = "drawn"
    SUGGESTED = "suggested"


class BuildingKind(StrEnum):
    FLOOR = "floor"
    BUILDING = "building"


class Point(BaseModel):
    x: float
    y: float


class RoomSpec(BaseModel):
    id: str
    name: str = Field(description="Label as printed on the plan, e.g. 'Bedroom 2'.")
    type: RoomType
    outdoor: bool = Field(description="True for porches, sit-outs, terraces and open balconies.")
    label: Point | None = Field(description="A point inside the room, or null.")
    polygon: list[Point] = Field(description="Room outline in metres, vertices in order.")
    steps_down: int | None = Field(
        default=None, description="Steps its floor lies below the level's main floor, else null."
    )


class WallSpec(BaseModel):
    id: str
    start: Point
    end: Point
    kind: WallKind
    thickness: float | None = Field(description="Drawn thickness in metres, or null if unclear.")


class OpeningSpec(BaseModel):
    id: str
    type: OpeningType
    wall: str | None = Field(description="Id of the wall the opening is in, or null.")
    rooms: list[str] = Field(
        description=f"The two room ids this opening connects; use '{EXTERIOR}' for the outside."
    )
    position: Point = Field(description="Centre of the opening, on the shared room edge.")
    width: float = Field(description="Clear width in metres.")
    height: float | None = Field(
        default=None, description="Its own height in metres if known, else null."
    )


class FlightSpec(BaseModel):
    start: Point = Field(description="Centre of the bottom step's front edge.")
    end: Point = Field(description="Centre of the top step's back edge.")
    width: float
    risers: int
    via: Point | None = Field(
        description="A point on the centre line of a curved flight, else null."
    )


class LandingSpec(BaseModel):
    polygon: list[Point]


class StairSpec(BaseModel):
    id: str
    direction: StairDirection = Field(description="Whether the stair is drawn going up or down.")
    flights: list[FlightSpec]
    landings: list[LandingSpec]


class ColumnSpec(BaseModel):
    position: Point
    size: float


class RoofSpec(BaseModel):
    """A pitched roof as drawn on the plan of a level above the one it covers."""

    outline: list[Point]
    eaves: list[bool] = Field(
        description="Whether the side from each corner to the next is a free, low edge."
    )
    storeys_down: int = Field(description="0 if it covers the level right below, 1 if one lower.")


class FixtureSpec(BaseModel):
    """A piece of furniture or a fitting, as a rectangle on the floor."""

    id: str
    type: FixtureType
    position: Point = Field(description="Centre of the footprint.")
    width: float = Field(description="Along the back edge, in metres.")
    depth: float = Field(description="From the back edge to the front, in metres.")
    rotation: float = Field(description="Direction the front faces, in degrees: 0 is +x, 90 is +y.")
    seats: int | None = Field(description="Chairs around a dining table, else null.")
    source: FixtureSource = Field(description="suggested only for auto-furnished pieces.")


class FloorSpec(BaseModel):
    name: str = Field(description="Level name, e.g. 'Ground floor'.")
    height: float = Field(description="Floor-to-ceiling height in metres, usually 3.0.")
    derive_walls: bool = Field(
        description=(
            "Keep as given. True: walls follow the room outlines and `walls` lists only stubs and "
            "low walls. False: `walls` lists every wall and rooms are found from them."
        )
    )
    rooms: list[RoomSpec]
    walls: list[WallSpec]
    openings: list[OpeningSpec]
    stairs: list[StairSpec]
    columns: list[ColumnSpec]
    fixtures: list[FixtureSpec] = Field(default_factory=list)
    voids: list[list[Point]] = Field(
        default_factory=list, description="Outlines of areas open to the floor below."
    )
    roofs: list[RoofSpec] = Field(default_factory=list)
    notes: str = Field(description="How the scale was determined and anything uncertain.")


class LevelSpec(BaseModel):
    index: int
    elevation: float
    slab: float = 0.15
    offset: Point = Point(x=0, y=0)
    roof: bool = False
    floor: FloorSpec


class BuildingSpec(BaseModel):
    kind: BuildingKind
    levels: list[LevelSpec]
    roof_pitch: float | None = None
    """Slope of its pitched roofs in degrees, if known."""
    notes: str = ""


class Bounds(BaseModel):
    min: Point
    max: Point


class Point3(BaseModel):
    x: float
    y: float
    z: float


class Room(BaseModel):
    id: str
    name: str
    type: RoomType
    outdoor: bool
    polygon: list[Point]
    holes: list[list[Point]] = []
    centroid: Point
    area: float
    furnishable: bool = False
    """An indoor living space with nothing in it, which auto-furnish would fill."""


class Opening(BaseModel):
    id: str
    type: OpeningType
    offset: float
    width: float
    sill: float
    head: float


class Wall(BaseModel):
    id: str
    start: Point
    end: Point
    kind: WallKind
    thickness: float
    height: float
    exterior: bool
    openings: list[Opening] = []


class Step(BaseModel):
    """One step: its corners start with the two of its front edge. The underside slopes from
    `bottom` below that edge to `bottom_back` below the opposite one."""

    corners: list[Point]
    bottom: float
    bottom_back: float = 0.0
    top: float


class Landing(BaseModel):
    polygon: list[Point]
    bottom: float = 0.0
    height: float


class Stair(BaseModel):
    """A staircase, heights relative to its level's floor. A stair that arrives from the level
    below has no steps: only the railing around its well."""

    id: str
    direction: StairDirection
    riser: float
    steps: list[Step]
    landings: list[Landing]
    railings: list[list[Point3]]
    footprint: list[Point]


class Column(BaseModel):
    position: Point
    size: float
    height: float


class Slab(BaseModel):
    outline: list[Point]
    holes: list[list[Point]]
    thickness: float


class RoofPlane(BaseModel):
    """One slope of a pitched roof, counter-clockwise, heights from its level's floor."""

    corners: list[Point3]


class Fixture(BaseModel):
    """A piece to draw: like FixtureSpec but in the world frame, with a height and its room.
    Dining chairs are separate fixtures here."""

    id: str
    type: FixtureType
    room: str | None
    position: Point
    width: float
    depth: float
    height: float
    rotation: float
    source: FixtureSource


class LevelGeometry(BaseModel):
    index: int
    name: str
    elevation: float
    height: float
    rooms: list[Room]
    walls: list[Wall]
    stairs: list[Stair] = []
    columns: list[Column] = []
    slabs: list[Slab] = []
    roofs: list[Slab] = []
    """Covers the indoor rooms with no level above them. They lie on top of the walls."""
    pitched: list[RoofPlane] = []
    fixtures: list[Fixture] = []


class BuildingGeometry(BaseModel):
    bounds: Bounds
    levels: list[LevelGeometry]

    @property
    def rooms(self) -> list[Room]:
        return [room for level in self.levels for room in level.rooms]


class PlanResponse(BaseModel):
    spec: BuildingSpec
    geometry: BuildingGeometry
    warnings: list[str]


class SaveRequest(BaseModel):
    spec: BuildingSpec
    name: str = Field(min_length=1, max_length=80)


class FurnishRequest(BaseModel):
    level: int | None = None
    replace_suggested: bool = False


class RenameRequest(BaseModel):
    name: str = Field(min_length=1, max_length=80)


class Orientation(BaseModel):
    """How the home lies on the compass, and what the user has said about it for Vastu."""

    top: float | None = Field(default=None, ge=0, lt=360)
    """The compass bearing of the top of the drawing, or None if it isn't known."""
    door: str | None = None
    """The main door, as level and opening id ("0:o1"), or None to go by the likeliest."""
    bedroom: str | None = None
    """The main bedroom, as level and room id ("0:r3"), or None to go by the likeliest."""


class CityChoice(BaseModel):
    city: str

    @field_validator("city")
    @classmethod
    def _is_known(cls, city: str) -> str:
        if city not in {known.id for known in CITIES}:
            raise ValueError("There is no such city.")
        return city


class PlanSummary(BaseModel):
    id: str
    name: str
    kind: BuildingKind = BuildingKind.FLOOR
    level_count: int = 1
    created_at: datetime
    updated_at: datetime
    has_image: bool
    has_level_images: bool = False
    """Whether each level was read from its own photo, rather than all from one image."""
    room_count: int
    area: float
    width: float
    depth: float


class PlanRecord(PlanSummary):
    plan: PlanResponse
    version: int = 1
    can_undo: bool = False
    orientation: Orientation | None = None
    city: str | None = None
    """Where the home stands, for the sun: the id of a city, or None until it is chosen."""
