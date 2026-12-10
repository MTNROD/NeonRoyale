import json
from collections import defaultdict
from pathlib import Path

import bpy


REPO_ROOT = Path(__file__).resolve().parents[2]
REPORT_PATH = (
    REPO_ROOT
    / "Temp"
    / "PandaCustomAnimation"
    / "panda_skin_weight_audit.json"
)
WEIGHT_EPSILON = 1e-6
NORMALIZATION_TOLERANCE = 1e-4
DROP_WARNING_THRESHOLD = 0.01
DROP_SEVERE_THRESHOLD = 0.05
CENTER_SEAM_HALF_WIDTH = 0.025
LOWER_BODY_BONES = {
    "L_Thigh",
    "L_ThighTwist01",
    "L_ThighTwist02",
    "L_Calf",
    "L_CalfTwist01",
    "L_CalfTwist02",
    "L_Foot",
    "L_ToeBase",
    "L_ToeDigit1_01",
    "L_ToeDigit1_02",
    "L_ToeDigit2_01",
    "L_ToeDigit2_02",
    "L_ToeDigit3_01",
    "L_ToeDigit3_02",
    "R_Thigh",
    "R_ThighTwist01",
    "R_ThighTwist02",
    "R_Calf",
    "R_CalfTwist01",
    "R_CalfTwist02",
    "R_Foot",
    "R_ToeBase",
    "R_ToeDigit1_01",
    "R_ToeDigit1_02",
    "R_ToeDigit2_01",
    "R_ToeDigit2_02",
    "R_ToeDigit3_01",
    "R_ToeDigit3_02",
}
LEFT_LOWER_BODY_BONES = {name for name in LOWER_BODY_BONES if name.startswith("L_")}
RIGHT_LOWER_BODY_BONES = {name for name in LOWER_BODY_BONES if name.startswith("R_")}


def find_single_armature():
    armatures = [obj for obj in bpy.data.objects if obj.type == "ARMATURE"]
    if len(armatures) != 1:
        raise RuntimeError(f"Expected one armature, found {len(armatures)}")
    return armatures[0]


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


def new_counts():
    return {
        "vertices": 0,
        "unweighted_vertices": 0,
        "vertices_over_4_influences": 0,
        "vertices_with_normalization_error": 0,
        "vertices_dropping_over_0_01": 0,
        "vertices_dropping_over_0_05": 0,
        "max_influence_count": 0,
        "max_normalization_error": 0.0,
        "max_dropped_weight_after_top_4": 0.0,
        "total_dropped_weight_after_top_4": 0.0,
    }


def record_vertex(counts, assignments):
    counts["vertices"] += 1
    if not assignments:
        counts["unweighted_vertices"] += 1
        return

    weights = sorted((weight for _, weight in assignments), reverse=True)
    influence_count = len(weights)
    total_weight = sum(weights)
    normalization_error = abs(total_weight - 1.0)
    dropped_weight = sum(weights[4:])

    counts["max_influence_count"] = max(
        counts["max_influence_count"], influence_count
    )
    counts["max_normalization_error"] = max(
        counts["max_normalization_error"], normalization_error
    )
    counts["max_dropped_weight_after_top_4"] = max(
        counts["max_dropped_weight_after_top_4"], dropped_weight
    )
    counts["total_dropped_weight_after_top_4"] += dropped_weight

    if influence_count > 4:
        counts["vertices_over_4_influences"] += 1
    if normalization_error > NORMALIZATION_TOLERANCE:
        counts["vertices_with_normalization_error"] += 1
    if dropped_weight > DROP_WARNING_THRESHOLD:
        counts["vertices_dropping_over_0_01"] += 1
    if dropped_weight > DROP_SEVERE_THRESHOLD:
        counts["vertices_dropping_over_0_05"] += 1


def merge_counts(target, source):
    additive_keys = (
        "vertices",
        "unweighted_vertices",
        "vertices_over_4_influences",
        "vertices_with_normalization_error",
        "vertices_dropping_over_0_01",
        "vertices_dropping_over_0_05",
        "total_dropped_weight_after_top_4",
    )
    maximum_keys = (
        "max_influence_count",
        "max_normalization_error",
        "max_dropped_weight_after_top_4",
    )
    for key in additive_keys:
        target[key] += source[key]
    for key in maximum_keys:
        target[key] = max(target[key], source[key])


def rounded_counts(counts):
    result = dict(counts)
    for key in (
        "max_normalization_error",
        "max_dropped_weight_after_top_4",
        "total_dropped_weight_after_top_4",
    ):
        result[key] = round(result[key], 8)
    return result


def audit_mesh(mesh_object, armature, all_bone_names, deform_bone_names):
    group_names = {
        group.index: group.name
        for group in mesh_object.vertex_groups
    }
    group_stats = defaultdict(
        lambda: {"weighted_vertices": 0, "weight_sum": 0.0, "max_weight": 0.0}
    )
    all_joint_counts = new_counts()
    deform_joint_counts = new_counts()
    lower_body_counts = new_counts()
    dominant_lower_body_vertices = 0
    cross_side_lower_body_vertices = 0
    max_cross_side_lower_body_weight = 0.0
    cross_side_center_vertices = 0
    cross_side_off_center_vertices = 0
    cross_side_opposite_weight_over_0_01 = 0
    cross_side_opposite_weight_over_0_05 = 0
    max_off_center_opposite_weight = 0.0
    cross_side_pairs = defaultdict(
        lambda: {"vertices": 0, "max_minimum_pair_weight": 0.0}
    )
    worst_cross_side_vertices = []
    vertices_with_non_bone_weights = 0
    non_bone_weight_assignments = 0
    missing_group_indices = set()

    to_armature_space = armature.matrix_world.inverted() @ mesh_object.matrix_world

    for vertex in mesh_object.data.vertices:
        named_assignments = []
        for assignment in vertex.groups:
            if assignment.weight <= WEIGHT_EPSILON:
                continue
            group_name = group_names.get(assignment.group)
            if group_name is None:
                missing_group_indices.add(assignment.group)
                continue
            named_assignments.append((group_name, assignment.weight))
            stats = group_stats[group_name]
            stats["weighted_vertices"] += 1
            stats["weight_sum"] += assignment.weight
            stats["max_weight"] = max(stats["max_weight"], assignment.weight)

        all_joint_assignments = [
            item for item in named_assignments if item[0] in all_bone_names
        ]
        deform_joint_assignments = [
            item for item in named_assignments if item[0] in deform_bone_names
        ]
        non_bone_assignments = [
            item for item in named_assignments if item[0] not in all_bone_names
        ]
        if non_bone_assignments:
            vertices_with_non_bone_weights += 1
            non_bone_weight_assignments += len(non_bone_assignments)

        record_vertex(all_joint_counts, all_joint_assignments)
        record_vertex(deform_joint_counts, deform_joint_assignments)

        lower_assignments = [
            item for item in all_joint_assignments if item[0] in LOWER_BODY_BONES
        ]
        if lower_assignments:
            record_vertex(lower_body_counts, all_joint_assignments)
            dominant = max(all_joint_assignments, key=lambda item: item[1])[0]
            if dominant in LOWER_BODY_BONES:
                dominant_lower_body_vertices += 1

            left_weight = sum(
                weight
                for name, weight in lower_assignments
                if name in LEFT_LOWER_BODY_BONES
            )
            right_weight = sum(
                weight
                for name, weight in lower_assignments
                if name in RIGHT_LOWER_BODY_BONES
            )
            if left_weight > WEIGHT_EPSILON and right_weight > WEIGHT_EPSILON:
                cross_side_lower_body_vertices += 1
                max_cross_side_lower_body_weight = max(
                    max_cross_side_lower_body_weight,
                    min(left_weight, right_weight),
                )
                position = to_armature_space @ vertex.co
                if abs(position.y) <= CENTER_SEAM_HALF_WIDTH:
                    cross_side_center_vertices += 1
                    opposite_weight = min(left_weight, right_weight)
                else:
                    cross_side_off_center_vertices += 1
                    opposite_weight = right_weight if position.y > 0.0 else left_weight
                    max_off_center_opposite_weight = max(
                        max_off_center_opposite_weight, opposite_weight
                    )
                    if opposite_weight > DROP_WARNING_THRESHOLD:
                        cross_side_opposite_weight_over_0_01 += 1
                    if opposite_weight > DROP_SEVERE_THRESHOLD:
                        cross_side_opposite_weight_over_0_05 += 1

                left_items = [
                    item for item in lower_assignments if item[0] in LEFT_LOWER_BODY_BONES
                ]
                right_items = [
                    item for item in lower_assignments if item[0] in RIGHT_LOWER_BODY_BONES
                ]
                for left_name, left_item_weight in left_items:
                    for right_name, right_item_weight in right_items:
                        pair_key = f"{left_name}|{right_name}"
                        pair = cross_side_pairs[pair_key]
                        pair["vertices"] += 1
                        pair["max_minimum_pair_weight"] = max(
                            pair["max_minimum_pair_weight"],
                            min(left_item_weight, right_item_weight),
                        )

                worst_cross_side_vertices.append(
                    {
                        "vertex": vertex.index,
                        "position_xyz": [
                            round(position.x, 7),
                            round(position.y, 7),
                            round(position.z, 7),
                        ],
                        "left_weight": round(left_weight, 8),
                        "right_weight": round(right_weight, 8),
                        "opposite_weight": round(opposite_weight, 8),
                        "lower_assignments": [
                            [name, round(weight, 8)]
                            for name, weight in sorted(
                                lower_assignments,
                                key=lambda item: (-item[1], item[0]),
                            )
                        ],
                    }
                )

    formatted_group_stats = {}
    for group_name, stats in sorted(group_stats.items()):
        weighted_vertices = stats["weighted_vertices"]
        formatted_group_stats[group_name] = {
            "is_armature_bone": group_name in all_bone_names,
            "is_deform_bone": group_name in deform_bone_names,
            "is_lower_body_bone": group_name in LOWER_BODY_BONES,
            "weighted_vertices": weighted_vertices,
            "average_weight": round(stats["weight_sum"] / weighted_vertices, 8),
            "max_weight": round(stats["max_weight"], 8),
        }

    formatted_cross_side_pairs = {
        pair_name: {
            "vertices": pair["vertices"],
            "max_minimum_pair_weight": round(
                pair["max_minimum_pair_weight"], 8
            ),
        }
        for pair_name, pair in sorted(
            cross_side_pairs.items(),
            key=lambda item: (-item[1]["vertices"], item[0]),
        )
    }
    worst_cross_side_vertices.sort(
        key=lambda item: item["opposite_weight"], reverse=True
    )
    worst_off_center_vertices = [
        item
        for item in worst_cross_side_vertices
        if abs(item["position_xyz"][1]) > CENTER_SEAM_HALF_WIDTH
    ]

    return {
        "mesh": mesh_object.name,
        "vertex_count": len(mesh_object.data.vertices),
        "vertex_group_count": len(mesh_object.vertex_groups),
        "all_armature_joint_weights": rounded_counts(all_joint_counts),
        "deform_joint_weights": rounded_counts(deform_joint_counts),
        "lower_body_vertices": rounded_counts(lower_body_counts),
        "dominant_lower_body_vertices": dominant_lower_body_vertices,
        "cross_side_lower_body_vertices": cross_side_lower_body_vertices,
        "max_cross_side_lower_body_weight": round(
            max_cross_side_lower_body_weight, 8
        ),
        "cross_side_center_vertices": cross_side_center_vertices,
        "cross_side_off_center_vertices": cross_side_off_center_vertices,
        "cross_side_opposite_weight_over_0_01": (
            cross_side_opposite_weight_over_0_01
        ),
        "cross_side_opposite_weight_over_0_05": (
            cross_side_opposite_weight_over_0_05
        ),
        "max_off_center_opposite_weight": round(
            max_off_center_opposite_weight, 8
        ),
        "cross_side_pairs": formatted_cross_side_pairs,
        "worst_cross_side_vertices": worst_cross_side_vertices[:20],
        "worst_off_center_vertices": worst_off_center_vertices[:20],
        "vertices_with_non_bone_weights": vertices_with_non_bone_weights,
        "non_bone_weight_assignments": non_bone_weight_assignments,
        "missing_group_indices": sorted(missing_group_indices),
        "groups": formatted_group_stats,
    }


def main():
    armature = find_single_armature()
    meshes = find_skinned_meshes(armature)
    all_bone_names = {bone.name for bone in armature.data.bones}
    deform_bone_names = {
        bone.name for bone in armature.data.bones if bone.use_deform
    }

    total_all_joint_counts = new_counts()
    total_deform_joint_counts = new_counts()
    total_lower_body_counts = new_counts()
    mesh_reports = []
    total_cross_side = 0
    max_cross_side_weight = 0.0

    for mesh_object in meshes:
        mesh_report = audit_mesh(
            mesh_object,
            armature,
            all_bone_names,
            deform_bone_names,
        )
        mesh_reports.append(mesh_report)
        merge_counts(
            total_all_joint_counts,
            mesh_report["all_armature_joint_weights"],
        )
        merge_counts(
            total_deform_joint_counts,
            mesh_report["deform_joint_weights"],
        )
        merge_counts(
            total_lower_body_counts,
            mesh_report["lower_body_vertices"],
        )
        total_cross_side += mesh_report["cross_side_lower_body_vertices"]
        max_cross_side_weight = max(
            max_cross_side_weight,
            mesh_report["max_cross_side_lower_body_weight"],
        )

    all_joint_counts = rounded_counts(total_all_joint_counts)
    deform_joint_counts = rounded_counts(total_deform_joint_counts)
    lower_body_counts = rounded_counts(total_lower_body_counts)
    needs_cleanup = (
        all_joint_counts["vertices_over_4_influences"] > 0
        or all_joint_counts["vertices_with_normalization_error"] > 0
        or all_joint_counts["unweighted_vertices"] > 0
    )

    report = {
        "source_blend": bpy.data.filepath,
        "armature": armature.name,
        "bone_count": len(all_bone_names),
        "deform_bone_count": len(deform_bone_names),
        "mesh_count": len(meshes),
        "thresholds": {
            "weight_epsilon": WEIGHT_EPSILON,
            "normalization_tolerance": NORMALIZATION_TOLERANCE,
            "drop_warning": DROP_WARNING_THRESHOLD,
            "drop_severe": DROP_SEVERE_THRESHOLD,
            "center_seam_half_width": CENTER_SEAM_HALF_WIDTH,
        },
        "all_armature_joint_weights": all_joint_counts,
        "deform_joint_weights": deform_joint_counts,
        "lower_body_vertices": lower_body_counts,
        "cross_side_lower_body_vertices": total_cross_side,
        "max_cross_side_lower_body_weight": round(max_cross_side_weight, 8),
        "meshes": mesh_reports,
        "status": "NEEDS_CLEANUP" if needs_cleanup else "PASS",
    }

    REPORT_PATH.parent.mkdir(parents=True, exist_ok=True)
    with REPORT_PATH.open("w", encoding="utf-8") as report_file:
        json.dump(report, report_file, indent=2, ensure_ascii=True)

    print(f"PANDA_SKIN_AUDIT={REPORT_PATH}")
    print(
        "PANDA_SKIN_ALL="
        f"vertices:{all_joint_counts['vertices']},"
        f"over4:{all_joint_counts['vertices_over_4_influences']},"
        f"maxInfluences:{all_joint_counts['max_influence_count']},"
        f"maxDropped:{all_joint_counts['max_dropped_weight_after_top_4']:.8f},"
        f"unnormalized:{all_joint_counts['vertices_with_normalization_error']},"
        f"unweighted:{all_joint_counts['unweighted_vertices']}"
    )
    print(
        "PANDA_SKIN_LOWER="
        f"vertices:{lower_body_counts['vertices']},"
        f"over4:{lower_body_counts['vertices_over_4_influences']},"
        f"maxDropped:{lower_body_counts['max_dropped_weight_after_top_4']:.8f},"
        f"crossSide:{total_cross_side},"
        f"maxCrossSide:{max_cross_side_weight:.8f}"
    )
    print(f"PANDA_SKIN_RESULT={report['status']}")


if __name__ == "__main__":
    main()
