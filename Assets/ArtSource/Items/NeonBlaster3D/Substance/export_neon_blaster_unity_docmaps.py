import json
import os

import substance_painter as sp
from substance_painter import export, project, textureset


ROOT = (
    "C:/Users/mrodr/Documents/Codex/2026-06-30/ho/outputs/"
    "NeonRoyale_UnityScaffold/Assets/ArtSource/Items/NeonBlaster3D/Substance"
)
EXPORT_DIR = os.path.join(ROOT, "Exports", "UnityDocMaps")
SPP_PATH = os.path.join(ROOT, "NR_Item_NeonBlaster_BakePass.spp")
RESULT_PATH = os.path.join(ROOT, "Exports", "UnityDocMaps_export_result.json")
PRESET_DUMP_PATH = os.path.join(ROOT, "Exports", "Painter_export_presets.json")
ERROR_PATH = os.path.join(ROOT, "Exports", "UnityDocMaps_export_error.txt")


def choose_export_preset():
    presets = export.list_predefined_export_presets()
    preset_dump = [
        {
            "name": str(getattr(preset, "name", "")),
            "url": str(getattr(preset, "url", "")),
        }
        for preset in presets
    ]
    os.makedirs(os.path.dirname(PRESET_DUMP_PATH), exist_ok=True)
    with open(PRESET_DUMP_PATH, "w", encoding="utf-8") as handle:
        json.dump(preset_dump, handle, indent=2)

    token_sets = (
        ("document", "channels", "normal", "ao", "no alpha"),
        ("doc-channel-normal-no-alpha",),
        ("pbr", "metallic", "roughness"),
        ("gltf",),
    )
    for tokens in token_sets:
        for preset in presets:
            haystack = (
                str(getattr(preset, "name", "")) + " " + str(getattr(preset, "url", ""))
            ).lower()
            if all(token in haystack for token in tokens):
                return preset
    raise RuntimeError("No usable Painter export preset found.")


def export_textures():
    os.makedirs(EXPORT_DIR, exist_ok=True)
    preset = choose_export_preset()
    export_list = [{"rootPath": texture_set.name} for texture_set in textureset.all_texture_sets()]
    config = {
        "defaultExportPreset": preset.url,
        "exportList": export_list,
        "exportMesh": False,
        "exportMeshTessellation": False,
        "exportParameters": [
            {
                "filter": {},
                "parameters": {
                    "dilationDistance": 16,
                    "paddingAlgorithm": "infinite",
                    "fileFormat": "png",
                    "bitDepth": "8",
                },
            }
        ],
        "exportPath": EXPORT_DIR,
        "exportPresets": [],
        "exportShaderParams": False,
        "exportUSD": False,
    }
    result = export.export_project_textures(config)
    project.save_as(SPP_PATH)
    payload = {
        "preset": preset.name,
        "status": str(result.status),
        "texture_count": len(result.textures or []),
        "textures": [str(texture) for texture in (result.textures or [])],
        "export_dir": EXPORT_DIR,
    }
    with open(RESULT_PATH, "w", encoding="utf-8") as handle:
        json.dump(payload, handle, indent=2)
    print("Neon Blaster Unity document-map export:", RESULT_PATH)


try:
    export_textures()
except Exception as exc:
    os.makedirs(os.path.dirname(ERROR_PATH), exist_ok=True)
    with open(ERROR_PATH, "w", encoding="utf-8") as handle:
        handle.write(repr(exc))
    raise
