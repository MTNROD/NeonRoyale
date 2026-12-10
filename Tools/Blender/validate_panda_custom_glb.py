import json
from pathlib import Path

import bpy


REPO_ROOT = Path(__file__).resolve().parents[2]
GLB_PATH = REPO_ROOT / "Assets" / "ArtSource" / "Characters" / "Panda" / "BlenderCustom" / "NR_Panda_CustomLocomotion_V1.glb"
REPORT_PATH = REPO_ROOT / "Temp" / "PandaCustomAnimation" / "panda_custom_glb_validation.json"
EXPECTED_SUFFIXES = {
    "Idle",
    "WalkForward", "WalkBackward", "WalkLeft", "WalkRight",
    "RunForward", "RunBackward", "RunLeft", "RunRight",
    "CrouchIdle",
    "CrouchWalkForward", "CrouchWalkBackward", "CrouchWalkLeft", "CrouchWalkRight",
    "CrouchArmedIdle",
    "CrouchArmedWalkForward", "CrouchArmedWalkBackward", "CrouchArmedWalkLeft", "CrouchArmedWalkRight",
    "CrouchAimIdle",
    "CrouchAimWalkForward", "CrouchAimWalkBackward", "CrouchAimWalkLeft", "CrouchAimWalkRight",
    "CrouchEnter", "CrouchExit",
    "CrouchArmedEnter", "CrouchArmedExit",
    "CrouchAimEnter", "CrouchAimExit",
    "ArmedIdle",
    "ArmedWalkForward", "ArmedWalkBackward", "ArmedWalkLeft", "ArmedWalkRight",
    "ArmedRunForward", "ArmedRunBackward", "ArmedRunLeft", "ArmedRunRight",
    "AimIdle",
    "AimWalkForward", "AimWalkBackward", "AimWalkLeft", "AimWalkRight",
    "Jump", "Fall", "Land",
    "ArmedJump", "ArmedFall", "ArmedLand",
    "RollRecovery", "ArmedRollRecovery",
    "StepOver", "ArmedStepOver",
    "Vault", "ArmedVault",
    "Mantle", "ArmedMantle",
    "StartForward", "StartBackward", "StartLeft", "StartRight",
    "StopForward", "StopBackward", "StopLeft", "StopRight",
    "TurnLeft90", "TurnRight90", "TurnLeft180", "TurnRight180",
    "ArmedStartForward", "ArmedStartBackward", "ArmedStartLeft", "ArmedStartRight",
    "ArmedStopForward", "ArmedStopBackward", "ArmedStopLeft", "ArmedStopRight",
    "ArmedTurnLeft90", "ArmedTurnRight90", "ArmedTurnLeft180", "ArmedTurnRight180",
}
EXPECTED_ACTIONS = {"NR_Panda_Custom_V1_" + suffix for suffix in EXPECTED_SUFFIXES}


def clear_scene():
    for obj in list(bpy.data.objects):
        bpy.data.objects.remove(obj, do_unlink=True)
    for action in list(bpy.data.actions):
        bpy.data.actions.remove(action)


def main():
    clear_scene()
    result = bpy.ops.import_scene.gltf(filepath=str(GLB_PATH))
    if "FINISHED" not in result:
        raise RuntimeError(f"Could not import {GLB_PATH}: {result}")

    armatures = [obj for obj in bpy.data.objects if obj.type == "ARMATURE"]
    meshes = [obj for obj in bpy.data.objects if obj.type == "MESH"]
    skinned_meshes = [
        mesh
        for mesh in meshes
        if any(modifier.type == "ARMATURE" for modifier in mesh.modifiers)
    ]
    action_names = {action.name for action in bpy.data.actions}
    missing_actions = sorted(EXPECTED_ACTIONS - action_names)
    unexpected_actions = sorted(action_names - EXPECTED_ACTIONS)
    report = {
        "glb": str(GLB_PATH),
        "armature_count": len(armatures),
        "mesh_count": len(meshes),
        "skinned_mesh_count": len(skinned_meshes),
        "actions": [
            {
                "name": action.name,
                "frame_range": [round(value, 4) for value in action.frame_range],
                "slots": len(action.slots),
            }
            for action in bpy.data.actions
        ],
        "missing_expected_actions": missing_actions,
        "unexpected_actions": unexpected_actions,
        "expected_action_count": len(EXPECTED_ACTIONS),
        "armatures": [
            {
                "name": armature.name,
                "bone_count": len(armature.data.bones),
                "deform_bone_count": sum(1 for bone in armature.data.bones if bone.use_deform),
                "root_bones": [bone.name for bone in armature.data.bones if bone.parent is None],
            }
            for armature in armatures
        ],
        "meshes": [
            {
                "name": mesh.name,
                "vertices": len(mesh.data.vertices),
                "polygons": len(mesh.data.polygons),
                "vertex_groups": len(mesh.vertex_groups),
            }
            for mesh in meshes
        ],
    }
    report["passed"] = (
        len(armatures) == 1
        and len(skinned_meshes) == 1
        and not missing_actions
        and not unexpected_actions
        and len(action_names) == len(EXPECTED_ACTIONS)
        and len(armatures[0].data.bones) == 87
    )

    REPORT_PATH.parent.mkdir(parents=True, exist_ok=True)
    with REPORT_PATH.open("w", encoding="utf-8") as report_file:
        json.dump(report, report_file, indent=2, ensure_ascii=True)

    print(f"PANDA_CUSTOM_GLB_VALIDATION={REPORT_PATH}")
    print(f"PASS={report['passed']}")
    print(f"ACTIONS={','.join(sorted(action_names))}")
    print(f"MISSING={','.join(missing_actions)}")
    print(f"UNEXPECTED={','.join(unexpected_actions)}")
    if not report["passed"]:
        raise RuntimeError("Panda custom GLB validation failed")


if __name__ == "__main__":
    main()
