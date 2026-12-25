"""The cities a home can be in, which decide where the sun stands over it."""

from pydantic import BaseModel


class City(BaseModel):
    id: str
    name: str
    latitude: float
    longitude: float


UTC_OFFSET = 5.5
"""Hours. Every city below keeps Indian Standard Time all year."""

CITIES = [
    City(id=name.lower().replace(" ", "-"), name=name, latitude=latitude, longitude=longitude)
    for name, latitude, longitude in [
        ("Ahmedabad", 23.02, 72.57),
        ("Bengaluru", 12.97, 77.59),
        ("Bhopal", 23.26, 77.41),
        ("Chandigarh", 30.73, 76.78),
        ("Chennai", 13.08, 80.27),
        ("Delhi", 28.61, 77.21),
        ("Guwahati", 26.14, 91.74),
        ("Hyderabad", 17.39, 78.49),
        ("Jaipur", 26.91, 75.79),
        ("Kochi", 9.93, 76.27),
        ("Kolkata", 22.57, 88.36),
        ("Lucknow", 26.85, 80.95),
        ("Mumbai", 19.08, 72.88),
        ("Mysuru", 12.30, 76.64),
        ("Pune", 18.52, 73.86),
        ("Visakhapatnam", 17.69, 83.22),
    ]
]
DEFAULT = next(city for city in CITIES if city.id == "bengaluru")


def city_of(city_id: str | None) -> City:
    return next((city for city in CITIES if city.id == city_id), DEFAULT)
