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
    / "panda_biomechanics_audit.json"
)


def load_builder():
    spec = importlib.util.spec_from_file_location("panda_custom_builder", BUILDER_PATH)
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    return module


def main():
    builder = load_builder()
    armature = builder.find_rig()
    armature.animation_data_create()
    armature.animation_data.action = None
    neutral_basis = builder.build_neutral_pose(armature)
    metrics = {}
    missing_actions = []

    for name, cycle_frames, *_ in builder.CLIP_SPECS:
        action = bpy.data.actions.get(name)
        if action is None:
            missing_actions.append(name)
            continue
        metrics[name] = builder.sample_action_metrics(
            armature,
            action,
            neutral_basis,
            cycle_frames,
        )

    validation = (
        builder.validate_biomechanics(metrics)
        if not missing_actions
        else {
            "passed": False,
            "idle_clips_checked": 0,
            "cycle_clips_checked": 0,
            "errors": ["Missing actions: " + ", ".join(missing_actions)],
        }
    )
    report = {
        "source_blend": bpy.data.filepath,
        "missing_actions": missing_actions,
        "clips": metrics,
        "validation": validation,
        "status": "PASS" if validation["passed"] else "NEEDS_WORK",
    }

    REPORT_PATH.parent.mkdir(parents=True, exist_ok=True)
    with REPORT_PATH.open("w", encoding="utf-8") as report_file:
        json.dump(report, report_file, indent=2, ensure_ascii=True)

    print(f"PANDA_BIOMECHANICS_AUDIT={REPORT_PATH}")
    print(
        "PANDA_BIOMECHANICS_CHECKS="
        f"idle:{validation['idle_clips_checked']},"
        f"cycles:{validation['cycle_clips_checked']},"
        f"errors:{len(validation['errors'])}"
    )
    print(f"PANDA_BIOMECHANICS_RESULT={report['status']}")
    for error in validation["errors"][:20]:
        print(f"PANDA_BIOMECHANICS_ERROR={error}")


if __name__ == "__main__":
    main()
