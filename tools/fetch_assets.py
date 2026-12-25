"""Downloads the scanned CC0 materials, models and sky used by the Unity app and packs them for it.

Sources: polyhaven.com and ambientcg.com. Run with: uv run --with pillow --with numpy --with opencv-python-headless tools/fetch_assets.py
Each material becomes <Name>_Color.jpg, <Name>_Normal.jpg and <Name>_Mask.jpg (R occlusion, G roughness, B metalness).
"""

import io
import json
import urllib.request
import zipfile
from concurrent.futures import ThreadPoolExecutor
from pathlib import Path

import cv2
import numpy as np
from PIL import Image

ROOT = Path(__file__).parents[1] / "unity-project/floor-plan-viz/Assets/FloorPlanViz/Scanned"
AGENT = {"User-Agent": "asset-fetch/1.0"}
TINTABLE_MEAN = 0.8

TINT = "tint"  # the colour map becomes neutral grey, so the material sets the colour
TURN = "turn"  # the grain runs up the image and is turned to run across it, as the app's meshes expect
SOFTEN = "soften"  # evens out strong blotches

# name: (source asset, resolution, adjustments)
MATERIALS = {
    "FloorOak": ("wood_floor", 2, {TURN}),
    "FloorAsh": ("laminate_floor_02", 2, set()),
    "TileStone": ("Tiles141", 1, set()),
    "TileKitchen": ("Tiles040", 1, {SOFTEN}),
    "TileBath": ("Tiles107", 1, set()),
    "Deck": ("brown_planks_03", 1, {TURN}),
    "Plaster": ("Plaster001", 1, {TINT}),
    "Stucco": ("white_stucco", 1, {TINT}),
    "Concrete": ("concrete_floor_02", 1, {TINT, SOFTEN}),
    "Oak": ("oak_veneer_01", 1, {TURN}),
    "Walnut": ("walnut_veneer", 1, {TURN}),
    "Marble": ("Marble012", 1, set()),
    "Weave": ("Fabric030", 1, {TINT}),
    "Linen": ("Fabric036", 1, {TINT}),
    "Carpet": ("Carpet016", 1, {TINT}),
    "Grass": ("Grass004", 1, set()),
}

# name: source asset
MODELS = {
    "Armchair": "modern_arm_chair_01",
    "CoffeeTable": "modern_coffee_table_01",
    "SideTable": "side_table_01",
    "TvCabinet": "modern_wooden_cabinet",
    "Shelves": "wooden_display_shelves_01",
    "PlantLarge": "potted_plant_02",
    "PlantSmall": "potted_plant_04",
    "Pendant": "modern_ceiling_lamp_01",
    "Vase": "ceramic_vase_01",
    "VaseWide": "ceramic_vase_02",
    "Picture": "hanging_picture_frame_02",
    "PictureTall": "hanging_picture_frame_01",
    "Bowl": "wooden_bowl_01",
}

SKY = ("suburban_garden", "4k")
SKY_EXPOSURE = 5.0  # brings the garden's grass to the brightness of the app's own lawn
SKY_LIMIT = 40.0  # the sun is a separate light, so its disc only needs to look bright


def fetch(url: str) -> bytes:
    with urllib.request.urlopen(urllib.request.Request(url, headers=AGENT), timeout=120) as response:
        return response.read()


def poly_haven(asset: str) -> dict:
    return json.loads(fetch(f"https://api.polyhaven.com/files/{asset}"))


def image(data: bytes, mode: str = "RGB") -> Image.Image:
    return Image.open(io.BytesIO(data)).convert(mode)


def pack(occlusion, roughness, metalness, size) -> Image.Image:
    layers = [(occlusion, 255), (roughness, 200), (metalness, 0)]
    return Image.merge("RGB", [layer.convert("L").resize(size) if layer else Image.new("L", size, fallback) for layer, fallback in layers])


def neutral(colour: Image.Image) -> Image.Image:
    grey = np.asarray(colour.convert("L"), dtype=np.float32) / 255
    return Image.fromarray(np.uint8(np.clip(grey * TINTABLE_MEAN / grey.mean(), 0, 1) * 255)).convert("RGB")


def soften(colour: Image.Image) -> Image.Image:
    pixels = np.asarray(colour, dtype=np.float32)
    return Image.fromarray(np.uint8(pixels * 0.45 + pixels.mean(axis=(0, 1)) * 0.55))


def turn_normal(normal: Image.Image) -> Image.Image:
    red, green, blue = normal.transpose(Image.Transpose.ROTATE_90).split()
    return Image.merge("RGB", (green.point(lambda value: 255 - value), red, blue))


def poly_haven_maps(asset: str, size: int):
    files = poly_haven(asset)
    key = f"{size}k"
    colour, normal, mask = (image(fetch(files[name][key]["jpg"]["url"])) for name in ("Diffuse", "nor_gl", "arm"))
    return colour, normal, mask


def ambient_cg_maps(asset: str, size: int):
    archive = zipfile.ZipFile(io.BytesIO(fetch(f"https://ambientcg.com/get?file={asset}_{size}K-JPG.zip")))
    maps = {Path(name).stem.split("_")[-1]: archive.read(name) for name in archive.namelist() if name.endswith(".jpg")}
    colour, normal = image(maps["Color"]), image(maps["NormalGL"])
    layers = [image(maps[name], "L") if name in maps else None for name in ("AmbientOcclusion", "Roughness", "Metalness")]
    return colour, normal, pack(*layers, colour.size)


def fetch_material(name: str) -> str:
    folder = ROOT / "Materials"
    if (folder / f"{name}_Mask.jpg").exists():
        return f"{name}: kept"
    asset, size, adjustments = MATERIALS[name]
    maps = ambient_cg_maps if asset[0].isupper() else poly_haven_maps
    colour, normal, mask = maps(asset, size)
    if TINT in adjustments:
        colour = neutral(colour)
    if SOFTEN in adjustments:
        colour = soften(colour)
    if TURN in adjustments:
        colour, mask = (layer.transpose(Image.Transpose.ROTATE_90) for layer in (colour, mask))
        normal = turn_normal(normal)
    folder.mkdir(parents=True, exist_ok=True)
    colour.save(folder / f"{name}_Color.jpg", quality=92)
    normal.save(folder / f"{name}_Normal.jpg", quality=95)
    mask.save(folder / f"{name}_Mask.jpg", quality=92)
    return f"{name}: {asset}"


def model_layers(files: dict) -> list[str]:
    """The texture sets of a model: [""] for a single set, or prefixes such as "pot_" and "leaves_"."""
    if "Diffuse" in files:
        return [""]
    return [name.removesuffix("diff") for name in files if name.endswith("_diff")]


def fetch_model(name: str) -> str:
    folder = ROOT / "Models" / name
    if (folder / f"{name}.fbx").exists():
        return f"{name}: kept"
    files = poly_haven(MODELS[name])
    folder.mkdir(parents=True, exist_ok=True)
    for prefix in model_layers(files):
        suffix = f"_{prefix.rstrip('_').title()}" if prefix else ""
        colour = image(fetch(files[f"{prefix}diff" if prefix else "Diffuse"]["1k"]["jpg"]["url"]))
        alpha = files.get(f"{prefix}alpha")
        if alpha:
            colour.putalpha(image(fetch(alpha["1k"]["png"]["url"]), "L").resize(colour.size))
            colour.save(folder / f"{name}{suffix}_Color.png")
        else:
            colour.save(folder / f"{name}{suffix}_Color.jpg", quality=92)
        for source, target in ((f"{prefix}nor_gl", "Normal"), (f"{prefix}arm", "Mask")):
            image(fetch(files[source]["1k"]["jpg"]["url"])).save(folder / f"{name}{suffix}_{target}.jpg", quality=93)
    (folder / f"{name}.fbx").write_bytes(fetch(files["fbx"]["1k"]["fbx"]["url"]))
    return f"{name}: {MODELS[name]}"


def fetch_sky(_: str) -> str:
    asset, size = SKY
    path = ROOT / "Sky" / "Garden.hdr"
    if path.exists():
        return "Sky: kept"
    path.parent.mkdir(parents=True, exist_ok=True)
    encoded = np.frombuffer(fetch(poly_haven(asset)["hdri"][size]["hdr"]["url"]), dtype=np.uint8)
    pixels = cv2.imdecode(encoded, cv2.IMREAD_UNCHANGED)
    cv2.imwrite(str(path), np.minimum(pixels * SKY_EXPOSURE, SKY_LIMIT))
    return f"Sky: {asset}"


def main() -> None:
    jobs = [(fetch_material, n) for n in MATERIALS] + [(fetch_model, n) for n in MODELS] + [(fetch_sky, "")]
    with ThreadPoolExecutor(8) as pool:
        for future in [(name, pool.submit(job, name)) for job, name in jobs]:
            try:
                print(future[1].result())
            except Exception as error:
                print(f"{future[0]}: FAILED {error!r}")


if __name__ == "__main__":
    main()
