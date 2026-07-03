import math
import os
from pathlib import Path

import bpy
from mathutils import Vector


PROJECT_ROOT = Path(__file__).resolve().parents[1]
ART_SOURCE = PROJECT_ROOT / "Assets" / "ArtSource" / "Items"
GLB_EXPORTS = ART_SOURCE / "Exports"
WORLD_MODELS = PROJECT_ROOT / "Assets" / "Resources" / "Items" / "WorldModels"
PREVIEWS = PROJECT_ROOT / "Assets" / "Resources" / "Items" / "Previews"


def clear_scene():
    bpy.ops.object.select_all(action="SELECT")
    bpy.ops.object.delete()


def ensure_dirs():
    ART_SOURCE.mkdir(parents=True, exist_ok=True)
    GLB_EXPORTS.mkdir(parents=True, exist_ok=True)
    WORLD_MODELS.mkdir(parents=True, exist_ok=True)
    PREVIEWS.mkdir(parents=True, exist_ok=True)


def make_mat(name, base, emission=None, strength=1.0, metallic=0.0, roughness=0.35):
    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    nodes = mat.node_tree.nodes
    bsdf = nodes.get("Principled BSDF")
    if emission:
        nodes.clear()
        output = nodes.new(type="ShaderNodeOutputMaterial")
        shader = nodes.new(type="ShaderNodeEmission")
        shader.inputs["Color"].default_value = base
        shader.inputs["Strength"].default_value = strength
        mat.node_tree.links.new(shader.outputs["Emission"], output.inputs["Surface"])
    elif bsdf:
        bsdf.inputs["Base Color"].default_value = base
        bsdf.inputs["Metallic"].default_value = metallic
        bsdf.inputs["Roughness"].default_value = roughness
    return mat


def cube_obj(name, location, scale, material, parent=None, rotation=(0.0, 0.0, 0.0), bevel=0.025):
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=location, rotation=rotation)
    obj = bpy.context.object
    obj.name = name
    obj.dimensions = scale
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    if material:
        obj.data.materials.append(material)
    if bevel:
        mod = obj.modifiers.new("Small bevel", "BEVEL")
        mod.width = bevel
        mod.segments = 2
        obj.modifiers.new("Weighted normals", "WEIGHTED_NORMAL")
    if parent:
        obj.parent = parent
        obj.location = location
        obj.rotation_euler = rotation
    return obj


def cyl_obj(name, location, radius, depth, material, parent=None, vertices=48, rotation=(0.0, 0.0, 0.0), bevel=0.01):
    bpy.ops.mesh.primitive_cylinder_add(vertices=vertices, radius=radius, depth=depth, location=location, rotation=rotation)
    obj = bpy.context.object
    obj.name = name
    if material:
        obj.data.materials.append(material)
    if bevel:
        mod = obj.modifiers.new("Soft rim", "BEVEL")
        mod.width = bevel
        mod.segments = 2
        obj.modifiers.new("Weighted normals", "WEIGHTED_NORMAL")
    if parent:
        obj.parent = parent
        obj.location = location
        obj.rotation_euler = rotation
    return obj


def torus_obj(name, location, major_radius, minor_radius, material, parent=None, rotation=(0.0, 0.0, 0.0)):
    bpy.ops.mesh.primitive_torus_add(
        major_segments=72,
        minor_segments=12,
        major_radius=major_radius,
        minor_radius=minor_radius,
        location=location,
        rotation=rotation,
    )
    obj = bpy.context.object
    obj.name = name
    if material:
        obj.data.materials.append(material)
    if parent:
        obj.parent = parent
        obj.location = location
        obj.rotation_euler = rotation
    return obj


def prism_from_points(name, points, depth, material, parent=None, location=(0.0, 0.0, 0.0), rotation=(0.0, 0.0, 0.0), bevel=0.015):
    half = depth * 0.5
    verts = [(x, y, -half) for x, y in points] + [(x, y, half) for x, y in points]
    n = len(points)
    faces = [tuple(range(n)), tuple(range(n, n * 2))]
    for i in range(n):
        faces.append((i, (i + 1) % n, ((i + 1) % n) + n, i + n))
    mesh = bpy.data.meshes.new(name + "Mesh")
    mesh.from_pydata(verts, [], faces)
    mesh.update()
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    obj.location = location
    obj.rotation_euler = rotation
    if material:
        mesh.materials.append(material)
    if bevel:
        mod = obj.modifiers.new("Edge bevel", "BEVEL")
        mod.width = bevel
        mod.segments = 2
        obj.modifiers.new("Weighted normals", "WEIGHTED_NORMAL")
    if parent:
        obj.parent = parent
        obj.location = location
        obj.rotation_euler = rotation
    return obj


def prism_xz_from_points(name, points, depth, material, parent=None, location=(0.0, 0.0, 0.0), rotation=(0.0, 0.0, 0.0), bevel=0.015):
    half = depth * 0.5
    verts = [(x, -half, z) for x, z in points] + [(x, half, z) for x, z in points]
    n = len(points)
    faces = [tuple(range(n)), tuple(range(n, n * 2))]
    for i in range(n):
        faces.append((i, (i + 1) % n, ((i + 1) % n) + n, i + n))
    mesh = bpy.data.meshes.new(name + "Mesh")
    mesh.from_pydata(verts, [], faces)
    mesh.update()
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    obj.location = location
    obj.rotation_euler = rotation
    if material:
        mesh.materials.append(material)
    if bevel:
        mod = obj.modifiers.new("Edge bevel", "BEVEL")
        mod.width = bevel
        mod.segments = 2
        obj.modifiers.new("Weighted normals", "WEIGHTED_NORMAL")
    if parent:
        obj.parent = parent
        obj.location = location
        obj.rotation_euler = rotation
    return obj


def root_empty(name, location):
    obj = bpy.data.objects.new(name, None)
    obj.empty_display_type = "CUBE"
    obj.empty_display_size = 0.4
    obj.location = location
    bpy.context.collection.objects.link(obj)
    return obj


def create_medkit(mats):
    root = root_empty("NR_Item_Medkit", (-2.6, 0.0, 0.0))
    casing = mats["casing"]
    green = mats["green"]
    cyan = mats["cyan"]
    ring = mats["soft_green"]

    cube_obj("Medkit_Dark_Case", (0.0, 0.0, 0.24), (0.86, 0.72, 0.32), casing, root, bevel=0.055)
    cube_obj("Medkit_Top_Neon_Panel", (0.0, -0.01, 0.43), (0.66, 0.54, 0.045), green, root, bevel=0.025)
    cube_obj("Medkit_Cross_Horizontal", (0.0, -0.01, 0.49), (0.48, 0.13, 0.06), cyan, root, bevel=0.018)
    cube_obj("Medkit_Cross_Vertical", (0.0, -0.01, 0.50), (0.13, 0.44, 0.07), cyan, root, bevel=0.018)
    cube_obj("Medkit_Left_Grip", (-0.48, 0.0, 0.24), (0.08, 0.48, 0.18), green, root, bevel=0.03)
    cube_obj("Medkit_Right_Grip", (0.48, 0.0, 0.24), (0.08, 0.48, 0.18), green, root, bevel=0.03)
    torus_obj("Medkit_Rarity_Base_Ring", (0.0, 0.0, 0.055), 0.48, 0.018, ring, root)
    return root


def create_shield(mats):
    root = root_empty("NR_Item_Shield", (0.0, 0.0, 0.0))
    casing = mats["casing"]
    blue = mats["blue"]
    cyan = mats["cyan"]

    cyl_obj("Shield_Dark_Projector", (0.0, 0.0, 0.08), 0.28, 0.16, casing, root, vertices=48, bevel=0.025)
    torus_obj("Shield_Ground_Halo", (0.0, 0.0, 0.17), 0.43, 0.022, blue, root)
    shield_points = [(-0.32, -0.22), (-0.25, 0.18), (0.0, 0.36), (0.25, 0.18), (0.32, -0.22), (0.0, -0.42)]
    prism_xz_from_points(
        "Shield_Energy_Plate",
        shield_points,
        0.075,
        blue,
        root,
        location=(0.0, -0.03, 0.62),
        rotation=(0.0, 0.0, 0.0),
        bevel=0.025,
    )
    cube_obj("Shield_Center_Stripe", (0.0, -0.085, 0.61), (0.07, 0.04, 0.50), casing, root, bevel=0.012)
    cube_obj("Shield_Lower_Notch", (0.0, -0.09, 0.44), (0.28, 0.045, 0.12), casing, root, bevel=0.012)
    torus_obj("Shield_Upper_Energy_Ring", (0.0, 0.0, 0.92), 0.30, 0.014, cyan, root)
    return root


def create_speedboost(mats):
    root = root_empty("NR_Item_SpeedBoost", (2.6, 0.0, 0.0))
    casing = mats["casing"]
    yellow = mats["yellow"]
    magenta = mats["magenta"]

    cube_obj("SpeedBoost_Dark_Backplate", (0.0, 0.0, 0.46), (0.64, 0.08, 0.92), casing, root, rotation=(0.0, 0.0, math.radians(-10)), bevel=0.045)
    bolt_points = [(-0.06, 0.42), (-0.32, 0.02), (-0.10, 0.02), (-0.22, -0.42), (0.34, 0.14), (0.08, 0.14)]
    prism_xz_from_points(
        "SpeedBoost_Neon_Bolt",
        bolt_points,
        0.15,
        yellow,
        root,
        location=(0.0, -0.06, 0.48),
        rotation=(0.0, 0.0, math.radians(-8)),
        bevel=0.025,
    )
    cube_obj("SpeedBoost_Front_Arrow_Left", (-0.19, -0.08, 0.86), (0.14, 0.12, 0.26), magenta, root, rotation=(0.0, 0.0, math.radians(38)), bevel=0.02)
    cube_obj("SpeedBoost_Front_Arrow_Right", (0.19, -0.08, 0.86), (0.14, 0.12, 0.26), magenta, root, rotation=(0.0, 0.0, math.radians(-38)), bevel=0.02)
    cube_obj("SpeedBoost_Tail_Arrow_Left", (-0.20, -0.08, 0.12), (0.12, 0.12, 0.24), magenta, root, rotation=(0.0, 0.0, math.radians(-38)), bevel=0.02)
    cube_obj("SpeedBoost_Tail_Arrow_Right", (0.20, -0.08, 0.12), (0.12, 0.12, 0.24), magenta, root, rotation=(0.0, 0.0, math.radians(38)), bevel=0.02)
    torus_obj("SpeedBoost_Rarity_Base_Ring", (0.0, 0.0, 0.055), 0.48, 0.018, magenta, root)
    return root


def create_lighting_and_camera():
    bpy.ops.object.light_add(type="AREA", location=(0.0, 4.0, 4.5))
    light = bpy.context.object
    light.name = "Preview_Key_Light"
    light.data.energy = 450
    light.data.size = 4.0

    bpy.ops.object.camera_add(location=(0.0, -5.8, 2.1), rotation=(math.radians(68), 0.0, 0.0))
    camera = bpy.context.object
    bpy.context.scene.camera = camera
    camera.name = "Preview_Camera"
    camera.data.type = "ORTHO"
    camera.data.ortho_scale = 5.7

    bpy.context.scene.render.engine = "BLENDER_EEVEE"
    if hasattr(bpy.context.scene, "eevee"):
        bpy.context.scene.eevee.taa_render_samples = 64
    bpy.context.scene.world.color = (0.005, 0.008, 0.02)
    bpy.context.scene.render.resolution_x = 1400
    bpy.context.scene.render.resolution_y = 900


def look_at(obj, target):
    direction = Vector(target) - obj.location
    obj.rotation_euler = direction.to_track_quat("-Z", "Y").to_euler()


def select_hierarchy(root):
    bpy.ops.object.select_all(action="DESELECT")
    for child in root.children_recursive:
        child.select_set(True)
    root.select_set(True)
    bpy.context.view_layer.objects.active = root


def export_item(root, name):
    select_hierarchy(root)
    fbx_path = WORLD_MODELS / f"NR_Item_{name}.fbx"
    glb_path = GLB_EXPORTS / f"NR_Item_{name}.glb"
    previous_location = root.location.copy()
    root.location = (0.0, 0.0, 0.0)
    bpy.context.view_layer.update()
    bpy.ops.export_scene.fbx(
        filepath=str(fbx_path),
        use_selection=True,
        apply_unit_scale=True,
        bake_space_transform=False,
        object_types={"EMPTY", "MESH"},
        add_leaf_bones=False,
    )
    bpy.ops.export_scene.gltf(
        filepath=str(glb_path),
        use_selection=True,
        export_format="GLB",
    )
    root.location = previous_location
    bpy.context.view_layer.update()


def render_preview(name, camera_location, target, ortho_scale):
    camera = bpy.context.scene.camera
    camera.location = camera_location
    look_at(camera, target)
    camera.data.ortho_scale = ortho_scale
    bpy.context.scene.render.filepath = str(PREVIEWS / f"NR_Item_{name}_preview.png")
    bpy.ops.render.render(write_still=True)


def main():
    ensure_dirs()
    clear_scene()
    mats = {
        "casing": make_mat("NR_Item_Casing", (0.01, 0.018, 0.045, 1.0), (0.02, 0.04, 0.08, 1.0), 0.6, metallic=0.15),
        "green": make_mat("NR_Item_Medkit_Green", (0.0, 1.0, 0.28, 1.0), (0.0, 3.2, 0.9, 1.0), 1.8),
        "cyan": make_mat("NR_Item_Cyan_Cross", (0.0, 0.9, 1.0, 1.0), (0.0, 2.8, 3.2, 1.0), 1.6),
        "blue": make_mat("NR_Item_Shield_Blue", (0.0, 0.46, 1.0, 1.0), (0.0, 1.8, 3.8, 1.0), 1.8),
        "yellow": make_mat("NR_Item_Speed_Yellow", (1.0, 0.92, 0.05, 1.0), (3.3, 2.7, 0.15, 1.0), 1.6),
        "magenta": make_mat("NR_Item_Boost_Magenta", (1.0, 0.0, 0.84, 1.0), (3.0, 0.0, 2.4, 1.0), 1.7),
        "soft_green": make_mat("NR_Item_Soft_Green_Ring", (0.1, 1.0, 0.45, 1.0), (0.3, 2.4, 0.8, 1.0), 1.2),
    }

    roots = {
        "Medkit": create_medkit(mats),
        "Shield": create_shield(mats),
        "SpeedBoost": create_speedboost(mats),
    }
    create_lighting_and_camera()

    bpy.ops.wm.save_as_mainfile(filepath=str(ART_SOURCE / "NR_Items_Collectibles.blend"))
    for name, root in roots.items():
        export_item(root, name)

    render_preview("Medkit", (-2.6, -3.0, 1.35), (-2.6, 0.0, 0.34), 1.9)
    render_preview("Shield", (0.0, -3.2, 1.55), (0.0, 0.0, 0.52), 1.95)
    render_preview("SpeedBoost", (2.6, -3.0, 1.45), (2.6, 0.0, 0.48), 1.95)
    render_preview("Collectibles", (0.0, -6.2, 2.35), (0.0, 0.0, 0.45), 7.4)


if __name__ == "__main__":
    main()
