from shapely.geometry import Polygon
from shapely.ops import unary_union

from floorplan.furniture.arrange import arrange
from floorplan.geometry.frame import building_frame, counter_clockwise, to_world
from floorplan.geometry.openings import attach_openings
from floorplan.geometry.regions import wall_sides
from floorplan.geometry.roofs import covered_level, pitched_roof
from floorplan.geometry.stairways import level_rise
from floorplan.geometry.stairwells import Storey, StoreyStairs, building_stairs
from floorplan.geometry.vec import point, vec
from floorplan.geometry.wallgraph import connect
from floorplan.geometry.walls import derive_walls
from floorplan.models import (
    Bounds,
    BuildingGeometry,
    BuildingSpec,
    Column,
    FloorSpec,
    LevelGeometry,
    LevelSpec,
    Point,
    Room,
    RoomSpec,
    RoomType,
    Slab,
    Wall,
    WallKind,
    WallSpec,
)

THICKNESS = {
    WallKind.EXTERIOR: 0.2,
    WallKind.INTERIOR: 0.12,
    WallKind.PARTITION: 0.075,
    WallKind.LOW: 0.115,
    WallKind.PARAPET: 0.115,
}
LOW_WALL_HEIGHT = 1.0
MIN_THICKNESS = 0.05
UNFURNISHED_TYPES = (RoomType.HALLWAY, RoomType.STAIRCASE)
MIN_FURNISHED_AREA = 2.0
MAX_THICKNESS = 0.4
MIN_ROOF_WIDTH = 0.4
SLIVER = 0.12
"""Strips of floor narrower than this beside a stair opening lie under a wall."""
HAIRLINE = 0.02


def build_building(spec: BuildingSpec) -> tuple[BuildingGeometry, list[str]]:
    frame = building_frame(spec)
    floors = [to_world(level.floor, frame, level.offset) for level in spec.levels]
    walled = [
        build_walls(floor, level.roof) for floor, level in zip(floors, spec.levels, strict=True)
    ]
    storeys = [
        Storey(floor.stairs, walls, level_rise(spec.levels, i), floor.rooms, floor.voids)
        for i, (floor, (walls, _)) in enumerate(zip(floors, walled, strict=True))
    ]
    levels: list[LevelGeometry] = []
    warnings: list[str] = []
    for level, floor, (walls, wall_warnings), stairs, above in zip(
        spec.levels, floors, walled, building_stairs(storeys), [*floors[1:], None], strict=True
    ):
        levels.append(_level(level, floor, walls, stairs, above))
        _add_pitched(levels[-1], spec, floors)
        prefix = f"{floor.name}: " if len(spec.levels) > 1 else ""
        warnings += [prefix + w for w in wall_warnings + stairs.warnings]
    return BuildingGeometry(bounds=_bounds(levels), levels=levels), warnings


def build_walls(floor: FloorSpec, roof: bool = False) -> tuple[list[Wall], list[str]]:
    """Every wall of the floor with its thickness and openings."""
    walls, wall_rooms = _outline_walls(floor) if floor.derive_walls else _listed_walls(floor, roof)
    return walls, attach_openings(walls, wall_rooms, floor.openings)


def _level(
    level: LevelSpec,
    floor: FloorSpec,
    walls: list[Wall],
    stairs: StoreyStairs,
    above: FloorSpec | None,
) -> LevelGeometry:
    face = _face(walls)
    fixtures = arrange(floor, walls)
    furnished = {f.room for f in fixtures}
    rooms = [
        _room(r, stairs.wells, furnishable=can_furnish(r) and r.id not in furnished)
        for r in floor.rooms
    ]
    return LevelGeometry(
        index=level.index,
        name=floor.name,
        elevation=level.elevation,
        height=floor.height,
        rooms=rooms,
        walls=walls,
        stairs=stairs.stairs,
        columns=[
            Column(position=c.position, size=c.size, height=floor.height) for c in floor.columns
        ],
        slabs=_slabs(floor, stairs.wells, level.slab, face) if level.elevation > 0 else [],
        roofs=_roofs(floor, above, level.slab, face),
        fixtures=fixtures,
    )


def _face(walls: list[Wall]) -> float:
    """How far the outer face of the outer walls lies from their centre lines."""
    return max((w.thickness / 2 for w in walls if w.kind == WallKind.EXTERIOR), default=0.0)


def _add_pitched(level: LevelGeometry, spec: BuildingSpec, floors: list[FloorSpec]) -> None:
    """Puts on the level the pitched roofs that the plans above it show over it."""
    position = [lv.index for lv in spec.levels].index(level.index)
    thickness = spec.levels[position].slab
    grounds = [_ground(floor.rooms) for floor in floors]
    ground = grounds[position].buffer(_face(level.walls), join_style="mitre")
    for above in range(position + 1, len(floors)):
        for roof in floors[above].roofs:
            if covered_level(roof, above, grounds) != position:
                continue
            planes, posts = pitched_roof(roof, ground, level.height + thickness, spec.roof_pitch)
            level.pitched += planes
            level.columns += posts


def can_furnish(room: RoomSpec) -> bool:
    """Whether a room is an indoor living space of a usable size."""
    return (
        not room.outdoor
        and room.type not in UNFURNISHED_TYPES
        and len(room.polygon) >= 3
        and _shape(room.polygon).area >= MIN_FURNISHED_AREA
    )


def _slabs(floor: FloorSpec, wells: list[Polygon], thickness: float, face: float) -> list[Slab]:
    """The floor slab under the level, out to the face of its outer walls, less its stair wells."""
    shape = _ground(floor.rooms).buffer(face, join_style="mitre")
    return _plates(shape.difference(unary_union(wells)), thickness)


def _roofs(floor: FloorSpec, above: FloorSpec | None, thickness: float, face: float) -> list[Slab]:
    """Roofs over the indoor rooms, or the parts of them, that the level above doesn't cover."""
    bare = _ground([r for r in floor.rooms if not r.outdoor])
    covered = _ground(above.rooms).buffer(face, join_style="mitre") if above else Polygon()
    half = MIN_ROOF_WIDTH / 2
    wide = bare.difference(covered).buffer(-half, join_style="mitre")
    return _plates(wide.buffer(half + face, join_style="mitre").difference(covered), thickness)


def _ground(rooms: list[RoomSpec]) -> Polygon:
    """The ground the rooms cover, with the hairline gaps between their outlines closed."""
    shapes = [_shape(r.polygon).buffer(0.01, join_style="mitre") for r in rooms if r.polygon]
    return unary_union([s for s in shapes if not s.is_empty])


def _plates(shape, thickness: float) -> list[Slab]:
    return [
        Slab(
            outline=_ring(part.exterior.coords),
            holes=[_ring(hole.coords) for hole in part.interiors],
            thickness=thickness,
        )
        for part in _polygons(shape)
    ]


WallsWithRooms = tuple[list[Wall], dict[str, frozenset[str]]]


def _outline_walls(floor: FloorSpec) -> WallsWithRooms:
    """Walls along the indoor room outlines, plus the floor's extra walls joined onto them."""
    walls: list[Wall] = []
    wall_rooms: dict[str, frozenset[str]] = {}
    for segment in derive_walls([r for r in floor.rooms if not r.outdoor]):
        kind = WallKind.EXTERIOR if segment.exterior else WallKind.INTERIOR
        wall = Wall(
            id=f"w{len(walls) + 1}",
            start=point(segment.start),
            end=point(segment.end),
            kind=kind,
            thickness=THICKNESS[kind],
            height=floor.height,
            exterior=segment.exterior,
        )
        walls.append(wall)
        wall_rooms[wall.id] = segment.rooms

    extras = [_extra_wall(spec, spec.id, floor.height) for spec in floor.walls]
    for wall in connect(walls, extras):
        wall = wall.model_copy(update={"id": f"w{len(walls) + 1}"})
        walls.append(wall)
        wall_rooms[wall.id] = frozenset()
    return walls, wall_rooms


def _listed_walls(floor: FloorSpec, roof: bool = False) -> WallsWithRooms:
    """Every wall as listed, with exterior or interior decided by the rooms on either side. On a
    roof level, walls with no indoor room beside them are parapets."""
    rooms = {
        r.id: Polygon([(p.x, p.y) for p in r.polygon])
        for r in floor.rooms
        if not r.outdoor and len(r.polygon) >= 3
    }
    segments = [(vec(w.start), vec(w.end)) for w in floor.walls]
    walls: list[Wall] = []
    wall_rooms: dict[str, frozenset[str]] = {}
    for spec, (left, right) in zip(floor.walls, wall_sides(segments, rooms), strict=True):
        kind = spec.kind
        if roof and not left and not right:
            kind = WallKind.PARAPET
        elif kind in (WallKind.EXTERIOR, WallKind.INTERIOR):
            kind = WallKind.EXTERIOR if not left or not right else WallKind.INTERIOR
        wall = _extra_wall(spec.model_copy(update={"kind": kind}), spec.id, floor.height)
        walls.append(wall)
        wall_rooms[wall.id] = left | right
    return walls, wall_rooms


def _extra_wall(spec: WallSpec, wall_id: str, floor_height: float) -> Wall:
    thickness = spec.thickness or THICKNESS[spec.kind]
    low = spec.kind in (WallKind.LOW, WallKind.PARAPET)
    return Wall(
        id=wall_id,
        start=spec.start,
        end=spec.end,
        kind=spec.kind,
        thickness=round(min(max(thickness, MIN_THICKNESS), MAX_THICKNESS), 3),
        height=min(LOW_WALL_HEIGHT, floor_height) if low else floor_height,
        exterior=spec.kind in (WallKind.EXTERIOR, WallKind.PARAPET),
    )


def _room(spec: RoomSpec, wells: list[Polygon], furnishable: bool) -> Room:
    shape = _shape(spec.polygon)
    label = shape.centroid if shape.contains(shape.centroid) else shape.representative_point()
    polygon, holes = spec.polygon, []
    cut = [w for w in wells if w.intersects(shape)]
    if cut:
        rest = shape.difference(unary_union(cut))
        parts = _trimmed(rest, SLIVER) or _trimmed(rest, HAIRLINE)
        if parts:
            floor = max(parts, key=lambda p: p.area)
            polygon = counter_clockwise(_ring(floor.exterior.coords))
            holes = [_ring(hole.coords) for hole in floor.interiors]
    return Room(
        id=spec.id,
        name=spec.name,
        type=spec.type,
        outdoor=spec.outdoor,
        polygon=polygon,
        holes=holes,
        centroid=point((label.x, label.y)),
        area=round(shape.area, 2),
        furnishable=furnishable,
    )


def _trimmed(shape, width: float) -> list[Polygon]:
    """The parts of a floor without their stretches narrower than `width`."""
    wide = shape.buffer(-width / 2, join_style="mitre").buffer(width / 2, join_style="mitre")
    return _polygons(wide.simplify(0.002))


def _shape(polygon: list[Point]) -> Polygon:
    return Polygon([(p.x, p.y) for p in polygon])


def _polygons(shape) -> list[Polygon]:
    parts = getattr(shape, "geoms", [shape])
    return [p for p in parts if isinstance(p, Polygon) and p.area > 1e-4]


def _ring(coords) -> list[Point]:
    return [point(c) for c in list(coords)[:-1]]


def _bounds(levels: list[LevelGeometry]) -> Bounds:
    points = [p for level in levels for room in level.rooms for p in room.polygon]
    points += [column.position for level in levels for column in level.columns]
    xs, ys = [p.x for p in points], [p.y for p in points]
    return Bounds(min=Point(x=min(xs), y=min(ys)), max=Point(x=max(xs), y=max(ys)))
