import math
import os
from mathutils import Vector
import bpy


ROOT = os.path.dirname(os.path.abspath(__file__))
EXPORTS = os.path.join(ROOT, "Exports")
PREVIEWS = os.path.join(ROOT, "Previews")
SUBSTANCE = os.path.join(ROOT, "Substance")
BLEND_PATH = os.path.join(ROOT, "NR_Item_NeonBlaster_Physical.blend")
FBX_PATH = os.path.join(EXPORTS, "NR_Item_NeonBlaster_Physical.fbx")
GLB_PATH = os.path.join(EXPORTS, "NR_Item_NeonBlaster_Physical.glb")
SUBSTANCE_FBX_PATH = os.path.join(SUBSTANCE, "NR_Item_NeonBlaster_Substance_Source.fbx")
PREVIEW_PATH = os.path.join(PREVIEWS, "NR_Item_NeonBlaster_Physical_preview.png")
MODEL_SCALE = 0.15


def ensure_dirs():
    os.makedirs(EXPORTS, exist_ok=True)
    os.makedirs(PREVIEWS, exist_ok=True)
    os.makedirs(SUBSTANCE, exist_ok=True)


def clear_scene():
    bpy.ops.object.select_all(action="SELECT")
    bpy.ops.object.delete()


def make_mat(name, base, metallic=0.0, roughness=0.45, emission=None, strength=0.0, alpha=1.0):
    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    mat.diffuse_color = base
    bsdf = next((node for node in mat.node_tree.nodes if node.type == "BSDF_PRINCIPLED"), None)
    if bsdf:
        set_input(bsdf, "Base Color", base)
        set_input(bsdf, "Metallic", metallic)
        set_input(bsdf, "Roughness", roughness)
        set_input(bsdf, "Alpha", alpha)
        if emission is not None:
            set_input(bsdf, "Emission Color", emission)
            set_input(bsdf, "Emission Strength", strength)
    if alpha < 1.0:
        mat.blend_method = "BLEND"
        mat.use_screen_refraction = True
        mat.show_transparent_back = True
    return mat


def set_input(node, name, value):
    socket = node.inputs.get(name)
    if socket:
        socket.default_value = value


def apply_mat(obj, mat):
    obj.data.materials.clear()
    obj.data.materials.append(mat)


def shade_and_bevel(obj, bevel=0.0, segments=2):
    bpy.context.view_layer.objects.active = obj
    obj.select_set(True)
    try:
        bpy.ops.object.shade_smooth()
    except Exception:
        pass
    obj.select_set(False)
    if bevel > 0.0:
        mod = obj.modifiers.new("soft_chamfer", "BEVEL")
        mod.width = bevel
        mod.segments = segments
        mod.affect = "EDGES"
        obj.modifiers.new("weighted_panel_normals", "WEIGHTED_NORMAL")
    return obj


def parent_to(obj, parent):
    obj.parent = parent
    return obj


def cube(name, loc, scale, mat, rot=(0.0, 0.0, 0.0), bevel=0.008, parent=None):
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=loc, rotation=rot)
    obj = bpy.context.object
    obj.name = name
    obj.dimensions = scale
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    apply_mat(obj, mat)
    shade_and_bevel(obj, bevel)
    if parent:
        parent_to(obj, parent)
    return obj


def cyl(name, loc, radius, depth, mat, rot=(math.pi / 2.0, 0.0, 0.0), vertices=48, bevel=0.0, parent=None):
    bpy.ops.mesh.primitive_cylinder_add(vertices=vertices, radius=radius, depth=depth, location=loc, rotation=rot)
    obj = bpy.context.object
    obj.name = name
    apply_mat(obj, mat)
    shade_and_bevel(obj, bevel)
    if parent:
        parent_to(obj, parent)
    return obj


def cone(name, loc, radius1, radius2, depth, mat, rot=(math.pi / 2.0, 0.0, 0.0), vertices=64, bevel=0.0, parent=None):
    bpy.ops.mesh.primitive_cone_add(vertices=vertices, radius1=radius1, radius2=radius2, depth=depth, location=loc, rotation=rot)
    obj = bpy.context.object
    obj.name = name
    apply_mat(obj, mat)
    shade_and_bevel(obj, bevel)
    if parent:
        parent_to(obj, parent)
    return obj


def torus(name, loc, major_radius, minor_radius, mat, rot=(math.pi / 2.0, 0.0, 0.0), parent=None):
    bpy.ops.mesh.primitive_torus_add(
        major_segments=72,
        minor_segments=12,
        major_radius=major_radius,
        minor_radius=minor_radius,
        location=loc,
        rotation=rot,
    )
    obj = bpy.context.object
    obj.name = name
    apply_mat(obj, mat)
    shade_and_bevel(obj, 0.0)
    if parent:
        parent_to(obj, parent)
    return obj


def sphere(name, loc, radius, mat, scale=(1.0, 1.0, 1.0), parent=None):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=48, ring_count=16, radius=radius, location=loc)
    obj = bpy.context.object
    obj.name = name
    obj.scale = scale
    apply_mat(obj, mat)
    shade_and_bevel(obj, 0.0)
    if parent:
        parent_to(obj, parent)
    return obj


def triangle_prism(name, side_x, center_y, center_z, size, thickness, mat, parent=None):
    half = size * 0.5
    x0 = side_x
    x1 = side_x + math.copysign(thickness, side_x)
    verts = [
        (x0, center_y, center_z + half),
        (x0, center_y - half, center_z - half),
        (x0, center_y + half, center_z - half),
        (x1, center_y, center_z + half),
        (x1, center_y - half, center_z - half),
        (x1, center_y + half, center_z - half),
    ]
    faces = [(0, 1, 2), (3, 5, 4), (0, 3, 4, 1), (1, 4, 5, 2), (2, 5, 3, 0)]
    mesh = bpy.data.meshes.new(name + "_Mesh")
    mesh.from_pydata(verts, [], faces)
    mesh.update()
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    apply_mat(obj, mat)
    shade_and_bevel(obj, 0.002, 1)
    if parent:
        parent_to(obj, parent)
    return obj


def neon_strip(name, loc, scale, mat, rot=(0.0, 0.0, 0.0), parent=None):
    return cube(name, loc, scale, mat, rot=rot, bevel=0.003, parent=parent)


def build_model():
    ensure_dirs()
    clear_scene()

    bpy.context.scene.unit_settings.system = "METRIC"
    bpy.context.scene.unit_settings.scale_length = 1.0

    dark = make_mat("NR_BLS_DarkGunmetal", (0.015, 0.017, 0.026, 1), metallic=0.85, roughness=0.32)
    graphite = make_mat("NR_BLS_GraphitePanels", (0.085, 0.078, 0.105, 1), metallic=0.72, roughness=0.38)
    edge = make_mat("NR_BLS_CutEdgeSteel", (0.32, 0.31, 0.36, 1), metallic=0.8, roughness=0.28)
    grip = make_mat("NR_BLS_RibbedGripRubber", (0.018, 0.018, 0.024, 1), metallic=0.1, roughness=0.68)
    cyan = make_mat("NR_BLS_Emission_Cyan", (0.0, 0.9, 1.0, 1), metallic=0.0, roughness=0.18, emission=(0.0, 0.9, 1.0, 1), strength=4.5)
    magenta = make_mat("NR_BLS_Emission_Magenta", (1.0, 0.08, 0.92, 1), metallic=0.0, roughness=0.18, emission=(1.0, 0.05, 0.92, 1), strength=5.5)
    glass = make_mat("NR_BLS_EnergyGlass_Magenta", (1.0, 0.16, 1.0, 0.42), metallic=0.0, roughness=0.04, emission=(1.0, 0.05, 0.95, 1), strength=1.8, alpha=0.42)

    root = bpy.data.objects.new("NR_NeonBlaster_ROOT", None)
    bpy.context.collection.objects.link(root)

    # Main silhouette.
    cube("BLS_Main_UpperReceiver", (0.0, 0.0, 0.19), (0.34, 0.88, 0.22), dark, bevel=0.018, parent=root)
    cube("BLS_RearPowerHousing", (0.0, -0.34, 0.15), (0.42, 0.38, 0.30), graphite, bevel=0.02, parent=root)
    cube("BLS_LowerReceiver", (0.0, 0.02, 0.015), (0.29, 0.72, 0.16), graphite, bevel=0.014, parent=root)
    cube("BLS_FrontReinforcedShroud", (0.0, 0.48, 0.16), (0.40, 0.33, 0.28), dark, bevel=0.019, parent=root)
    cube("BLS_TopAngularRail", (0.0, -0.03, 0.35), (0.22, 0.62, 0.075), graphite, rot=(math.radians(-2), 0, 0), bevel=0.01, parent=root)
    cube("BLS_TopSight_Block", (0.0, -0.29, 0.45), (0.17, 0.20, 0.10), dark, rot=(math.radians(-6), 0, 0), bevel=0.012, parent=root)
    cube("BLS_TopSight_MagentaLens", (0.0, -0.36, 0.51), (0.105, 0.065, 0.03), magenta, rot=(math.radians(-6), 0, 0), bevel=0.004, parent=root)
    cube("BLS_TopSight_FrontBrow", (0.0, -0.205, 0.507), (0.145, 0.035, 0.036), edge, rot=(math.radians(-6), 0, 0), bevel=0.004, parent=root)
    cube("BLS_V2_Receiver_LeftShoulderPlate", (-0.135, -0.01, 0.312), (0.055, 0.54, 0.05), edge, rot=(0.0, 0.0, math.radians(-4)), bevel=0.004, parent=root)
    cube("BLS_V2_Receiver_RightShoulderPlate", (0.135, -0.01, 0.312), (0.055, 0.54, 0.05), edge, rot=(0.0, 0.0, math.radians(4)), bevel=0.004, parent=root)
    neon_strip("BLS_V2_TopSpine_CenterCore", (0.0, 0.13, 0.455), (0.044, 0.42, 0.021), cyan, parent=root)
    neon_strip("BLS_V2_TopSpine_RearMagentaCell", (0.0, -0.36, 0.54), (0.076, 0.060, 0.026), magenta, rot=(math.radians(-6), 0, 0), parent=root)

    # Barrel and muzzle assembly.
    cyl("Blaster Barrel", (0.0, 0.64, 0.16), 0.115, 0.36, dark, vertices=64, bevel=0.004, parent=root)
    cyl("BLS_Barrel_InnerCore", (0.0, 0.69, 0.16), 0.072, 0.42, graphite, vertices=48, bevel=0.003, parent=root)
    cyl("BLS_Barrel_CutEdgeFront", (0.0, 0.80, 0.16), 0.128, 0.035, edge, vertices=64, bevel=0.002, parent=root)
    cyl("BLS_Barrel_CutEdgeRear", (0.0, 0.50, 0.16), 0.127, 0.03, edge, vertices=64, bevel=0.002, parent=root)
    cone("BLS_V2_Barrel_TaperedBlastCone", (0.0, 0.755, 0.16), 0.108, 0.146, 0.13, graphite, vertices=64, bevel=0.003, parent=root)
    cyl("BLS_Muzzle_OuterRing", (0.0, 0.88, 0.16), 0.155, 0.11, dark, vertices=64, bevel=0.006, parent=root)
    cyl("BLS_Muzzle_ArmorCollar", (0.0, 0.835, 0.16), 0.176, 0.045, graphite, vertices=64, bevel=0.004, parent=root)
    cyl("BLS_Muzzle_InnerSteelBezel", (0.0, 0.975, 0.16), 0.099, 0.021, edge, vertices=64, bevel=0.0015, parent=root)
    cyl("BLS_Muzzle_CyanRing", (0.0, 0.935, 0.16), 0.122, 0.025, cyan, vertices=64, bevel=0.002, parent=root)
    cyl("BLS_Muzzle_MagentaEmitter", (0.0, 0.965, 0.16), 0.082, 0.055, magenta, vertices=64, bevel=0.002, parent=root)
    torus("BLS_V2_Muzzle_OuterCutRing", (0.0, 0.995, 0.16), 0.119, 0.014, edge, parent=root)
    torus("BLS_V2_Muzzle_CyanHaloRing", (0.0, 1.006, 0.16), 0.082, 0.009, cyan, parent=root)
    torus("BLS_V2_Muzzle_InnerMagentaRing", (0.0, 1.018, 0.16), 0.052, 0.010, magenta, parent=root)
    sphere("BLS_Muzzle_EnergyOrb", (0.0, 0.995, 0.16), 0.052, magenta, scale=(1.0, 0.55, 1.0), parent=root)
    cube("BLS_V2_Muzzle_TopArmorJaw", (0.0, 0.88, 0.305), (0.245, 0.19, 0.046), graphite, rot=(math.radians(-2), 0, 0), bevel=0.008, parent=root)
    cube("BLS_V2_Muzzle_BottomArmorJaw", (0.0, 0.88, 0.015), (0.235, 0.17, 0.041), graphite, rot=(math.radians(2), 0, 0), bevel=0.008, parent=root)
    for side in [-1, 1]:
        cube(f"BLS_V2_Muzzle_SideJaw_{side:+d}", (side * 0.18, 0.88, 0.16), (0.045, 0.18, 0.215), graphite, rot=(0.0, 0.0, side * math.radians(5)), bevel=0.007, parent=root)
        neon_strip(f"BLS_V2_Muzzle_SideCyanPin_{side:+d}", (side * 0.205, 0.915, 0.25), (0.014, 0.115, 0.022), cyan, parent=root)
    for i, z in enumerate([0.055, 0.265]):
        cube(f"BLS_Barrel_TopReliefCut_{i+1}", (0.0, 0.64, z), (0.19, 0.25, 0.022), graphite, bevel=0.004, parent=root)
    for side in [-1, 1]:
        sx = side * 0.145
        for i, y in enumerate([0.53, 0.61, 0.69, 0.77]):
            cube(
                f"BLS_Barrel_SideHeatFin_{side:+d}_{i+1}",
                (sx, y, 0.16),
                (0.026, 0.045, 0.17),
                edge,
                rot=(0.0, 0.0, side * math.radians(8)),
                bevel=0.0025,
                parent=root,
            )

    # Energy chamber.
    cyl("BLS_EnergyTube_Glass", (0.0, 0.06, 0.055), 0.082, 0.42, glass, vertices=48, bevel=0.003, parent=root)
    cyl("BLS_EnergyTube_Core", (0.0, 0.06, 0.055), 0.044, 0.48, magenta, vertices=32, bevel=0.0, parent=root)
    for i, y in enumerate([-0.14, 0.02, 0.18]):
        cyl(f"BLS_EnergyTube_RetentionRing_{i+1}", (0.0, y, 0.055), 0.092, 0.035, graphite, vertices=48, bevel=0.002, parent=root)
        torus(f"BLS_V2_EnergyTube_CutRing_{i+1}", (0.0, y + 0.019, 0.055), 0.085, 0.0055, edge, parent=root)
    for side in [-1, 1]:
        cube(f"BLS_V2_EnergyCage_SideRail_{side:+d}", (side * 0.104, 0.045, 0.055), (0.015, 0.48, 0.028), edge, bevel=0.002, parent=root)
    cube("BLS_V2_EnergyCage_TopRail", (0.0, 0.045, 0.145), (0.17, 0.45, 0.020), edge, bevel=0.002, parent=root)
    cube("BLS_V2_EnergyCage_BottomRail", (0.0, 0.045, -0.036), (0.15, 0.39, 0.018), edge, bevel=0.002, parent=root)
    for i, y in enumerate([-0.205, -0.075, 0.085, 0.235]):
        neon_strip(f"BLS_V2_EnergyTube_MagentaPulse_{i+1}", (0.0, y, 0.055), (0.064, 0.016, 0.064), magenta, parent=root)

    # External capsules keep the magenta power chamber readable from gameplay camera angles.
    for side in [-1, 1]:
        sx = side * 0.255
        cyl(f"BLS_SideEnergyTube_Glass_{side:+d}", (sx, 0.05, 0.055), 0.055, 0.43, glass, vertices=48, bevel=0.002, parent=root)
        cyl(f"BLS_SideEnergyTube_Core_{side:+d}", (sx, 0.05, 0.055), 0.030, 0.47, magenta, vertices=32, bevel=0.0, parent=root)
        for i, y in enumerate([-0.15, 0.05, 0.25]):
            cyl(f"BLS_SideEnergyTube_Ring_{side:+d}_{i+1}", (sx, y, 0.055), 0.064, 0.028, graphite, vertices=40, bevel=0.002, parent=root)
        neon_strip(f"BLS_SideEnergyTube_CyanRailTop_{side:+d}", (sx, 0.05, 0.13), (0.018, 0.39, 0.014), cyan, parent=root)
        neon_strip(f"BLS_SideEnergyTube_CyanRailBottom_{side:+d}", (sx, 0.05, -0.02), (0.018, 0.34, 0.014), cyan, parent=root)

    # Side plating, mirrored.
    for side in [-1, 1]:
        sx = side * 0.222
        cube(f"BLS_SideArmor_Rear_{side:+d}", (sx, -0.28, 0.22), (0.045, 0.28, 0.20), graphite, bevel=0.006, parent=root)
        cube(f"BLS_SideArmor_Front_{side:+d}", (sx, 0.38, 0.22), (0.045, 0.25, 0.18), graphite, bevel=0.006, parent=root)
        cube(f"BLS_SideArmor_RearRaisedLip_{side:+d}", (sx + side * 0.025, -0.28, 0.335), (0.028, 0.30, 0.027), edge, bevel=0.0025, parent=root)
        cube(f"BLS_SideArmor_FrontRaisedLip_{side:+d}", (sx + side * 0.025, 0.39, 0.322), (0.028, 0.27, 0.025), edge, bevel=0.0025, parent=root)
        cube(f"BLS_SideArmor_LowerSkid_{side:+d}", (sx + side * 0.018, 0.06, -0.065), (0.026, 0.44, 0.034), edge, bevel=0.0025, parent=root)
        cube(f"BLS_SideVentPanel_{side:+d}", (sx, 0.41, 0.065), (0.05, 0.25, 0.12), dark, bevel=0.006, parent=root)
        cube(f"BLS_V2_RearWingArmor_{side:+d}", (sx + side * 0.014, -0.42, 0.245), (0.06, 0.24, 0.18), dark, rot=(0.0, 0.0, side * math.radians(7)), bevel=0.008, parent=root)
        cube(f"BLS_V2_RearWing_CyanCap_{side:+d}", (sx + side * 0.046, -0.535, 0.185), (0.021, 0.075, 0.19), cyan, bevel=0.003, parent=root)
        cube(f"BLS_V2_SidePanel_BevelInset_{side:+d}", (sx + side * 0.035, 0.075, 0.188), (0.022, 0.36, 0.16), dark, rot=(0.0, 0.0, side * math.radians(-4)), bevel=0.003, parent=root)
        triangle_prism(f"BLS_V2_RarityTriangle_Backplate_{side:+d}", sx + side * 0.018, -0.34, 0.225, 0.162, 0.015, edge, root)
        triangle_prism(f"BLS_RarityTriangle_Emblem_{side:+d}", sx + side * 0.026, -0.34, 0.225, 0.108, 0.018, magenta, root)
        triangle_prism(f"BLS_V2_RarityTriangle_InnerShadow_{side:+d}", sx + side * 0.040, -0.34, 0.225, 0.057, 0.010, dark, root)

        # Front chevrons.
        for i, y in enumerate([0.38, 0.48, 0.58]):
            cube(
                f"BLS_MagentaChevron_{side:+d}_{i+1}",
                (sx + side * 0.02, y, 0.11),
                (0.022, 0.075, 0.05),
                magenta,
                rot=(0.0, 0.0, side * math.radians(18)),
                bevel=0.003,
                parent=root,
            )

        neon_strip(f"BLS_CyanSideTrace_Upper_{side:+d}", (sx + side * 0.018, 0.0, 0.33), (0.018, 0.58, 0.026), cyan, rot=(0, 0, 0), parent=root)
        neon_strip(f"BLS_CyanSideTrace_Lower_{side:+d}", (sx + side * 0.016, 0.08, -0.045), (0.016, 0.34, 0.022), cyan, rot=(0, 0, side * math.radians(-8)), parent=root)
        neon_strip(f"BLS_RearMagentaSlashes_{side:+d}_A", (sx + side * 0.023, -0.19, 0.035), (0.016, 0.075, 0.022), magenta, rot=(0, 0, side * math.radians(-16)), parent=root)
        neon_strip(f"BLS_RearMagentaSlashes_{side:+d}_B", (sx + side * 0.023, -0.12, 0.035), (0.016, 0.075, 0.022), magenta, rot=(0, 0, side * math.radians(-16)), parent=root)
        neon_strip(f"BLS_RearMagentaSlashes_{side:+d}_C", (sx + side * 0.023, -0.05, 0.035), (0.016, 0.075, 0.022), magenta, rot=(0, 0, side * math.radians(-16)), parent=root)
        for i, y in enumerate([-0.45, -0.25, -0.04, 0.18, 0.52]):
            cube(
                f"BLS_PainterPanelBreak_{side:+d}_{i+1}",
                (sx + side * 0.027, y, 0.162),
                (0.012, 0.018, 0.185),
                edge,
                rot=(0.0, 0.0, side * math.radians(3)),
                bevel=0.001,
                parent=root,
            )
        for i, y in enumerate([-0.49, -0.08, 0.31, 0.51]):
            cyl(
                f"BLS_ArmorMicroBolt_{side:+d}_{i+1}",
                (sx + side * 0.032, y, 0.315),
                0.010,
                0.008,
                edge,
                rot=(0, math.pi / 2, 0),
                vertices=20,
                bevel=0.0008,
                parent=root,
            )

    # Top neon spine and rear cap.
    neon_strip("BLS_CyanTopSpine", (0.0, 0.02, 0.405), (0.055, 0.62, 0.025), cyan, parent=root)
    neon_strip("BLS_MagentaTopRearAccent", (0.0, -0.28, 0.49), (0.09, 0.13, 0.024), magenta, parent=root)
    cube("BLS_TopRail_LeftEdge", (-0.095, 0.02, 0.392), (0.018, 0.60, 0.036), edge, bevel=0.002, parent=root)
    cube("BLS_TopRail_RightEdge", (0.095, 0.02, 0.392), (0.018, 0.60, 0.036), edge, bevel=0.002, parent=root)
    cube("BLS_TopSight_CyanStatusPip", (0.0, -0.205, 0.498), (0.070, 0.038, 0.021), cyan, rot=(math.radians(-6), 0, 0), bevel=0.003, parent=root)
    cube("BLS_RearCyanEndCap", (0.0, -0.545, 0.165), (0.38, 0.045, 0.235), cyan, bevel=0.006, parent=root)
    cyl("BLS_RearMagentaPowerPort", (0.0, -0.575, 0.165), 0.108, 0.035, magenta, vertices=48, bevel=0.002, parent=root)
    for side in [-1, 1]:
        cube(
            f"BLS_RearBatteryLatch_{side:+d}",
            (side * 0.155, -0.525, 0.015),
            (0.065, 0.035, 0.06),
            edge,
            rot=(0.0, 0.0, side * math.radians(8)),
            bevel=0.003,
            parent=root,
        )

    # Grip, trigger, guard.
    cube("BLS_PistolGrip_Main", (0.0, -0.33, -0.28), (0.19, 0.20, 0.50), grip, rot=(math.radians(-12), 0, 0), bevel=0.018, parent=root)
    cube("BLS_PistolGrip_Backstrap", (0.0, -0.40, -0.28), (0.21, 0.04, 0.48), graphite, rot=(math.radians(-12), 0, 0), bevel=0.008, parent=root)
    cube("BLS_PistolGrip_BaseMagenta", (0.0, -0.37, -0.55), (0.24, 0.18, 0.07), magenta, rot=(math.radians(-12), 0, 0), bevel=0.01, parent=root)
    cube("BLS_V2_Grip_MagwellSteelHeel", (0.0, -0.335, -0.595), (0.255, 0.205, 0.038), edge, rot=(math.radians(-12), 0, 0), bevel=0.006, parent=root)
    for i, z in enumerate([-0.12, -0.19, -0.26, -0.33, -0.40]):
        cube(f"BLS_Grip_Rib_{i+1}", (0.0, -0.43, z), (0.205, 0.035, 0.018), edge, rot=(math.radians(-12), 0, 0), bevel=0.003, parent=root)
    for side in [-1, 1]:
        neon_strip(f"BLS_Grip_CyanTrace_{side:+d}", (side * 0.11, -0.34, -0.30), (0.018, 0.035, 0.31), cyan, rot=(math.radians(-12), 0, 0), parent=root)
        cube(f"BLS_V2_Grip_SidePalmPlate_{side:+d}", (side * 0.098, -0.315, -0.302), (0.023, 0.105, 0.255), graphite, rot=(math.radians(-12), 0, side * math.radians(2)), bevel=0.005, parent=root)
        neon_strip(f"BLS_V2_Grip_MagentaHeelTrace_{side:+d}", (side * 0.122, -0.34, -0.53), (0.015, 0.105, 0.025), magenta, rot=(math.radians(-12), 0, 0), parent=root)
    cube("BLS_Trigger", (0.0, -0.18, -0.13), (0.055, 0.065, 0.16), dark, rot=(math.radians(-12), 0, 0), bevel=0.006, parent=root)
    cube("BLS_TriggerGuard_Front", (0.0, -0.10, -0.15), (0.052, 0.045, 0.18), graphite, rot=(math.radians(4), 0, 0), bevel=0.006, parent=root)
    cube("BLS_TriggerGuard_Bottom", (0.0, -0.19, -0.24), (0.055, 0.20, 0.045), graphite, rot=(math.radians(-5), 0, 0), bevel=0.006, parent=root)
    for i, z in enumerate([-0.17, -0.235, -0.30, -0.365, -0.43]):
        cube(
            f"BLS_Grip_FingerprintGroove_{i+1}",
            (0.0, -0.365, z),
            (0.225, 0.018, 0.014),
            dark,
            rot=(math.radians(-12), 0, 0),
            bevel=0.002,
            parent=root,
        )

    # Screws and small hard-surface details.
    for side in [-1, 1]:
        sx = side * 0.247
        for y, z in [(-0.49, 0.25), (-0.05, 0.25), (0.44, 0.245), (-0.18, -0.005)]:
            cyl(f"BLS_SideScrew_{side:+d}_{y:+.2f}_{z:+.2f}", (sx, y, z), 0.018, 0.01, edge, rot=(0, math.pi / 2, 0), vertices=24, bevel=0.001, parent=root)
    for i, y in enumerate([-0.48, -0.31, -0.13, 0.10, 0.32, 0.53]):
        cube(f"BLS_TopServiceSeam_{i+1}", (0.0, y, 0.438), (0.165, 0.009, 0.010), edge, bevel=0.0008, parent=root)

    # Gameplay helper empty at muzzle.
    muzzle = bpy.data.objects.new("Muzzle", None)
    muzzle.empty_display_type = "SPHERE"
    muzzle.empty_display_size = 0.04
    muzzle.location = (0.0, 1.02, 0.16)
    bpy.context.collection.objects.link(muzzle)
    parent_to(muzzle, root)

    # Simple collision proxy kept visible in source but hidden in render/export previews.
    collision_mat = make_mat("NR_BLS_CollisionProxy_Display", (0.1, 1.0, 0.35, 0.18), alpha=0.18)
    col = cube("COL_NeonBlaster_Box", (0.0, 0.10, 0.04), (0.50, 1.20, 0.82), collision_mat, bevel=0.0, parent=root)
    col.hide_render = True

    # Keep source shapes easy to edit, but export at real prop scale: about 24 cm long.
    root.location = (0.0, 0.0, 0.0)
    root.scale = (MODEL_SCALE, MODEL_SCALE, MODEL_SCALE)
    bpy.ops.object.select_all(action="DESELECT")
    for obj in bpy.context.scene.objects:
        obj.select_set(obj.name.startswith("BLS_") or obj.name.startswith("Blaster Barrel") or obj.name.startswith("NR_NeonBlaster") or obj.name == "Muzzle")

    setup_lighting_and_camera()
    prepare_substance_uvs()
    save_and_export()


def setup_lighting_and_camera():
    try:
        bpy.context.scene.render.engine = "BLENDER_EEVEE_NEXT"
    except TypeError:
        bpy.context.scene.render.engine = "BLENDER_WORKBENCH"
    if bpy.context.scene.render.engine == "BLENDER_WORKBENCH":
        bpy.context.scene.display.shading.light = "STUDIO"
        bpy.context.scene.display.shading.color_type = "MATERIAL"
    bpy.context.scene.view_settings.view_transform = "Standard"
    bpy.context.scene.view_settings.look = "Medium High Contrast"
    bpy.context.scene.view_settings.exposure = 0.0
    bpy.context.scene.view_settings.gamma = 1.0
    bpy.context.scene.world = bpy.data.worlds.new("NR_DarkPreviewWorld")
    bpy.context.scene.world.color = (0.006, 0.008, 0.014)

    bpy.ops.object.light_add(type="AREA", location=(0.0, -1.2, 2.2))
    key = bpy.context.object
    key.name = "Preview_Key_Area"
    key.data.energy = 260
    key.data.size = 4.0

    bpy.ops.object.light_add(type="POINT", location=(-1.0, 0.9, 0.7))
    rim = bpy.context.object
    rim.name = "Preview_Magenta_Rim"
    rim.data.color = (1.0, 0.1, 0.9)
    rim.data.energy = 130

    bpy.ops.object.light_add(type="POINT", location=(1.0, 0.8, 0.8))
    cyan_light = bpy.context.object
    cyan_light.name = "Preview_Cyan_Fill"
    cyan_light.data.color = (0.0, 0.9, 1.0)
    cyan_light.data.energy = 95

    bpy.ops.object.camera_add(location=(-0.28, 0.42, 0.16))
    camera = bpy.context.object
    camera.name = "Preview_Camera_3Q"
    look_at(camera, Vector((0.0, 0.03, 0.005)))
    camera.data.lens = 58
    camera.data.type = "ORTHO"
    camera.data.ortho_scale = 0.31
    bpy.context.scene.camera = camera
    bpy.context.scene.render.resolution_x = 1400
    bpy.context.scene.render.resolution_y = 900
    bpy.context.scene.render.film_transparent = False


def look_at(obj, target):
    direction = target - obj.location
    obj.rotation_euler = direction.to_track_quat("-Z", "Y").to_euler()


def prepare_substance_uvs():
    previous_active = bpy.context.view_layer.objects.active
    for obj in bpy.context.scene.objects:
        obj.select_set(False)

    for obj in bpy.context.scene.objects:
        if obj.type != "MESH" or obj.name.startswith("COL_"):
            continue

        bpy.context.view_layer.objects.active = obj
        obj.select_set(True)
        if not obj.data.uv_layers:
            obj.data.uv_layers.new(name="UVMap")

        try:
            bpy.ops.object.mode_set(mode="EDIT")
            bpy.ops.mesh.select_all(action="SELECT")
            bpy.ops.uv.smart_project(angle_limit=math.radians(66), island_margin=0.025)
            bpy.ops.object.mode_set(mode="OBJECT")
        except TypeError:
            bpy.ops.uv.smart_project()
            bpy.ops.object.mode_set(mode="OBJECT")
        except Exception:
            try:
                bpy.ops.object.mode_set(mode="OBJECT")
            except Exception:
                pass

        obj.select_set(False)

    if previous_active:
        bpy.context.view_layer.objects.active = previous_active


def save_and_export():
    bpy.ops.wm.save_as_mainfile(filepath=BLEND_PATH)

    for obj in bpy.context.scene.objects:
        obj.select_set(False)
    export_objects = [obj for obj in bpy.context.scene.objects if obj.type in {"MESH", "EMPTY"} and not obj.name.startswith("COL_")]
    for obj in export_objects:
        obj.select_set(True)

    bpy.ops.export_scene.fbx(
        filepath=FBX_PATH,
        use_selection=True,
        apply_unit_scale=True,
        add_leaf_bones=False,
        axis_forward="-Z",
        axis_up="Y",
        object_types={"EMPTY", "MESH"},
    )
    bpy.ops.export_scene.fbx(
        filepath=SUBSTANCE_FBX_PATH,
        use_selection=True,
        apply_unit_scale=True,
        add_leaf_bones=False,
        axis_forward="-Z",
        axis_up="Y",
        object_types={"EMPTY", "MESH"},
    )

    try:
        bpy.ops.export_scene.gltf(
            filepath=GLB_PATH,
            export_format="GLB",
            use_selection=True,
            export_materials="EXPORT",
            export_apply=True,
        )
    except TypeError:
        bpy.ops.export_scene.gltf(
            filepath=GLB_PATH,
            export_format="GLB",
            use_selection=True,
            export_materials="EXPORT",
        )

    bpy.context.scene.render.filepath = PREVIEW_PATH
    bpy.ops.render.render(write_still=True)


if __name__ == "__main__":
    build_model()
