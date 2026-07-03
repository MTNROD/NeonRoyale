import substance_painter as sp
from substance_painter import layerstack, project, textureset
from substance_painter.colormanagement import Color, GenericColorSpace


SPP_PATH = (
    "C:/Users/mrodr/Documents/Codex/2026-06-30/ho/outputs/"
    "NeonRoyale_UnityScaffold/Assets/ArtSource/Items/NeonBlaster3D/"
    "Substance/NR_Item_NeonBlaster_BakePass.spp"
)


MATERIAL_PASS = {
    "NR_BLS_DarkGunmetal": {
        "name": "NR_Base_DarkGunmetal",
        "base": (0.018, 0.020, 0.030),
        "metallic": 0.86,
        "roughness": 0.36,
    },
    "NR_BLS_GraphitePanels": {
        "name": "NR_Base_GraphitePanels",
        "base": (0.075, 0.070, 0.095),
        "metallic": 0.74,
        "roughness": 0.43,
    },
    "NR_BLS_CutEdgeSteel": {
        "name": "NR_Base_CutEdgeSteel",
        "base": (0.34, 0.33, 0.38),
        "metallic": 0.90,
        "roughness": 0.26,
    },
    "NR_BLS_RibbedGripRubber": {
        "name": "NR_Base_RibbedGripRubber",
        "base": (0.020, 0.020, 0.026),
        "metallic": 0.04,
        "roughness": 0.76,
    },
    "NR_BLS_EnergyGlass_Magenta": {
        "name": "NR_Base_EnergyGlass_Magenta",
        "base": (1.00, 0.18, 0.95),
        "metallic": 0.00,
        "roughness": 0.08,
        "emissive": (1.00, 0.08, 0.92),
    },
    "NR_BLS_Emission_Cyan": {
        "name": "NR_Base_Emission_Cyan",
        "base": (0.00, 0.90, 1.00),
        "metallic": 0.00,
        "roughness": 0.18,
        "emissive": (0.00, 0.90, 1.00),
    },
    "NR_BLS_Emission_Magenta": {
        "name": "NR_Base_Emission_Magenta",
        "base": (1.00, 0.08, 0.92),
        "metallic": 0.00,
        "roughness": 0.16,
        "emissive": (1.00, 0.05, 0.92),
    },
}


def color(rgb):
    return Color(rgb[0], rgb[1], rgb[2], GenericColorSpace.sRGB)


def grey(value):
    return Color(value, value, value, GenericColorSpace.Raw)


def get_emissive_channel():
    for name in ("Emissive", "EmissiveColor", "Emission", "EmissiveIntensity"):
        channel = getattr(textureset.ChannelType, name, None)
        if channel is not None:
            return channel
    return None


def texture_set_material_name(texture_set):
    return getattr(texture_set, "name", str(texture_set))


def apply_material_pass():
    emissive_channel = get_emissive_channel()
    changed = []
    missing = []

    with layerstack.ScopedModification("Neon Blaster base material pass"):
        for texture_set in textureset.all_texture_sets():
            tex_name = texture_set_material_name(texture_set)
            settings = MATERIAL_PASS.get(tex_name)
            if settings is None:
                missing.append(tex_name)
                continue

            stack = texture_set.all_stacks()[0]
            insert_position = layerstack.InsertPosition.from_textureset_stack(stack)
            fill = layerstack.insert_fill(insert_position)
            fill.set_name(settings["name"])

            fill.set_source(textureset.ChannelType.BaseColor, color(settings["base"]))
            fill.set_source(textureset.ChannelType.Metallic, grey(settings["metallic"]))
            fill.set_source(textureset.ChannelType.Roughness, grey(settings["roughness"]))

            if emissive_channel is not None and "emissive" in settings:
                try:
                    fill.set_source(emissive_channel, color(settings["emissive"]))
                except Exception:
                    pass

            changed.append(tex_name)

    project.save_as(SPP_PATH)
    return changed, missing


changed_sets, missing_sets = apply_material_pass()
print("Neon Blaster base material pass applied:", ", ".join(changed_sets))
if missing_sets:
    print("Texture sets without configured base material:", ", ".join(missing_sets))
