import math
from pathlib import Path

import bpy
from mathutils import Vector


PROJECT_ROOT = Path(__file__).resolve().parents[2]
SOURCE_DIR = PROJECT_ROOT / "Assets" / "ArtSource" / "Items" / "Medkit3D"
EXPORT_DIR = SOURCE_DIR / "Exports"
PREVIEW_DIR = SOURCE_DIR / "Previews"

BLEND_PATH = SOURCE_DIR / "NR_Item_Medkit_Physical.blend"
GLB_PATH = EXPORT_DIR / "NR_Item_Medkit_Physical.glb"
FBX_PATH = EXPORT_DIR / "NR_Item_Medkit_Physical.fbx"
PREVIEW_PATH = PREVIEW_DIR / "NR_Item_Medkit_Physical_preview.png"

MODEL_OBJECTS = []


def ensure_dirs():
    SOURCE_DIR.mkdir(parents=True, exist_ok=True)
    EXPORT_DIR.mkdir(parents=True, exist_ok=True)
    PREVIEW_DIR.mkdir(parents=True, exist_ok=True)


def clear_scene():
    bpy.ops.object.select_all(action="SELECT")
    bpy.ops.object.delete()


def set_units():
    bpy.context.scene.unit_settings.system = "METRIC"
    bpy.context.scene.unit_settings.scale_length = 1.0


def get_node_by_type(nodes, node_type):
    for node in nodes:
        if node.type == node_type:
            return node
    return None


def material_principled(name, base, metallic=0.0, roughness=0.45, emission=None, emission_strength=0.0):
    mat = bpy.data.materials.new(name)
    mat.diffuse_color = base
    mat.use_nodes = True
    bsdf = get_node_by_type(mat.node_tree.nodes, "BSDF_PRINCIPLED")
    if bsdf is not None:
        if "Base Color" in bsdf.inputs:
            bsdf.inputs["Base Color"].default_value = base
        if "Metallic" in bsdf.inputs:
            bsdf.inputs["Metallic"].default_value = metallic
        if "Roughness" in bsdf.inputs:
            bsdf.inputs["Roughness"].default_value = roughness
        if emission is not None:
            if "Emission Color" in bsdf.inputs:
                bsdf.inputs["Emission Color"].default_value = emission
            if "Emission Strength" in bsdf.inputs:
                bsdf.inputs["Emission Strength"].default_value = emission_strength
    return mat


def material_emission(name, color, strength):
    mat = bpy.data.materials.new(name)
    mat.diffuse_color = color
    mat.use_nodes = True
    nodes = mat.node_tree.nodes
    nodes.clear()
    emission = nodes.new(type="ShaderNodeEmission")
    emission.inputs["Color"].default_value = color
    emission.inputs["Strength"].default_value = strength
    output = nodes.new(type="ShaderNodeOutputMaterial")
    mat.node_tree.links.new(emission.outputs["Emission"], output.inputs["Surface"])
    return mat


def add_bevel(obj, width, segments=1):
    if width <= 0:
        return
    bevel = obj.modifiers.new("weighted_chamfers", "BEVEL")
    bevel.width = width
    bevel.segments = segments
    bevel.affect = "EDGES"
    bevel.harden_normals = True
    obj.modifiers.new("weighted_normals", "WEIGHTED_NORMAL")


def track_model(obj):
    MODEL_OBJECTS.append(obj)
    return obj


def create_box(name, loc, dims, mat, rot=(0.0, 0.0, 0.0), bevel=0.0, segments=2):
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=loc)
    obj = bpy.context.object
    obj.name = name
    obj.dimensions = dims
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    obj.rotation_euler = rot
    if mat is not None:
        obj.data.materials.append(mat)
    add_bevel(obj, bevel, segments)
    return track_model(obj)


def create_cylinder(name, loc, radius, depth, mat, vertices=32, rot=(0.0, 0.0, 0.0), bevel=0.0):
    bpy.ops.mesh.primitive_cylinder_add(vertices=vertices, radius=radius, depth=depth, location=loc, rotation=rot)
    obj = bpy.context.object
    obj.name = name
    if mat is not None:
        obj.data.materials.append(mat)
    add_bevel(obj, bevel, 1)
    return track_model(obj)


def create_oct_panel(name, loc, width, height, depth, corner_cut, mat, bevel=0.0):
    x = width * 0.5
    z = height * 0.5
    c = corner_cut
    points = [
        (-x + c, -z),
        (x - c, -z),
        (x, -z + c),
        (x, z - c),
        (x - c, z),
        (-x + c, z),
        (-x, z - c),
        (-x, -z + c),
    ]

    verts = []
    for px, pz in points:
        verts.append((px, -depth * 0.5, pz))
    for px, pz in points:
        verts.append((px, depth * 0.5, pz))

    faces = [tuple(range(8)), tuple(range(15, 7, -1))]
    for i in range(8):
        j = (i + 1) % 8
        faces.append((i, j, j + 8, i + 8))

    mesh = bpy.data.meshes.new(name + "Mesh")
    mesh.from_pydata(verts, [], faces)
    mesh.update()
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    obj.location = loc
    if mat is not None:
        mesh.materials.append(mat)
    add_bevel(obj, bevel, 2)
    return track_model(obj)


def create_front_trim(mat_neon):
    y = -0.726
    create_box("front_neon_trim_top", (0, y, 0.96), (1.22, 0.035, 0.045), mat_neon, bevel=0.015)
    create_box("front_neon_trim_bottom", (0, y, 0.28), (1.08, 0.035, 0.045), mat_neon, bevel=0.015)
    create_box("front_neon_trim_left", (-0.78, y, 0.62), (0.045, 0.035, 0.42), mat_neon, bevel=0.015)
    create_box("front_neon_trim_right", (0.78, y, 0.62), (0.045, 0.035, 0.42), mat_neon, bevel=0.015)
    angle = math.radians(38)
    create_box("front_neon_trim_diag_tl", (-0.58, y, 0.88), (0.38, 0.035, 0.045), mat_neon, rot=(0, angle, 0), bevel=0.015)
    create_box("front_neon_trim_diag_tr", (0.58, y, 0.88), (0.38, 0.035, 0.045), mat_neon, rot=(0, -angle, 0), bevel=0.015)
    create_box("front_neon_trim_diag_bl", (-0.58, y, 0.36), (0.38, 0.035, 0.045), mat_neon, rot=(0, -angle, 0), bevel=0.015)
    create_box("front_neon_trim_diag_br", (0.58, y, 0.36), (0.38, 0.035, 0.045), mat_neon, rot=(0, angle, 0), bevel=0.015)


def create_front_armor_facets(mat_dark, mat_panel, mat_light_metal, mat_neon):
    y = -0.842
    create_box("front_upper_silver_brow", (0.0, y, 1.075), (1.34, 0.055, 0.105), mat_light_metal, bevel=0.018)
    create_box("front_lower_black_vent_housing", (0.0, y, 0.145), (1.22, 0.07, 0.16), mat_dark, bevel=0.018)
    for i in range(6):
        x = -0.46 + i * 0.184
        create_box("front_lower_neon_tooth_%02d" % i, (x, y - 0.012, 0.205), (0.075, 0.035, 0.085), mat_neon, rot=(0, math.radians(-12), 0), bevel=0.008)

    for side in [-1, 1]:
        sx = side
        create_box("front_side_dark_column_%s" % side, (sx * 1.17, y, 0.62), (0.24, 0.075, 0.82), mat_dark, bevel=0.025)
        create_box("front_side_silver_shoulder_%s" % side, (sx * 1.23, y - 0.01, 0.99), (0.34, 0.065, 0.23), mat_light_metal, rot=(0, math.radians(-sx * 9), 0), bevel=0.025)
        create_box("front_side_silver_foot_%s" % side, (sx * 1.23, y - 0.01, 0.25), (0.34, 0.065, 0.23), mat_light_metal, rot=(0, math.radians(sx * 9), 0), bevel=0.025)
        create_box("front_side_inset_panel_%s" % side, (sx * 1.33, y - 0.017, 0.61), (0.13, 0.04, 0.31), mat_panel, bevel=0.016)
        create_box("front_vertical_green_power_line_%s" % side, (sx * 1.44, y - 0.025, 0.68), (0.046, 0.035, 0.70), mat_neon, bevel=0.012)

    create_box("front_oct_inner_frame_top", (0.0, y - 0.02, 0.965), (0.92, 0.04, 0.035), mat_light_metal, bevel=0.01)
    create_box("front_oct_inner_frame_bottom", (0.0, y - 0.02, 0.275), (0.82, 0.04, 0.035), mat_light_metal, bevel=0.01)
    create_box("front_oct_inner_frame_left", (-0.765, y - 0.02, 0.62), (0.035, 0.04, 0.43), mat_light_metal, bevel=0.01)
    create_box("front_oct_inner_frame_right", (0.765, y - 0.02, 0.62), (0.035, 0.04, 0.43), mat_light_metal, bevel=0.01)

def create_handle(mat_dark, mat_gunmetal, mat_neon):
    create_box("handle_left_support", (-0.88, -0.03, 1.38), (0.18, 0.26, 0.62), mat_gunmetal, bevel=0.035)
    create_box("handle_right_support", (0.88, -0.03, 1.38), (0.18, 0.26, 0.62), mat_gunmetal, bevel=0.035)
    create_box("handle_left_outer_plate", (-1.03, -0.02, 1.44), (0.16, 0.32, 0.54), mat_dark, rot=(0, math.radians(-8), 0), bevel=0.03)
    create_box("handle_right_outer_plate", (1.03, -0.02, 1.44), (0.16, 0.32, 0.54), mat_dark, rot=(0, math.radians(8), 0), bevel=0.03)
    create_box("handle_bridge_core", (0.0, -0.03, 1.72), (1.62, 0.25, 0.23), mat_dark, bevel=0.04)
    create_box("handle_bridge_top_armor", (0.0, -0.03, 1.84), (1.42, 0.29, 0.08), mat_gunmetal, bevel=0.025)
    create_box("handle_inner_green_glow", (0.0, -0.19, 1.56), (1.28, 0.035, 0.06), mat_neon, bevel=0.015)
    for i in range(8):
        x = -0.62 + i * 0.177
        create_box("handle_rib_%02d" % i, (x, -0.03, 1.86), (0.07, 0.34, 0.12), mat_gunmetal, bevel=0.015)


def create_side_vents(mat_dark, mat_gunmetal, mat_neon):
    for side, label in [(1, "right"), (-1, "left")]:
        x = side * 1.82
        create_box(label + "_outer_end_cap", (x, 0.0, 0.63), (0.52, 1.42, 1.05), mat_dark, bevel=0.07)
        create_box(label + "_silver_top_plate", (x, -0.32, 1.10), (0.44, 0.54, 0.16), mat_gunmetal, bevel=0.035)
        create_box(label + "_outer_silver_crown", (x, 0.18, 1.10), (0.46, 0.40, 0.13), mat_gunmetal, bevel=0.028)
        create_box(label + "_rear_silver_bumper_upper", (x, 0.63, 0.91), (0.42, 0.16, 0.25), mat_gunmetal, bevel=0.03)
        create_box(label + "_rear_silver_bumper_lower", (x, 0.63, 0.31), (0.42, 0.16, 0.25), mat_gunmetal, bevel=0.03)
        create_box(label + "_front_bumper_upper", (x, -0.72, 0.91), (0.44, 0.16, 0.28), mat_gunmetal, bevel=0.035)
        create_box(label + "_front_bumper_lower", (x, -0.72, 0.31), (0.44, 0.16, 0.28), mat_gunmetal, bevel=0.035)
        create_box(label + "_vertical_neon_tube", (side * 1.49, -0.74, 0.72), (0.065, 0.055, 0.68), mat_neon, bevel=0.02)
        create_box(label + "_small_front_light", (side * 1.5, -0.79, 0.65), (0.18, 0.035, 0.07), mat_neon, bevel=0.02)
        create_box(label + "_inner_black_recess", (side * 1.83, -0.41, 0.62), (0.055, 0.38, 0.55), mat_dark, bevel=0.02)
        for rib in range(4):
            y = -0.18 + rib * 0.16
            create_box(label + "_side_green_slat_%02d" % rib, (side * 2.09, y, 0.38 + rib * 0.13), (0.045, 0.36, 0.055), mat_neon, rot=(0, 0, math.radians(side * 0)), bevel=0.018)
        for rib in range(3):
            create_box(label + "_side_armor_rib_%02d" % rib, (side * 1.82, 0.36 - rib * 0.32, 0.16), (0.50, 0.08, 0.20), mat_gunmetal, bevel=0.02)


def create_bottom_bars(mat_neon, mat_gunmetal):
    create_box("bottom_black_lip", (0, -0.70, 0.07), (1.48, 0.13, 0.16), mat_gunmetal, bevel=0.035)
    for i in range(6):
        x = -0.48 + i * 0.19
        create_box("bottom_green_status_%02d" % i, (x, -0.78, 0.18), (0.08, 0.035, 0.10), mat_neon, rot=(0, math.radians(-12), 0), bevel=0.012)


def create_surface_detail(mat_dark, mat_panel, mat_gunmetal, mat_light_metal, mat_neon):
    create_box("top_lid_large_plate", (0, 0.0, 1.12), (2.42, 1.10, 0.16), mat_gunmetal, bevel=0.035)
    create_box("top_recess_dark_plate", (0, 0.0, 1.225), (1.82, 0.80, 0.07), mat_dark, bevel=0.025)
    create_box("top_front_green_line", (0, -0.60, 1.25), (1.68, 0.045, 0.055), mat_neon, bevel=0.018)
    create_box("top_back_green_line", (0, 0.53, 1.205), (1.40, 0.045, 0.045), mat_neon, bevel=0.018)
    create_box("top_center_black_recess", (0, -0.02, 1.315), (1.40, 0.48, 0.035), mat_dark, bevel=0.016)
    for i in range(5):
        x = -0.56 + i * 0.28
        create_box("top_panel_split_%02d" % i, (x, 0.285, 1.335), (0.025, 0.38, 0.024), mat_panel, bevel=0.006)
    for side in [-1, 1]:
        create_box("top_side_silver_plate_%s" % side, (side * 1.12, -0.24, 1.24), (0.48, 0.50, 0.13), mat_light_metal, bevel=0.035)
        create_box("top_side_dark_insert_%s" % side, (side * 1.18, 0.35, 1.20), (0.36, 0.36, 0.08), mat_dark, bevel=0.025)
        create_box("front_side_green_line_%s" % side, (side * 1.18, -0.76, 0.99), (0.44, 0.035, 0.055), mat_neon, bevel=0.015)


def create_screws(mat_gunmetal):
    screw_positions = [(-0.73, -0.785, 0.31), (0.73, -0.785, 0.31), (-0.73, -0.785, 0.92), (0.73, -0.785, 0.92)]
    for i, loc in enumerate(screw_positions):
        create_cylinder("front_panel_screw_%02d" % i, loc, 0.045, 0.035, mat_gunmetal, vertices=20, rot=(math.radians(90), 0, 0), bevel=0.004)


def create_medkit():
    mat_dark = material_principled("NR_dark_ceramic_black", (0.010, 0.012, 0.016, 1), metallic=0.25, roughness=0.38)
    mat_panel = material_principled("NR_black_recessed_panel", (0.001, 0.004, 0.006, 1), metallic=0.12, roughness=0.55)
    mat_gunmetal = material_principled("NR_burnished_gunmetal", (0.16, 0.17, 0.17, 1), metallic=0.8, roughness=0.3)
    mat_light_metal = material_principled("NR_scratched_silver_armor", (0.50, 0.53, 0.51, 1), metallic=0.85, roughness=0.24)
    mat_neon = material_emission("NR_medkit_neon_green", (0.30, 1.00, 0.08, 1), 7.5)

    root = bpy.data.objects.new("NR_Item_Medkit_Physical", None)
    bpy.context.collection.objects.link(root)
    MODEL_OBJECTS.append(root)

    create_box("core_armored_case", (0, 0, 0.58), (3.10, 1.22, 0.94), mat_dark, bevel=0.045)
    create_box("front_outer_armor_frame", (0, -0.705, 0.62), (1.72, 0.12, 0.88), mat_gunmetal, bevel=0.045)
    create_oct_panel("front_octagonal_medical_panel", (0, -0.782, 0.62), 1.47, 0.76, 0.08, 0.16, mat_panel, bevel=0.035)
    create_box("medical_cross_vertical_glass", (0, -0.835, 0.62), (0.23, 0.045, 0.58), mat_neon, bevel=0.02)
    create_box("medical_cross_horizontal_glass", (0, -0.855, 0.62), (0.67, 0.045, 0.23), mat_neon, bevel=0.02)

    create_front_trim(mat_neon)
    create_front_armor_facets(mat_dark, mat_panel, mat_light_metal, mat_neon)
    create_surface_detail(mat_dark, mat_panel, mat_gunmetal, mat_light_metal, mat_neon)
    create_side_vents(mat_dark, mat_gunmetal, mat_neon)
    create_handle(mat_dark, mat_gunmetal, mat_neon)
    create_bottom_bars(mat_neon, mat_gunmetal)
    create_screws(mat_gunmetal)

    for obj in MODEL_OBJECTS:
        if obj is not root:
            obj.parent = root

    bpy.context.view_layer.objects.active = root
    root.location = (0, 0, 0)
    return root


def create_preview_scene():
    world = bpy.context.scene.world
    world.color = (0.005, 0.007, 0.010)

    bpy.ops.object.light_add(type="AREA", location=(0, -4.2, 4.3))
    key = bpy.context.object
    key.name = "preview_key_light"
    key.data.energy = 520
    key.data.size = 4.0

    bpy.ops.object.light_add(type="POINT", location=(-2.8, -2.3, 1.4))
    green_left = bpy.context.object
    green_left.name = "preview_neon_green_left"
    green_left.data.color = (0.3, 1.0, 0.08)
    green_left.data.energy = 120
    green_left.data.shadow_soft_size = 4.0

    bpy.ops.object.light_add(type="POINT", location=(2.6, -1.4, 1.0))
    green_right = bpy.context.object
    green_right.name = "preview_neon_green_right"
    green_right.data.color = (0.3, 1.0, 0.08)
    green_right.data.energy = 80
    green_right.data.shadow_soft_size = 3.0

    bpy.ops.object.camera_add(location=(4.8, -5.4, 2.55), rotation=(math.radians(62), 0, math.radians(41)))
    camera = bpy.context.object
    bpy.context.scene.camera = camera
    aim_camera(camera, Vector((0, 0, 0.74)))
    camera.data.lens = 42
    camera.data.dof.use_dof = False

    try:
        bpy.context.scene.render.engine = "BLENDER_EEVEE_NEXT"
    except TypeError:
        bpy.context.scene.render.engine = "BLENDER_EEVEE"

    bpy.context.scene.render.resolution_x = 1400
    bpy.context.scene.render.resolution_y = 1000
    bpy.context.scene.eevee.taa_render_samples = 64
    bpy.context.scene.render.film_transparent = False
    bpy.context.scene.render.filepath = str(PREVIEW_PATH)
    bpy.context.scene.view_settings.exposure = -0.25
    bpy.context.scene.view_settings.gamma = 1.0


def aim_camera(camera, target):
    direction = target - camera.location
    camera.rotation_euler = direction.to_track_quat("-Z", "Y").to_euler()


def export_assets():
    bpy.ops.object.select_all(action="DESELECT")
    for obj in MODEL_OBJECTS:
        obj.select_set(True)
    bpy.context.view_layer.objects.active = MODEL_OBJECTS[0]

    bpy.ops.export_scene.gltf(
        filepath=str(GLB_PATH),
        export_format="GLB",
        use_selection=True,
        export_apply=True,
    )

    bpy.ops.export_scene.fbx(
        filepath=str(FBX_PATH),
        use_selection=True,
        apply_unit_scale=True,
        use_mesh_modifiers=True,
        add_leaf_bones=False,
        object_types={"EMPTY", "MESH"},
    )


def render_preview():
    bpy.ops.render.render(write_still=True)


def main():
    ensure_dirs()
    clear_scene()
    set_units()
    create_medkit()
    create_preview_scene()
    bpy.ops.wm.save_as_mainfile(filepath=str(BLEND_PATH))
    export_assets()
    render_preview()
    print("Created medkit source:", BLEND_PATH)
    print("Exported:", GLB_PATH)
    print("Exported:", FBX_PATH)
    print("Rendered:", PREVIEW_PATH)


if __name__ == "__main__":
    main()
