import importlib.util
import json
from pathlib import Path

import bpy


REPO_ROOT = Path(__file__).resolve().parents[2]
BUILDER_PATH = REPO_ROOT / "Tools" / "Blender" / "build_panda_custom_locomotion.py"
REPORT_PATH = (
    REPO_ROOT
    / "Temp"
    / "PandaCustomAnimation"
    / "panda_biomechanical_gait_probe.json"
)
PROBE_SUFFIXES = {
    "Idle",
    "WalkForward",
    "WalkBackward",
    "WalkLeft",
    "WalkRight",
    "RunForward",
    "RunBackward",
    "RunLeft",
    "RunRight",
    "CrouchWalkForward",
    "CrouchWalkBackward",
}


def load_builder():
    spec = importlib.util.spec_from_file_location("panda_custom_builder", BUILDER_PATH)
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    return module


def main():
    builder = load_builder()
    armature = builder.find_rig()
    mesh_objects = builder.find_skinned_meshes(armature)
    armature.animation_data_create()
    armature.animation_data.action = None
    neutral_basis = builder.build_neutral_pose(armature)
    floor_z = builder.mesh_world_min_z(mesh_objects)
    metrics = {}

    for spec in builder.CLIP_SPECS:
        name = spec[0]
        suffix = name.removeprefix("NR_Panda_Custom_V1_")
        if suffix not in PROBE_SUFFIXES:
            continue
        action = builder.create_action(
            armature,
            mesh_objects,
            floor_z,
            neutral_basis,
            *spec,
        )
        metrics[name] = builder.sample_action_metrics(
            armature,
            action,
            neutral_basis,
            spec[1],
        )

    errors = []
    idle = metrics["NR_Panda_Custom_V1_Idle"]
    if idle["lower_body_position_motion"] > builder.IDLE_FOOT_MOTION_TOLERANCE:
        errors.append("Idle lower body is not static")

    for name, clip in metrics.items():
        if name.endswith("Idle"):
            continue
        if clip["minimum_foot_lateral_separation"] < 0.035:
            errors.append(f"{name} crosses the feet")
        if clip["minimum_knee_lateral_separation"] < 0.045:
            errors.append(f"{name} crosses the knees")
        is_strafe = name.endswith(("Left", "Right"))
        if not is_strafe and abs(
            clip["left_foot_contact_fraction"]
            - clip["right_foot_contact_fraction"]
        ) > 0.10:
            errors.append(f"{name} has asymmetric contact timing")
        if "Crouch" in name:
            knee_limit = 76.0
        else:
            knee_limit = 60.0 if "Run" in name else 48.0
        neutral_deltas = clip["maximum_angular_delta_from_neutral_degrees"]
        if neutral_deltas["L_Calf"] > knee_limit:
            errors.append(f"{name} exceeds the left knee motion limit")
        if neutral_deltas["R_Calf"] > knee_limit:
            errors.append(f"{name} exceeds the right knee motion limit")

    report = {
        "source_blend": bpy.data.filepath,
        "clips": metrics,
        "errors": errors,
        "status": "PASS" if not errors else "NEEDS_WORK",
    }
    REPORT_PATH.parent.mkdir(parents=True, exist_ok=True)
    with REPORT_PATH.open("w", encoding="utf-8") as report_file:
        json.dump(report, report_file, indent=2, ensure_ascii=True)

    print(f"PANDA_GAIT_PROBE={REPORT_PATH}")
    print(f"PANDA_GAIT_PROBE_CLIPS={len(metrics)}")
    print(f"PANDA_GAIT_PROBE_ERRORS={len(errors)}")
    print(f"PANDA_GAIT_PROBE_RESULT={report['status']}")
    for error in errors:
        print(f"PANDA_GAIT_PROBE_ERROR={error}")


if __name__ == "__main__":
    main()
