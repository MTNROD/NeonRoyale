import json
import mathutils
import os
import sys

import bpy


FBX_PATHS = {
    "base_textured": r"C:\Users\mrodr\Documents\Modelos3D\Panda2\Meshy_AI_Panda_Base_Mannequin_0706170943_image-to-3d-texture_fbx\Meshy_AI_Panda_Base_Mannequin_0706170943_image-to-3d-texture.fbx",
    "base_biped": r"C:\Users\mrodr\Documents\Modelos3D\Panda2\Meshy_AI_Panda_Base_Mannequin__biped\Meshy_AI_Panda_Base_Mannequin__biped_Character_output.fbx",
    "jacket": r"C:\Users\mrodr\Documents\Modelos3D\Panda2\Meshy_AI_Panda_Neon_Jacket_Hoo_0706172243_image-to-3d-texture_fbx\Meshy_AI_Panda_Neon_Jacket_Hoo_0706172243_image-to-3d-texture.fbx",
    "pants": r"C:\Users\mrodr\Documents\Modelos3D\Panda2\Meshy_AI_Panda_Neon_Cargo_Pant_0706172410_image-to-3d-texture_fbx\Meshy_AI_Panda_Neon_Cargo_Pant_0706172410_image-to-3d-texture.fbx",
    "sneakers": r"C:\Users\mrodr\Documents\Modelos3D\Panda2\Meshy_AI_Panda_Neon_Sneakers_0706172702_image-to-3d-texture_fbx\Meshy_AI_Panda_Neon_Sneakers_0706172702_image-to-3d-texture.fbx",
    "gloves": r"C:\Users\mrodr\Documents\Modelos3D\Panda2\Meshy_AI_Panda_Neon_Gloves_0706172801_image-to-3d-texture_fbx\Meshy_AI_Panda_Neon_Gloves_0706172801_image-to-3d-texture.fbx",
    "glasses": r"C:\Users\mrodr\Documents\Modelos3D\Panda2\Meshy_AI_Panda_Neon_Glasses_0706172139_image-to-3d-texture_fbx\Meshy_AI_Panda_Neon_Glasses_0706172139_image-to-3d-texture.fbx",
    "necklace": r"C:\Users\mrodr\Documents\Modelos3D\Panda2\Meshy_AI_Panda_Gold_Paw_Neckla_0706172943_image-to-3d-texture_fbx\Meshy_AI_Panda_Gold_Paw_Neckla_0706172943_image-to-3d-texture.fbx",
    "wallet_chain": r"C:\Users\mrodr\Documents\Modelos3D\Panda2\Meshy_AI_Panda_Gold_Wallet_Cha_0706173022_image-to-3d-texture_fbx\Meshy_AI_Panda_Gold_Wallet_Cha_0706173022_image-to-3d-texture.fbx",
}


def clear_scene():
    bpy.ops.object.select_all(action="SELECT")
    bpy.ops.object.delete()


def import_fbx(path):
    before = set(bpy.data.objects)
    bpy.ops.import_scene.fbx(filepath=path)
    return [obj for obj in bpy.data.objects if obj not in before]


def world_bounds(objects):
    corners = []
    for obj in objects:
        if obj.type != "MESH":
            continue
        for corner in obj.bound_box:
            corners.append(obj.matrix_world @ mathutils.Vector(corner))
    if not corners:
        return None
    min_v = mathutils.Vector((min(v.x for v in corners), min(v.y for v in corners), min(v.z for v in corners)))
    max_v = mathutils.Vector((max(v.x for v in corners), max(v.y for v in corners), max(v.z for v in corners)))
    size = max_v - min_v
    center = (min_v + max_v) * 0.5
    return {
        "min": [round(min_v.x, 6), round(min_v.y, 6), round(min_v.z, 6)],
        "max": [round(max_v.x, 6), round(max_v.y, 6), round(max_v.z, 6)],
        "center": [round(center.x, 6), round(center.y, 6), round(center.z, 6)],
        "size": [round(size.x, 6), round(size.y, 6), round(size.z, 6)],
    }


def summarize(path):
    clear_scene()
    imported = import_fbx(path)
    mesh_objects = [obj for obj in imported if obj.type == "MESH"]
    armatures = [obj for obj in imported if obj.type == "ARMATURE"]
    materials = sorted({slot.material.name for obj in mesh_objects for slot in obj.material_slots if slot.material})
    return {
        "path": path,
        "mesh_count": len(mesh_objects),
        "armature_count": len(armatures),
        "mesh_names": [obj.name for obj in mesh_objects],
        "armature_names": [obj.name for obj in armatures],
        "materials": materials,
        "bounds": world_bounds(mesh_objects),
        "vertex_count": sum(len(obj.data.vertices) for obj in mesh_objects),
        "poly_count": sum(len(obj.data.polygons) for obj in mesh_objects),
    }


def main():
    report = {name: summarize(path) for name, path in FBX_PATHS.items()}
    out_path = sys.argv[-1] if len(sys.argv) > 1 and sys.argv[-1].lower().endswith(".json") else r"C:\Users\mrodr\Documents\GitHub\NeonRoyale\Temp\panda_fbx_report.json"
    os.makedirs(os.path.dirname(out_path), exist_ok=True)
    with open(out_path, "w", encoding="utf-8") as f:
        json.dump(report, f, indent=2)


if __name__ == "__main__":
    main()
