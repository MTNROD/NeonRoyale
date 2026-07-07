import json
import os

import bpy
import mathutils


SOURCE_ROOT = r"C:\Users\mrodr\Documents\Modelos3D\Panda2"
OUTPUT_PATH = r"C:\Users\mrodr\Documents\GitHub\NeonRoyale\Temp\PandaWardrobeFitting\panda_source_asset_inspection.json"

ASSETS = {
    "base": (
        "Meshy_AI_Panda_Base_Mannequin_0706170943_image-to-3d-texture_fbx",
        "Meshy_AI_Panda_Base_Mannequin_0706170943_image-to-3d-texture.fbx",
    ),
    "jacket": (
        "Meshy_AI_Panda_Neon_Jacket_Hoo_0706172243_image-to-3d-texture_fbx",
        "Meshy_AI_Panda_Neon_Jacket_Hoo_0706172243_image-to-3d-texture.fbx",
    ),
    "pants": (
        "Meshy_AI_Panda_Neon_Cargo_Pant_0706172410_image-to-3d-texture_fbx",
        "Meshy_AI_Panda_Neon_Cargo_Pant_0706172410_image-to-3d-texture.fbx",
    ),
    "shoes": (
        "Meshy_AI_Panda_Neon_Sneakers_0706172702_image-to-3d-texture_fbx",
        "Meshy_AI_Panda_Neon_Sneakers_0706172702_image-to-3d-texture.fbx",
    ),
    "gloves": (
        "Meshy_AI_Panda_Neon_Gloves_0706172801_image-to-3d-texture_fbx",
        "Meshy_AI_Panda_Neon_Gloves_0706172801_image-to-3d-texture.fbx",
    ),
    "glasses": (
        "Meshy_AI_Panda_Neon_Glasses_0706172139_image-to-3d-texture_fbx",
        "Meshy_AI_Panda_Neon_Glasses_0706172139_image-to-3d-texture.fbx",
    ),
    "necklace": (
        "Meshy_AI_Panda_Gold_Paw_Neckla_0706172943_image-to-3d-texture_fbx",
        "Meshy_AI_Panda_Gold_Paw_Neckla_0706172943_image-to-3d-texture.fbx",
    ),
    "wallet_chain": (
        "Meshy_AI_Panda_Gold_Wallet_Cha_0706173022_image-to-3d-texture_fbx",
        "Meshy_AI_Panda_Gold_Wallet_Cha_0706173022_image-to-3d-texture.fbx",
    ),
}


def clear_scene():
    bpy.ops.object.select_all(action="SELECT")
    bpy.ops.object.delete()


def import_asset(folder, filename):
    path = os.path.join(SOURCE_ROOT, folder, filename)
    bpy.ops.import_scene.fbx(filepath=path)


def object_bounds(obj):
    corners = [obj.matrix_world @ mathutils.Vector(corner) for corner in obj.bound_box]
    min_v = mathutils.Vector((
        min(corner.x for corner in corners),
        min(corner.y for corner in corners),
        min(corner.z for corner in corners),
    ))
    max_v = mathutils.Vector((
        max(corner.x for corner in corners),
        max(corner.y for corner in corners),
        max(corner.z for corner in corners),
    ))
    center = (min_v + max_v) * 0.5
    size = max_v - min_v
    return {
        "center": [round(center.x, 6), round(center.y, 6), round(center.z, 6)],
        "size": [round(size.x, 6), round(size.y, 6), round(size.z, 6)],
    }


def inspect_asset(key, folder, filename):
    clear_scene()
    import_asset(folder, filename)
    result = {
        "objects": [],
        "total_vertices": 0,
        "total_faces": 0,
    }
    for obj in bpy.data.objects:
        if obj.type != "MESH":
            continue
        mesh = obj.data
        materials = [slot.material.name if slot.material else "" for slot in obj.material_slots]
        result["total_vertices"] += len(mesh.vertices)
        result["total_faces"] += len(mesh.polygons)
        result["objects"].append({
            "name": obj.name,
            "mesh": mesh.name,
            "vertices": len(mesh.vertices),
            "faces": len(mesh.polygons),
            "bounds": object_bounds(obj),
            "materials": materials,
        })
    return result


def main():
    os.makedirs(os.path.dirname(OUTPUT_PATH), exist_ok=True)
    report = {}
    for key, (folder, filename) in ASSETS.items():
        report[key] = inspect_asset(key, folder, filename)
    with open(OUTPUT_PATH, "w", encoding="utf-8") as file:
        json.dump(report, file, indent=2)


if __name__ == "__main__":
    main()
