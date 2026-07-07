import json
import math
import os
from dataclasses import dataclass

import bpy
import mathutils
from mathutils.bvhtree import BVHTree


REPO_ROOT = r"C:\Users\mrodr\Documents\GitHub\NeonRoyale"
SOURCE_ROOT = r"C:\Users\mrodr\Documents\Modelos3D\Panda2"
OUTPUT_ROOT = os.path.join(REPO_ROOT, "Assets", "ArtSource", "Characters", "Panda2Clean", "Fitted")
PREVIEW_ROOT = os.path.join(REPO_ROOT, "Temp", "PandaWardrobeFitting")
BLEND_PATH = os.path.join(OUTPUT_ROOT, "NR_Panda2Clean_FittedAssembly.blend")
REPORT_PATH = os.path.join(PREVIEW_ROOT, "panda_wardrobe_fit_report.json")


MATERIALS = {}


@dataclass(frozen=True)
class AssetSpec:
    key: str
    folder: str
    file_name: str
    prefab_name: str
    target_center: tuple[float, float, float]
    target_size: tuple[float, float, float]
    clearance: float = 0.0
    desired_gap: float = 0.0
    pull_strength: float = 0.0
    max_pull_distance: float = 0.0

    @property
    def source_path(self) -> str:
        return os.path.join(SOURCE_ROOT, self.folder, self.file_name)

    @property
    def output_path(self) -> str:
        return os.path.join(OUTPUT_ROOT, self.prefab_name + ".fbx")


BASE = AssetSpec(
    "base",
    "Meshy_AI_Panda_Base_Mannequin_0706170943_image-to-3d-texture_fbx",
    "Meshy_AI_Panda_Base_Mannequin_0706170943_image-to-3d-texture.fbx",
    "NR_Panda2Clean_BaseMannequinVisual",
    (0.0, 0.0, 0.875),
    (1.51, 0.70, 1.75),
)

PIECES = [
    AssetSpec(
        "torso",
        "Meshy_AI_Panda_Neon_Jacket_Hoo_0706172243_image-to-3d-texture_fbx",
        "Meshy_AI_Panda_Neon_Jacket_Hoo_0706172243_image-to-3d-texture.fbx",
        "NR_Panda2Clean_Torso_NeonJacketHoodie",
        (0.0, -0.015, 0.995),
        (1.38, 0.58, 0.88),
        clearance=0.018,
        desired_gap=0.030,
        pull_strength=0.62,
        max_pull_distance=0.48,
    ),
    AssetSpec(
        "legs",
        "Meshy_AI_Panda_Neon_Cargo_Pant_0706172410_image-to-3d-texture_fbx",
        "Meshy_AI_Panda_Neon_Cargo_Pant_0706172410_image-to-3d-texture.fbx",
        "NR_Panda2Clean_Legs_CargoPants",
        (0.0, 0.0, 0.50),
        (0.96, 0.48, 0.82),
        clearance=0.014,
        desired_gap=0.024,
        pull_strength=0.64,
        max_pull_distance=0.38,
    ),
    AssetSpec(
        "feet",
        "Meshy_AI_Panda_Neon_Sneakers_0706172702_image-to-3d-texture_fbx",
        "Meshy_AI_Panda_Neon_Sneakers_0706172702_image-to-3d-texture.fbx",
        "NR_Panda2Clean_Feet_NeonSneakers",
        (0.0, 0.08, 0.115),
        (0.88, 0.46, 0.22),
        clearance=0.010,
        desired_gap=0.020,
        pull_strength=0.45,
        max_pull_distance=0.26,
    ),
    AssetSpec(
        "hands",
        "Meshy_AI_Panda_Neon_Gloves_0706172801_image-to-3d-texture_fbx",
        "Meshy_AI_Panda_Neon_Gloves_0706172801_image-to-3d-texture.fbx",
        "NR_Panda2Clean_Hands_NeonGloves",
        (0.0, 0.02, 0.77),
        (1.18, 0.30, 0.28),
        clearance=0.012,
        desired_gap=0.022,
        pull_strength=0.55,
        max_pull_distance=0.32,
    ),
    AssetSpec(
        "face",
        "Meshy_AI_Panda_Neon_Glasses_0706172139_image-to-3d-texture_fbx",
        "Meshy_AI_Panda_Neon_Glasses_0706172139_image-to-3d-texture.fbx",
        "NR_Panda2Clean_Face_NeonGlasses",
        (0.0, -0.305, 1.455),
        (0.64, 0.105, 0.115),
    ),
    AssetSpec(
        "neck",
        "Meshy_AI_Panda_Gold_Paw_Neckla_0706172943_image-to-3d-texture_fbx",
        "Meshy_AI_Panda_Gold_Paw_Neckla_0706172943_image-to-3d-texture.fbx",
        "NR_Panda2Clean_Neck_GoldPawNecklace",
        (0.0, -0.205, 1.225),
        (0.62, 0.075, 0.22),
    ),
    AssetSpec(
        "waist",
        "Meshy_AI_Panda_Gold_Wallet_Cha_0706173022_image-to-3d-texture_fbx",
        "Meshy_AI_Panda_Gold_Wallet_Cha_0706173022_image-to-3d-texture.fbx",
        "NR_Panda2Clean_Waist_GoldWalletChain",
        (-0.18, -0.12, 0.82),
        (0.72, 0.11, 0.18),
    ),
]


def ensure_dirs():
    os.makedirs(OUTPUT_ROOT, exist_ok=True)
    os.makedirs(PREVIEW_ROOT, exist_ok=True)


def clear_scene():
    bpy.ops.object.select_all(action="SELECT")
    bpy.ops.object.delete()


def import_fbx(path: str) -> list[bpy.types.Object]:
    before = set(bpy.data.objects)
    bpy.ops.import_scene.fbx(filepath=path)
    return [obj for obj in bpy.data.objects if obj not in before]


def mesh_objects(objects: list[bpy.types.Object]) -> list[bpy.types.Object]:
    return [obj for obj in objects if obj.type == "MESH"]


def world_bounds(objects: list[bpy.types.Object]):
    corners = []
    for obj in mesh_objects(objects):
        for corner in obj.bound_box:
            corners.append(obj.matrix_world @ mathutils.Vector(corner))
    if not corners:
        return None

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
    return min_v, max_v, (min_v + max_v) * 0.5, max_v - min_v


def fit_group_to_bounds(objects: list[bpy.types.Object], target_center, target_size):
    bounds = world_bounds(objects)
    if bounds is None:
        return

    min_v, max_v, center, size = bounds
    target_center = mathutils.Vector(target_center)
    target_size = mathutils.Vector(target_size)
    scale = mathutils.Vector((
        target_size.x / size.x if size.x > 0.000001 else 1.0,
        target_size.y / size.y if size.y > 0.000001 else 1.0,
        target_size.z / size.z if size.z > 0.000001 else 1.0,
    ))
    transform = (
        mathutils.Matrix.Translation(target_center)
        @ mathutils.Matrix.Diagonal((scale.x, scale.y, scale.z, 1.0))
        @ mathutils.Matrix.Translation(-center)
    )

    for obj in objects:
        obj.matrix_world = transform @ obj.matrix_world


def build_bvh(body_obj: bpy.types.Object):
    depsgraph = bpy.context.evaluated_depsgraph_get()
    return BVHTree.FromObject(body_obj, depsgraph)


def fit_clearance(objects, body_bvh, spec: AssetSpec):
    if spec.clearance <= 0.0:
        return {"vertices": 0, "pushed": 0, "pulled": 0, "min_before": None, "min_after": None}

    stats = {
        "vertices": 0,
        "pushed": 0,
        "pulled": 0,
        "min_before": None,
        "min_after": None,
    }

    for obj in mesh_objects(objects):
        mesh = obj.data
        inverse_world = obj.matrix_world.inverted()
        for vertex in mesh.vertices:
            world_point = obj.matrix_world @ vertex.co
            nearest = body_bvh.find_nearest(world_point)
            if nearest is None:
                continue

            nearest_point, normal, _index, distance = nearest
            stats["vertices"] += 1
            stats["min_before"] = distance if stats["min_before"] is None else min(stats["min_before"], distance)

            direction = world_point - nearest_point
            if direction.length <= 0.000001:
                direction = normal.normalized() if normal.length > 0.000001 else mathutils.Vector((0, 1, 0))
            else:
                direction.normalize()

            new_point = None
            if distance < spec.clearance:
                new_point = nearest_point + direction * spec.clearance
                stats["pushed"] += 1
            elif spec.max_pull_distance > 0.0 and spec.desired_gap > 0.0 and distance < spec.max_pull_distance:
                target = nearest_point + direction * spec.desired_gap
                new_point = world_point.lerp(target, spec.pull_strength)
                stats["pulled"] += 1

            if new_point is not None:
                vertex.co = inverse_world @ new_point

        mesh.update()
        smooth_normals(obj)

    for obj in mesh_objects(objects):
        for vertex in obj.data.vertices:
            world_point = obj.matrix_world @ vertex.co
            nearest = body_bvh.find_nearest(world_point)
            if nearest is None:
                continue
            distance = nearest[3]
            stats["min_after"] = distance if stats["min_after"] is None else min(stats["min_after"], distance)

    return stats


def get_material(name, color, metallic=0.0, roughness=0.55):
    if name in MATERIALS:
        return MATERIALS[name]

    material = bpy.data.materials.new(name)
    material.diffuse_color = color
    material.use_nodes = True
    bsdf = material.node_tree.nodes.get("Principled BSDF")
    if bsdf is not None:
        if "Base Color" in bsdf.inputs:
            bsdf.inputs["Base Color"].default_value = color
        if "Metallic" in bsdf.inputs:
            bsdf.inputs["Metallic"].default_value = metallic
        if "Roughness" in bsdf.inputs:
            bsdf.inputs["Roughness"].default_value = roughness
        if "Emission Color" in bsdf.inputs:
            bsdf.inputs["Emission Color"].default_value = color
        if "Emission Strength" in bsdf.inputs and name.endswith("_Neon"):
            bsdf.inputs["Emission Strength"].default_value = 0.8

    MATERIALS[name] = material
    return material


def make_wardrobe_materials():
    return {
        "fabric": get_material("NR_Panda_Fitted_BlackFabric", (0.006, 0.006, 0.007, 1.0), 0.0, 0.72),
        "leather": get_material("NR_Panda_Fitted_BlackLeather", (0.012, 0.011, 0.013, 1.0), 0.0, 0.38),
        "shirt": get_material("NR_Panda_Fitted_CharcoalShirt", (0.018, 0.019, 0.024, 1.0), 0.0, 0.64),
        "rib": get_material("NR_Panda_Fitted_RibbedTrim", (0.002, 0.002, 0.003, 1.0), 0.0, 0.48),
        "cyan": get_material("NR_Panda_Fitted_Cyan_Neon", (0.0, 0.86, 1.0, 1.0), 0.0, 0.25),
        "magenta": get_material("NR_Panda_Fitted_Magenta_Neon", (1.0, 0.0, 0.78, 1.0), 0.0, 0.25),
        "lens": get_material("NR_Panda_Fitted_SmokedLens", (0.035, 0.020, 0.052, 1.0), 0.0, 0.18),
        "silver": get_material("NR_Panda_Fitted_SilverTrim", (0.72, 0.72, 0.76, 1.0), 0.15, 0.28),
        "gold": get_material("NR_Panda_Fitted_GoldTrim", (0.92, 0.58, 0.10, 1.0), 0.45, 0.28),
    }


def create_body_shell(body_obj, name, predicate, offset, materials, material_selector=None):
    source_mesh = body_obj.data
    world = body_obj.matrix_world
    normal_matrix = world.to_3x3().inverted().transposed()
    vertices = []
    faces = []
    face_material_indices = []
    vertex_map = {}

    def map_vertex(vertex_index):
        if vertex_index in vertex_map:
            return vertex_map[vertex_index]

        vertex = source_mesh.vertices[vertex_index]
        point = world @ vertex.co
        normal = normal_matrix @ vertex.normal
        if normal.length <= 0.000001:
            normal = point - mathutils.Vector((0.0, 0.0, point.z))
        if normal.length <= 0.000001:
            normal = mathutils.Vector((0.0, -1.0, 0.0))
        normal.normalize()

        vertices.append(tuple(point + normal * offset))
        mapped_index = len(vertices) - 1
        vertex_map[vertex_index] = mapped_index
        return mapped_index

    for polygon in source_mesh.polygons:
        center = world @ polygon.center
        if not predicate(center):
            continue

        faces.append([map_vertex(index) for index in polygon.vertices])
        if material_selector is None:
            face_material_indices.append(0)
        else:
            face_material_indices.append(material_selector(center))

    mesh = bpy.data.meshes.new(name + "_Mesh")
    mesh.from_pydata(vertices, [], faces)
    mesh.update()

    obj = bpy.data.objects.new(name, mesh)
    bpy.context.scene.collection.objects.link(obj)
    for material in materials:
        obj.data.materials.append(material)
    for polygon, material_index in zip(obj.data.polygons, face_material_indices):
        polygon.material_index = material_index
        polygon.use_smooth = True

    return obj


def create_curve_tube(name, points, radius, material, cyclic=False):
    curve = bpy.data.curves.new(name, "CURVE")
    curve.dimensions = "3D"
    curve.resolution_u = 3
    curve.bevel_depth = radius
    curve.bevel_resolution = 3

    spline = curve.splines.new("POLY")
    spline.points.add(len(points) - 1)
    spline.use_cyclic_u = cyclic
    for point, value in zip(spline.points, points):
        point.co = (value[0], value[1], value[2], 1.0)

    obj = bpy.data.objects.new(name, curve)
    bpy.context.scene.collection.objects.link(obj)
    obj.data.materials.append(material)
    bpy.ops.object.select_all(action="DESELECT")
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj
    bpy.ops.object.convert(target="MESH")
    mesh_obj = bpy.context.object
    mesh_obj.name = name
    mesh_obj.data.name = name + "_Mesh"
    return mesh_obj


def create_rounded_box(name, location, scale, material, bevel=0.015):
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=location)
    obj = bpy.context.object
    obj.name = name
    obj.data.name = name + "_Mesh"
    obj.scale = scale
    obj.data.materials.append(material)
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)

    if bevel > 0.0:
        modifier = obj.modifiers.new("NR_RoundedBoxBevel", "BEVEL")
        modifier.width = bevel
        modifier.segments = 4
        modifier.affect = "EDGES"
        bpy.ops.object.modifier_apply(modifier=modifier.name)

    smooth_normals(obj)
    return obj


def create_ellipsoid(name, location, scale, material, segments=32, ring_count=16):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=segments, ring_count=ring_count, location=location)
    obj = bpy.context.object
    obj.name = name
    obj.data.name = name + "_Mesh"
    obj.scale = scale
    obj.data.materials.append(material)
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    smooth_normals(obj)
    return obj


def create_rotated_ellipsoid(name, location, scale, rotation, material, segments=32, ring_count=16):
    obj = create_ellipsoid(name, location, scale, material, segments, ring_count)
    obj.rotation_euler = rotation
    return obj


def create_flat_panel(name, center, size_x, size_z, material):
    x, y, z = center
    half_x = size_x * 0.5
    half_z = size_z * 0.5
    mesh = bpy.data.meshes.new(name + "_Mesh")
    vertices = [
        (x - half_x, y, z - half_z),
        (x + half_x, y, z - half_z),
        (x + half_x, y, z + half_z),
        (x - half_x, y, z + half_z),
    ]
    mesh.from_pydata(vertices, [], [(0, 1, 2, 3)])
    mesh.update()

    obj = bpy.data.objects.new(name, mesh)
    bpy.context.scene.collection.objects.link(obj)
    obj.data.materials.append(material)
    for polygon in obj.data.polygons:
        polygon.use_smooth = True
    return obj


def tighten_mesh(obj, x_scale=1.0, y_scale=1.0, z_min=None, z_max=None, x_abs_min=None):
    if obj.type != "MESH":
        return

    for vertex in obj.data.vertices:
        co = vertex.co
        if z_min is not None and co.z < z_min:
            continue
        if z_max is not None and co.z > z_max:
            continue
        if x_abs_min is not None and abs(co.x) < x_abs_min:
            continue

        co.x *= x_scale
        co.y *= y_scale

    obj.data.update()
    smooth_normals(obj)


def add_cloth_thickness(obj, thickness):
    if obj.type != "MESH" or thickness <= 0.0:
        return

    modifier = obj.modifiers.new("NR_GameClothThickness", "SOLIDIFY")
    modifier.thickness = thickness
    modifier.offset = 0.0
    modifier.use_quality_normals = True
    bpy.context.view_layer.objects.active = obj
    obj.select_set(True)
    bpy.ops.object.modifier_apply(modifier=modifier.name)
    obj.select_set(False)
    smooth_normals(obj)


def create_logo_bars(prefix, center_x, y, center_z, width, height, materials):
    objects = []
    bar_count = 7
    for index in range(bar_count):
        t = index / max(bar_count - 1, 1)
        z = center_z + (0.5 - t) * height
        current_width = width * (0.46 + 0.54 * math.sin(math.pi * t))
        material = materials["cyan"] if index < 4 else materials["magenta"]
        objects.append(create_flat_panel(
            f"{prefix}_SunsetBar_{index:02d}",
            (center_x, y, z),
            current_width,
            height / 12.0,
            material,
        ))
    return objects


def create_zipper_teeth(prefix, x, y, z_min, z_max, materials, side_label):
    objects = []
    tooth_count = 7
    for index in range(tooth_count):
        t = index / max(tooth_count - 1, 1)
        z = z_min + (z_max - z_min) * t
        objects.append(create_flat_panel(
            f"{prefix}_ZipTooth_{side_label}_{index:02d}",
            (x, y, z),
            0.009,
            0.018,
            materials["rib"],
        ))
    return objects


def create_front_panel(name, center, size_x, size_z, material, thickness=0.010, bevel=0.012):
    x, y, z = center
    return create_rounded_box(name, (x, y, z), (size_x, thickness, size_z), material, bevel=bevel)


def create_paw_patch(prefix, center, radius, materials, label):
    x, y, z = center
    objects = []
    objects.append(create_ellipsoid(
        f"{prefix}_OpenJacketShell_PatchBase_{label}",
        (x, y, z),
        (radius, 0.004, radius * 0.78),
        materials["leather"],
        segments=28,
        ring_count=10,
    ))
    objects.append(create_curve_tube(
        f"{prefix}_Magenta_PatchRim_{label}",
        ellipse_xz_points(x, y - 0.006, z, radius * 1.05, radius * 0.82, 32),
        0.003,
        materials["magenta"],
        cyclic=True,
    ))
    objects.append(create_ellipsoid(
        f"{prefix}_Gold_PawPadCenter_{label}",
        (x, y - 0.010, z - radius * 0.08),
        (radius * 0.24, 0.002, radius * 0.18),
        materials["gold"],
        segments=14,
        ring_count=6,
    ))
    for index, (toe_x, toe_z) in enumerate(((-0.30, 0.20), (-0.10, 0.34), (0.10, 0.34), (0.30, 0.20))):
        objects.append(create_ellipsoid(
            f"{prefix}_Gold_PawPadToe_{label}_{index:02d}",
            (x + radius * toe_x, y - 0.010, z + radius * toe_z),
            (radius * 0.105, 0.002, radius * 0.125),
            materials["gold"],
            segments=12,
            ring_count=6,
        ))
    return objects


def ellipse_points(cx, cy, cz, rx, ry, count=36):
    return [
        (cx + math.cos((math.pi * 2.0 * i) / count) * rx, cy + math.sin((math.pi * 2.0 * i) / count) * ry, cz)
        for i in range(count)
    ]


def ellipse_xz_points(cx, y, cz, rx, rz, count=36):
    return [
        (cx + math.cos((math.pi * 2.0 * i) / count) * rx, y, cz + math.sin((math.pi * 2.0 * i) / count) * rz)
        for i in range(count)
    ]


def arc_xz_points(cx, y, cz, rx, rz, start_degrees, end_degrees, count=24):
    start = math.radians(start_degrees)
    end = math.radians(end_degrees)
    return [
        (
            cx + math.cos(start + (end - start) * (i / max(count - 1, 1))) * rx,
            y,
            cz + math.sin(start + (end - start) * (i / max(count - 1, 1))) * rz,
        )
        for i in range(count)
    ]


def arc_points(cx, cy, cz, rx, ry, start_degrees, end_degrees, count=24):
    start = math.radians(start_degrees)
    end = math.radians(end_degrees)
    return [
        (
            cx + math.cos(start + (end - start) * (i / max(count - 1, 1))) * rx,
            cy + math.sin(start + (end - start) * (i / max(count - 1, 1))) * ry,
            cz,
        )
        for i in range(count)
    ]


def make_fitted_soft_piece(spec: AssetSpec, body_obj: bpy.types.Object):
    mats = make_wardrobe_materials()

    if spec.key == "torso":
        jacket_materials = [mats["leather"]]
        shirt_materials = [mats["shirt"]]

        def shirt_predicate(center):
            return 0.62 < center.z < 1.22 and center.y < 0.05 and abs(center.x) < 0.46

        def predicate(center):
            if center.z < 0.64 or center.z > 1.34:
                return False
            if center.y < -0.16 and abs(center.x) < 0.36 and 0.68 < center.z < 1.24:
                return False
            if abs(center.x) > 0.55 and center.z < 0.70:
                return False
            return True

        shirt = create_body_shell(body_obj, spec.prefab_name + "_ShirtUnderlayer", shirt_predicate, 0.030, shirt_materials)
        jacket = create_body_shell(body_obj, spec.prefab_name + "_OpenJacketShell", predicate, 0.026, jacket_materials)
        tighten_mesh(shirt, x_scale=0.94, y_scale=1.02)
        tighten_mesh(jacket, x_scale=0.91, y_scale=0.90)
        tighten_mesh(jacket, x_scale=0.88, y_scale=0.92, x_abs_min=0.45)
        add_cloth_thickness(shirt, 0.006)
        add_cloth_thickness(jacket, 0.010)

        objects = [shirt, jacket]
        objects.append(create_front_panel(
            spec.prefab_name + "_ShirtUnderlayer_FrontTailoredPanel",
            (0.0, -0.407, 0.940),
            0.55,
            0.48,
            mats["shirt"],
            thickness=0.012,
            bevel=0.020,
        ))
        objects.append(create_front_panel(
            spec.prefab_name + "_ShirtUnderlayer_NeckRib",
            (0.0, -0.413, 1.188),
            0.31,
            0.040,
            mats["rib"],
            thickness=0.010,
            bevel=0.010,
        ))
        for side in (-1.0, 1.0):
            label = "L" if side < 0 else "R"
            objects.append(create_front_panel(
                f"{spec.prefab_name}_OpenJacketShell_FrontPanel_{label}",
                (side * 0.315, -0.418, 0.950),
                0.205,
                0.590,
                mats["leather"],
                thickness=0.016,
                bevel=0.025,
            ))
            objects.append(create_front_panel(
                f"{spec.prefab_name}_OpenJacketShell_PocketFlap_{label}",
                (side * 0.405, -0.431, 0.885),
                0.115,
                0.055,
                mats["leather"],
                thickness=0.011,
                bevel=0.010,
            ))
            objects.append(create_curve_tube(
                f"{spec.prefab_name}_Magenta_PocketStitch_{label}",
                [
                    (side * 0.350, -0.440, 0.855),
                    (side * 0.405, -0.445, 0.835),
                    (side * 0.465, -0.440, 0.855),
                ],
                0.0024,
                mats["magenta"],
            ))
        objects.append(create_front_panel(
            spec.prefab_name + "_OpenJacketShell_LeftZipTape",
            (-0.225, -0.431, 0.925),
            0.018,
            0.560,
            mats["rib"],
            thickness=0.010,
            bevel=0.004,
        ))
        objects.append(create_front_panel(
            spec.prefab_name + "_OpenJacketShell_RightZipTape",
            (0.225, -0.431, 0.925),
            0.018,
            0.560,
            mats["rib"],
            thickness=0.010,
            bevel=0.004,
        ))
        objects.extend(create_logo_bars(spec.prefab_name, 0.0, -0.382, 0.99, 0.34, 0.18, mats))
        objects.extend(create_zipper_teeth(spec.prefab_name, -0.302, -0.392, 0.72, 1.13, mats, "L"))
        objects.extend(create_zipper_teeth(spec.prefab_name, 0.302, -0.392, 0.72, 1.13, mats, "R"))
        objects.extend(create_paw_patch(spec.prefab_name, (0.365, -0.444, 1.105), 0.035, mats, "Chest"))
        objects.append(create_curve_tube(
            spec.prefab_name + "_CollarRib",
            ellipse_points(0.0, -0.035, 1.245, 0.35, 0.18, 48),
            0.007,
            mats["rib"],
            cyclic=True,
        ))
        objects.append(create_curve_tube(
            spec.prefab_name + "_WaistHemMagenta",
            arc_points(0.0, -0.005, 0.645, 0.48, 0.23, 205, 335, 30),
            0.006,
            mats["magenta"],
        ))

        for side in (-1.0, 1.0):
            label = "L" if side < 0 else "R"
            x = side * 0.55
            objects.append(create_curve_tube(
                f"{spec.prefab_name}_SleeveCuffMagenta_{'L' if side < 0 else 'R'}",
                ellipse_points(side * 0.49, 0.0, 0.66, 0.085, 0.06, 32),
                0.006,
                mats["magenta"],
                cyclic=True,
            ))
            objects.append(create_curve_tube(
                f"{spec.prefab_name}_SleeveCyan_{'L' if side < 0 else 'R'}",
                [(x * 0.91, -0.03, 1.16), (side * 0.51, -0.01, 0.94), (side * 0.48, -0.005, 0.74)],
                0.004,
                mats["cyan"],
            ))
            objects.append(create_curve_tube(
                f"{spec.prefab_name}_SleeveMagenta_{'L' if side < 0 else 'R'}",
                [(x * 0.91 + side * 0.02, -0.025, 1.14), (side * 0.535, -0.005, 0.93), (side * 0.505, 0.0, 0.74)],
                0.0035,
                mats["magenta"],
            ))
            objects.append(create_curve_tube(
                f"{spec.prefab_name}_SleeveInnerMagenta_{'L' if side < 0 else 'R'}",
                [(x * 0.88 + side * 0.035, -0.020, 1.125), (side * 0.560, 0.000, 0.925), (side * 0.530, 0.000, 0.745)],
                0.0026,
                mats["magenta"],
            ))
            objects.append(create_flat_panel(
                f"{spec.prefab_name}_SleeveGoldDash_{'L' if side < 0 else 'R'}",
                (side * 0.50, -0.245, 1.04),
                0.085,
                0.012,
                mats["gold"],
            ))
            objects.extend(create_paw_patch(spec.prefab_name, (side * 0.505, -0.245, 1.010), 0.032, mats, f"Sleeve_{label}"))
        return objects

    if spec.key == "legs":
        materials = [mats["fabric"]]

        def predicate(center):
            return 0.13 < center.z < 0.78 and abs(center.x) < 0.46

        pants = create_body_shell(body_obj, spec.prefab_name + "_FittedShell", predicate, 0.018, materials)
        tighten_mesh(pants, x_scale=0.86, y_scale=0.90)
        add_cloth_thickness(pants, 0.008)
        objects = [pants]
        objects.append(create_front_panel(
            spec.prefab_name + "_FittedShell_RibbedWaistband",
            (0.0, -0.330, 0.748),
            0.560,
            0.075,
            mats["rib"],
            thickness=0.014,
            bevel=0.014,
        ))
        for draw_index, x in enumerate((-0.045, 0.045)):
            objects.append(create_curve_tube(
                f"{spec.prefab_name}_Magenta_Drawstring_{draw_index:02d}",
                [(x, -0.345, 0.745), (x * 0.72, -0.365, 0.675), (x * 0.82, -0.365, 0.625)],
                0.0032,
                mats["magenta"],
            ))
        objects.append(create_curve_tube(
            spec.prefab_name + "_WaistbandMagenta",
            arc_points(0.0, 0.0, 0.755, 0.34, 0.18, 210, 330, 24),
            0.005,
            mats["magenta"],
        ))
        for side in (-1.0, 1.0):
            objects.append(create_curve_tube(
                f"{spec.prefab_name}_SideStripeCyan_{'L' if side < 0 else 'R'}",
                [(side * 0.28, -0.02, 0.74), (side * 0.292, -0.005, 0.46), (side * 0.26, 0.005, 0.18)],
                0.004,
                mats["cyan"],
            ))
            objects.append(create_curve_tube(
                f"{spec.prefab_name}_SideStripeMagenta_{'L' if side < 0 else 'R'}",
                [(side * 0.305, -0.015, 0.72), (side * 0.315, 0.0, 0.45), (side * 0.282, 0.01, 0.20)],
                0.0035,
                mats["magenta"],
            ))
            objects.append(create_curve_tube(
                f"{spec.prefab_name}_KneeSeam_{'L' if side < 0 else 'R'}",
                [(side * 0.18, -0.18, 0.46), (side * 0.30, -0.10, 0.46)],
                0.003,
                mats["rib"],
            ))
            objects.append(create_front_panel(
                f"{spec.prefab_name}_FittedShell_CargoPocket_{'L' if side < 0 else 'R'}",
                (side * 0.300, -0.238, 0.468),
                0.135,
                0.145,
                mats["fabric"],
                thickness=0.010,
                bevel=0.012,
            ))
            objects.append(create_curve_tube(
                f"{spec.prefab_name}_Magenta_CargoPocketZip_{'L' if side < 0 else 'R'}",
                [(side * 0.245, -0.249, 0.530), (side * 0.300, -0.252, 0.545), (side * 0.355, -0.249, 0.530)],
                0.0028,
                mats["magenta"],
            ))
            objects.append(create_curve_tube(
                f"{spec.prefab_name}_AnkleCuff_{'L' if side < 0 else 'R'}",
                ellipse_points(side * 0.205, 0.02, 0.18, 0.10, 0.055, 30),
                0.005,
                mats["rib"],
                cyclic=True,
            ))
        return objects

    if spec.key == "hands":
        materials = [mats["leather"]]

        def predicate(center):
            return abs(center.x) > 0.47 and 0.50 < center.z < 0.78

        gloves = create_body_shell(body_obj, spec.prefab_name + "_FittedShell", predicate, 0.014, materials)
        tighten_mesh(gloves, x_scale=0.88, y_scale=0.88, x_abs_min=0.42)
        add_cloth_thickness(gloves, 0.006)
        objects = [gloves]
        for side in (-1.0, 1.0):
            label = "L" if side < 0 else "R"
            objects.append(create_curve_tube(
                f"{spec.prefab_name}_GloveCuffCyan_{label}",
                ellipse_points(side * 0.485, 0.02, 0.61, 0.07, 0.045, 26),
                0.004,
                mats["cyan"],
                cyclic=True,
            ))
            objects.append(create_curve_tube(
                f"{spec.prefab_name}_Magenta_GloveCuff_{label}",
                ellipse_points(side * 0.485, 0.02, 0.595, 0.074, 0.048, 26),
                0.0027,
                mats["magenta"],
                cyclic=True,
            ))
            for finger in range(4):
                x = side * (0.505 + finger * 0.018)
                objects.append(create_curve_tube(
                    f"{spec.prefab_name}_KneeSeam_FingerStitch_{label}_{finger:02d}",
                    [(x, -0.070, 0.705), (x + side * 0.018, -0.083, 0.665)],
                    0.0017,
                    mats["rib"],
                ))
        return objects

    raise ValueError(f"{spec.key} is not a fitted soft wardrobe piece.")


def make_procedural_sneakers(spec: AssetSpec):
    mats = make_wardrobe_materials()
    objects = []

    for side in (-1.0, 1.0):
        label = "L" if side < 0 else "R"
        center_x = side * 0.275
        objects.append(create_rounded_box(
            f"{spec.prefab_name}_Sole_{label}",
            (center_x, -0.055, 0.050),
            (0.165, 0.190, 0.038),
            mats["rib"],
            bevel=0.018,
        ))
        objects.append(create_ellipsoid(
            f"{spec.prefab_name}_Upper_{label}",
            (center_x, -0.058, 0.108),
            (0.136, 0.142, 0.064),
            mats["leather"],
            segments=32,
            ring_count=12,
        ))
        objects.append(create_ellipsoid(
            f"{spec.prefab_name}_ToeCap_{label}",
            (center_x, -0.175, 0.086),
            (0.130, 0.055, 0.045),
            mats["leather"],
            segments=28,
            ring_count=10,
        ))
        objects.append(create_front_panel(
            f"{spec.prefab_name}_Upper_Tongue_{label}",
            (center_x, -0.210, 0.158),
            0.090,
            0.105,
            mats["leather"],
            thickness=0.012,
            bevel=0.012,
        ))
        objects.append(create_rounded_box(
            f"{spec.prefab_name}_Upper_HighTopCollar_{label}",
            (center_x, 0.006, 0.178),
            (0.150, 0.102, 0.080),
            mats["leather"],
            bevel=0.018,
        ))
        objects.append(create_rounded_box(
            f"{spec.prefab_name}_Sole_CyanSideBlock_{label}",
            (center_x + side * 0.105, -0.050, 0.057),
            (0.052, 0.230, 0.032),
            mats["cyan"],
            bevel=0.010,
        ))
        objects.append(create_rounded_box(
            f"{spec.prefab_name}_Sole_MagentaToeBlock_{label}",
            (center_x, -0.211, 0.046),
            (0.138, 0.024, 0.033),
            mats["magenta"],
            bevel=0.009,
        ))
        objects.append(create_rounded_box(
            f"{spec.prefab_name}_Sole_CyanHeelBlock_{label}",
            (center_x, 0.116, 0.058),
            (0.122, 0.024, 0.030),
            mats["cyan"],
            bevel=0.009,
        ))
        objects.append(create_curve_tube(
            f"{spec.prefab_name}_OuterSoleCyan_{label}",
            [
                (center_x + side * 0.145, -0.180, 0.060),
                (center_x + side * 0.165, -0.090, 0.064),
                (center_x + side * 0.145, 0.070, 0.062),
            ],
            0.0045,
            mats["cyan"],
        ))
        objects.append(create_curve_tube(
            f"{spec.prefab_name}_ToeSoleMagenta_{label}",
            [
                (center_x - 0.095, -0.205, 0.040),
                (center_x, -0.225, 0.040),
                (center_x + 0.095, -0.205, 0.040),
            ],
            0.004,
            mats["magenta"],
        ))
        objects.append(create_curve_tube(
            f"{spec.prefab_name}_HeelGlowCyan_{label}",
            [
                (center_x - 0.085, 0.115, 0.055),
                (center_x, 0.130, 0.055),
                (center_x + 0.085, 0.115, 0.055),
            ],
            0.0038,
            mats["cyan"],
        ))
        for lace in range(4):
            z = 0.160 + lace * 0.008
            y = -0.095 + lace * 0.020
            objects.append(create_curve_tube(
                f"{spec.prefab_name}_LaceMagenta_{label}_{lace:02d}",
                [(center_x - 0.060, y, z), (center_x + 0.060, y + 0.010, z + 0.002)],
                0.0028,
                mats["magenta"],
            ))
            objects.append(create_curve_tube(
                f"{spec.prefab_name}_LaceMagentaCross_{label}_{lace:02d}",
                [(center_x + 0.060, y - 0.002, z + 0.002), (center_x - 0.060, y + 0.012, z)],
                0.0022,
                mats["magenta"],
            ))
        objects.append(create_curve_tube(
            f"{spec.prefab_name}_SideLogoCyan_{label}",
            [
                (center_x + side * 0.105, -0.010, 0.105),
                (center_x + side * 0.132, -0.065, 0.118),
                (center_x + side * 0.100, -0.120, 0.104),
            ],
            0.004,
            mats["cyan"],
        ))
        objects.append(create_curve_tube(
            f"{spec.prefab_name}_Cyan_BearLogo_{label}",
            ellipse_xz_points(center_x + side * 0.082, -0.196, 0.184, 0.020, 0.016, 20),
            0.0024,
            mats["cyan"],
            cyclic=True,
        ))
        for ear_side in (-1.0, 1.0):
            objects.append(create_curve_tube(
                f"{spec.prefab_name}_Cyan_BearLogoEar_{label}_{'L' if ear_side < 0 else 'R'}",
                ellipse_xz_points(center_x + side * 0.082 + ear_side * 0.014, -0.197, 0.198, 0.006, 0.006, 12),
                0.0019,
                mats["cyan"],
                cyclic=True,
            ))

    return objects


def make_procedural_glasses(spec: AssetSpec):
    mats = make_wardrobe_materials()
    objects = []
    y = -0.334
    z = 1.485

    for side in (-1.0, 1.0):
        label = "L" if side < 0 else "R"
        cx = side * 0.145
        objects.append(create_rounded_box(
            f"{spec.prefab_name}_Lens_{label}",
            (cx, y - 0.006, z - 0.004),
            (0.172, 0.008, 0.070),
            mats["lens"],
            bevel=0.014,
        ))
        for frame_part, dz, sx in (("Top", 0.041, 0.185), ("Bottom", -0.041, 0.170)):
            objects.append(create_front_panel(
                f"{spec.prefab_name}_FrameMagenta_{frame_part}_{label}",
                (cx, y - 0.018, z + dz),
                sx,
                0.010,
                mats["magenta"],
                thickness=0.008,
                bevel=0.004,
            ))
        for frame_part, dx in (("Inner", -side * 0.082), ("Outer", side * 0.092)):
            objects.append(create_front_panel(
                f"{spec.prefab_name}_FrameMagenta_{frame_part}_{label}",
                (cx + dx, y - 0.018, z - 0.002),
                0.012,
                0.074,
                mats["magenta"],
                thickness=0.008,
                bevel=0.004,
            ))
        objects.append(create_curve_tube(
            f"{spec.prefab_name}_FrameCyanEdge_{label}",
            arc_xz_points(cx, y - 0.018, z + 0.003, 0.092, 0.041, 205, 335, 18),
            0.0026,
            mats["cyan"],
        ))
        objects.append(create_curve_tube(
            f"{spec.prefab_name}_TempleMagenta_{label}",
            [
                (cx + side * 0.094, y - 0.004, z + 0.010),
                (cx + side * 0.145, y + 0.055, z + 0.014),
                (cx + side * 0.163, y + 0.134, z - 0.010),
            ],
            0.005,
            mats["magenta"],
        ))
        objects.append(create_curve_tube(
            f"{spec.prefab_name}_Cyan_TempleInset_{label}",
            [
                (cx + side * 0.110, y + 0.012, z + 0.018),
                (cx + side * 0.151, y + 0.072, z + 0.016),
            ],
            0.0024,
            mats["cyan"],
        ))

    objects.append(create_curve_tube(
        spec.prefab_name + "_BridgeMagenta",
        [(-0.045, y - 0.012, z + 0.002), (0.0, y - 0.020, z + 0.016), (0.045, y - 0.012, z + 0.002)],
        0.004,
        mats["magenta"],
    ))
    objects.append(create_curve_tube(
        spec.prefab_name + "_BrowCyanAccent",
        [(-0.230, y - 0.020, z + 0.052), (0.0, y - 0.032, z + 0.060), (0.230, y - 0.020, z + 0.052)],
        0.0028,
        mats["cyan"],
    ))
    return objects


def make_procedural_necklace(spec: AssetSpec):
    mats = make_wardrobe_materials()
    objects = []
    y = -0.292

    chain_points = arc_xz_points(0.0, y, 1.240, 0.255, 0.125, 205, 335, 40)
    objects.append(create_curve_tube(spec.prefab_name + "_ChainGold", chain_points, 0.0035, mats["gold"]))
    for index, point in enumerate(chain_points[2:-2:2]):
        x, py, z = point
        objects.append(create_rotated_ellipsoid(
            f"{spec.prefab_name}_ChainLinkGold_{index:02d}",
            (x, py - 0.002, z),
            (0.011, 0.0025, 0.005),
            (0.0, 0.0, math.radians(18.0 if index % 2 == 0 else -18.0)),
            mats["gold"],
            segments=16,
            ring_count=8,
        ))

    medallion = create_ellipsoid(
        spec.prefab_name + "_MedallionGold",
        (0.0, y - 0.018, 1.125),
        (0.038, 0.007, 0.030),
        mats["gold"],
        segments=32,
        ring_count=12,
    )
    objects.append(medallion)
    objects.append(create_ellipsoid(
        spec.prefab_name + "_PawPadRib_MedallionDisk",
        (0.0, y - 0.026, 1.123),
        (0.030, 0.0025, 0.023),
        mats["rib"],
        segments=18,
        ring_count=8,
    ))
    objects.append(create_ellipsoid(
        spec.prefab_name + "_Gold_PawPadCenter",
        (0.0, y - 0.028, 1.120),
        (0.010, 0.0022, 0.0075),
        mats["gold"],
        segments=16,
        ring_count=8,
    ))
    for index, x in enumerate((-0.031, -0.010, 0.010, 0.031)):
        objects.append(create_ellipsoid(
            f"{spec.prefab_name}_Gold_PawPadToe_{index:02d}",
            (x * 0.52, y - 0.029, 1.136 + (0.003 if abs(x) < 0.02 else 0.0)),
            (0.0055, 0.0022, 0.0048),
            mats["gold"],
            segments=12,
            ring_count=6,
        ))

    objects.append(create_curve_tube(
        spec.prefab_name + "_MedallionBailGold",
        ellipse_xz_points(0.0, y - 0.016, 1.172, 0.014, 0.010, 18),
        0.0028,
        mats["gold"],
        cyclic=True,
    ))
    return objects


def make_procedural_waist_chain(spec: AssetSpec):
    mats = make_wardrobe_materials()
    objects = []
    anchors = [
        (-0.38, -0.235, 0.835),
        (-0.455, -0.170, 0.795),
        (-0.500, -0.075, 0.742),
        (-0.455, 0.035, 0.760),
        (-0.350, 0.095, 0.800),
    ]
    objects.append(create_curve_tube(spec.prefab_name + "_HipChain_Base", anchors, 0.0048, mats["gold"]))
    for index, point in enumerate(anchors):
        x, y, z = point
        objects.append(create_rotated_ellipsoid(
            f"{spec.prefab_name}_HipChain_LinkGold_{index:02d}",
            (x, y, z),
            (0.020, 0.006, 0.010),
            (0.0, 0.0, math.radians(30.0 if index % 2 == 0 else -30.0)),
            mats["gold"],
            segments=16,
            ring_count=8,
        ))
    objects.append(create_curve_tube(
        spec.prefab_name + "_HipChain_ClipGold",
        ellipse_points(-0.365, -0.240, 0.835, 0.018, 0.012, 18),
        0.003,
        mats["gold"],
        cyclic=True,
    ))
    return objects


def smooth_normals(obj):
    for poly in obj.data.polygons:
        poly.use_smooth = True

    try:
        modifier = obj.modifiers.new("NR_FitWeightedNormals", "WEIGHTED_NORMAL")
        modifier.keep_sharp = True
        bpy.context.view_layer.objects.active = obj
        obj.select_set(True)
        bpy.ops.object.modifier_apply(modifier=modifier.name)
        obj.select_set(False)
    except Exception:
        pass


def rename_objects(objects, prefix):
    for index, obj in enumerate(objects):
        if obj.type == "MESH":
            obj.name = f"{prefix}_{index:02d}" if index else prefix
            obj.data.name = obj.name + "_Mesh"


def set_collection(objects, name):
    collection = bpy.data.collections.new(name)
    bpy.context.scene.collection.children.link(collection)
    for obj in objects:
        for existing in obj.users_collection:
            existing.objects.unlink(obj)
        collection.objects.link(obj)
    return collection


def export_piece(objects, path):
    bpy.ops.object.select_all(action="DESELECT")
    for obj in mesh_objects(objects):
        obj.select_set(True)
    active = next((obj for obj in mesh_objects(objects)), None)
    if active is not None:
        bpy.context.view_layer.objects.active = active

    bpy.ops.export_scene.fbx(
        filepath=path,
        use_selection=True,
        object_types={"MESH"},
        apply_unit_scale=True,
        apply_scale_options="FBX_SCALE_ALL",
        bake_space_transform=False,
        add_leaf_bones=False,
        path_mode="AUTO",
    )


def make_basic_lighting():
    bpy.ops.object.light_add(type="AREA", location=(0.0, -3.0, 3.0))
    key = bpy.context.object
    key.name = "Preview Key Light"
    key.data.energy = 550
    key.data.size = 5

    bpy.ops.object.light_add(type="POINT", location=(-2.0, 2.0, 1.2))
    rim = bpy.context.object
    rim.name = "Preview Cyan Rim"
    rim.data.energy = 85
    rim.data.color = (0.0, 0.85, 1.0)


def look_at(obj, target):
    direction = mathutils.Vector(target) - obj.location
    obj.rotation_euler = direction.to_track_quat("-Z", "Y").to_euler()


def render_preview(name, camera_location):
    bpy.ops.object.camera_add(location=camera_location)
    camera = bpy.context.object
    look_at(camera, (0.0, 0.0, 0.9))
    bpy.context.scene.camera = camera
    bpy.context.scene.render.filepath = os.path.join(PREVIEW_ROOT, f"{name}.png")
    bpy.ops.render.render(write_still=True)
    bpy.data.objects.remove(camera, do_unlink=True)


def configure_render():
    try:
        bpy.context.scene.render.engine = "BLENDER_EEVEE_NEXT"
    except TypeError:
        bpy.context.scene.render.engine = "BLENDER_EEVEE"
    bpy.context.scene.render.resolution_x = 1400
    bpy.context.scene.render.resolution_y = 1400
    bpy.context.scene.eevee.taa_render_samples = 64
    bpy.context.scene.view_settings.view_transform = "Filmic"
    bpy.context.scene.view_settings.look = "Medium High Contrast"
    bpy.context.scene.world.color = (0.01, 0.012, 0.018)


def as_report_bounds(objects):
    bounds = world_bounds(objects)
    if bounds is None:
        return None
    min_v, max_v, center, size = bounds
    return {
        "center": [round(center.x, 5), round(center.y, 5), round(center.z, 5)],
        "size": [round(size.x, 5), round(size.y, 5), round(size.z, 5)],
    }


def main():
    ensure_dirs()
    clear_scene()

    report = {"pieces": {}}
    base_objects = import_fbx(BASE.source_path)
    rename_objects(base_objects, "NR_Panda_BaseReference")
    fit_group_to_bounds(base_objects, BASE.target_center, BASE.target_size)
    set_collection(base_objects, "00_Panda_BaseReference")

    body_meshes = mesh_objects(base_objects)
    if not body_meshes:
        raise RuntimeError("Panda base body has no mesh object.")
    body_obj = body_meshes[0]
    body_bvh = build_bvh(body_obj)
    report["base"] = as_report_bounds(base_objects)

    all_piece_objects = []
    for spec in PIECES:
        if spec.key in {"torso", "legs", "hands"}:
            objects = make_fitted_soft_piece(spec, body_obj)
            clearance_stats = {
                "mode": "body_shell",
                "vertices": sum(len(obj.data.vertices) for obj in mesh_objects(objects)),
                "pushed": 0,
                "pulled": 0,
                "min_before": None,
                "min_after": None,
            }
        elif spec.key == "feet":
            objects = make_procedural_sneakers(spec)
            clearance_stats = {
                "mode": "procedural_sneakers",
                "vertices": sum(len(obj.data.vertices) for obj in mesh_objects(objects)),
                "pushed": 0,
                "pulled": 0,
                "min_before": None,
                "min_after": None,
            }
        elif spec.key == "face":
            objects = make_procedural_glasses(spec)
            clearance_stats = {
                "mode": "procedural_glasses",
                "vertices": sum(len(obj.data.vertices) for obj in mesh_objects(objects)),
                "pushed": 0,
                "pulled": 0,
                "min_before": None,
                "min_after": None,
            }
        elif spec.key == "neck":
            objects = make_procedural_necklace(spec)
            clearance_stats = {
                "mode": "procedural_necklace",
                "vertices": sum(len(obj.data.vertices) for obj in mesh_objects(objects)),
                "pushed": 0,
                "pulled": 0,
                "min_before": None,
                "min_after": None,
            }
        elif spec.key == "waist":
            objects = make_procedural_waist_chain(spec)
            clearance_stats = {
                "mode": "procedural_chain",
                "vertices": sum(len(obj.data.vertices) for obj in mesh_objects(objects)),
                "pushed": 0,
                "pulled": 0,
                "min_before": None,
                "min_after": None,
            }
        else:
            objects = import_fbx(spec.source_path)
            rename_objects(objects, spec.prefab_name)
            fit_group_to_bounds(objects, spec.target_center, spec.target_size)
            clearance_stats = fit_clearance(objects, body_bvh, spec)
        set_collection(objects, f"Piece_{spec.key}_{spec.prefab_name}")
        export_piece(objects, spec.output_path)
        all_piece_objects.extend(objects)
        report["pieces"][spec.key] = {
            "output": spec.output_path,
            "bounds": as_report_bounds(objects),
            "clearance": clearance_stats,
        }

    make_basic_lighting()
    configure_render()
    render_preview("panda_fitted_front", (0.0, -4.3, 1.25))
    render_preview("panda_fitted_three_quarter", (2.8, -3.6, 1.35))
    render_preview("panda_fitted_side", (4.2, 0.0, 1.25))

    with open(REPORT_PATH, "w", encoding="utf-8") as file:
        json.dump(report, file, indent=2)

    try:
        if os.path.exists(BLEND_PATH):
            os.remove(BLEND_PATH)
        bpy.ops.wm.save_as_mainfile(filepath=BLEND_PATH)
    except RuntimeError as error:
        report["blend_save_warning"] = str(error)
        with open(REPORT_PATH, "w", encoding="utf-8") as file:
            json.dump(report, file, indent=2)


if __name__ == "__main__":
    main()
