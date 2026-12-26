"""Says what a view of the model shows, so that the picture made from it keeps to the plan."""

from collections import Counter

from floorplan.models import BuildingGeometry, LevelGeometry, Room, RoomType
from floorplan.names import label, room_name
from floorplan.photos.photo import PhotoLight, PhotoRequest, PhotoStyle, PhotoView

KEEP = (
    "Turn this view of a 3D model into a photorealistic architectural photograph. The design is "
    "real, so keep the camera position, perspective, framing, crop and proportions exactly as they "
    "are. Every wall, door, window, opening and stair stays in the same place, at the same size "
    "and in the same number. Show no people, text or watermarks."
)

KEEP_FURNITURE = (
    "The furniture stays too: do not add, remove, move or resize any piece, and add no ornaments."
)

REDESIGN = (
    "Within those walls, redesign the interior. Replace every piece of furniture with a finer one "
    "of the same kind, in the same place and at about the same size, and choose new wall finishes, "
    "floors, fabrics and lighting that go together. Add what a finished home has, such as rugs, "
    "curtains, lamps, art and plants, but keep doors and walkways clear. Furnish empty rooms to "
    "suit their use."
)

WISHES = (
    "The owner asks for this, which goes before the style and what is said about furniture, but "
    'never before the walls, doors, windows and camera: "{wishes}".'
)

STYLES = {
    PhotoStyle.AS_DESIGNED: "Keep the materials and colours as shown and only make them real.",
    PhotoStyle.MODERN: (
        "The style is contemporary luxury, as in a high-end architectural visualisation: warm grey "
        "plaster and fine concrete walls, wide walnut plank floors with large stone tiles in wet "
        "rooms, slim black window frames, sheer white and charcoal curtains, a deep light grey "
        "sofa, marble and dark oak tables, handleless dark kitchen fronts, layered grey bedding, "
        "sculptural warm lamps. Physically true materials with visible grain and weave, crisp "
        "fine detail, soft bounced light and exact contact shadows."
    ),
    PhotoStyle.SCANDINAVIAN: (
        "Change only finishes and colours, to a Scandinavian style: white walls, pale oak floors "
        "and furniture, light wool and linen, soft grey-blue accents."
    ),
    PhotoStyle.JAPANDI: (
        "Change only finishes and colours, to a Japandi style: warm off-white limewash walls, "
        "natural ash and walnut, undyed linen, charcoal accents."
    ),
    PhotoStyle.KERALA: (
        "Change only finishes and colours, to a traditional Kerala style: white lime plaster, dark "
        "polished teak, terracotta floor tiles, cream cotton with a thin gold border, brass."
    ),
}

LIGHTS = {
    PhotoLight.DAY: "Natural daylight with soft, true shadows.",
    PhotoLight.EVENING: "Early evening: dusk outside the windows, the home's lamps lit warmly.",
}

KINDS = {RoomType.LIVING: "living room", RoomType.DINING: "dining room", RoomType.OTHER: "room"}


def describe(geometry: BuildingGeometry, request: PhotoRequest) -> str:
    scene = _inside if request.view == PhotoView.INSIDE else _above
    furniture = REDESIGN if _redesigns(request) else KEEP_FURNITURE
    parts = [KEEP, furniture, scene(geometry, request), STYLES[request.style]]
    if request.wishes:
        parts.append(WISHES.format(wishes=request.wishes))
    return " ".join([*parts, LIGHTS[request.light]])


def _redesigns(request: PhotoRequest) -> bool:
    return request.style == PhotoStyle.MODERN


def title(geometry: BuildingGeometry, request: PhotoRequest) -> str:
    level = _level(geometry, request)
    if request.view == PhotoView.INSIDE:
        room = _room(level, request)
        return room_name(room.name) if room else "Outside"
    return level.name if level and len(geometry.levels) > 1 else "Whole home"


def _inside(geometry: BuildingGeometry, request: PhotoRequest) -> str:
    level = _level(geometry, request)
    room = _room(level, request)
    if level is None or room is None:
        return "It is seen from the garden, by someone standing outside the home."
    where = f"It is seen at eye level by someone standing in the {_kind(room)}."
    pieces = Counter(label(f.type).lower() for f in level.fixtures if f.room == room.id)
    if not pieces:
        empty = "furnish it to suit its use" if _redesigns(request) else "leave it empty"
        return f"{where} The room is unfurnished: {empty}."
    listed = ", ".join(f"{count} x {name}" for name, count in pieces.items())
    return f"{where} The whole room holds {listed}. Show only those that are in view here."


def _above(geometry: BuildingGeometry, request: PhotoRequest) -> str:
    level = _level(geometry, request)
    rooms = (level or geometry).rooms
    kinds = Counter(_kind(room) for room in rooms)
    listed = ", ".join(f"{count} x {kind}" for kind, count in kinds.items())
    if request.roofed:
        return (
            "It is a home seen from outside with its roof on, like an architect's model on a plain "
            "pale background. Keep the background plain."
        )
    return (
        "It is a home seen from outside with its roof off, like an architect's model on a plain "
        f"pale background, with the cut tops of its walls showing. Its rooms are {listed}. Keep "
        "the background plain and the doors as they stand."
    )


def _kind(room: Room) -> str:
    return KINDS.get(room.type, room.type.value)


def _level(geometry: BuildingGeometry, request: PhotoRequest) -> LevelGeometry | None:
    return next((level for level in geometry.levels if level.index == request.level), None)


def _room(level: LevelGeometry | None, request: PhotoRequest) -> Room | None:
    return next((room for room in level.rooms if room.id == request.room), None) if level else None
