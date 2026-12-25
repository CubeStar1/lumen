"""The rectangle a piece takes up on the floor."""

import math
from dataclasses import dataclass, replace

from shapely.geometry import Polygon

from floorplan.geometry.vec import Vec, add, point, scale, sub, vec
from floorplan.models import FixtureSpec


@dataclass(frozen=True)
class Footprint:
    centre: Vec
    width: float
    depth: float
    front: Vec
    """Unit vector the piece faces along."""

    @property
    def side(self) -> Vec:
        """Unit vector along the width."""
        return (-self.front[1], self.front[0])

    @property
    def back(self) -> Vec:
        return self.at(0.0, -self.depth / 2)

    @property
    def shape(self) -> Polygon:
        return self._box(-self.depth / 2, self.depth / 2)

    def at(self, along: float, forward: float) -> Vec:
        return add(self.centre, add(scale(self.side, along), scale(self.front, forward)))

    def ahead(self, distance: float) -> Polygon:
        """The strip of floor just in front of the piece."""
        return self._box(self.depth / 2, self.depth / 2 + distance)

    def local(self, p: Vec) -> Vec:
        """A point as (along the width, towards the front) from the centre."""
        d = sub(p, self.centre)
        side, front = self.side, self.front
        return (d[0] * side[0] + d[1] * side[1], d[0] * front[0] + d[1] * front[1])

    def contains(self, p: Vec) -> bool:
        along, forward = self.local(p)
        return abs(along) <= self.width / 2 and abs(forward) <= self.depth / 2

    def reach(self, direction: Vec) -> float:
        """How far the rectangle extends from its centre along a unit direction."""
        side, front = self.side, self.front
        return (
            abs(side[0] * direction[0] + side[1] * direction[1]) * self.width / 2
            + abs(front[0] * direction[0] + front[1] * direction[1]) * self.depth / 2
        )

    def moved(self, by: Vec) -> "Footprint":
        return replace(self, centre=add(self.centre, by))

    def resized(self, width: float, depth: float, keep_back: bool) -> "Footprint":
        shift = (depth - self.depth) / 2 if keep_back else 0.0
        return replace(self, centre=self.at(0.0, shift), width=width, depth=depth)

    def _box(self, near: float, far: float) -> Polygon:
        half = self.width / 2
        return Polygon(
            [self.at(-half, near), self.at(half, near), self.at(half, far), self.at(-half, far)]
        )


def footprint_of(spec: FixtureSpec) -> Footprint:
    angle = math.radians(spec.rotation)
    return Footprint(vec(spec.position), spec.width, spec.depth, (math.cos(angle), math.sin(angle)))


def with_footprint(spec: FixtureSpec, footprint: Footprint) -> FixtureSpec:
    return spec.model_copy(
        update={
            "position": point(footprint.centre),
            "width": round(footprint.width, 4),
            "depth": round(footprint.depth, 4),
            "rotation": degrees(footprint.front),
        }
    )


def degrees(direction: Vec) -> float:
    return round(math.degrees(math.atan2(direction[1], direction[0])), 2) % 360
