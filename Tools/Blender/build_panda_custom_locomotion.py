import json
import math
from pathlib import Path

import bpy
from mathutils import Matrix, Quaternion, Vector


REPO_ROOT = Path(__file__).resolve().parents[2]
OUTPUT_ROOT = REPO_ROOT / "Assets" / "ArtSource" / "Characters" / "Panda" / "BlenderCustom"
MASTER_BLEND_PATH = REPO_ROOT / "Tools" / "Blender" / "Output" / "Panda_AnimationMaster_V1.blend"
EXPORT_GLB_PATH = OUTPUT_ROOT / "NR_Panda_CustomLocomotion_V1.glb"
REPORT_PATH = REPO_ROOT / "Temp" / "PandaCustomAnimation" / "panda_custom_locomotion_build.json"
FPS = 30
MAX_SKIN_INFLUENCES = 4
SKIN_WEIGHT_EPSILON = 1e-6
SKIN_NORMALIZATION_TOLERANCE = 1e-4
GAIT_CONTACT_HEIGHT_TOLERANCE = 0.006
GAIT_LOOP_POSITION_TOLERANCE = 0.0002
IDLE_FOOT_MOTION_TOLERANCE = 0.0001
PANDA_HEIGHT_METERS = 1.75
PANDA_LORE_WEIGHT_KG = 110.0
PANDA_GAMEPLAY_MASS_KG = 100.0
PANDA_WIDTH_METERS = 0.85
PANDA_SINGLE_ARM_MASS_KG = PANDA_GAMEPLAY_MASS_KG * 0.055
PANDA_SINGLE_LEG_MASS_KG = PANDA_GAMEPLAY_MASS_KG * 0.16
PANDA_CORE_MASS_KG = PANDA_GAMEPLAY_MASS_KG - 2.0 * (
    PANDA_SINGLE_ARM_MASS_KG + PANDA_SINGLE_LEG_MASS_KG
)
ARM_SWING_PHASE_LAG = 0.12 * math.sqrt(PANDA_SINGLE_ARM_MASS_KG / 4.4)
BELLY_RESPONSE_PHASE_LAG = 0.19 * math.sqrt(PANDA_CORE_MASS_KG / 50.0)

SECONDARY_MOTION_BONES = (
    "Belly_Lower",
    "Chest_C",
    "Belly_C",
    "Belly_L",
    "Belly_R",
)

ANIMATED_BONES = (
    "Root",
    "Hip",
    "Pelvis",
    "Waist",
    "Spine01",
    "Spine02",
    *SECONDARY_MOTION_BONES,
    "NeckTwist01",
    "NeckTwist02",
    "Head",
    "L_Clavicle",
    "L_Upperarm",
    "L_Forearm",
    "L_Hand",
    "R_Clavicle",
    "R_Upperarm",
    "R_Forearm",
    "R_Hand",
    "L_Thigh",
    "L_Calf",
    "L_Foot",
    "L_ToeBase",
    "R_Thigh",
    "R_Calf",
    "R_Foot",
    "R_ToeBase",
)

TRANSLATED_BONES = {
    "Root",
    "Hip",
    *SECONDARY_MOTION_BONES,
}

CLIP_SPECS = (
    # name, frames, motion type, forward, lateral, run amount, armed amount
    ("NR_Panda_Custom_V1_Idle", 120, "idle", 0.0, 0.0, 0.0, 0.0),
    ("NR_Panda_Custom_V1_WalkForward", 32, "ground", 1.0, 0.0, 0.0, 0.0),
    ("NR_Panda_Custom_V1_WalkBackward", 34, "ground", -1.0, 0.0, 0.0, 0.0),
    ("NR_Panda_Custom_V1_WalkLeft", 32, "strafe", 0.0, 1.0, 0.0, 0.0),
    ("NR_Panda_Custom_V1_WalkRight", 32, "strafe", 0.0, -1.0, 0.0, 0.0),
    ("NR_Panda_Custom_V1_RunForward", 22, "ground", 1.0, 0.0, 1.0, 0.0),
    ("NR_Panda_Custom_V1_RunBackward", 24, "ground", -1.0, 0.0, 1.0, 0.0),
    ("NR_Panda_Custom_V1_RunLeft", 22, "strafe", 0.0, 1.0, 1.0, 0.0),
    ("NR_Panda_Custom_V1_RunRight", 22, "strafe", 0.0, -1.0, 1.0, 0.0),
    ("NR_Panda_Custom_V1_CrouchIdle", 90, "crouch_idle", 0.0, 0.0, 0.0, 0.0),
    ("NR_Panda_Custom_V1_CrouchWalkForward", 38, "crouch_ground", 1.0, 0.0, 0.0, 0.0),
    ("NR_Panda_Custom_V1_CrouchWalkBackward", 40, "crouch_ground", -1.0, 0.0, 0.0, 0.0),
    ("NR_Panda_Custom_V1_CrouchWalkLeft", 38, "crouch_strafe", 0.0, 1.0, 0.0, 0.0),
    ("NR_Panda_Custom_V1_CrouchWalkRight", 38, "crouch_strafe", 0.0, -1.0, 0.0, 0.0),
    ("NR_Panda_Custom_V1_CrouchArmedIdle", 90, "crouch_armed_idle", 0.0, 0.0, 0.0, 1.0),
    ("NR_Panda_Custom_V1_CrouchArmedWalkForward", 38, "crouch_armed_ground", 1.0, 0.0, 0.0, 1.0),
    ("NR_Panda_Custom_V1_CrouchArmedWalkBackward", 40, "crouch_armed_ground", -1.0, 0.0, 0.0, 1.0),
    ("NR_Panda_Custom_V1_CrouchArmedWalkLeft", 38, "crouch_armed_strafe", 0.0, 1.0, 0.0, 1.0),
    ("NR_Panda_Custom_V1_CrouchArmedWalkRight", 38, "crouch_armed_strafe", 0.0, -1.0, 0.0, 1.0),
    ("NR_Panda_Custom_V1_CrouchAimIdle", 90, "crouch_aim_idle", 0.0, 0.0, 0.0, 1.0),
    ("NR_Panda_Custom_V1_CrouchAimWalkForward", 38, "crouch_aim_ground", 1.0, 0.0, 0.0, 1.0),
    ("NR_Panda_Custom_V1_CrouchAimWalkBackward", 40, "crouch_aim_ground", -1.0, 0.0, 0.0, 1.0),
    ("NR_Panda_Custom_V1_CrouchAimWalkLeft", 38, "crouch_aim_strafe", 0.0, 1.0, 0.0, 1.0),
    ("NR_Panda_Custom_V1_CrouchAimWalkRight", 38, "crouch_aim_strafe", 0.0, -1.0, 0.0, 1.0),
    ("NR_Panda_Custom_V1_CrouchEnter", 13, "crouch_enter", 0.0, 0.0, 0.0, 0.0),
    ("NR_Panda_Custom_V1_CrouchExit", 12, "crouch_exit", 0.0, 0.0, 0.0, 0.0),
    ("NR_Panda_Custom_V1_CrouchArmedEnter", 13, "crouch_armed_enter", 0.0, 0.0, 0.0, 1.0),
    ("NR_Panda_Custom_V1_CrouchArmedExit", 12, "crouch_armed_exit", 0.0, 0.0, 0.0, 1.0),
    ("NR_Panda_Custom_V1_CrouchAimEnter", 13, "crouch_aim_enter", 0.0, 0.0, 0.0, 1.0),
    ("NR_Panda_Custom_V1_CrouchAimExit", 12, "crouch_aim_exit", 0.0, 0.0, 0.0, 1.0),
    ("NR_Panda_Custom_V1_ArmedIdle", 90, "armed_idle", 0.0, 0.0, 0.0, 1.0),
    ("NR_Panda_Custom_V1_ArmedWalkForward", 32, "armed_ground", 1.0, 0.0, 0.0, 1.0),
    ("NR_Panda_Custom_V1_ArmedWalkBackward", 34, "armed_ground", -1.0, 0.0, 0.0, 1.0),
    ("NR_Panda_Custom_V1_ArmedWalkLeft", 32, "armed_strafe", 0.0, 1.0, 0.0, 1.0),
    ("NR_Panda_Custom_V1_ArmedWalkRight", 32, "armed_strafe", 0.0, -1.0, 0.0, 1.0),
    ("NR_Panda_Custom_V1_ArmedRunForward", 22, "armed_ground", 1.0, 0.0, 1.0, 1.0),
    ("NR_Panda_Custom_V1_ArmedRunBackward", 24, "armed_ground", -1.0, 0.0, 1.0, 1.0),
    ("NR_Panda_Custom_V1_ArmedRunLeft", 22, "armed_strafe", 0.0, 1.0, 1.0, 1.0),
    ("NR_Panda_Custom_V1_ArmedRunRight", 22, "armed_strafe", 0.0, -1.0, 1.0, 1.0),
    ("NR_Panda_Custom_V1_AimIdle", 90, "aim_idle", 0.0, 0.0, 0.0, 1.0),
    ("NR_Panda_Custom_V1_AimWalkForward", 38, "aim_ground", 1.0, 0.0, 0.0, 1.0),
    ("NR_Panda_Custom_V1_AimWalkBackward", 40, "aim_ground", -1.0, 0.0, 0.0, 1.0),
    ("NR_Panda_Custom_V1_AimWalkLeft", 38, "aim_strafe", 0.0, 1.0, 0.0, 1.0),
    ("NR_Panda_Custom_V1_AimWalkRight", 38, "aim_strafe", 0.0, -1.0, 0.0, 1.0),
    ("NR_Panda_Custom_V1_Jump", 18, "jump", 0.0, 0.0, 0.0, 0.0),
    ("NR_Panda_Custom_V1_Fall", 24, "fall", 0.0, 0.0, 0.0, 0.0),
    ("NR_Panda_Custom_V1_Land", 16, "land", 0.0, 0.0, 0.0, 0.0),
    ("NR_Panda_Custom_V1_ArmedJump", 18, "armed_jump", 0.0, 0.0, 0.0, 1.0),
    ("NR_Panda_Custom_V1_ArmedFall", 24, "armed_fall", 0.0, 0.0, 0.0, 1.0),
    ("NR_Panda_Custom_V1_ArmedLand", 16, "armed_land", 0.0, 0.0, 0.0, 1.0),
    ("NR_Panda_Custom_V1_RollRecovery", 24, "roll_recovery", 0.0, 0.0, 0.0, 0.0),
    ("NR_Panda_Custom_V1_ArmedRollRecovery", 24, "armed_roll_recovery", 0.0, 0.0, 0.0, 1.0),
    ("NR_Panda_Custom_V1_StepOver", 16, "step_over", 0.0, 0.0, 0.0, 0.0),
    ("NR_Panda_Custom_V1_ArmedStepOver", 16, "armed_step_over", 0.0, 0.0, 0.0, 1.0),
    ("NR_Panda_Custom_V1_Vault", 22, "vault", 0.0, 0.0, 0.0, 0.0),
    ("NR_Panda_Custom_V1_ArmedVault", 22, "armed_vault", 0.0, 0.0, 0.0, 1.0),
    ("NR_Panda_Custom_V1_Mantle", 28, "mantle", 0.0, 0.0, 0.0, 0.0),
    ("NR_Panda_Custom_V1_ArmedMantle", 28, "armed_mantle", 0.0, 0.0, 0.0, 1.0),
    ("NR_Panda_Custom_V1_StartForward", 18, "start_ground", 1.0, 0.0, 0.25, 0.0),
    ("NR_Panda_Custom_V1_StartBackward", 20, "start_ground", -1.0, 0.0, 0.15, 0.0),
    ("NR_Panda_Custom_V1_StartLeft", 18, "start_strafe", 0.0, 1.0, 0.2, 0.0),
    ("NR_Panda_Custom_V1_StartRight", 18, "start_strafe", 0.0, -1.0, 0.2, 0.0),
    ("NR_Panda_Custom_V1_StopForward", 17, "stop_ground", 1.0, 0.0, 0.2, 0.0),
    ("NR_Panda_Custom_V1_StopBackward", 18, "stop_ground", -1.0, 0.0, 0.12, 0.0),
    ("NR_Panda_Custom_V1_StopLeft", 17, "stop_strafe", 0.0, 1.0, 0.16, 0.0),
    ("NR_Panda_Custom_V1_StopRight", 17, "stop_strafe", 0.0, -1.0, 0.16, 0.0),
    ("NR_Panda_Custom_V1_TurnLeft90", 20, "turn_90", 0.0, 1.0, 0.0, 0.0),
    ("NR_Panda_Custom_V1_TurnRight90", 20, "turn_90", 0.0, -1.0, 0.0, 0.0),
    ("NR_Panda_Custom_V1_TurnLeft180", 28, "turn_180", 0.0, 1.0, 0.0, 0.0),
    ("NR_Panda_Custom_V1_TurnRight180", 28, "turn_180", 0.0, -1.0, 0.0, 0.0),
    ("NR_Panda_Custom_V1_ArmedStartForward", 18, "armed_start_ground", 1.0, 0.0, 0.25, 1.0),
    ("NR_Panda_Custom_V1_ArmedStartBackward", 20, "armed_start_ground", -1.0, 0.0, 0.15, 1.0),
    ("NR_Panda_Custom_V1_ArmedStartLeft", 18, "armed_start_strafe", 0.0, 1.0, 0.2, 1.0),
    ("NR_Panda_Custom_V1_ArmedStartRight", 18, "armed_start_strafe", 0.0, -1.0, 0.2, 1.0),
    ("NR_Panda_Custom_V1_ArmedStopForward", 17, "armed_stop_ground", 1.0, 0.0, 0.2, 1.0),
    ("NR_Panda_Custom_V1_ArmedStopBackward", 18, "armed_stop_ground", -1.0, 0.0, 0.12, 1.0),
    ("NR_Panda_Custom_V1_ArmedStopLeft", 17, "armed_stop_strafe", 0.0, 1.0, 0.16, 1.0),
    ("NR_Panda_Custom_V1_ArmedStopRight", 17, "armed_stop_strafe", 0.0, -1.0, 0.16, 1.0),
    ("NR_Panda_Custom_V1_ArmedTurnLeft90", 20, "armed_turn_90", 0.0, 1.0, 0.0, 1.0),
    ("NR_Panda_Custom_V1_ArmedTurnRight90", 20, "armed_turn_90", 0.0, -1.0, 0.0, 1.0),
    ("NR_Panda_Custom_V1_ArmedTurnLeft180", 28, "armed_turn_180", 0.0, 1.0, 0.0, 1.0),
    ("NR_Panda_Custom_V1_ArmedTurnRight180", 28, "armed_turn_180", 0.0, -1.0, 0.0, 1.0),
)


def rounded_vector(value):
    return [round(component, 7) for component in value]


def rounded_quaternion_xyzw(value):
    return [round(value.x, 7), round(value.y, 7), round(value.z, 7), round(value.w, 7)]


def find_rig():
    armatures = [obj for obj in bpy.data.objects if obj.type == "ARMATURE"]
    if len(armatures) != 1:
        raise RuntimeError(f"Expected one armature, found {len(armatures)}")

    armature = armatures[0]
    missing = [name for name in ANIMATED_BONES if name not in armature.pose.bones]
    if missing:
        raise RuntimeError(f"Missing required bones: {', '.join(missing)}")
    return armature


def find_skinned_meshes(armature):
    meshes = []
    for obj in bpy.data.objects:
        if obj.type != "MESH":
            continue
        if obj.parent == armature or any(
            modifier.type == "ARMATURE" and modifier.object == armature
            for modifier in obj.modifiers
        ):
            meshes.append(obj)
    if not meshes:
        raise RuntimeError(f"No skinned meshes found for {armature.name}")
    return meshes


def normalize_skin_weights(armature, mesh_objects):
    deform_bone_names = {
        bone.name for bone in armature.data.bones if bone.use_deform
    }
    report = {
        "maximum_influences": MAX_SKIN_INFLUENCES,
        "weight_epsilon": SKIN_WEIGHT_EPSILON,
        "normalization_tolerance": SKIN_NORMALIZATION_TOLERANCE,
        "vertices": 0,
        "normalized_vertices": 0,
        "trimmed_vertices": 0,
        "removed_influences": 0,
        "unweighted_vertices": 0,
        "max_before_influences": 0,
        "max_before_normalization_error": 0.0,
        "max_dropped_weight": 0.0,
        "total_dropped_weight": 0.0,
        "meshes": {},
    }

    for mesh_object in mesh_objects:
        group_by_index = {
            group.index: group for group in mesh_object.vertex_groups
        }
        mesh_report = {
            "vertices": len(mesh_object.data.vertices),
            "normalized_vertices": 0,
            "trimmed_vertices": 0,
            "removed_influences": 0,
            "unweighted_vertices": 0,
        }
        report["vertices"] += len(mesh_object.data.vertices)

        for vertex in mesh_object.data.vertices:
            assignments = []
            for assignment in vertex.groups:
                group = group_by_index.get(assignment.group)
                if group is None or group.name not in deform_bone_names:
                    continue
                assignments.append((group, assignment.weight))

            active_assignments = [
                item for item in assignments if item[1] > SKIN_WEIGHT_EPSILON
            ]
            if not active_assignments:
                mesh_report["unweighted_vertices"] += 1
                report["unweighted_vertices"] += 1
                continue

            active_assignments.sort(key=lambda item: (-item[1], item[0].name))
            original_sum = sum(weight for _, weight in active_assignments)
            original_count = len(active_assignments)
            kept_assignments = active_assignments[:MAX_SKIN_INFLUENCES]
            kept_indices = {group.index for group, _ in kept_assignments}
            kept_sum = sum(weight for _, weight in kept_assignments)
            dropped_weight = max(0.0, original_sum - kept_sum)

            report["max_before_influences"] = max(
                report["max_before_influences"], original_count
            )
            report["max_before_normalization_error"] = max(
                report["max_before_normalization_error"],
                abs(original_sum - 1.0),
            )
            report["max_dropped_weight"] = max(
                report["max_dropped_weight"], dropped_weight
            )
            report["total_dropped_weight"] += dropped_weight

            if original_count > MAX_SKIN_INFLUENCES:
                mesh_report["trimmed_vertices"] += 1
                report["trimmed_vertices"] += 1
            removed_count = sum(
                1
                for group, weight in assignments
                if group.index not in kept_indices
                or weight <= SKIN_WEIGHT_EPSILON
            )
            mesh_report["removed_influences"] += removed_count
            report["removed_influences"] += removed_count

            needs_normalization = (
                abs(original_sum - 1.0) > SKIN_NORMALIZATION_TOLERANCE
                or original_count > MAX_SKIN_INFLUENCES
                or removed_count > 0
            )
            if not needs_normalization:
                continue
            if kept_sum <= SKIN_WEIGHT_EPSILON:
                raise RuntimeError(
                    f"Vertex {vertex.index} on {mesh_object.name} has no usable skin weight"
                )

            for group, weight in assignments:
                if group.index not in kept_indices or weight <= SKIN_WEIGHT_EPSILON:
                    group.remove([vertex.index])
            for group, weight in kept_assignments:
                group.add([vertex.index], weight / kept_sum, "REPLACE")

            mesh_report["normalized_vertices"] += 1
            report["normalized_vertices"] += 1

        report["meshes"][mesh_object.name] = mesh_report

    for mesh_object in mesh_objects:
        group_by_index = {
            group.index: group for group in mesh_object.vertex_groups
        }
        for vertex in mesh_object.data.vertices:
            weights = [
                assignment.weight
                for assignment in vertex.groups
                if assignment.weight > SKIN_WEIGHT_EPSILON
                and group_by_index[assignment.group].name in deform_bone_names
            ]
            if not weights:
                raise RuntimeError(
                    f"Vertex {vertex.index} on {mesh_object.name} became unweighted"
                )
            if len(weights) > MAX_SKIN_INFLUENCES:
                raise RuntimeError(
                    f"Vertex {vertex.index} on {mesh_object.name} still has "
                    f"{len(weights)} skin influences"
                )
            if abs(sum(weights) - 1.0) > SKIN_NORMALIZATION_TOLERANCE:
                raise RuntimeError(
                    f"Vertex {vertex.index} on {mesh_object.name} is not normalized"
                )

    for key in (
        "max_before_normalization_error",
        "max_dropped_weight",
        "total_dropped_weight",
    ):
        report[key] = round(report[key], 8)
    return report


def mesh_world_min_z(mesh_objects):
    bpy.context.view_layer.update()
    depsgraph = bpy.context.evaluated_depsgraph_get()
    minimum_z = math.inf
    for mesh_object in mesh_objects:
        evaluated_object = mesh_object.evaluated_get(depsgraph)
        evaluated_mesh = evaluated_object.to_mesh()
        try:
            if evaluated_mesh.vertices:
                minimum_z = min(
                    minimum_z,
                    min(
                        (evaluated_object.matrix_world @ vertex.co).z
                        for vertex in evaluated_mesh.vertices
                    ),
                )
        finally:
            evaluated_object.to_mesh_clear()
    if not math.isfinite(minimum_z):
        raise RuntimeError("Could not resolve the Panda mesh floor contact")
    return minimum_z


def lock_pose_to_floor(armature, mesh_objects, floor_z):
    total_correction = 0.0
    for _ in range(2):
        correction = floor_z - mesh_world_min_z(mesh_objects)
        if abs(correction) <= 0.00005:
            break
        if abs(correction) > 0.14:
            raise RuntimeError(
                f"Unsafe crouch floor correction requested: {correction:.5f}"
            )
        translate_pose_bone(armature, "Hip", (0.0, 0.0, correction))
        total_correction += correction
    return total_correction


def prevent_floor_penetration(
    armature,
    mesh_objects,
    floor_z,
    maximum_correction=0.14,
):
    penetration = floor_z - mesh_world_min_z(mesh_objects)
    if penetration <= 0.00005:
        return 0.0
    if penetration > maximum_correction:
        raise RuntimeError(
            f"Unsafe grounded floor correction requested: {penetration:.5f}"
        )
    translate_pose_bone(armature, "Hip", (0.0, 0.0, penetration))
    return penetration


def reset_pose(armature):
    for pose_bone in armature.pose.bones:
        pose_bone.rotation_mode = "QUATERNION"
        pose_bone.matrix_basis = Matrix.Identity(4)
    bpy.context.view_layer.update()


def rotate_pose_bone(armature, bone_name, axis, degrees):
    if abs(degrees) < 0.00001:
        return
    pose_bone = armature.pose.bones[bone_name]
    pivot = pose_bone.head.copy()
    rotation = Matrix.Rotation(math.radians(degrees), 4, Vector(axis).normalized())
    pose_bone.matrix = (
        Matrix.Translation(pivot)
        @ rotation
        @ Matrix.Translation(-pivot)
        @ pose_bone.matrix
    )
    bpy.context.view_layer.update()


def translate_pose_bone(armature, bone_name, offset):
    pose_bone = armature.pose.bones[bone_name]
    matrix = pose_bone.matrix.copy()
    matrix.translation += Vector(offset)
    pose_bone.matrix = matrix
    bpy.context.view_layer.update()


def align_pose_bone(armature, bone_name, desired_direction):
    pose_bone = armature.pose.bones[bone_name]
    current_direction = pose_bone.tail - pose_bone.head
    desired = Vector(desired_direction).normalized()
    if current_direction.length < 0.000001:
        raise RuntimeError(f"Bone {bone_name} has zero pose length")
    rotation = current_direction.normalized().rotation_difference(desired)
    pivot = pose_bone.head.copy()
    pose_bone.matrix = (
        Matrix.Translation(pivot)
        @ rotation.to_matrix().to_4x4()
        @ Matrix.Translation(-pivot)
        @ pose_bone.matrix
    )
    bpy.context.view_layer.update()


def capture_basis(armature):
    result = {}
    for pose_bone in armature.pose.bones:
        pose_bone.rotation_mode = "QUATERNION"
        result[pose_bone.name] = {
            "location": pose_bone.location.copy(),
            "rotation": pose_bone.rotation_quaternion.copy(),
            "scale": pose_bone.scale.copy(),
        }
    return result


def apply_basis(armature, basis):
    for name, transform in basis.items():
        pose_bone = armature.pose.bones[name]
        pose_bone.rotation_mode = "QUATERNION"
        pose_bone.location = transform["location"]
        pose_bone.rotation_quaternion = transform["rotation"]
        pose_bone.scale = transform["scale"]
    bpy.context.view_layer.update()


def build_neutral_pose(armature):
    reset_pose(armature)

    # The T-pose arms are lowered into a relaxed stance that remains outside
    # the Panda's broad torso. +X is forward, +Y is anatomical left, +Z is up.
    align_pose_bone(armature, "L_Upperarm", (0.07, 0.39, -0.918))
    align_pose_bone(armature, "L_Forearm", (0.10, 0.18, -0.979))
    align_pose_bone(armature, "R_Upperarm", (0.07, -0.39, -0.918))
    align_pose_bone(armature, "R_Forearm", (0.10, -0.18, -0.979))

    rotate_pose_bone(armature, "L_Hand", (0.0, 1.0, 0.0), -4.0)
    rotate_pose_bone(armature, "R_Hand", (0.0, 1.0, 0.0), -4.0)
    return capture_basis(armature)


def apply_idle_motion(armature, phase):
    breath = math.sin(phase * 2.0)
    slow_sway = math.sin(phase)

    rotate_pose_bone(armature, "Waist", (0.0, 1.0, 0.0), breath * 0.72)
    rotate_pose_bone(armature, "Spine01", (0.0, 1.0, 0.0), breath * 1.2)
    rotate_pose_bone(armature, "Spine02", (0.0, 1.0, 0.0), breath * 1.45)
    rotate_pose_bone(armature, "Spine02", (1.0, 0.0, 0.0), slow_sway * 0.68)
    rotate_pose_bone(armature, "NeckTwist01", (0.0, 0.0, 1.0), slow_sway * -0.62)
    rotate_pose_bone(armature, "Head", (0.0, 0.0, 1.0), slow_sway * 1.25)
    rotate_pose_bone(armature, "Head", (0.0, 1.0, 0.0), breath * -0.62)
    rotate_pose_bone(armature, "L_Upperarm", (0.0, 1.0, 0.0), breath * 0.66)
    rotate_pose_bone(armature, "R_Upperarm", (0.0, 1.0, 0.0), breath * -0.66)
    rotate_pose_bone(armature, "L_Forearm", (0.0, 1.0, 0.0), breath * 0.48)
    rotate_pose_bone(armature, "R_Forearm", (0.0, 1.0, 0.0), breath * -0.48)


def apply_belly_secondary(
    armature,
    phase,
    motion_amount,
    run_amount,
    crouch_amount=0.0,
    airborne_amount=0.0,
    impact_amount=0.0,
    rebound_amount=0.0,
):
    delayed_phase = phase - BELLY_RESPONSE_PHASE_LAG
    breath = math.sin(phase * 2.0 - BELLY_RESPONSE_PHASE_LAG * 0.35)
    step = math.sin(delayed_phase * 2.0 - 0.28)
    sway = math.sin(delayed_phase)
    support = 0.5 + 0.5 * math.cos(delayed_phase * 2.0)
    crouch_damping = 1.0 - 0.34 * crouch_amount

    vertical = (
        breath * 0.0024 * (1.0 - 0.55 * motion_amount)
        + step * (0.0058 + 0.0048 * run_amount) * motion_amount
        + support * (0.0012 + 0.0008 * run_amount) * motion_amount
        - airborne_amount * 0.0060
        - impact_amount * 0.0100
        + rebound_amount * 0.0065
    ) * crouch_damping
    fore_aft = (
        breath * 0.0055 * (1.0 - 0.48 * motion_amount)
        - step * (0.0052 + 0.0038 * run_amount) * motion_amount
        + crouch_amount * 0.0065
        + airborne_amount * 0.0035
        + impact_amount * 0.0075
        - rebound_amount * 0.0040
    ) * crouch_damping
    lateral = sway * (0.0036 + 0.0022 * run_amount) * motion_amount * crouch_damping

    translate_pose_bone(
        armature,
        "Belly_Lower",
        (fore_aft * 0.78, lateral * 0.58, vertical - crouch_amount * 0.0024),
    )
    translate_pose_bone(
        armature,
        "Belly_C",
        (fore_aft, lateral * 0.34, vertical * 0.82),
    )
    translate_pose_bone(
        armature,
        "Belly_L",
        (fore_aft * 0.82, lateral * 0.72, vertical * 0.64 + sway * 0.0008 * motion_amount),
    )
    translate_pose_bone(
        armature,
        "Belly_R",
        (fore_aft * 0.82, lateral * 0.72, vertical * 0.64 - sway * 0.0008 * motion_amount),
    )
    translate_pose_bone(
        armature,
        "Chest_C",
        (-fore_aft * 0.16, -lateral * 0.18, -vertical * 0.12),
    )

    rotate_pose_bone(
        armature,
        "Belly_Lower",
        (0.0, 1.0, 0.0),
        -step * (1.0 + 0.72 * run_amount) * motion_amount
        - impact_amount * 1.65
        + rebound_amount * 0.85,
    )
    rotate_pose_bone(armature, "Belly_C", (1.0, 0.0, 0.0), sway * 1.32 * motion_amount)
    rotate_pose_bone(armature, "Belly_C", (0.0, 1.0, 0.0), -step * 1.18 * motion_amount)
    rotate_pose_bone(armature, "Belly_L", (1.0, 0.0, 0.0), sway * 1.58 * motion_amount)
    rotate_pose_bone(armature, "Belly_R", (1.0, 0.0, 0.0), sway * 1.58 * motion_amount)
    rotate_pose_bone(armature, "Chest_C", (1.0, 0.0, 0.0), -sway * 0.46 * motion_amount)
    rotate_pose_bone(
        armature,
        "Chest_C",
        (0.0, 1.0, 0.0),
        impact_amount * 0.62 - rebound_amount * 0.42,
    )


def interpolate_profile(value, keyframes):
    value = max(0.0, min(1.0, value))
    for index in range(len(keyframes) - 1):
        start_time, start_value = keyframes[index]
        end_time, end_value = keyframes[index + 1]
        if value > end_time:
            continue
        duration = max(1e-6, end_time - start_time)
        blend = max(0.0, min(1.0, (value - start_time) / duration))
        blend = blend * blend * (3.0 - 2.0 * blend)
        return start_value + (end_value - start_value) * blend
    return keyframes[-1][1]


def evaluate_leg_gait(cycle, run_amount, reverse_motion=False):
    cycle = cycle % 1.0
    run_amount = max(0.0, min(1.0, run_amount))
    stance_end = 0.62 + (0.49 - 0.62) * run_amount
    swing_duration = 1.0 - stance_end

    if cycle <= stance_end:
        stance_progress = cycle / stance_end
        stride_driver = 1.0 - 2.0 * smoothstep(stance_progress)
        swing_progress = 0.0
        swing_lift = 0.0
    else:
        swing_progress = (cycle - stance_end) / swing_duration
        stride_driver = -1.0 + 2.0 * smoothstep(swing_progress)
        swing_lift = math.sin(math.pi * swing_progress) ** 0.86

    contact_knee = 7.0 + 3.0 * run_amount
    loading_knee = 13.0 + 6.0 * run_amount
    mid_stance_knee = 4.5 + 3.0 * run_amount
    toe_off_knee = 17.0 + 7.0 * run_amount
    swing_knee = 40.0 + 14.0 * run_amount
    pre_contact_knee = 12.0 + 4.0 * run_amount
    knee = interpolate_profile(
        cycle,
        (
            (0.0, contact_knee),
            (stance_end * 0.16, loading_knee),
            (stance_end * 0.52, mid_stance_knee),
            (stance_end * 0.82, 10.0 + 5.0 * run_amount),
            (stance_end, toe_off_knee),
            (stance_end + swing_duration * 0.38, swing_knee),
            (stance_end + swing_duration * 0.76, pre_contact_knee),
            (1.0, contact_knee),
        ),
    )

    ankle_trim = interpolate_profile(
        cycle,
        (
            (0.0, -4.0 - 1.5 * run_amount),
            (stance_end * 0.18, -0.5),
            (stance_end * 0.56, 1.0),
            (stance_end * 0.82, 4.0 + 2.0 * run_amount),
            (stance_end, 9.0 + 4.0 * run_amount),
            (stance_end + swing_duration * 0.30, -1.5 - 1.5 * run_amount),
            (stance_end + swing_duration * 0.72, -4.0 - 1.0 * run_amount),
            (1.0, -4.0 - 1.5 * run_amount),
        ),
    )
    toe_roll = interpolate_profile(
        cycle,
        (
            (0.0, 0.0),
            (stance_end * 0.62, 0.0),
            (stance_end * 0.84, 4.0 + 2.0 * run_amount),
            (stance_end, 13.0 + 6.0 * run_amount),
            (stance_end + swing_duration * 0.24, 3.0),
            (stance_end + swing_duration * 0.48, 0.0),
            (1.0, 0.0),
        ),
    )
    support = interpolate_profile(
        cycle,
        (
            (0.0, 0.72),
            (stance_end * 0.12, 1.0),
            (stance_end * 0.62, 0.88),
            (stance_end, 0.16),
            (stance_end + swing_duration * 0.28, 0.0),
            (stance_end + swing_duration * 0.78, 0.18),
            (1.0, 0.72),
        ),
    )

    if reverse_motion:
        knee *= 0.88
        ankle_trim *= -0.58
        toe_roll *= 0.36

    return {
        "stride": stride_driver,
        "knee": knee,
        "ankle_trim": ankle_trim,
        "toe_roll": toe_roll,
        "support": support,
        "swing_lift": swing_lift,
        "stance_end": stance_end,
        "swing_progress": swing_progress,
    }


def apply_ground_motion(
    armature,
    phase,
    travel_direction,
    run_amount,
    motion_scale=1.0,
    arm_scale=1.0,
):
    cycle = (phase / math.tau) % 1.0
    reverse_motion = travel_direction < 0.0
    left_gait = evaluate_leg_gait(cycle, run_amount, reverse_motion)
    right_gait = evaluate_leg_gait(cycle + 0.5, run_amount, reverse_motion)
    arm_phase_offset = ARM_SWING_PHASE_LAG / math.tau
    left_arm_gait = evaluate_leg_gait(
        cycle - arm_phase_offset,
        run_amount,
        reverse_motion,
    )
    right_arm_gait = evaluate_leg_gait(
        cycle + 0.5 - arm_phase_offset,
        run_amount,
        reverse_motion,
    )
    gait_twist = 0.5 * (left_gait["stride"] - right_gait["stride"])
    arm_driver = 0.5 * (left_arm_gait["stride"] - right_arm_gait["stride"])
    double_wave = math.sin(phase * 2.0)

    stride = (24.0 + 12.0 * run_amount) * motion_scale
    if reverse_motion:
        stride *= 0.78 - 0.06 * run_amount
    arm_swing = (23.0 + 15.0 * run_amount) * motion_scale * arm_scale
    foot_counter = 0.42 + 0.04 * run_amount
    hip_yaw = (3.0 + 1.7 * run_amount) * motion_scale
    torso_yaw = (2.4 + 1.8 * run_amount) * motion_scale
    forward_lean = (1.4 + 4.2 * run_amount) * motion_scale

    bob = (0.0038 + 0.0045 * run_amount) * (0.5 - 0.5 * math.cos(phase * 2.0))
    support_balance = left_gait["support"] - right_gait["support"]
    lateral_shift = (0.0040 + 0.0024 * run_amount) * support_balance
    translate_pose_bone(
        armature,
        "Hip",
        (-0.0015 * run_amount, lateral_shift, bob),
    )
    rotate_pose_bone(
        armature,
        "Hip",
        (0.0, 0.0, 1.0),
        travel_direction * gait_twist * hip_yaw,
    )
    rotate_pose_bone(
        armature,
        "Pelvis",
        (1.0, 0.0, 0.0),
        support_balance * (1.7 + run_amount),
    )

    left_thigh = -travel_direction * stride * left_gait["stride"]
    right_thigh = -travel_direction * stride * right_gait["stride"]
    left_knee = left_gait["knee"] * motion_scale
    right_knee = right_gait["knee"] * motion_scale
    rotate_pose_bone(armature, "L_Thigh", (0.0, 1.0, 0.0), left_thigh)
    rotate_pose_bone(armature, "R_Thigh", (0.0, 1.0, 0.0), right_thigh)
    rotate_pose_bone(armature, "L_Calf", (0.0, 1.0, 0.0), left_knee)
    rotate_pose_bone(armature, "R_Calf", (0.0, 1.0, 0.0), right_knee)
    rotate_pose_bone(
        armature,
        "L_Foot",
        (0.0, 1.0, 0.0),
        -(
            left_knee * foot_counter
            + travel_direction * left_gait["stride"] * 5.5 * motion_scale
        )
        + left_gait["ankle_trim"] * motion_scale,
    )
    rotate_pose_bone(
        armature,
        "R_Foot",
        (0.0, 1.0, 0.0),
        -(
            right_knee * foot_counter
            + travel_direction * right_gait["stride"] * 5.5 * motion_scale
        )
        + right_gait["ankle_trim"] * motion_scale,
    )
    rotate_pose_bone(
        armature,
        "L_ToeBase",
        (0.0, 1.0, 0.0),
        left_gait["toe_roll"] * motion_scale,
    )
    rotate_pose_bone(
        armature,
        "R_ToeBase",
        (0.0, 1.0, 0.0),
        right_gait["toe_roll"] * motion_scale,
    )

    left_arm = travel_direction * arm_swing * arm_driver
    right_arm = -travel_direction * arm_swing * arm_driver
    rotate_pose_bone(armature, "L_Clavicle", (0.0, 1.0, 0.0), left_arm * 0.12)
    rotate_pose_bone(armature, "R_Clavicle", (0.0, 1.0, 0.0), right_arm * 0.12)
    rotate_pose_bone(armature, "L_Upperarm", (0.0, 1.0, 0.0), left_arm)
    rotate_pose_bone(armature, "R_Upperarm", (0.0, 1.0, 0.0), right_arm)
    left_arm_forward = max(0.0, -left_arm / max(arm_swing, 1e-5))
    right_arm_forward = max(0.0, -right_arm / max(arm_swing, 1e-5))
    rotate_pose_bone(
        armature,
        "L_Forearm",
        (0.0, 1.0, 0.0),
        (7.0 + 12.0 * left_arm_forward + 6.0 * run_amount)
        * motion_scale
        * arm_scale,
    )
    rotate_pose_bone(
        armature,
        "R_Forearm",
        (0.0, 1.0, 0.0),
        (7.0 + 12.0 * right_arm_forward + 6.0 * run_amount)
        * motion_scale
        * arm_scale,
    )

    rotate_pose_bone(armature, "Waist", (0.0, 1.0, 0.0), -travel_direction * forward_lean)
    rotate_pose_bone(armature, "Spine01", (0.0, 0.0, 1.0), -travel_direction * gait_twist * torso_yaw * 0.45)
    rotate_pose_bone(armature, "Spine02", (0.0, 0.0, 1.0), -travel_direction * gait_twist * torso_yaw * 0.55)
    rotate_pose_bone(armature, "Spine02", (1.0, 0.0, 0.0), double_wave * (0.7 + 0.45 * run_amount))
    rotate_pose_bone(armature, "NeckTwist01", (0.0, 0.0, 1.0), travel_direction * gait_twist * 0.8)
    rotate_pose_bone(armature, "Head", (0.0, 0.0, 1.0), travel_direction * gait_twist * 0.7)
    rotate_pose_bone(armature, "Head", (0.0, 1.0, 0.0), -double_wave * 0.45)


def apply_strafe_motion(
    armature,
    phase,
    side_direction,
    run_amount,
    motion_scale=1.0,
    arm_scale=1.0,
):
    cycle = (phase / math.tau) % 1.0
    if side_direction < 0.0:
        left_cycle = cycle + 0.5
        right_cycle = cycle
    else:
        left_cycle = cycle
        right_cycle = cycle + 0.5
    left_gait = evaluate_leg_gait(left_cycle, run_amount)
    right_gait = evaluate_leg_gait(right_cycle, run_amount)
    gait_balance = 0.5 * (left_gait["stride"] - right_gait["stride"])
    support_balance = left_gait["support"] - right_gait["support"]
    double_wave = math.sin(phase * 2.0)
    side_stride = (9.5 + 4.5 * run_amount) * motion_scale
    arm_swing = (17.0 + 12.0 * run_amount) * motion_scale * arm_scale

    bob = (0.0035 + 0.0042 * run_amount) * motion_scale * (0.5 - 0.5 * math.cos(phase * 2.0))
    weight_shift = (0.0048 + 0.0025 * run_amount) * support_balance * motion_scale
    translate_pose_bone(armature, "Hip", (-0.001 * run_amount, weight_shift, bob))
    rotate_pose_bone(armature, "Hip", (1.0, 0.0, 0.0), -side_direction * gait_balance * (3.4 + run_amount))
    rotate_pose_bone(armature, "Pelvis", (0.0, 1.0, 0.0), double_wave * (1.1 + 0.8 * run_amount))

    left_side = side_direction * side_stride * left_gait["stride"]
    right_side = side_direction * side_stride * right_gait["stride"]
    left_knee = left_gait["knee"] * 0.78 * motion_scale
    right_knee = right_gait["knee"] * 0.78 * motion_scale
    rotate_pose_bone(armature, "L_Thigh", (1.0, 0.0, 0.0), left_side)
    rotate_pose_bone(armature, "R_Thigh", (1.0, 0.0, 0.0), right_side)
    rotate_pose_bone(armature, "L_Thigh", (0.0, 1.0, 0.0), -left_gait["swing_lift"] * (6.0 + 3.0 * run_amount))
    rotate_pose_bone(armature, "R_Thigh", (0.0, 1.0, 0.0), -right_gait["swing_lift"] * (6.0 + 3.0 * run_amount))
    rotate_pose_bone(armature, "L_Calf", (0.0, 1.0, 0.0), left_knee)
    rotate_pose_bone(armature, "R_Calf", (0.0, 1.0, 0.0), right_knee)
    rotate_pose_bone(armature, "L_Foot", (1.0, 0.0, 0.0), -left_side * 0.40)
    rotate_pose_bone(armature, "R_Foot", (1.0, 0.0, 0.0), -right_side * 0.40)
    rotate_pose_bone(
        armature,
        "L_Foot",
        (0.0, 1.0, 0.0),
        -left_knee * 0.40 + left_gait["ankle_trim"] * 0.55 * motion_scale,
    )
    rotate_pose_bone(
        armature,
        "R_Foot",
        (0.0, 1.0, 0.0),
        -right_knee * 0.40 + right_gait["ankle_trim"] * 0.55 * motion_scale,
    )
    rotate_pose_bone(armature, "L_ToeBase", (0.0, 1.0, 0.0), left_gait["toe_roll"] * 0.65 * motion_scale)
    rotate_pose_bone(armature, "R_ToeBase", (0.0, 1.0, 0.0), right_gait["toe_roll"] * 0.65 * motion_scale)

    left_arm = -side_direction * arm_swing * gait_balance
    right_arm = side_direction * arm_swing * gait_balance
    rotate_pose_bone(armature, "L_Clavicle", (0.0, 1.0, 0.0), left_arm * 0.13)
    rotate_pose_bone(armature, "R_Clavicle", (0.0, 1.0, 0.0), right_arm * 0.13)
    rotate_pose_bone(armature, "L_Upperarm", (0.0, 1.0, 0.0), left_arm)
    rotate_pose_bone(armature, "R_Upperarm", (0.0, 1.0, 0.0), right_arm)
    rotate_pose_bone(armature, "L_Forearm", (0.0, 1.0, 0.0), (8.0 + left_gait["swing_lift"] * 8.0) * arm_scale)
    rotate_pose_bone(armature, "R_Forearm", (0.0, 1.0, 0.0), (8.0 + right_gait["swing_lift"] * 8.0) * arm_scale)

    rotate_pose_bone(armature, "Waist", (1.0, 0.0, 0.0), side_direction * gait_balance * (2.2 + run_amount))
    rotate_pose_bone(armature, "Spine01", (1.0, 0.0, 0.0), side_direction * gait_balance * (1.8 + run_amount))
    rotate_pose_bone(armature, "Spine02", (0.0, 0.0, 1.0), -side_direction * double_wave * (1.0 + run_amount))
    rotate_pose_bone(armature, "Head", (1.0, 0.0, 0.0), -side_direction * gait_balance * 0.65)


def apply_crouch_pose(armature, phase, movement_amount, pose_amount=1.0):
    pose_amount = max(0.0, min(1.0, pose_amount))
    breath = math.sin(phase * 2.0)
    step_pulse = 0.5 - 0.5 * math.cos(phase * 2.0)
    thigh_angle = (-27.0 + 3.0 * movement_amount) * pose_amount
    calf_angle = (56.0 - 8.0 * movement_amount) * pose_amount
    foot_angle = (-29.0 + 9.0 * movement_amount) * pose_amount
    translate_pose_bone(
        armature,
        "Hip",
        (
            -0.004 * pose_amount,
            0.0,
            (-0.054 + step_pulse * 0.0024 * movement_amount) * pose_amount,
        ),
    )
    rotate_pose_bone(armature, "Pelvis", (0.0, 1.0, 0.0), 1.4 * pose_amount)
    rotate_pose_bone(armature, "L_Thigh", (0.0, 1.0, 0.0), thigh_angle)
    rotate_pose_bone(armature, "R_Thigh", (0.0, 1.0, 0.0), thigh_angle)
    rotate_pose_bone(armature, "L_Calf", (0.0, 1.0, 0.0), calf_angle)
    rotate_pose_bone(armature, "R_Calf", (0.0, 1.0, 0.0), calf_angle)
    rotate_pose_bone(armature, "L_Foot", (0.0, 1.0, 0.0), foot_angle)
    rotate_pose_bone(armature, "R_Foot", (0.0, 1.0, 0.0), foot_angle)
    rotate_pose_bone(armature, "L_ToeBase", (0.0, 1.0, 0.0), 1.2 * pose_amount)
    rotate_pose_bone(armature, "R_ToeBase", (0.0, 1.0, 0.0), 1.2 * pose_amount)
    rotate_pose_bone(
        armature,
        "Waist",
        (0.0, 1.0, 0.0),
        (13.5 + 1.5 * movement_amount) * pose_amount,
    )
    rotate_pose_bone(armature, "Spine01", (0.0, 1.0, 0.0), 5.8 * pose_amount)
    rotate_pose_bone(
        armature,
        "Spine02",
        (0.0, 1.0, 0.0),
        (2.8 - breath * 0.30) * pose_amount,
    )
    rotate_pose_bone(armature, "NeckTwist01", (0.0, 1.0, 0.0), -4.6 * pose_amount)
    rotate_pose_bone(
        armature,
        "Head",
        (0.0, 1.0, 0.0),
        (-6.8 + breath * 0.20) * pose_amount,
    )


def apply_weapon_upper_body(armature, phase, aim_amount, run_amount):
    step = math.sin(phase * 2.0)
    brace = 1.0 - 0.20 * run_amount
    left_upper = Vector((0.64 + 0.12 * aim_amount, 0.31 - 0.07 * aim_amount, -0.70 + 0.12 * aim_amount))
    right_upper = Vector((0.68 + 0.12 * aim_amount, -0.30 + 0.06 * aim_amount, -0.67 + 0.10 * aim_amount))
    left_forearm = Vector((0.80 + 0.10 * aim_amount, -0.18, -0.49 + 0.20 * aim_amount))
    right_forearm = Vector((0.84 + 0.09 * aim_amount, 0.11, -0.46 + 0.17 * aim_amount))
    align_pose_bone(armature, "L_Upperarm", left_upper)
    align_pose_bone(armature, "R_Upperarm", right_upper)
    align_pose_bone(armature, "L_Forearm", left_forearm)
    align_pose_bone(armature, "R_Forearm", right_forearm)
    rotate_pose_bone(armature, "L_Clavicle", (0.0, 0.0, 1.0), -3.0 * brace)
    rotate_pose_bone(armature, "R_Clavicle", (0.0, 0.0, 1.0), 3.0 * brace)
    rotate_pose_bone(armature, "Spine02", (0.0, 0.0, 1.0), -2.0 - 1.5 * aim_amount)
    rotate_pose_bone(armature, "Spine02", (0.0, 1.0, 0.0), -1.5 - 2.8 * aim_amount)
    rotate_pose_bone(armature, "L_Upperarm", (0.0, 1.0, 0.0), step * 0.7 * run_amount)
    rotate_pose_bone(armature, "R_Upperarm", (0.0, 1.0, 0.0), -step * 0.7 * run_amount)
    rotate_pose_bone(armature, "L_Hand", (1.0, 0.0, 0.0), -4.0 - 2.0 * aim_amount)
    rotate_pose_bone(armature, "R_Hand", (1.0, 0.0, 0.0), 3.0 + 1.5 * aim_amount)


def apply_jump_motion(armature, normalized):
    arc = math.sin(math.pi * normalized)
    compression = math.sin(math.pi * min(1.0, normalized / 0.42)) if normalized < 0.42 else 0.0
    tuck = math.sin(math.pi * min(1.0, max(0.0, (normalized - 0.18) / 0.82)))
    translate_pose_bone(armature, "Hip", (0.004 * arc, 0.0, -0.032 * compression + 0.025 * tuck))
    rotate_pose_bone(armature, "Pelvis", (0.0, 1.0, 0.0), -2.5 * compression + 1.5 * tuck)
    rotate_pose_bone(armature, "L_Thigh", (0.0, 1.0, 0.0), -13.0 * compression - 9.0 * tuck)
    rotate_pose_bone(armature, "R_Thigh", (0.0, 1.0, 0.0), -13.0 * compression - 5.0 * tuck)
    rotate_pose_bone(armature, "L_Calf", (0.0, 1.0, 0.0), 24.0 * compression + 20.0 * tuck)
    rotate_pose_bone(armature, "R_Calf", (0.0, 1.0, 0.0), 24.0 * compression + 14.0 * tuck)
    rotate_pose_bone(armature, "L_Foot", (0.0, 1.0, 0.0), -10.0 * compression - 8.0 * tuck)
    rotate_pose_bone(armature, "R_Foot", (0.0, 1.0, 0.0), -10.0 * compression - 5.0 * tuck)
    rotate_pose_bone(armature, "Waist", (0.0, 1.0, 0.0), -5.0 * arc)
    rotate_pose_bone(armature, "Spine01", (0.0, 1.0, 0.0), 3.0 * arc)
    rotate_pose_bone(armature, "Head", (0.0, 1.0, 0.0), 2.0 * compression - 1.5 * tuck)
    rotate_pose_bone(armature, "L_Upperarm", (0.0, 1.0, 0.0), -31.0 * arc)
    rotate_pose_bone(armature, "R_Upperarm", (0.0, 1.0, 0.0), -31.0 * arc)
    rotate_pose_bone(armature, "L_Forearm", (0.0, 1.0, 0.0), 14.0 * arc)
    rotate_pose_bone(armature, "R_Forearm", (0.0, 1.0, 0.0), 14.0 * arc)


def apply_fall_motion(armature, phase):
    drift = math.sin(phase)
    flutter = math.sin(phase * 2.0)
    translate_pose_bone(armature, "Hip", (0.004 * flutter, 0.002 * drift, 0.006 * flutter))
    rotate_pose_bone(armature, "L_Thigh", (0.0, 1.0, 0.0), -10.0 + drift * 7.5)
    rotate_pose_bone(armature, "R_Thigh", (0.0, 1.0, 0.0), -5.0 - drift * 7.5)
    rotate_pose_bone(armature, "L_Calf", (0.0, 1.0, 0.0), 24.0 - drift * 11.0)
    rotate_pose_bone(armature, "R_Calf", (0.0, 1.0, 0.0), 16.0 + drift * 11.0)
    rotate_pose_bone(armature, "L_Foot", (0.0, 1.0, 0.0), -12.0 + drift * 5.5)
    rotate_pose_bone(armature, "R_Foot", (0.0, 1.0, 0.0), -8.0 - drift * 5.5)
    rotate_pose_bone(armature, "L_ToeBase", (0.0, 1.0, 0.0), -flutter * 3.5)
    rotate_pose_bone(armature, "R_ToeBase", (0.0, 1.0, 0.0), flutter * 3.5)
    rotate_pose_bone(armature, "L_Upperarm", (1.0, 0.0, 0.0), 13.0)
    rotate_pose_bone(armature, "R_Upperarm", (1.0, 0.0, 0.0), -13.0)
    rotate_pose_bone(armature, "L_Upperarm", (0.0, 1.0, 0.0), -10.0 + flutter * 5.5)
    rotate_pose_bone(armature, "R_Upperarm", (0.0, 1.0, 0.0), -10.0 - flutter * 5.5)
    rotate_pose_bone(armature, "L_Forearm", (0.0, 1.0, 0.0), 12.0 - drift * 4.0)
    rotate_pose_bone(armature, "R_Forearm", (0.0, 1.0, 0.0), 12.0 + drift * 4.0)
    rotate_pose_bone(armature, "Waist", (0.0, 1.0, 0.0), 3.0 + flutter * 2.5)
    rotate_pose_bone(armature, "Spine02", (1.0, 0.0, 0.0), drift * 3.5)
    rotate_pose_bone(armature, "Head", (0.0, 1.0, 0.0), -2.0 - flutter * 2.5)


def apply_land_motion(armature, normalized):
    impact = math.sin(math.pi * normalized)
    settle = math.sin(math.pi * min(1.0, normalized * 1.35))
    translate_pose_bone(armature, "Hip", (0.004 * impact, 0.0, -0.068 * impact))
    rotate_pose_bone(armature, "L_Thigh", (0.0, 1.0, 0.0), -24.0 * impact)
    rotate_pose_bone(armature, "R_Thigh", (0.0, 1.0, 0.0), -24.0 * impact)
    rotate_pose_bone(armature, "L_Calf", (0.0, 1.0, 0.0), 43.0 * impact)
    rotate_pose_bone(armature, "R_Calf", (0.0, 1.0, 0.0), 43.0 * impact)
    rotate_pose_bone(armature, "L_Foot", (0.0, 1.0, 0.0), -18.0 * impact)
    rotate_pose_bone(armature, "R_Foot", (0.0, 1.0, 0.0), -18.0 * impact)
    rotate_pose_bone(armature, "L_ToeBase", (0.0, 1.0, 0.0), 3.0 * settle)
    rotate_pose_bone(armature, "R_ToeBase", (0.0, 1.0, 0.0), 3.0 * settle)
    rotate_pose_bone(armature, "Waist", (0.0, 1.0, 0.0), -9.5 * impact)
    rotate_pose_bone(armature, "Spine01", (0.0, 1.0, 0.0), 5.2 * settle)
    rotate_pose_bone(armature, "Spine02", (0.0, 1.0, 0.0), 2.2 * settle)
    rotate_pose_bone(armature, "L_Upperarm", (0.0, 1.0, 0.0), 19.0 * impact)
    rotate_pose_bone(armature, "R_Upperarm", (0.0, 1.0, 0.0), 19.0 * impact)
    rotate_pose_bone(armature, "Head", (0.0, 1.0, 0.0), 3.0 * impact)


def apply_roll_recovery_motion(armature, normalized, armed=False):
    anticipation = (
        math.sin(math.pi * smoothstep(min(1.0, normalized / 0.16)))
        if normalized < 0.16
        else 0.0
    )
    roll_progress = smoothstep((normalized - 0.10) / 0.72)
    recovery = smoothstep((normalized - 0.80) / 0.20)
    tuck = math.sin(math.pi * roll_progress) * (1.0 - recovery * 0.35)
    shoulder_bias = math.sin(math.pi * roll_progress)
    contact_pulse = math.sin(math.pi * min(1.0, normalized / 0.32))

    translate_pose_bone(
        armature,
        "Hip",
        (
            0.025 * tuck,
            -0.035 * shoulder_bias,
            -0.055 * anticipation + 0.075 * tuck,
        ),
    )
    rotate_pose_bone(armature, "Pelvis", (0.0, 1.0, 0.0), 8.0 * tuck)
    rotate_pose_bone(armature, "Waist", (0.0, 1.0, 0.0), 18.0 * tuck)
    rotate_pose_bone(armature, "Spine01", (0.0, 1.0, 0.0), 13.0 * tuck)
    rotate_pose_bone(armature, "Spine02", (0.0, 1.0, 0.0), 10.0 * tuck)
    rotate_pose_bone(armature, "Spine02", (1.0, 0.0, 0.0), -7.0 * shoulder_bias)
    rotate_pose_bone(armature, "NeckTwist01", (0.0, 1.0, 0.0), -12.0 * tuck)
    rotate_pose_bone(armature, "Head", (0.0, 1.0, 0.0), -22.0 * tuck)
    rotate_pose_bone(armature, "Head", (1.0, 0.0, 0.0), 5.0 * shoulder_bias)

    for side in ("L", "R"):
        rotate_pose_bone(
            armature,
            f"{side}_Thigh",
            (0.0, 1.0, 0.0),
            -54.0 * tuck - 13.0 * anticipation,
        )
        rotate_pose_bone(
            armature,
            f"{side}_Calf",
            (0.0, 1.0, 0.0),
            88.0 * tuck + 24.0 * anticipation,
        )
        rotate_pose_bone(
            armature,
            f"{side}_Foot",
            (0.0, 1.0, 0.0),
            -34.0 * tuck - 10.0 * anticipation,
        )
        rotate_pose_bone(
            armature,
            f"{side}_ToeBase",
            (0.0, 1.0, 0.0),
            8.0 * tuck,
        )

    if armed:
        apply_weapon_upper_body(armature, normalized * math.tau, 0.45, 0.0)
        rotate_pose_bone(armature, "L_Upperarm", (0.0, 1.0, 0.0), -18.0 * tuck)
        rotate_pose_bone(armature, "R_Upperarm", (0.0, 1.0, 0.0), -18.0 * tuck)
        rotate_pose_bone(armature, "L_Forearm", (0.0, 1.0, 0.0), 22.0 * tuck)
        rotate_pose_bone(armature, "R_Forearm", (0.0, 1.0, 0.0), 22.0 * tuck)
    else:
        rotate_pose_bone(armature, "L_Clavicle", (0.0, 0.0, 1.0), -7.0 * tuck)
        rotate_pose_bone(armature, "R_Clavicle", (0.0, 0.0, 1.0), 7.0 * tuck)
        rotate_pose_bone(
            armature,
            "L_Upperarm",
            (0.0, 1.0, 0.0),
            -68.0 * tuck + 12.0 * contact_pulse,
        )
        rotate_pose_bone(
            armature,
            "R_Upperarm",
            (0.0, 1.0, 0.0),
            -58.0 * tuck + 6.0 * contact_pulse,
        )
        rotate_pose_bone(
            armature,
            "L_Forearm",
            (0.0, 1.0, 0.0),
            82.0 * tuck + 18.0 * contact_pulse,
        )
        rotate_pose_bone(
            armature,
            "R_Forearm",
            (0.0, 1.0, 0.0),
            74.0 * tuck + 12.0 * contact_pulse,
        )

    # The root turns continuously while the gameplay motor owns world travel.
    rotate_pose_bone(armature, "Root", (1.0, 0.0, 0.0), -7.5 * shoulder_bias)
    rotate_pose_bone(armature, "Root", (0.0, 1.0, 0.0), 360.0 * roll_progress)


def smoothstep(value):
    value = max(0.0, min(1.0, value))
    return value * value * (3.0 - 2.0 * value)


def phase_pulse(normalized, start, end):
    if normalized <= start or normalized >= end:
        return 0.0
    phase = (normalized - start) / max(0.0001, end - start)
    return math.sin(math.pi * smoothstep(phase))


def apply_traversal_motion(armature, normalized, traversal_kind, armed=False):
    body_arc = math.sin(math.pi * normalized)
    anticipation = phase_pulse(normalized, 0.0, 0.30)
    recovery = smoothstep((normalized - 0.72) / 0.28)

    if traversal_kind == "step_over":
        lead_lift = phase_pulse(normalized, 0.04, 0.58)
        trail_lift = phase_pulse(normalized, 0.38, 0.94)
        support_shift = lead_lift - trail_lift
        translate_pose_bone(
            armature,
            "Hip",
            (0.012 * body_arc, -0.009 * support_shift, 0.026 * body_arc - 0.008 * anticipation),
        )
        rotate_pose_bone(armature, "Pelvis", (1.0, 0.0, 0.0), -3.5 * support_shift)
        rotate_pose_bone(armature, "Pelvis", (0.0, 1.0, 0.0), 3.0 * body_arc)
        rotate_pose_bone(armature, "L_Thigh", (0.0, 1.0, 0.0), -34.0 * lead_lift)
        rotate_pose_bone(armature, "L_Calf", (0.0, 1.0, 0.0), 61.0 * lead_lift)
        rotate_pose_bone(armature, "L_Foot", (0.0, 1.0, 0.0), -28.0 * lead_lift)
        rotate_pose_bone(armature, "L_ToeBase", (0.0, 1.0, 0.0), 7.0 * lead_lift)
        rotate_pose_bone(armature, "R_Thigh", (0.0, 1.0, 0.0), -30.0 * trail_lift)
        rotate_pose_bone(armature, "R_Calf", (0.0, 1.0, 0.0), 54.0 * trail_lift)
        rotate_pose_bone(armature, "R_Foot", (0.0, 1.0, 0.0), -25.0 * trail_lift)
        rotate_pose_bone(armature, "R_ToeBase", (0.0, 1.0, 0.0), 6.0 * trail_lift)
        torso_pitch = 6.5 * body_arc
        arm_drive = 18.0 * support_shift
    elif traversal_kind == "vault":
        lead_lift = phase_pulse(normalized, 0.0, 0.66)
        trail_lift = phase_pulse(normalized, 0.20, 0.90)
        tuck = phase_pulse(normalized, 0.12, 0.84)
        support_shift = lead_lift - trail_lift
        translate_pose_bone(
            armature,
            "Hip",
            (0.020 * body_arc, -0.014 * support_shift, 0.070 * body_arc - 0.012 * anticipation),
        )
        rotate_pose_bone(armature, "Pelvis", (1.0, 0.0, 0.0), -5.0 * support_shift)
        rotate_pose_bone(armature, "Pelvis", (0.0, 1.0, 0.0), 7.0 * tuck)
        rotate_pose_bone(armature, "L_Thigh", (0.0, 1.0, 0.0), -51.0 * lead_lift - 9.0 * tuck)
        rotate_pose_bone(armature, "L_Calf", (0.0, 1.0, 0.0), 83.0 * lead_lift + 12.0 * tuck)
        rotate_pose_bone(armature, "L_Foot", (0.0, 1.0, 0.0), -35.0 * lead_lift)
        rotate_pose_bone(armature, "R_Thigh", (0.0, 1.0, 0.0), -45.0 * trail_lift - 7.0 * tuck)
        rotate_pose_bone(armature, "R_Calf", (0.0, 1.0, 0.0), 76.0 * trail_lift + 10.0 * tuck)
        rotate_pose_bone(armature, "R_Foot", (0.0, 1.0, 0.0), -32.0 * trail_lift)
        rotate_pose_bone(armature, "L_ToeBase", (0.0, 1.0, 0.0), 8.0 * lead_lift)
        rotate_pose_bone(armature, "R_ToeBase", (0.0, 1.0, 0.0), 8.0 * trail_lift)
        torso_pitch = 15.0 * tuck
        arm_drive = 28.0 * support_shift
    elif traversal_kind == "mantle":
        reach = phase_pulse(normalized, 0.0, 0.55)
        press = phase_pulse(normalized, 0.22, 0.82)
        stand = smoothstep((normalized - 0.52) / 0.42)
        tuck = phase_pulse(normalized, 0.16, 0.78)
        support_shift = phase_pulse(normalized, 0.12, 0.70) - phase_pulse(normalized, 0.42, 0.96)
        translate_pose_bone(
            armature,
            "Hip",
            (0.024 * body_arc, -0.010 * support_shift, 0.082 * body_arc - 0.015 * anticipation),
        )
        rotate_pose_bone(armature, "Pelvis", (0.0, 1.0, 0.0), 10.0 * tuck - 5.0 * stand)
        rotate_pose_bone(armature, "L_Thigh", (0.0, 1.0, 0.0), -50.0 * tuck)
        rotate_pose_bone(armature, "R_Thigh", (0.0, 1.0, 0.0), -43.0 * tuck)
        rotate_pose_bone(armature, "L_Calf", (0.0, 1.0, 0.0), 84.0 * tuck)
        rotate_pose_bone(armature, "R_Calf", (0.0, 1.0, 0.0), 74.0 * tuck)
        rotate_pose_bone(armature, "L_Foot", (0.0, 1.0, 0.0), -34.0 * tuck)
        rotate_pose_bone(armature, "R_Foot", (0.0, 1.0, 0.0), -30.0 * tuck)
        rotate_pose_bone(armature, "L_ToeBase", (0.0, 1.0, 0.0), 8.0 * tuck)
        rotate_pose_bone(armature, "R_ToeBase", (0.0, 1.0, 0.0), 7.0 * tuck)
        torso_pitch = 24.0 * reach - 12.0 * stand
        arm_drive = 34.0 * reach - 20.0 * press
    else:
        raise RuntimeError(f"Unknown traversal kind: {traversal_kind}")

    rotate_pose_bone(armature, "Waist", (0.0, 1.0, 0.0), torso_pitch)
    rotate_pose_bone(armature, "Spine01", (0.0, 1.0, 0.0), torso_pitch * 0.48)
    rotate_pose_bone(armature, "Spine02", (0.0, 1.0, 0.0), torso_pitch * 0.24)
    rotate_pose_bone(armature, "NeckTwist01", (0.0, 1.0, 0.0), -torso_pitch * 0.28)
    rotate_pose_bone(armature, "Head", (0.0, 1.0, 0.0), -torso_pitch * 0.42)
    rotate_pose_bone(armature, "Spine02", (1.0, 0.0, 0.0), -3.0 * support_shift)

    if armed:
        apply_weapon_upper_body(armature, normalized * math.tau, 0.34, 0.0)
        brace = body_arc * (0.55 if traversal_kind == "step_over" else 1.0)
        rotate_pose_bone(armature, "L_Upperarm", (0.0, 1.0, 0.0), -10.0 * brace)
        rotate_pose_bone(armature, "R_Upperarm", (0.0, 1.0, 0.0), -10.0 * brace)
        rotate_pose_bone(armature, "L_Forearm", (0.0, 1.0, 0.0), 15.0 * brace)
        rotate_pose_bone(armature, "R_Forearm", (0.0, 1.0, 0.0), 15.0 * brace)
    else:
        rotate_pose_bone(armature, "L_Clavicle", (0.0, 0.0, 1.0), -4.0 * body_arc)
        rotate_pose_bone(armature, "R_Clavicle", (0.0, 0.0, 1.0), 4.0 * body_arc)
        rotate_pose_bone(armature, "L_Upperarm", (0.0, 1.0, 0.0), arm_drive)
        rotate_pose_bone(armature, "R_Upperarm", (0.0, 1.0, 0.0), -arm_drive * 0.82)
        rotate_pose_bone(armature, "L_Forearm", (0.0, 1.0, 0.0), 18.0 * body_arc + max(0.0, arm_drive) * 0.55)
        rotate_pose_bone(armature, "R_Forearm", (0.0, 1.0, 0.0), 15.0 * body_arc + max(0.0, -arm_drive) * 0.55)

    rotate_pose_bone(armature, "Head", (1.0, 0.0, 0.0), -1.5 * support_shift)
    rotate_pose_bone(armature, "Pelvis", (0.0, 0.0, 1.0), -2.5 * support_shift * (1.0 - recovery))


def apply_start_stop_motion(
    armature,
    normalized,
    forward_direction,
    side_direction,
    run_amount,
    starting,
):
    eased = smoothstep(normalized)
    movement_strength = eased if starting else 1.0 - eased
    reaction = math.sin(math.pi * normalized) * (1.0 if starting else -1.0)
    phase = (
        -math.pi * 0.5 + normalized * math.pi
        if starting
        else math.pi * 0.5 + normalized * math.pi
    )

    if abs(forward_direction) > 0.01:
        apply_ground_motion(
            armature,
            phase,
            forward_direction,
            run_amount,
            movement_strength,
            0.9,
        )
        rotate_pose_bone(
            armature,
            "Waist",
            (0.0, 1.0, 0.0),
            -forward_direction * reaction * (5.4 + 1.8 * run_amount),
        )
        rotate_pose_bone(
            armature,
            "Spine01",
            (0.0, 1.0, 0.0),
            forward_direction * reaction * 2.2,
        )
        translate_pose_bone(
            armature,
            "Hip",
            (-forward_direction * reaction * 0.008, 0.0, -abs(reaction) * 0.006),
        )
    else:
        apply_strafe_motion(
            armature,
            phase,
            side_direction,
            run_amount,
            movement_strength,
            0.9,
        )
        rotate_pose_bone(
            armature,
            "Waist",
            (1.0, 0.0, 0.0),
            side_direction * reaction * (6.2 + 1.6 * run_amount),
        )
        rotate_pose_bone(
            armature,
            "Spine01",
            (1.0, 0.0, 0.0),
            -side_direction * reaction * 2.5,
        )
        translate_pose_bone(
            armature,
            "Hip",
            (0.0, side_direction * reaction * 0.007, -abs(reaction) * 0.006),
        )

    rotate_pose_bone(armature, "Head", (0.0, 1.0, 0.0), reaction * 0.9)
    return movement_strength, reaction


def apply_turn_motion(armature, normalized, side_direction, turn_amount):
    pulse = math.sin(math.pi * normalized)
    step = math.sin(math.tau * normalized)
    strength = 0.72 + 0.28 * turn_amount
    hip_yaw = side_direction * pulse * (11.0 + 7.5 * turn_amount)
    torso_counter = -side_direction * pulse * (5.0 + 3.0 * turn_amount)

    translate_pose_bone(
        armature,
        "Hip",
        (-0.003 * pulse, side_direction * 0.007 * pulse, -0.006 * pulse),
    )
    rotate_pose_bone(armature, "Hip", (0.0, 0.0, 1.0), hip_yaw)
    rotate_pose_bone(armature, "Pelvis", (0.0, 0.0, 1.0), hip_yaw * 0.42)
    rotate_pose_bone(armature, "Waist", (0.0, 0.0, 1.0), torso_counter * 0.55)
    rotate_pose_bone(armature, "Spine01", (0.0, 0.0, 1.0), torso_counter * 0.45)
    rotate_pose_bone(armature, "Spine02", (0.0, 0.0, 1.0), torso_counter * 0.62)
    rotate_pose_bone(armature, "NeckTwist01", (0.0, 0.0, 1.0), -torso_counter * 0.4)
    rotate_pose_bone(armature, "Head", (0.0, 0.0, 1.0), -torso_counter * 0.72)

    left_lift = max(0.0, step * side_direction)
    right_lift = max(0.0, -step * side_direction)
    rotate_pose_bone(armature, "L_Thigh", (0.0, 1.0, 0.0), -left_lift * 13.0 * strength)
    rotate_pose_bone(armature, "R_Thigh", (0.0, 1.0, 0.0), -right_lift * 13.0 * strength)
    rotate_pose_bone(armature, "L_Calf", (0.0, 1.0, 0.0), left_lift * 25.0 * strength)
    rotate_pose_bone(armature, "R_Calf", (0.0, 1.0, 0.0), right_lift * 25.0 * strength)
    rotate_pose_bone(armature, "L_Foot", (0.0, 0.0, 1.0), side_direction * pulse * 8.0 * strength)
    rotate_pose_bone(armature, "R_Foot", (0.0, 0.0, 1.0), -side_direction * pulse * 8.0 * strength)
    rotate_pose_bone(armature, "L_Foot", (0.0, 1.0, 0.0), -left_lift * 10.0)
    rotate_pose_bone(armature, "R_Foot", (0.0, 1.0, 0.0), -right_lift * 10.0)

    arm_reaction = side_direction * pulse * (8.0 + 4.0 * turn_amount)
    rotate_pose_bone(armature, "L_Upperarm", (0.0, 1.0, 0.0), arm_reaction)
    rotate_pose_bone(armature, "R_Upperarm", (0.0, 1.0, 0.0), -arm_reaction)
    return pulse


def create_action(
    armature,
    mesh_objects,
    floor_z,
    neutral_basis,
    name,
    cycle_frames,
    motion_type,
    forward_direction,
    side_direction,
    run_amount,
    armed_amount,
):
    existing = bpy.data.actions.get(name)
    if existing is not None:
        bpy.data.actions.remove(existing)

    action = bpy.data.actions.new(name)
    action.use_fake_user = True
    action["nr_loop"] = not (
        motion_type.endswith(("jump", "land"))
        or motion_type.endswith("roll_recovery")
        or motion_type.endswith(("step_over", "vault", "mantle"))
        or "start_" in motion_type
        or "stop_" in motion_type
        or "turn_" in motion_type
        or motion_type.endswith(("_enter", "_exit"))
    )
    action["nr_in_place"] = True
    action["nr_sample_rate"] = FPS
    action["nr_cycle_frames"] = cycle_frames
    action["nr_character_height_m"] = PANDA_HEIGHT_METERS
    action["nr_lore_weight_kg"] = PANDA_LORE_WEIGHT_KG
    action["nr_gameplay_mass_kg"] = PANDA_GAMEPLAY_MASS_KG
    action["nr_body_width_m"] = PANDA_WIDTH_METERS
    action["nr_single_arm_mass_kg"] = PANDA_SINGLE_ARM_MASS_KG
    action["nr_single_leg_mass_kg"] = PANDA_SINGLE_LEG_MASS_KG
    action["nr_core_mass_kg"] = PANDA_CORE_MASS_KG
    action["nr_arm_phase_lag_radians"] = ARM_SWING_PHASE_LAG
    action["nr_belly_response_phase_lag_radians"] = BELLY_RESPONSE_PHASE_LAG
    action["nr_secondary_motion_bones"] = ",".join(SECONDARY_MOTION_BONES)
    armature.animation_data_create()
    armature.animation_data.action = action

    scene = bpy.context.scene
    scene.frame_start = 1
    scene.frame_end = cycle_frames + 1
    floor_corrections = []
    for sample in range(cycle_frames + 1):
        frame = sample + 1
        phase = math.tau * sample / cycle_frames
        scene.frame_set(frame)
        apply_basis(armature, neutral_basis)
        normalized = sample / cycle_frames
        secondary_motion_amount = 0.0
        secondary_run_amount = 0.0
        secondary_crouch_amount = 0.0
        secondary_airborne_amount = 0.0
        secondary_impact_amount = 0.0
        secondary_rebound_amount = 0.0
        if motion_type == "idle":
            apply_idle_motion(armature, phase)
        elif motion_type == "ground":
            apply_ground_motion(armature, phase, forward_direction, run_amount)
            secondary_motion_amount = 1.0
            secondary_run_amount = run_amount
        elif motion_type == "strafe":
            apply_strafe_motion(armature, phase, side_direction, run_amount)
            secondary_motion_amount = 1.0
            secondary_run_amount = run_amount
        elif motion_type == "crouch_idle":
            apply_crouch_pose(armature, phase, 0.0)
            secondary_crouch_amount = 1.0
        elif motion_type == "crouch_ground":
            apply_ground_motion(armature, phase, forward_direction, 0.0, 0.56, 0.58)
            apply_crouch_pose(armature, phase, 1.0)
            secondary_motion_amount = 0.56
            secondary_crouch_amount = 1.0
        elif motion_type == "crouch_strafe":
            apply_strafe_motion(armature, phase, side_direction, 0.0, 0.56, 0.58)
            apply_crouch_pose(armature, phase, 1.0)
            secondary_motion_amount = 0.56
            secondary_crouch_amount = 1.0
        elif motion_type == "crouch_armed_idle":
            apply_crouch_pose(armature, phase, 0.0)
            apply_weapon_upper_body(armature, phase, 0.2, 0.0)
            secondary_crouch_amount = 1.0
        elif motion_type == "crouch_armed_ground":
            apply_ground_motion(armature, phase, forward_direction, 0.0, 0.56, 0.15)
            apply_crouch_pose(armature, phase, 1.0)
            apply_weapon_upper_body(armature, phase, 0.2, 0.0)
            secondary_motion_amount = 0.56
            secondary_crouch_amount = 1.0
        elif motion_type == "crouch_armed_strafe":
            apply_strafe_motion(armature, phase, side_direction, 0.0, 0.56, 0.15)
            apply_crouch_pose(armature, phase, 1.0)
            apply_weapon_upper_body(armature, phase, 0.2, 0.0)
            secondary_motion_amount = 0.56
            secondary_crouch_amount = 1.0
        elif motion_type == "crouch_aim_idle":
            apply_crouch_pose(armature, phase, 0.0)
            apply_weapon_upper_body(armature, phase, 1.0, 0.0)
            secondary_crouch_amount = 1.0
        elif motion_type == "crouch_aim_ground":
            apply_ground_motion(armature, phase, forward_direction, 0.0, 0.56, 0.0)
            apply_crouch_pose(armature, phase, 1.0)
            apply_weapon_upper_body(armature, phase, 1.0, 0.0)
            secondary_motion_amount = 0.56
            secondary_crouch_amount = 1.0
        elif motion_type == "crouch_aim_strafe":
            apply_strafe_motion(armature, phase, side_direction, 0.0, 0.56, 0.0)
            apply_crouch_pose(armature, phase, 1.0)
            apply_weapon_upper_body(armature, phase, 1.0, 0.0)
            secondary_motion_amount = 0.56
            secondary_crouch_amount = 1.0
        elif motion_type in (
            "crouch_enter",
            "crouch_exit",
            "crouch_armed_enter",
            "crouch_armed_exit",
            "crouch_aim_enter",
            "crouch_aim_exit",
        ):
            entering = motion_type.endswith("_enter")
            transition_amount = smoothstep(normalized)
            crouch_amount = transition_amount if entering else 1.0 - transition_amount
            transition_pulse = math.sin(math.pi * normalized)
            apply_crouch_pose(armature, phase, 0.0, crouch_amount)
            translate_pose_bone(
                armature,
                "Hip",
                (-0.0025 * transition_pulse, 0.0, -0.0045 * transition_pulse),
            )
            rotate_pose_bone(
                armature,
                "Pelvis",
                (0.0, 1.0, 0.0),
                1.2 * transition_pulse,
            )
            if "_aim_" in motion_type:
                apply_weapon_upper_body(armature, phase, 1.0, 0.0)
            elif "_armed_" in motion_type:
                apply_weapon_upper_body(armature, phase, 0.2, 0.0)
            secondary_motion_amount = 0.12
            secondary_crouch_amount = crouch_amount
            secondary_impact_amount = transition_pulse * 0.08
            secondary_rebound_amount = (
                math.sin(math.tau * normalized)
                * math.exp(-2.8 * normalized)
                * 0.12
            )
        elif motion_type == "armed_idle":
            apply_idle_motion(armature, phase)
            apply_weapon_upper_body(armature, phase, 0.0, 0.0)
        elif motion_type == "armed_ground":
            apply_ground_motion(armature, phase, forward_direction, run_amount, 1.0, 0.18)
            apply_weapon_upper_body(armature, phase, 0.0, run_amount)
            secondary_motion_amount = 1.0
            secondary_run_amount = run_amount
        elif motion_type == "armed_strafe":
            apply_strafe_motion(armature, phase, side_direction, run_amount, 1.0, 0.18)
            apply_weapon_upper_body(armature, phase, 0.0, run_amount)
            secondary_motion_amount = 1.0
            secondary_run_amount = run_amount
        elif motion_type == "aim_idle":
            apply_idle_motion(armature, phase)
            apply_weapon_upper_body(armature, phase, 1.0, 0.0)
        elif motion_type == "aim_ground":
            apply_ground_motion(armature, phase, forward_direction, 0.0, 0.72, 0.0)
            apply_weapon_upper_body(armature, phase, 1.0, 0.0)
            secondary_motion_amount = 0.72
        elif motion_type == "aim_strafe":
            apply_strafe_motion(armature, phase, side_direction, 0.0, 0.72, 0.0)
            apply_weapon_upper_body(armature, phase, 1.0, 0.0)
            secondary_motion_amount = 0.72
        elif motion_type == "jump":
            apply_jump_motion(armature, normalized)
            secondary_motion_amount = 0.25
            secondary_airborne_amount = math.sin(math.pi * normalized)
        elif motion_type == "fall":
            apply_fall_motion(armature, phase)
            secondary_motion_amount = 0.18
            secondary_airborne_amount = 0.64
        elif motion_type == "land":
            apply_land_motion(armature, normalized)
            secondary_motion_amount = 0.15
            secondary_impact_amount = math.sin(math.pi * normalized)
            secondary_rebound_amount = (
                math.sin(math.tau * normalized)
                * math.exp(-2.4 * normalized)
            )
        elif motion_type == "armed_jump":
            apply_jump_motion(armature, normalized)
            apply_weapon_upper_body(armature, phase, 0.58, 0.0)
            secondary_motion_amount = 0.25
            secondary_airborne_amount = math.sin(math.pi * normalized)
        elif motion_type == "armed_fall":
            apply_fall_motion(armature, phase)
            apply_weapon_upper_body(armature, phase, 0.62, 0.0)
            secondary_motion_amount = 0.18
            secondary_airborne_amount = 0.64
        elif motion_type == "armed_land":
            apply_land_motion(armature, normalized)
            apply_weapon_upper_body(armature, phase, 0.42, 0.0)
            secondary_motion_amount = 0.15
            secondary_impact_amount = math.sin(math.pi * normalized)
            secondary_rebound_amount = (
                math.sin(math.tau * normalized)
                * math.exp(-2.4 * normalized)
            )
        elif motion_type == "roll_recovery":
            apply_roll_recovery_motion(armature, normalized, False)
            secondary_motion_amount = 0.42
            secondary_impact_amount = math.sin(math.pi * normalized)
            secondary_rebound_amount = math.sin(math.tau * normalized) * 0.18
        elif motion_type == "armed_roll_recovery":
            apply_roll_recovery_motion(armature, normalized, True)
            secondary_motion_amount = 0.36
            secondary_impact_amount = math.sin(math.pi * normalized)
            secondary_rebound_amount = math.sin(math.tau * normalized) * 0.14
        elif motion_type in ("step_over", "vault", "mantle"):
            apply_traversal_motion(armature, normalized, motion_type, False)
            secondary_motion_amount = 0.46 if motion_type == "step_over" else 0.7
            secondary_airborne_amount = (
                0.24 if motion_type == "step_over" else math.sin(math.pi * normalized)
            )
            secondary_impact_amount = phase_pulse(normalized, 0.68, 1.0) * 0.35
            secondary_rebound_amount = math.sin(math.tau * normalized) * 0.10
        elif motion_type in ("armed_step_over", "armed_vault", "armed_mantle"):
            traversal_kind = motion_type.removeprefix("armed_")
            apply_traversal_motion(armature, normalized, traversal_kind, True)
            secondary_motion_amount = 0.42 if traversal_kind == "step_over" else 0.64
            secondary_airborne_amount = (
                0.20 if traversal_kind == "step_over" else math.sin(math.pi * normalized)
            )
            secondary_impact_amount = phase_pulse(normalized, 0.68, 1.0) * 0.30
            secondary_rebound_amount = math.sin(math.tau * normalized) * 0.08
        elif motion_type in ("start_ground", "stop_ground"):
            secondary_motion_amount, reaction = apply_start_stop_motion(
                armature,
                normalized,
                forward_direction,
                side_direction,
                run_amount,
                motion_type.startswith("start_"),
            )
            secondary_run_amount = run_amount
            secondary_impact_amount = abs(reaction) * 0.18
        elif motion_type in ("start_strafe", "stop_strafe"):
            secondary_motion_amount, reaction = apply_start_stop_motion(
                armature,
                normalized,
                forward_direction,
                side_direction,
                run_amount,
                motion_type.startswith("start_"),
            )
            secondary_run_amount = run_amount
            secondary_impact_amount = abs(reaction) * 0.18
        elif motion_type in (
            "armed_start_ground",
            "armed_stop_ground",
            "armed_start_strafe",
            "armed_stop_strafe",
        ):
            base_motion_type = motion_type.removeprefix("armed_")
            secondary_motion_amount, reaction = apply_start_stop_motion(
                armature,
                normalized,
                forward_direction,
                side_direction,
                run_amount,
                base_motion_type.startswith("start_"),
            )
            apply_weapon_upper_body(armature, phase, 0.18, run_amount)
            secondary_run_amount = run_amount
            secondary_impact_amount = abs(reaction) * 0.14
        elif motion_type in ("turn_90", "turn_180"):
            turn_amount = 0.0 if motion_type == "turn_90" else 1.0
            pivot_pulse = apply_turn_motion(armature, normalized, side_direction, turn_amount)
            secondary_motion_amount = 0.42 + 0.18 * turn_amount
            secondary_impact_amount = pivot_pulse * 0.12
        elif motion_type in ("armed_turn_90", "armed_turn_180"):
            turn_amount = 0.0 if motion_type == "armed_turn_90" else 1.0
            pivot_pulse = apply_turn_motion(armature, normalized, side_direction, turn_amount)
            apply_weapon_upper_body(armature, phase, 0.22, 0.0)
            secondary_motion_amount = 0.38 + 0.16 * turn_amount
            secondary_impact_amount = pivot_pulse * 0.10
        else:
            raise RuntimeError(f"Unknown motion type: {motion_type}")

        apply_belly_secondary(
            armature,
            phase,
            secondary_motion_amount,
            secondary_run_amount,
            secondary_crouch_amount,
            secondary_airborne_amount,
            secondary_impact_amount,
            secondary_rebound_amount,
        )
        if motion_type.startswith("crouch_"):
            floor_corrections.append(
                lock_pose_to_floor(armature, mesh_objects, floor_z)
            )
        elif motion_type.endswith("roll_recovery"):
            floor_corrections.append(
                prevent_floor_penetration(
                    armature,
                    mesh_objects,
                    floor_z,
                    maximum_correction=PANDA_HEIGHT_METERS * 1.15,
                )
            )
        elif motion_type.endswith(("step_over", "vault", "mantle")):
            floor_corrections.append(
                prevent_floor_penetration(
                    armature,
                    mesh_objects,
                    floor_z,
                    maximum_correction=PANDA_HEIGHT_METERS * 0.28,
                )
            )
        elif motion_type.endswith(("ground", "strafe", "land", "jump", "turn_90", "turn_180")):
            floor_corrections.append(
                prevent_floor_penetration(armature, mesh_objects, floor_z)
            )

        for bone_name in ANIMATED_BONES:
            pose_bone = armature.pose.bones[bone_name]
            pose_bone.keyframe_insert(data_path="rotation_quaternion", frame=frame, group=bone_name)
            if bone_name in TRANSLATED_BONES:
                pose_bone.keyframe_insert(data_path="location", frame=frame, group=bone_name)

    action.frame_start = 1
    action.frame_end = cycle_frames + 1
    action["nr_floor_contact_locked"] = motion_type.startswith("crouch_")
    action["nr_floor_penetration_prevented"] = bool(floor_corrections)
    action["nr_floor_contact_correction_min"] = min(floor_corrections, default=0.0)
    action["nr_floor_contact_correction_max"] = max(floor_corrections, default=0.0)
    action["nr_secondary_motion_authored"] = True
    action["nr_biomechanical_gait_profiles"] = True
    action["nr_walk_stance_fraction"] = 0.62
    action["nr_run_stance_fraction"] = 0.49
    action["nr_crouch_uses_athletic_stance"] = motion_type.startswith("crouch_")
    action["nr_authored_crouch_transition"] = motion_type.endswith(("_enter", "_exit"))
    action["nr_landing_uses_damped_rebound"] = motion_type.endswith("land")
    action["nr_authored_roll_recovery"] = motion_type.endswith("roll_recovery")
    action["nr_authored_traversal"] = motion_type.endswith(("step_over", "vault", "mantle"))
    return action


def sample_action_metrics(armature, action, neutral_basis, cycle_frames):
    armature.animation_data.action = action
    scene = bpy.context.scene
    root_positions = []
    left_foot_y = []
    right_foot_y = []
    left_foot_positions = []
    right_foot_positions = []
    left_toe_positions = []
    right_toe_positions = []
    left_knee_positions = []
    right_knee_positions = []
    hand_clearance = []
    head_rotations = []
    neutral_head = neutral_basis["Head"]["rotation"]
    bone_rotations = {name: [] for name in ANIMATED_BONES}
    bone_locations = {name: [] for name in TRANSLATED_BONES}

    for frame in range(1, cycle_frames + 2):
        scene.frame_set(frame)
        bpy.context.view_layer.update()
        root_positions.append(armature.pose.bones["Root"].head.copy())
        left_foot = armature.pose.bones["L_Foot"].head.copy()
        right_foot = armature.pose.bones["R_Foot"].head.copy()
        left_foot_y.append(left_foot.y)
        right_foot_y.append(right_foot.y)
        left_foot_positions.append(left_foot)
        right_foot_positions.append(right_foot)
        left_toe_positions.append(armature.pose.bones["L_ToeBase"].head.copy())
        right_toe_positions.append(armature.pose.bones["R_ToeBase"].head.copy())
        left_knee_positions.append(armature.pose.bones["L_Calf"].head.copy())
        right_knee_positions.append(armature.pose.bones["R_Calf"].head.copy())
        hand_clearance.append(min(
            abs(armature.pose.bones["L_Hand"].head.y),
            abs(armature.pose.bones["R_Hand"].head.y),
        ))
        head_rotations.append(math.degrees(
            neutral_head.rotation_difference(armature.pose.bones["Head"].rotation_quaternion).angle
        ))
        for bone_name in ANIMATED_BONES:
            bone_rotations[bone_name].append(armature.pose.bones[bone_name].rotation_quaternion.copy())
        for bone_name in TRANSLATED_BONES:
            bone_locations[bone_name].append(armature.pose.bones[bone_name].location.copy())

    root_origin = root_positions[0]
    root_travel = max((position - root_origin).length for position in root_positions)
    minimum_foot_separation = min(
        left - right for left, right in zip(left_foot_y, right_foot_y)
    )
    minimum_knee_separation = min(
        left.y - right.y
        for left, right in zip(left_knee_positions, right_knee_positions)
    )
    maximum_knee_ankle_lateral_offset = max(
        max(
            abs(knee.y - foot.y)
            for knee, foot in zip(left_knee_positions, left_foot_positions)
        ),
        max(
            abs(knee.y - foot.y)
            for knee, foot in zip(right_knee_positions, right_foot_positions)
        ),
    )
    angular_ranges = {}
    maximum_angular_delta_from_neutral = {}
    for bone_name, rotations in bone_rotations.items():
        maximum_excursion = 0.0
        for index, first_rotation in enumerate(rotations[:-1]):
            maximum_excursion = max(
                maximum_excursion,
                max(
                    math.degrees(first_rotation.rotation_difference(second_rotation).angle)
                    for second_rotation in rotations[index + 1:]
                ),
            )
        angular_ranges[bone_name] = round(maximum_excursion, 3)
        neutral_rotation = neutral_basis[bone_name]["rotation"]
        maximum_angular_delta_from_neutral[bone_name] = round(max(
            math.degrees(neutral_rotation.rotation_difference(rotation).angle)
            for rotation in rotations
        ), 3)
    translation_ranges = {}
    for bone_name, locations in bone_locations.items():
        origin = locations[0]
        translation_ranges[bone_name] = round(max(
            (location - origin).length for location in locations
        ), 7)

    def axis_ranges(positions):
        return {
            "x": round(max(point.x for point in positions) - min(point.x for point in positions), 7),
            "y": round(max(point.y for point in positions) - min(point.y for point in positions), 7),
            "z": round(max(point.z for point in positions) - min(point.z for point in positions), 7),
        }

    def endpoint_error(positions):
        return round((positions[-1] - positions[0]).length, 7)

    contact_positions_left = left_foot_positions[:-1]
    contact_positions_right = right_foot_positions[:-1]
    left_minimum_height = min(point.z for point in contact_positions_left)
    right_minimum_height = min(point.z for point in contact_positions_right)
    left_contacts = [
        point.z <= left_minimum_height + GAIT_CONTACT_HEIGHT_TOLERANCE
        for point in contact_positions_left
    ]
    right_contacts = [
        point.z <= right_minimum_height + GAIT_CONTACT_HEIGHT_TOLERANCE
        for point in contact_positions_right
    ]
    contact_samples = max(1, len(left_contacts))
    double_support_samples = sum(
        1 for left, right in zip(left_contacts, right_contacts) if left and right
    )
    flight_samples = sum(
        1 for left, right in zip(left_contacts, right_contacts) if not left and not right
    )

    lower_body_position_motion = max(
        max((point - left_foot_positions[0]).length for point in left_foot_positions),
        max((point - right_foot_positions[0]).length for point in right_foot_positions),
        max((point - left_knee_positions[0]).length for point in left_knee_positions),
        max((point - right_knee_positions[0]).length for point in right_knee_positions),
    )

    return {
        "duration_seconds": round(cycle_frames / FPS, 5),
        "sample_count": cycle_frames + 1,
        "root_travel": round(root_travel, 7),
        "minimum_foot_lateral_separation": round(minimum_foot_separation, 7),
        "minimum_knee_lateral_separation": round(minimum_knee_separation, 7),
        "maximum_knee_ankle_lateral_offset": round(
            maximum_knee_ankle_lateral_offset, 7
        ),
        "lower_body_position_motion": round(lower_body_position_motion, 7),
        "left_foot_position_ranges": axis_ranges(left_foot_positions),
        "right_foot_position_ranges": axis_ranges(right_foot_positions),
        "left_toe_position_ranges": axis_ranges(left_toe_positions),
        "right_toe_position_ranges": axis_ranges(right_toe_positions),
        "left_foot_cycle_endpoint_error": endpoint_error(left_foot_positions),
        "right_foot_cycle_endpoint_error": endpoint_error(right_foot_positions),
        "left_foot_contact_fraction": round(sum(left_contacts) / contact_samples, 5),
        "right_foot_contact_fraction": round(sum(right_contacts) / contact_samples, 5),
        "double_support_fraction": round(double_support_samples / contact_samples, 5),
        "flight_fraction": round(flight_samples / contact_samples, 5),
        "minimum_hand_lateral_clearance": round(min(hand_clearance), 7),
        "maximum_head_delta_degrees": round(max(head_rotations), 3),
        "angular_ranges_degrees": angular_ranges,
        "maximum_angular_delta_from_neutral_degrees": (
            maximum_angular_delta_from_neutral
        ),
        "translation_ranges_m": translation_ranges,
        "floor_contact_correction_min_m": round(
            float(action.get("nr_floor_contact_correction_min", 0.0)),
            7,
        ),
        "floor_contact_correction_max_m": round(
            float(action.get("nr_floor_contact_correction_max", 0.0)),
            7,
        ),
    }


def validate_biomechanics(clip_metrics):
    errors = []
    checked_idle_clips = 0
    checked_cycle_clips = 0

    for name, cycle_frames, motion_type, *_ in CLIP_SPECS:
        metrics = clip_metrics[name]
        if motion_type in (
            "idle",
            "armed_idle",
            "aim_idle",
            "crouch_idle",
            "crouch_armed_idle",
            "crouch_aim_idle",
        ):
            checked_idle_clips += 1
            if metrics["lower_body_position_motion"] > IDLE_FOOT_MOTION_TOLERANCE:
                errors.append(
                    f"{name} moves the lower body "
                    f"{metrics['lower_body_position_motion']:.7f} m while idle"
                )

        is_cycle = motion_type in (
            "ground",
            "strafe",
            "armed_ground",
            "armed_strafe",
            "aim_ground",
            "aim_strafe",
            "crouch_ground",
            "crouch_strafe",
            "crouch_armed_ground",
            "crouch_armed_strafe",
            "crouch_aim_ground",
            "crouch_aim_strafe",
        )
        if not is_cycle:
            continue

        checked_cycle_clips += 1
        if metrics["left_foot_cycle_endpoint_error"] > GAIT_LOOP_POSITION_TOLERANCE:
            errors.append(f"{name} left foot does not close its cycle")
        if metrics["right_foot_cycle_endpoint_error"] > GAIT_LOOP_POSITION_TOLERANCE:
            errors.append(f"{name} right foot does not close its cycle")
        if metrics["minimum_foot_lateral_separation"] < 0.035:
            errors.append(f"{name} crosses or nearly crosses the feet")
        if metrics["minimum_knee_lateral_separation"] < 0.045:
            errors.append(f"{name} crosses or nearly crosses the knees")

        left_stride = metrics["left_foot_position_ranges"]["x"]
        right_stride = metrics["right_foot_position_ranges"]["x"]
        stride_maximum = max(left_stride, right_stride)
        if stride_maximum > 0.0001:
            stride_ratio = min(left_stride, right_stride) / stride_maximum
            if stride_ratio < 0.88:
                errors.append(
                    f"{name} has asymmetric foot travel ({stride_ratio:.3f})"
                )

        if "strafe" not in motion_type:
            left_contact = metrics["left_foot_contact_fraction"]
            right_contact = metrics["right_foot_contact_fraction"]
            if abs(left_contact - right_contact) > 0.10:
                errors.append(
                    f"{name} has asymmetric contact timing "
                    f"({left_contact:.3f}/{right_contact:.3f})"
                )

        if motion_type.startswith("crouch_"):
            knee_limit = 76.0
        else:
            knee_limit = 60.0 if "Run" in name else 48.0
        neutral_deltas = metrics["maximum_angular_delta_from_neutral_degrees"]
        if neutral_deltas["L_Calf"] > knee_limit:
            errors.append(f"{name} exceeds the left knee motion limit")
        if neutral_deltas["R_Calf"] > knee_limit:
            errors.append(f"{name} exceeds the right knee motion limit")

    return {
        "passed": not errors,
        "idle_clips_checked": checked_idle_clips,
        "cycle_clips_checked": checked_cycle_clips,
        "errors": errors,
    }


def export_glb(armature, actions):
    armature.animation_data.action = actions[0]
    bpy.context.scene.frame_start = 1
    bpy.context.scene.frame_end = max(spec[1] for spec in CLIP_SPECS) + 1
    result = bpy.ops.export_scene.gltf(
        filepath=str(EXPORT_GLB_PATH),
        export_format="GLB",
        export_animations=True,
        export_animation_mode="ACTIONS",
        export_force_sampling=False,
        export_frame_step=1,
        export_nla_strips=False,
        export_def_bones=False,
        export_skins=True,
        export_armature_object_remove=False,
        export_rest_position_armature=True,
        export_optimize_animation_size=False,
        export_yup=True,
        export_apply=False,
    )
    if "FINISHED" not in result:
        raise RuntimeError(f"glTF export failed: {result}")


def write_report(armature, neutral_basis, actions, skinning_report):
    report = {
        "source_blend": bpy.data.filepath,
        "master_blend": str(MASTER_BLEND_PATH),
        "export_glb": str(EXPORT_GLB_PATH),
        "fps": FPS,
        "armature": armature.name,
        "bone_count": len(armature.data.bones),
        "deform_bone_count": sum(1 for bone in armature.data.bones if bone.use_deform),
        "forward_axis": "+X",
        "lateral_axis": "+Y",
        "up_axis": "+Z",
        "skinning": skinning_report,
        "physical_profile": {
            "height_m": PANDA_HEIGHT_METERS,
            "lore_weight_kg": PANDA_LORE_WEIGHT_KG,
            "gameplay_mass_kg": PANDA_GAMEPLAY_MASS_KG,
            "width_m": PANDA_WIDTH_METERS,
            "single_arm_mass_kg": PANDA_SINGLE_ARM_MASS_KG,
            "single_leg_mass_kg": PANDA_SINGLE_LEG_MASS_KG,
            "core_mass_kg": PANDA_CORE_MASS_KG,
            "arm_phase_lag_radians": round(ARM_SWING_PHASE_LAG, 5),
            "belly_response_phase_lag_radians": round(BELLY_RESPONSE_PHASE_LAG, 5),
            "secondary_motion_bones": list(SECONDARY_MOTION_BONES),
        },
        "neutral_pose": {
            "left_hand_head": rounded_vector(armature.pose.bones["L_Hand"].head),
            "right_hand_head": rounded_vector(armature.pose.bones["R_Hand"].head),
            "left_hand_rotation_xyzw": rounded_quaternion_xyzw(neutral_basis["L_Hand"]["rotation"]),
            "right_hand_rotation_xyzw": rounded_quaternion_xyzw(neutral_basis["R_Hand"]["rotation"]),
        },
        "clips": {},
    }
    for action, spec in zip(actions, CLIP_SPECS):
        report["clips"][action.name] = sample_action_metrics(
            armature,
            action,
            neutral_basis,
            spec[1],
        )
    report["biomechanics"] = validate_biomechanics(report["clips"])

    REPORT_PATH.parent.mkdir(parents=True, exist_ok=True)
    with REPORT_PATH.open("w", encoding="utf-8") as report_file:
        json.dump(report, report_file, indent=2, ensure_ascii=True)
    if not report["biomechanics"]["passed"]:
        raise RuntimeError(
            "Panda biomechanics validation failed: "
            + "; ".join(report["biomechanics"]["errors"])
        )


def main():
    OUTPUT_ROOT.mkdir(parents=True, exist_ok=True)
    MASTER_BLEND_PATH.parent.mkdir(parents=True, exist_ok=True)
    REPORT_PATH.parent.mkdir(parents=True, exist_ok=True)

    armature = find_rig()
    armature.name = "NR_Panda_Current_Rig"
    armature.data.name = "NR_Panda_Current_Skeleton"
    mesh_objects = find_skinned_meshes(armature)
    skinning_report = normalize_skin_weights(armature, mesh_objects)
    bpy.context.scene.render.fps = FPS
    bpy.context.scene.render.fps_base = 1.0
    neutral_basis = build_neutral_pose(armature)
    floor_z = mesh_world_min_z(mesh_objects)
    actions = [
        create_action(armature, mesh_objects, floor_z, neutral_basis, *spec)
        for spec in CLIP_SPECS
    ]

    write_report(armature, neutral_basis, actions, skinning_report)
    export_glb(armature, actions)
    armature.animation_data.action = actions[0]
    bpy.context.scene.frame_start = 1
    bpy.context.scene.frame_end = CLIP_SPECS[0][1] + 1
    bpy.context.scene.frame_set(1)
    bpy.ops.wm.save_as_mainfile(filepath=str(MASTER_BLEND_PATH))

    print(f"PANDA_CUSTOM_MASTER={MASTER_BLEND_PATH}")
    print(f"PANDA_CUSTOM_GLB={EXPORT_GLB_PATH}")
    print(f"PANDA_CUSTOM_REPORT={REPORT_PATH}")
    print(
        "PANDA_CUSTOM_SKINNING="
        f"trimmed:{skinning_report['trimmed_vertices']},"
        f"normalized:{skinning_report['normalized_vertices']},"
        f"maxBefore:{skinning_report['max_before_influences']},"
        f"maxDropped:{skinning_report['max_dropped_weight']:.8f}"
    )
    print("PANDA_CUSTOM_ACTIONS=" + ",".join(action.name for action in actions))


if __name__ == "__main__":
    main()
