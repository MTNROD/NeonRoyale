import math
from pathlib import Path

import bpy
from mathutils import Vector


PROJECT_ROOT = Path(__file__).resolve().parents[1]
ART_SOURCE = PROJECT_ROOT / "Assets" / "ArtSource" / "Items"
EXPORTS = ART_SOURCE / "Exports"
WORLD_MODELS = PROJECT_ROOT / "Assets" / "Resources" / "Items" / "WorldModels"
PREVIEWS = PROJECT_ROOT / "Assets" / "Resources" / "Items" / "Previews"


def clear_scene():
    bpy.ops.object.select_all(action="SELECT")
    bpy.ops.object.delete()


def ensure_dirs():
    ART_SOURCE.mkdir(parents=True, exist_ok=True)
    EXPORTS.mkdir(parents=True, exist_ok=True)
    WORLD_MODELS.mkdir(parents=True, exist_ok=True)
    PREVIEWS.mkdir(parents=True, exist_ok=True)


def mat_principled(name, base, emission=None, strength=0.0, metallic=0.0, roughness=0.28):
    mat = bpy.data.materials.new(name)
    mat.diffuse_color = base
    mat.use_nodes = True
    bsdf = None
    for node in mat.node_tree.nodes:
        if node.type == "BSDF_PRINCIPLED":
            bsdf = node
            break
    if bsdf:
        if "Base Color" in bsdf.inputs:
            bsdf.inputs["Base Color"].default_value = base
        if "Metallic" in bsdf.inputs:
            bsdf.inputs["Metallic"].default_value = metallic
        if "Roughness" in bsdf.inputs:
            bsdf.inputs["Roughness"].default_value = roughness
        if emission and "Emission Color" in bsdf.inputs:
            bsdf.inputs["Emission Color"].default_value = emission
        if emission and "Emission Strength" in bsdf.inputs:
            bsdf.inputs["Emission Strength"].default_value = strength
    return mat


def add_bevel(obj, width=0.025, segments=2):
    bevel = obj.modifiers.new("Chamfered sci-fi edges", "BEVEL")
    bevel.width = width
    bevel.segments = segments
    bevel.affect = "EDGES"
    obj.modifiers.new("Weighted normals", "WEIGHTED_NORMAL")


def cube(name, loc, scale, mat, bevel=0.025, rot=(0.0, 0.0, 0.0), parent=None):
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=loc, rotation=rot)
    obj = bpy.context.object
    obj.name = name
    obj.dimensions = scale
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    if mat:
        obj.data.materials.append(mat)
    if bevel:
        add_bevel(obj, bevel, 2)
    if parent:
        obj.parent = parent
    return obj


def cyl(name, loc, radius, depth, mat, vertices=48, bevel=0.01, rot=(0.0, 0.0, 0.0), parent=None):
    bpy.ops.mesh.primitive_cylinder_add(vertices=vertices, radius=radius, depth=depth, location=loc, rotation=rot)
    obj = bpy.context.object
    obj.name = name
    if mat:
        obj.data.materials.append(mat)
    if bevel:
        add_bevel(obj, bevel, 2)
    if parent:
        obj.parent = parent
    return obj


def torus(name, loc, major, minor, mat, rot=(0.0, 0.0, 0.0), parent=None):
    bpy.ops.mesh.primitive_torus_add(
        major_radius=major,
        minor_radius=minor,
        major_segments=72,
        minor_segments=10,
        location=loc,
        rotation=rot,
    )
    obj = bpy.context.object
    obj.name = name
    if mat:
        obj.data.materials.append(mat)
    if parent:
        obj.parent = parent
    return obj


def prism_xz(name, points, depth, mat, loc=(0.0, 0.0, 0.0), bevel=0.015, parent=None):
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
    obj.location = loc
    if mat:
        mesh.materials.append(mat)
    if bevel:
        add_bevel(obj, bevel, 2)
    if parent:
        obj.parent = parent
    return obj


def empty_root(name):
    root = bpy.data.objects.new(name, None)
    root.empty_display_type = "CUBE"
    root.empty_display_size = 0.45
    bpy.context.collection.objects.link(root)
    return root


def make_materials():
    return {
        "dark": mat_principled("NR_Medkit_Black_PBR", (0.006, 0.009, 0.014, 1.0), metallic=0.65, roughness=0.2),
        "gunmetal": mat_principled("NR_Medkit_Gunmetal_Edges", (0.18, 0.19, 0.18, 1.0), metallic=0.85, roughness=0.18),
        "deep_panel": mat_principled("NR_Medkit_Deep_Recess", (0.0, 0.012, 0.018, 1.0), metallic=0.25, roughness=0.38),
        "green": mat_principled("NR_Medkit_Neon_Green", (0.20, 1.0, 0.05, 1.0), (0.35, 3.0, 0.14, 1.0), 2.5, roughness=0.12),
        "soft_green": mat_principled("NR_Medkit_Soft_Green_Glass", (0.42, 1.0, 0.24, 1.0), (0.42, 2.2, 0.18, 1.0), 1.9, roughness=0.08),
        "cyan": mat_principled("NR_Medkit_Cyan_UI_Glow", (0.15, 0.9, 1.0, 1.0), (0.1, 1.6, 2.6, 1.0), 1.8, roughness=0.18),
    }


def build_medkit():
    mats = make_materials()
    root = empty_root("NR_Item_Medkit")

    # Main sci-fi case.
    cube("Medkit_Core_Case", (0.0, 0.0, 0.38), (1.45, 0.55, 0.55), mats["dark"], 0.06, parent=root)
    cube("Medkit_Top_Lid", (0.0, 0.0, 0.70), (1.18, 0.47, 0.12), mats["gunmetal"], 0.04, parent=root)
    cube("Medkit_Front_Recess", (0.0, -0.292, 0.39), (0.82, 0.055, 0.38), mats["deep_panel"], 0.025, parent=root)
    cube("Medkit_Back_Panel", (0.0, 0.292, 0.39), (1.0, 0.055, 0.36), mats["deep_panel"], 0.025, parent=root)

    # Front octagonal medical panel.
    oct_pts = [(-0.44, 0.20), (-0.31, 0.33), (0.31, 0.33), (0.44, 0.20), (0.44, -0.20), (0.31, -0.33), (-0.31, -0.33), (-0.44, -0.20)]
    prism_xz("Medkit_Front_Octagonal_Bezel", oct_pts, 0.07, mats["gunmetal"], loc=(0.0, -0.335, 0.40), bevel=0.025, parent=root)
    prism_xz("Medkit_Front_Dark_Octagon", [(x * 0.78, z * 0.78) for x, z in oct_pts], 0.075, mats["deep_panel"], loc=(0.0, -0.382, 0.40), bevel=0.018, parent=root)

    # Emissive cross built from two pieces, slightly raised.
    cube("Medkit_Neon_Cross_Vertical", (0.0, -0.43, 0.40), (0.18, 0.055, 0.40), mats["green"], 0.018, parent=root)
    cube("Medkit_Neon_Cross_Horizontal", (0.0, -0.435, 0.40), (0.46, 0.055, 0.17), mats["green"], 0.018, parent=root)
    cube("Medkit_Cross_Inner_Glass_V", (0.0, -0.468, 0.40), (0.12, 0.025, 0.31), mats["soft_green"], 0.012, parent=root)
    cube("Medkit_Cross_Inner_Glass_H", (0.0, -0.471, 0.40), (0.35, 0.025, 0.11), mats["soft_green"], 0.012, parent=root)

    # Heavy rounded side canisters and corner armor.
    for side, x in (("L", -0.86), ("R", 0.86)):
        cube(f"Medkit_{side}_Side_Block", (x, 0.0, 0.38), (0.34, 0.62, 0.63), mats["dark"], 0.07, parent=root)
        cube(f"Medkit_{side}_Outer_Gunmetal_Cap", (x, 0.0, 0.39), (0.24, 0.69, 0.72), mats["gunmetal"], 0.055, parent=root)
        for z in (0.13, 0.38, 0.63):
            cube(f"Medkit_{side}_Armor_Rib_{z:.2f}", (x, -0.34, z), (0.25, 0.06, 0.095), mats["gunmetal"], 0.018, parent=root)
        cube(f"Medkit_{side}_Vertical_Green_Tube", (x * 0.87, -0.345, 0.54), (0.07, 0.045, 0.45), mats["green"], 0.012, parent=root)
        cube(f"Medkit_{side}_Small_Front_Light", (x * 0.88, -0.405, 0.39), (0.16, 0.035, 0.045), mats["green"], 0.008, parent=root)

    # Side vent slats visible in the 3/4 reference.
    for i, z in enumerate((0.22, 0.32, 0.42, 0.52)):
        cube(f"Medkit_Right_Side_Green_Vent_{i}", (1.035, 0.16, z), (0.045, 0.25, 0.045), mats["green"], 0.008, parent=root)
        cube(f"Medkit_Left_Side_Dark_Vent_{i}", (-1.035, 0.16, z), (0.045, 0.25, 0.045), mats["deep_panel"], 0.008, parent=root)

    # Top neon lines and panel breaks.
    cube("Medkit_Top_Green_Strip_Front", (0.0, -0.31, 0.79), (0.92, 0.035, 0.045), mats["green"], 0.01, parent=root)
    cube("Medkit_Top_Green_Strip_Back", (0.0, 0.31, 0.79), (0.92, 0.035, 0.035), mats["green"], 0.01, parent=root)
    for x in (-0.52, -0.26, 0.26, 0.52):
        cube(f"Medkit_Top_Panel_Break_{x:.2f}", (x, 0.0, 0.81), (0.035, 0.43, 0.035), mats["deep_panel"], 0.006, parent=root)

    # Segmented handle: two supports plus ribbed grip.
    for x in (-0.48, 0.48):
        cube(f"Medkit_Handle_Support_Front_{x:.2f}", (x, -0.21, 0.96), (0.14, 0.12, 0.42), mats["gunmetal"], 0.035, parent=root)
        cube(f"Medkit_Handle_Support_Back_{x:.2f}", (x, 0.21, 0.96), (0.14, 0.12, 0.42), mats["gunmetal"], 0.035, parent=root)
    cube("Medkit_Handle_Grip_Base", (0.0, 0.0, 1.22), (0.88, 0.18, 0.16), mats["dark"], 0.04, parent=root)
    for i, x in enumerate((-0.36, -0.22, -0.08, 0.08, 0.22, 0.36)):
        cube(f"Medkit_Handle_Rib_{i}", (x, 0.0, 1.25), (0.075, 0.22, 0.18), mats["gunmetal"], 0.02, parent=root)

    # Lower hazard/light strip.
    cube("Medkit_Lower_Green_Bar", (0.0, -0.405, 0.105), (0.70, 0.04, 0.05), mats["green"], 0.008, parent=root)
    for i, x in enumerate((-0.28, -0.14, 0.0, 0.14, 0.28)):
        cube(f"Medkit_Lower_Hazard_Slash_{i}", (x, -0.445, 0.055), (0.055, 0.035, 0.12), mats["green"], 0.006, rot=(0.0, 0.0, math.radians(-18)), parent=root)

    # Small screw-like circles on the front.
    for x in (-0.50, 0.50):
        for z in (0.18, 0.62):
            cyl(f"Medkit_Front_Screw_{x}_{z}", (x, -0.45, z), 0.035, 0.025, mats["gunmetal"], vertices=20, bevel=0.004, rot=(math.pi / 2, 0.0, 0.0), parent=root)

    return root


def look_at(obj, target):
    direction = Vector(target) - obj.location
    obj.rotation_euler = direction.to_track_quat("-Z", "Y").to_euler()


def setup_scene():
    bpy.ops.object.light_add(type="AREA", location=(-2.4, -3.2, 4.2))
    key = bpy.context.object
    key.name = "Medkit_Key_Light"
    key.data.energy = 580
    key.data.size = 4.2

    bpy.ops.object.light_add(type="POINT", location=(1.8, -2.2, 1.2))
    rim = bpy.context.object
    rim.name = "Green_Rim_Glow"
    rim.data.color = (0.45, 1.0, 0.2)
    rim.data.energy = 130
    rim.data.shadow_soft_size = 4

    bpy.ops.object.camera_add(location=(2.25, -3.2, 1.55))
    camera = bpy.context.object
    camera.name = "Medkit_Render_Camera"
    camera.data.type = "ORTHO"
    camera.data.ortho_scale = 2.35
    look_at(camera, (0.0, 0.0, 0.55))
    bpy.context.scene.camera = camera

    bpy.context.scene.render.engine = "BLENDER_WORKBENCH"
    bpy.context.scene.display.shading.light = "STUDIO"
    bpy.context.scene.display.shading.color_type = "MATERIAL"
    bpy.context.scene.view_settings.view_transform = "Filmic"
    bpy.context.scene.view_settings.look = "Medium High Contrast"
    bpy.context.scene.world.color = (0.002, 0.006, 0.01)
    bpy.context.scene.render.resolution_x = 1100
    bpy.context.scene.render.resolution_y = 800


def select_hierarchy(root):
    bpy.ops.object.select_all(action="DESELECT")
    for child in root.children_recursive:
        child.select_set(True)
    root.select_set(True)
    bpy.context.view_layer.objects.active = root


def export_assets(root):
    select_hierarchy(root)
    bpy.ops.export_scene.fbx(
        filepath=str(WORLD_MODELS / "NR_Item_Medkit.fbx"),
        use_selection=True,
        apply_unit_scale=True,
        bake_space_transform=False,
        object_types={"EMPTY", "MESH"},
        add_leaf_bones=False,
    )
    bpy.ops.export_scene.gltf(
        filepath=str(EXPORTS / "NR_Item_Medkit.glb"),
        use_selection=True,
        export_format="GLB",
    )


def render(name, camera_loc, target, scale):
    cam = bpy.context.scene.camera
    cam.location = camera_loc
    cam.data.ortho_scale = scale
    look_at(cam, target)
    bpy.context.scene.render.filepath = str(PREVIEWS / name)
    bpy.ops.render.render(write_still=True)


def main():
    ensure_dirs()
    clear_scene()
    root = build_medkit()
    setup_scene()
    bpy.ops.wm.save_as_mainfile(filepath=str(ART_SOURCE / "NR_Item_Medkit_Physical.blend"))
    export_assets(root)
    render("NR_Item_Medkit_physical_3q_preview.png", (2.25, -3.2, 1.55), (0.0, 0.0, 0.55), 2.35)


if __name__ == "__main__":
    main()
