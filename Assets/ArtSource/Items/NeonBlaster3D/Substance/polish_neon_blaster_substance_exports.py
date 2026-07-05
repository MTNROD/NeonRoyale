import json
import math
import os
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw, ImageFilter


ROOT = Path(__file__).resolve().parent
VISIBLE_SOURCE = ROOT / "Exports" / "UnityURP"
DOC_SOURCE = ROOT / "Exports" / "UnityDocMaps"
VISIBLE_TARGET = ROOT / "Exports" / "UnityPolished"
DOC_TARGET = ROOT / "Exports" / "UnityPolishedDocMaps"
RESULT_PATH = ROOT / "Exports" / "UnityPolished_export_result.json"


MATERIALS = {
    "NR_BLS_DarkGunmetal": {
        "seed": 11,
        "wear": 0.18,
        "scratch": 0.24,
        "noise": 0.042,
        "height": 0.075,
        "decal": (0, 210, 255),
        "contrast": 1.18,
        "lift": 0.006,
        "shadow_tint": (0.72, 0.78, 1.00),
        "highlight_tint": (0.94, 0.98, 1.08),
        "edge_highlight": 0.34,
        "grime": 0.042,
        "line_alpha": 0.13,
        "value_floor": (0.018, 0.022, 0.032),
    },
    "NR_BLS_GraphitePanels": {
        "seed": 23,
        "wear": 0.16,
        "scratch": 0.19,
        "noise": 0.038,
        "height": 0.060,
        "decal": (255, 42, 220),
        "contrast": 1.14,
        "lift": 0.008,
        "shadow_tint": (0.86, 0.78, 1.00),
        "highlight_tint": (1.04, 0.96, 1.10),
        "edge_highlight": 0.26,
        "grime": 0.034,
        "line_alpha": 0.11,
        "value_floor": (0.045, 0.038, 0.062),
    },
    "NR_BLS_CutEdgeSteel": {
        "seed": 37,
        "wear": 0.26,
        "scratch": 0.24,
        "noise": 0.032,
        "height": 0.055,
        "decal": (0, 235, 255),
        "contrast": 1.20,
        "lift": 0.012,
        "shadow_tint": (0.92, 0.94, 1.00),
        "highlight_tint": (1.08, 1.07, 1.12),
        "edge_highlight": 0.44,
        "grime": 0.020,
        "line_alpha": 0.08,
        "value_floor": (0.24, 0.24, 0.28),
    },
    "NR_BLS_RibbedGripRubber": {
        "seed": 41,
        "wear": 0.035,
        "scratch": 0.055,
        "noise": 0.045,
        "height": 0.090,
        "decal": (70, 85, 100),
        "contrast": 1.10,
        "lift": 0.004,
        "shadow_tint": (0.78, 0.78, 0.90),
        "highlight_tint": (0.88, 0.94, 1.00),
        "edge_highlight": 0.10,
        "grime": 0.060,
        "line_alpha": 0.18,
        "value_floor": (0.016, 0.016, 0.022),
    },
    "NR_BLS_EnergyGlass_Magenta": {
        "seed": 53,
        "wear": 0.025,
        "scratch": 0.040,
        "noise": 0.020,
        "height": 0.035,
        "decal": (255, 92, 255),
        "glow": True,
        "contrast": 1.22,
        "glow_core": (1.0, 0.24, 1.0),
        "glow_edge": (0.22, 0.02, 0.42),
        "energy_lines": 0.24,
    },
    "NR_BLS_Emission_Cyan": {
        "seed": 67,
        "wear": 0.018,
        "scratch": 0.020,
        "noise": 0.018,
        "height": 0.025,
        "decal": (120, 250, 255),
        "glow": True,
        "contrast": 1.18,
        "glow_core": (0.72, 1.0, 1.0),
        "glow_edge": (0.0, 0.25, 0.38),
        "energy_lines": 0.18,
    },
    "NR_BLS_Emission_Magenta": {
        "seed": 79,
        "wear": 0.018,
        "scratch": 0.020,
        "noise": 0.018,
        "height": 0.025,
        "decal": (255, 110, 255),
        "glow": True,
        "contrast": 1.20,
        "glow_core": (1.0, 0.28, 1.0),
        "glow_edge": (0.36, 0.02, 0.50),
        "energy_lines": 0.22,
    },
}


def load_rgb(path, fallback_size=None, fallback_value=0.5):
    if path.exists():
        image = Image.open(path).convert("RGB")
        return np.asarray(image, dtype=np.float32) / 255.0

    if fallback_size is None:
        raise FileNotFoundError(path)

    height, width = fallback_size
    return np.full((height, width, 3), fallback_value, dtype=np.float32)


def save_rgb(array, path):
    path.parent.mkdir(parents=True, exist_ok=True)
    clipped = np.clip(array * 255.0, 0, 255).astype(np.uint8)
    Image.fromarray(clipped, "RGB").save(path)


def save_luma(array, path):
    path.parent.mkdir(parents=True, exist_ok=True)
    clipped = np.clip(array * 255.0, 0, 255).astype(np.uint8)
    Image.fromarray(clipped, "L").save(path)


def save_rgba(array, path):
    path.parent.mkdir(parents=True, exist_ok=True)
    clipped = np.clip(array * 255.0, 0, 255).astype(np.uint8)
    Image.fromarray(clipped, "RGBA").save(path)


def save_emission_mask(mask, path):
    path.parent.mkdir(parents=True, exist_ok=True)
    mask = np.clip(mask, 0, 1)
    rgb = np.dstack((mask, mask, mask))
    save_rgb(rgb, path)


def softened_noise(height, width, seed, blur_radius):
    rng = np.random.default_rng(seed)
    noise = (rng.random((height, width)) * 255).astype(np.uint8)
    image = Image.fromarray(noise, "L").filter(ImageFilter.GaussianBlur(blur_radius))
    values = np.asarray(image, dtype=np.float32) / 255.0
    return values


def edge_mask(rgb):
    luma = rgb.mean(axis=2)
    dx = np.abs(np.roll(luma, -1, axis=1) - np.roll(luma, 1, axis=1))
    dy = np.abs(np.roll(luma, -1, axis=0) - np.roll(luma, 1, axis=0))
    mask = np.clip((dx + dy) * 5.5, 0.0, 1.0)
    return np.asarray(Image.fromarray((mask * 255).astype(np.uint8), "L").filter(ImageFilter.GaussianBlur(0.85)), dtype=np.float32) / 255.0


def scratch_mask(height, width, seed, amount):
    rng = np.random.default_rng(seed)
    image = Image.new("L", (width, height), 0)
    draw = ImageDraw.Draw(image)
    count = max(18, int((width * height / (2048 * 2048)) * amount))
    for index in range(count):
        x = int(rng.integers(0, width))
        y = int(rng.integers(0, height))
        length = int(rng.integers(max(12, width // 90), max(24, width // 24)))
        angle = rng.choice([-18, -8, 0, 8, 18]) * math.pi / 180.0
        x2 = int(x + math.cos(angle) * length)
        y2 = int(y + math.sin(angle) * length)
        value = int(rng.integers(80, 180))
        line_width = 1 if index % 5 else 2
        draw.line((x, y, x2, y2), fill=value, width=line_width)

    return np.asarray(image.filter(ImageFilter.GaussianBlur(0.45)), dtype=np.float32) / 255.0


def material_grade(rgb, settings):
    contrast = settings.get("contrast", 1.0)
    lift = settings.get("lift", 0.0)
    graded = (rgb - 0.5) * contrast + 0.5 + lift

    shadow_tint = np.array(settings.get("shadow_tint", (1.0, 1.0, 1.0)), dtype=np.float32)
    highlight_tint = np.array(settings.get("highlight_tint", (1.0, 1.0, 1.0)), dtype=np.float32)
    luma = np.clip(graded.mean(axis=2), 0, 1)
    shadow_weight = np.clip((0.45 - luma) / 0.45, 0, 1)
    highlight_weight = np.clip((luma - 0.42) / 0.58, 0, 1)
    graded *= (1.0 - shadow_weight[..., None]) + shadow_weight[..., None] * shadow_tint
    graded *= (1.0 - highlight_weight[..., None]) + highlight_weight[..., None] * highlight_tint
    return np.clip(graded, 0, 1)


def panel_line_mask(height, width, seed, amount):
    rng = np.random.default_rng(seed)
    image = Image.new("L", (width, height), 0)
    draw = ImageDraw.Draw(image)
    count = max(10, int(math.sqrt(width * height) / 16))
    for index in range(count):
        if rng.random() < 0.52:
            x = int(rng.integers(width * 0.05, width * 0.95))
            y0 = int(rng.integers(height * 0.04, height * 0.90))
            y1 = int(np.clip(y0 + rng.integers(height // 18, height // 5), 0, height - 1))
            draw.line((x, y0, x, y1), fill=int(255 * amount), width=1)
            if index % 3 == 0:
                draw.line((x - 4, y0, x + 4, y0), fill=int(190 * amount), width=1)
        else:
            y = int(rng.integers(height * 0.05, height * 0.95))
            x0 = int(rng.integers(width * 0.04, width * 0.90))
            x1 = int(np.clip(x0 + rng.integers(width // 18, width // 4), 0, width - 1))
            draw.line((x0, y, x1, y), fill=int(255 * amount), width=1)
            if index % 4 == 0:
                draw.line((x0, y - 4, x0, y + 4), fill=int(190 * amount), width=1)

    return np.asarray(image.filter(ImageFilter.GaussianBlur(0.32)), dtype=np.float32) / 255.0


def energy_pattern(height, width, settings):
    y = np.linspace(0.0, 1.0, height, dtype=np.float32)[:, None]
    x = np.linspace(0.0, 1.0, width, dtype=np.float32)[None, :]
    center = np.exp(-((x - 0.5) ** 2) * 9.0) * 0.62 + np.exp(-((y - 0.5) ** 2) * 5.5) * 0.38
    waves = (np.sin((x * 24.0) + (y * 5.0) + settings["seed"]) * 0.5 + 0.5)
    scan = (np.sin((y * 44.0) + settings["seed"] * 0.5) * 0.5 + 0.5)
    core = np.clip(center * 0.74 + waves * settings.get("energy_lines", 0.18) + scan * 0.09, 0, 1)
    return np.asarray(Image.fromarray((core * 255).astype(np.uint8), "L").filter(ImageFilter.GaussianBlur(0.85)), dtype=np.float32) / 255.0


def colorize_energy(rgb, settings, noise_soft, scratches):
    height, width, _ = rgb.shape
    core = energy_pattern(height, width, settings)
    core_color = np.array(settings.get("glow_core", (1.0, 1.0, 1.0)), dtype=np.float32)
    edge_color = np.array(settings.get("glow_edge", (0.0, 0.1, 0.2)), dtype=np.float32)
    luma = np.clip(rgb.mean(axis=2), 0, 1)
    energy = np.clip((luma * 0.45) + (core * 0.78) + ((noise_soft - 0.5) * 0.10), 0, 1)
    visible = edge_color * (1.0 - energy[..., None]) + core_color * energy[..., None]
    hot_core = np.clip((core - 0.72) / 0.28, 0, 1)
    visible = visible * (1.0 - hot_core[..., None]) + np.ones_like(visible) * hot_core[..., None]
    visible = np.clip(visible + scratches[..., None] * 0.025, 0, 1)
    return visible


def add_decals(rgb, settings):
    height, width, _ = rgb.shape
    image = Image.fromarray(np.clip(rgb * 255, 0, 255).astype(np.uint8), "RGB")
    draw = ImageDraw.Draw(image, "RGBA")
    rng = np.random.default_rng(settings["seed"] + 1000)
    decal = settings["decal"]
    count = 18 if not settings.get("glow") else 6
    for index in range(count):
        x = int(rng.integers(width * 0.08, width * 0.88))
        y = int(rng.integers(height * 0.10, height * 0.88))
        size = int(rng.integers(max(10, width // 120), max(18, width // 52)))
        alpha = 92 if index % 3 else 128
        if index % 3 == 0:
            draw.line((x, y, x + size, y), fill=(*decal, alpha), width=max(1, size // 9))
            draw.line((x, y + size // 3, x + size // 2, y + size // 3), fill=(*decal, alpha), width=max(1, size // 12))
        elif index % 3 == 1:
            draw.rectangle((x, y, x + size, y + max(2, size // 5)), outline=(*decal, alpha), width=max(1, size // 12))
        else:
            points = [(x, y + size), (x + size // 2, y), (x + size, y + size)]
            draw.line(points + [points[0]], fill=(*decal, alpha), width=max(1, size // 12))

    return np.asarray(image, dtype=np.float32) / 255.0


def normal_from_height(height_map, strength):
    dx = np.roll(height_map, -1, axis=1) - np.roll(height_map, 1, axis=1)
    dy = np.roll(height_map, -1, axis=0) - np.roll(height_map, 1, axis=0)
    nx = -dx * strength
    ny = dy * strength
    nz = np.ones_like(height_map)
    length = np.sqrt(nx * nx + ny * ny + nz * nz)
    normal = np.stack(
        (
            nx / length * 0.5 + 0.5,
            ny / length * 0.5 + 0.5,
            nz / length * 0.5 + 0.5,
        ),
        axis=2,
    )
    return normal


def polish_material(texture_set, settings):
    source = VISIBLE_SOURCE / f"{texture_set}_2D_View.png"
    rgb = load_rgb(source)
    height, width, _ = rgb.shape

    noise_soft = softened_noise(height, width, settings["seed"], 5.0)
    noise_fine = softened_noise(height, width, settings["seed"] + 1, 0.9)
    edges = edge_mask(rgb)
    scratches = scratch_mask(height, width, settings["seed"] + 2, 72)

    visible = rgb.copy()
    if settings.get("glow"):
        visible = colorize_energy(visible, settings, noise_soft, scratches)
    else:
        visible = material_grade(visible, settings)
        visible = np.clip(visible * 1.05 + 0.010, 0, 1)
        wear_color = np.array((0.82, 0.84, 0.90), dtype=np.float32)
        panel_lines = panel_line_mask(height, width, settings["seed"] + 3, settings.get("line_alpha", 0.10))
        wear = np.clip(edges * settings["wear"] + scratches * settings["scratch"] + panel_lines * 0.52, 0, 0.30)
        visible = visible * (1.0 - wear[..., None]) + wear[..., None] * wear_color
        edge_lift = np.clip(edges * settings.get("edge_highlight", 0.20), 0, 0.18)
        grime = np.clip((1.0 - noise_soft) * settings.get("grime", 0.030) + scratches * 0.020, 0, 0.08)
        visible = np.clip(visible - grime[..., None] + edge_lift[..., None] + (noise_fine - 0.5)[..., None] * settings["noise"], 0, 1)
        if "value_floor" in settings:
            floor = np.array(settings["value_floor"], dtype=np.float32)
            visible = np.maximum(visible, floor)

    visible = add_decals(visible, settings)
    save_rgb(visible, VISIBLE_TARGET / f"{texture_set}_2D_View.png")

    fallback = (height, width)
    old_height = load_rgb(DOC_SOURCE / f"{texture_set}_Height.png", fallback, 0.50).mean(axis=2)
    old_ao = load_rgb(DOC_SOURCE / f"{texture_set}_Mixed_AO.png", fallback, 0.78).mean(axis=2)
    metalness = load_rgb(DOC_SOURCE / f"{texture_set}_Base_metalness.png", fallback, 0.0).mean(axis=2)
    roughness = load_rgb(DOC_SOURCE / f"{texture_set}_Specular_roughness.png", fallback, 0.45).mean(axis=2)

    panel_lines = panel_line_mask(height, width, settings["seed"] + 3, settings.get("line_alpha", 0.10))
    detail_height = old_height + (noise_fine - 0.5) * settings["height"] + scratches * settings["height"] * 0.9 - edges * settings["height"] * 0.35 - panel_lines * settings["height"] * 0.42
    detail_height = np.clip(detail_height, 0, 1)
    save_luma(detail_height, DOC_TARGET / f"{texture_set}_Height.png")
    save_rgb(normal_from_height(detail_height, 3.2 if not settings.get("glow") else 1.4), DOC_TARGET / f"{texture_set}_Normal_OpenGL.png")

    ao = np.clip(old_ao - edges * 0.10 - scratches * 0.045 - panel_lines * 0.08, 0, 1)
    save_luma(ao, DOC_TARGET / f"{texture_set}_Mixed_AO.png")

    polished_roughness = roughness + (noise_soft - 0.5) * 0.12 + scratches * 0.10 + panel_lines * 0.05 - edges * 0.055
    if settings.get("glow"):
        polished_roughness = roughness + (noise_soft - 0.5) * 0.035 - energy_pattern(height, width, settings) * 0.10
    polished_roughness = np.clip(polished_roughness, 0.04, 0.96)
    smoothness = 1.0 - polished_roughness
    metallic_gloss = np.dstack((metalness, metalness, metalness, smoothness))
    save_rgba(metallic_gloss, DOC_TARGET / f"{texture_set}_MetallicGloss.png")

    emission_path = None
    if settings.get("glow"):
        energy = energy_pattern(height, width, settings)
        emission_mask = np.clip((energy ** 1.35) * 0.82 + edges * 0.12 + scratches * 0.06, 0, 1)
        emission_path = DOC_TARGET / f"{texture_set}_EmissionMask.png"
        save_emission_mask(emission_mask, emission_path)

    result = {
        "texture_set": texture_set,
        "visible": str(VISIBLE_TARGET / f"{texture_set}_2D_View.png"),
        "height": str(DOC_TARGET / f"{texture_set}_Height.png"),
        "normal": str(DOC_TARGET / f"{texture_set}_Normal_OpenGL.png"),
        "ao": str(DOC_TARGET / f"{texture_set}_Mixed_AO.png"),
        "metallic_gloss": str(DOC_TARGET / f"{texture_set}_MetallicGloss.png"),
    }
    if emission_path is not None:
        result["emission"] = str(emission_path)

    return result


def main():
    results = []
    missing = []
    for texture_set, settings in MATERIALS.items():
        source = VISIBLE_SOURCE / f"{texture_set}_2D_View.png"
        if not source.exists():
            missing.append(str(source))
            continue
        results.append(polish_material(texture_set, settings))

    payload = {
        "status": "success" if not missing else "partial",
        "texture_count": len(results),
        "textures": results,
        "missing": missing,
    }
    RESULT_PATH.parent.mkdir(parents=True, exist_ok=True)
    RESULT_PATH.write_text(json.dumps(payload, indent=2), encoding="utf-8")
    print(json.dumps(payload, indent=2))


if __name__ == "__main__":
    main()
