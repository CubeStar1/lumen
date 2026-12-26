"""Builds pitched roofs from their outlines as seen on a plan.

All the slopes of a roof rise at one pitch from its eaves, so at any point the roof is as high as
the nearest eave allows. That splits the outline into one flat plane per eave, which meet in the
hips and ridges by themselves. Sides that aren't eaves end against a wall or stay open.

A roof over rooms clears the top of their walls at the wall. A porch roof, which has no rooms below
it, reaches the level of the next floor with its highest point and stands on posts at its corners.
"""

import math
from dataclasses import dataclass

from shapely.geometry import LineString, Polygon

from floorplan.geometry.vec import Vec, dot, normalized, sub, vec
from floorplan.models import Column, Point, Point3, RoofPlane, RoofSpec

DEFAULT_PITCH = 17.0
PITCH_RANGE = (8.0, 50.0)
MAX_OVERHANG = 1.0
MIN_PLANE_AREA = 0.02
OVER = 0.25
POST_SIZE = 0.2
POST_INSET = 0.35
CLEARANCE = 0.02


@dataclass(frozen=True)
class _Eave:
    line: LineString
    start: Vec
    inward: Vec

    def distance(self, p: Vec) -> float:
        return dot(sub(p, self.start), self.inward)


def covered_level(spec: RoofSpec, drawn_on: int, grounds: list[Polygon]) -> int:
    """The level a roof drawn on the plan of a higher one lies on: a roof beside a storey rather
    than over it belongs to the one below."""
    outline = Polygon([vec(p) for p in spec.outline]).buffer(0)
    level = max(drawn_on - 1 - max(spec.storeys_down, 0), 0)
    while level > 0 and outline.intersection(grounds[level]).area < OVER * outline.area:
        level -= 1
    return level


def pitched_roof(
    spec: RoofSpec, footprint: Polygon, wall_top: float, pitch: float | None
) -> tuple[list[RoofPlane], list[Column]]:
    """The planes of a roof, and the posts it needs, heights measured from the floor of the level it
    covers. `footprint` is that level's ground and `wall_top` where its flat roof would end."""
    outline = Polygon([vec(p) for p in spec.outline]).buffer(0)
    eaves = _eaves(spec)
    if not isinstance(outline, Polygon) or outline.is_empty or not eaves:
        return [], []
    slope = math.tan(math.radians(_usual(pitch)))
    regions = [(eave, _nearest_to(eave, eaves, outline)) for eave in eaves]
    reaches = [eave.line.distance(footprint) for eave in eaves]
    overhang = max((r for r in reaches if r <= MAX_OVERHANG), default=0.0)
    is_porch = outline.intersection(footprint).area < OVER * outline.area
    highest = max((eave.distance(c) for eave, r in regions for c in _corners(r)), default=0.0)
    base = wall_top + CLEARANCE - slope * (highest if is_porch else overhang)

    def height(eave: _Eave, p: Vec) -> float:
        return round(base + slope * max(eave.distance(p), 0.0), 4)

    planes = [
        RoofPlane(
            corners=[
                Point3(x=round(x, 4), y=round(y, 4), z=height(eave, (x, y)))
                for x, y in _corners(region)
            ]
        )
        for eave, region in regions
        if region.area > MIN_PLANE_AREA
    ]
    posts = _posts(eaves, footprint, base + slope * POST_INSET) if is_porch else []
    return planes, posts


def _usual(pitch: float | None) -> float:
    return pitch if pitch and PITCH_RANGE[0] <= pitch <= PITCH_RANGE[1] else DEFAULT_PITCH


def _eaves(spec: RoofSpec) -> list[_Eave]:
    corners = [vec(p) for p in spec.outline]
    turn = 1 if Polygon(corners).exterior.is_ccw else -1
    eaves = []
    for a, b, low in zip(corners, corners[1:] + corners[:1], spec.eaves, strict=False):
        if low and math.dist(a, b) > 0.1:
            along = normalized(sub(b, a))
            eaves.append(_Eave(LineString([a, b]), a, (-along[1] * turn, along[0] * turn)))
    return eaves


def _nearest_to(eave: _Eave, eaves: list[_Eave], outline: Polygon) -> Polygon:
    """The part of the outline that is nearer to this eave's line than to any other."""
    region = outline
    for other in eaves:
        if other is not eave:
            region = _below(region, eave, other)
    parts = [p for p in getattr(region, "geoms", [region]) if isinstance(p, Polygon)]
    return max(parts, key=lambda p: p.area, default=Polygon())


def _below(region: Polygon, eave: _Eave, other: _Eave) -> Polygon:
    """Cuts away where `other` is nearer: beyond the straight line of equal distance to both."""
    normal = sub(eave.inward, other.inward)
    size = math.hypot(*normal)
    if size < 1e-6:
        return region
    offset = dot(eave.start, eave.inward) - dot(other.start, other.inward)
    unit = (normal[0] / size, normal[1] / size)
    foot = (unit[0] * offset / size, unit[1] * offset / size)
    far, side = 1000.0, (-unit[1], unit[0])
    kept = Polygon(
        [
            (foot[0] + side[0] * s - unit[0] * d, foot[1] + side[1] * s - unit[1] * d)
            for s, d in ((far, 0), (-far, 0), (-far, far), (far, far))
        ]
    )
    return region.intersection(kept)


def _corners(region: Polygon) -> list[Vec]:
    if region.is_empty:
        return []
    ring = region.exterior if region.exterior.is_ccw else region.exterior.reverse()
    return [(x, y) for x, y in list(ring.coords)[:-1]]


def _posts(eaves: list[_Eave], footprint: Polygon, height: float) -> list[Column]:
    """A post inside each corner where two eaves meet."""
    posts = []
    for one, two in zip(eaves, eaves[1:] + eaves[:1], strict=True):
        corner = one.line.coords[-1]
        if len(eaves) < 2 or math.dist(corner, two.line.coords[0]) > 0.1:
            continue
        x, y = (corner[i] + (one.inward[i] + two.inward[i]) * POST_INSET for i in (0, 1))
        if footprint.distance(LineString([(x, y), corner])) > POST_SIZE:
            spot = Point(x=round(x, 4), y=round(y, 4))
            posts.append(Column(position=spot, size=POST_SIZE, height=round(height, 4)))
    return posts
