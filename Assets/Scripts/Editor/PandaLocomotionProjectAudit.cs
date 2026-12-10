using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NeonRoyale.Combat;
using NeonRoyale.Core;
using NeonRoyale.Player;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace NeonRoyale.EditorTools
{
    [InitializeOnLoad]
    internal static class PandaLocomotionProjectAudit
    {
        private const string MarkerPath = "Temp/AuditPandaLocomotion.request";
        private const string LogPath = "Temp/NeonRoyalePandaLocomotionAudit.log";
        private const string PandaDefinitionPath = "Assets/Data/Panda.asset";
        private const string PandaPrefabPath = "Assets/Prefabs/Characters/Panda.prefab";
        private const string RiggedPrefabPath =
            "Assets/Prefabs/Characters/Validation/NR_Character_Panda_BlenderCustomV1.prefab";
        private const string CustomAnimationRoot =
            "Assets/ArtSource/Characters/Panda/BlenderCustom/Unity/Clips";
        private const string ControllerPath =
            "Assets/ArtSource/Characters/Panda/BlenderCustom/Unity/NR_Panda_BlenderCustom_V1_Locomotion.controller";
        private const string EquippedBlasterPrefabPath =
            "Assets/Resources/Items/World/Blaster/Visuals/NR_Item_NeonBlaster_EquippedVisual.prefab";
        private const string ExpectedStateName = "Directional Locomotion V3";

        private static readonly string[] ClipNames =
        {
            "Idle",
            "WalkForward",
            "WalkBackward",
            "WalkLeft",
            "WalkRight",
            "RunForward",
            "RunBackward",
            "RunLeft",
            "RunRight",
            "CrouchIdle",
            "CrouchWalkForward",
            "CrouchWalkBackward",
            "CrouchWalkLeft",
            "CrouchWalkRight",
            "CrouchArmedIdle",
            "CrouchArmedWalkForward",
            "CrouchArmedWalkBackward",
            "CrouchArmedWalkLeft",
            "CrouchArmedWalkRight",
            "CrouchAimIdle",
            "CrouchAimWalkForward",
            "CrouchAimWalkBackward",
            "CrouchAimWalkLeft",
            "CrouchAimWalkRight",
            "CrouchEnter",
            "CrouchExit",
            "CrouchArmedEnter",
            "CrouchArmedExit",
            "CrouchAimEnter",
            "CrouchAimExit",
            "ArmedIdle",
            "ArmedWalkForward",
            "ArmedWalkBackward",
            "ArmedWalkLeft",
            "ArmedWalkRight",
            "ArmedRunForward",
            "ArmedRunBackward",
            "ArmedRunLeft",
            "ArmedRunRight",
            "AimIdle",
            "AimWalkForward",
            "AimWalkBackward",
            "AimWalkLeft",
            "AimWalkRight",
            "Jump",
            "Fall",
            "Land",
            "ArmedJump",
            "ArmedFall",
            "ArmedLand",
            "RollRecovery",
            "ArmedRollRecovery",
            "StepOver",
            "ArmedStepOver",
            "Vault",
            "ArmedVault",
            "Mantle",
            "ArmedMantle",
            "StartForward",
            "StartBackward",
            "StartLeft",
            "StartRight",
            "StopForward",
            "StopBackward",
            "StopLeft",
            "StopRight",
            "TurnLeft90",
            "TurnRight90",
            "TurnLeft180",
            "TurnRight180",
            "ArmedStartForward",
            "ArmedStartBackward",
            "ArmedStartLeft",
            "ArmedStartRight",
            "ArmedStopForward",
            "ArmedStopBackward",
            "ArmedStopLeft",
            "ArmedStopRight",
            "ArmedTurnLeft90",
            "ArmedTurnRight90",
            "ArmedTurnLeft180",
            "ArmedTurnRight180"
        };

        private static readonly string[] LowerBodyRotationPaths =
        {
            "Root/Hip/Pelvis/L_Thigh",
            "Root/Hip/Pelvis/L_Thigh/L_Calf",
            "Root/Hip/Pelvis/L_Thigh/L_Calf/L_Foot",
            "Root/Hip/Pelvis/L_Thigh/L_Calf/L_Foot/L_ToeBase",
            "Root/Hip/Pelvis/R_Thigh",
            "Root/Hip/Pelvis/R_Thigh/R_Calf",
            "Root/Hip/Pelvis/R_Thigh/R_Calf/R_Foot",
            "Root/Hip/Pelvis/R_Thigh/R_Calf/R_Foot/R_ToeBase"
        };

        static PandaLocomotionProjectAudit()
        {
            EditorApplication.update -= PollMarker;
            EditorApplication.update += PollMarker;
        }

        [MenuItem("Neon Royale/Characters/Animation/Audit Panda Current Locomotion")]
        private static void RunFromMenu()
        {
            RunAudit();
        }

        private static void PollMarker()
        {
            if (!File.Exists(MarkerPath)
                || EditorApplication.isCompiling
                || EditorApplication.isUpdating
                || EditorApplication.isPlayingOrWillChangePlaymode)
            {
                return;
            }

            File.Delete(MarkerPath);
            RunAudit();
        }

        internal static bool RunAudit()
        {
            var report = new List<string>
            {
                $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] Neon Royale Panda locomotion audit"
            };
            int errorCount = 0;

            CharacterDefinition definition = AssetDatabase.LoadAssetAtPath<CharacterDefinition>(PandaDefinitionPath);
            GameObject pandaPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PandaPrefabPath);
            GameObject riggedPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(RiggedPrefabPath);
            AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
            GameObject equippedBlaster = AssetDatabase.LoadAssetAtPath<GameObject>(EquippedBlasterPrefabPath);

            Check(definition != null, "Panda definition exists.", "Missing Panda definition.", report, ref errorCount);
            Check(pandaPrefab != null, "Gameplay Panda prefab exists.", "Missing gameplay Panda prefab.", report, ref errorCount);
            Check(riggedPrefab != null, "Blender Custom V1 rig prefab exists.", "Missing Blender Custom V1 rig prefab.", report, ref errorCount);
            Check(controller != null, "Blender Custom V1 controller exists.", "Missing Blender Custom V1 controller.", report, ref errorCount);
            Check(equippedBlaster != null, "Equipped blaster prefab exists.", "Missing equipped blaster prefab.", report, ref errorCount);

            if (definition != null && pandaPrefab != null)
            {
                Check(
                    definition.prefab == pandaPrefab,
                    "Panda definition points to the audited gameplay prefab.",
                    "Panda definition points to a different gameplay prefab.",
                    report,
                    ref errorCount);
            }

            AuditGameplayPrefab(pandaPrefab, riggedPrefab, controller, report, ref errorCount);
            AuditBodyAndWeaponProfile(definition, pandaPrefab, equippedBlaster, report, ref errorCount);
            AuditRigAndClips(riggedPrefab, controller, report, ref errorCount);
            AuditPendingLegacyInstallers(report, ref errorCount);

            report.Add($"RESULT: {(errorCount == 0 ? "PASS" : "FAIL")} ({errorCount} error(s))");
            Directory.CreateDirectory("Temp");
            File.WriteAllLines(LogPath, report);

            string summary = $"Panda locomotion audit {(errorCount == 0 ? "passed" : "failed")} with {errorCount} error(s). Log: {LogPath}";
            if (errorCount == 0)
                Debug.Log(summary);
            else
                Debug.LogError(summary);

            return errorCount == 0;
        }

        private static void AuditGameplayPrefab(
            GameObject pandaPrefab,
            GameObject expectedRig,
            RuntimeAnimatorController expectedController,
            List<string> report,
            ref int errorCount)
        {
            if (pandaPrefab == null)
                return;

            GameObject root = PrefabUtility.LoadPrefabContents(PandaPrefabPath);
            if (root == null)
            {
                Check(false, string.Empty, "Could not load Panda prefab contents.", report, ref errorCount);
                return;
            }

            try
            {
                PandaUnityAIPlayableVisual[] playableComponents = root.GetComponents<PandaUnityAIPlayableVisual>();
                CombatantEliminationController[] eliminationControllers =
                    root.GetComponents<CombatantEliminationController>();
                CombatantDamageFeedback[] damageFeedbackControllers =
                    root.GetComponents<CombatantDamageFeedback>();
                Check(
                    playableComponents.Length == 1,
                    "Gameplay prefab has exactly one PandaUnityAIPlayableVisual.",
                    $"Gameplay prefab has {playableComponents.Length} PandaUnityAIPlayableVisual components.",
                    report,
                    ref errorCount);
                Check(
                    eliminationControllers.Length == 1,
                    "Gameplay prefab has one authoritative elimination controller.",
                    $"Gameplay prefab has {eliminationControllers.Length} elimination controllers; expected exactly one.",
                    report,
                    ref errorCount);

                if (eliminationControllers.Length == 1)
                {
                    CombatantEliminationController elimination = eliminationControllers[0];
                    Check(
                        elimination.PresentationDuration >= 1.2f
                            && elimination.PresentationDuration <= 1.8f
                            && elimination.DropEquippedWeapon,
                        $"Elimination presentation lasts {elimination.PresentationDuration:0.00}s and drops the equipped blaster.",
                        "Panda elimination timing or equipped-weapon drop is not configured correctly.",
                        report,
                        ref errorCount);
                }

                Check(
                    damageFeedbackControllers.Length == 1,
                    "Gameplay prefab has one authoritative audiovisual damage-feedback controller.",
                    $"Gameplay prefab has {damageFeedbackControllers.Length} audiovisual damage-feedback controllers; expected exactly one.",
                    report,
                    ref errorCount);
                if (damageFeedbackControllers.Length == 1)
                {
                    CombatantDamageFeedback feedback = damageFeedbackControllers[0];
                    Check(
                        feedback.BodyImpactAudioEnabled && feedback.LocalCameraImpulseEnabled,
                        "Damage feedback enables spatial body audio and local directional camera impulse.",
                        "Panda damage audio or local directional camera feedback is disabled.",
                        report,
                        ref errorCount);
                }

                CharacterProceduralLocomotion[] proceduralComponents =
                    root.GetComponentsInChildren<CharacterProceduralLocomotion>(true);
                int enabledProcedural = proceduralComponents.Count(component => component != null && component.enabled);
                Check(
                    enabledProcedural == 0,
                    "Legacy procedural locomotion is disabled in the Panda prefab.",
                    $"{enabledProcedural} legacy procedural locomotion component(s) are enabled.",
                    report,
                    ref errorCount);

                if (playableComponents.Length == 1)
                {
                    SerializedObject serialized = new SerializedObject(playableComponents[0]);
                    GameObject configuredRig = serialized.FindProperty("riggedVisualPrefab")?.objectReferenceValue as GameObject;
                    RuntimeAnimatorController configuredController =
                        serialized.FindProperty("locomotionController")?.objectReferenceValue as RuntimeAnimatorController;
                    bool armPolish = serialized.FindProperty("enableProceduralArmPolish")?.boolValue ?? true;
                    bool runtimePolish = serialized.FindProperty("enableRuntimeAnimationPolish")?.boolValue ?? true;
                    bool weaponGripRig = serialized.FindProperty("enableWeaponGripRig")?.boolValue ?? false;
                    bool weaponActionPolish = serialized.FindProperty("enableWeaponActionPolish")?.boolValue ?? false;
                    bool damageReactionPolish = serialized.FindProperty("enableDamageReactionPolish")?.boolValue ?? false;
                    bool terrainFootIK = serialized.FindProperty("enableTerrainFootIK")?.boolValue ?? false;
                    bool slopeLocomotionPolish = serialized.FindProperty("enableSlopeLocomotionPolish")?.boolValue ?? false;
                    bool footstepFeedback = serialized.FindProperty("enableFootstepFeedback")?.boolValue ?? false;
                    bool verticalLocomotionPolish = serialized.FindProperty("enableVerticalLocomotionPolish")?.boolValue ?? false;
                    bool traversalContactPolish = serialized.FindProperty("enableTraversalContactPolish")?.boolValue ?? false;
                    float yawOffset = serialized.FindProperty("visualYawOffsetDegrees")?.floatValue ?? float.NaN;

                    Check(
                        configuredRig == expectedRig,
                        "Playable visual uses the Blender Custom V1 rig.",
                        "Playable visual references a different rig prefab.",
                        report,
                        ref errorCount);
                    Check(
                        configuredController == expectedController,
                        "Playable visual uses the Blender Custom V1 controller.",
                        "Playable visual references a different locomotion controller.",
                        report,
                        ref errorCount);
                    Check(
                        !armPolish && !runtimePolish,
                        "Runtime locomotion polish is disabled; clips remain the movement authority.",
                        "Runtime locomotion polish is enabled and can overwrite generated clip rotations.",
                        report,
                        ref errorCount);
                    Check(
                        weaponGripRig,
                        "Weapon grip IK is enabled independently from locomotion polish.",
                        "Weapon grip IK is disabled; Panda cannot keep both hands attached to the equipped blaster.",
                        report,
                        ref errorCount);
                    Check(
                        weaponActionPolish,
                        "Weapon action polish is enabled independently for fire, charge and reload upper-body motion.",
                        "Weapon action polish is disabled; Panda cannot react physically to firing, charging or reloading.",
                        report,
                        ref errorCount);
                    Check(
                        damageReactionPolish,
                        "Directional damage and elimination reaction polish is enabled for Panda.",
                        "Damage reaction polish is disabled; Panda cannot physically respond to hits and eliminations.",
                        report,
                        ref errorCount);
                    Check(
                        terrainFootIK,
                        "Terrain foot IK is enabled independently from locomotion polish.",
                        "Terrain foot IK is disabled; Panda cannot adapt its feet and pelvis to uneven ground.",
                        report,
                        ref errorCount);
                    Check(
                        slopeLocomotionPolish,
                        "Slope-aware center-of-mass and stride polish is enabled for Panda.",
                        "Slope locomotion polish is disabled; Panda keeps a flat-ground posture on ramps and banks.",
                        report,
                        ref errorCount);
                    Check(
                        footstepFeedback,
                        "Surface-aware footstep, landing, particle and camera feedback is enabled for Panda.",
                        "Panda footstep feedback is disabled; grounded movement has no physical surface response.",
                        report,
                        ref errorCount);
                    Check(
                        verticalLocomotionPolish,
                        "Dedicated takeoff, apex, fall and landing polish is enabled for Panda.",
                        "Panda vertical locomotion polish is disabled; jump phases cannot coordinate body weight and foot IK.",
                        report,
                        ref errorCount);
                    Check(
                        traversalContactPolish,
                        "Obstacle-adaptive traversal contacts are enabled for Panda.",
                        "Panda traversal contact polish is disabled; hands, lead foot and body lean cannot adapt to obstacle geometry.",
                        report,
                        ref errorCount);
                    Check(
                        !float.IsNaN(yawOffset) && Mathf.Abs(yawOffset) <= 0.01f,
                        "Panda visual uses the rig's native forward orientation (0 degree yaw offset).",
                        $"Panda visual yaw offset is {yawOffset:0.##} degrees; expected 0 degrees.",
                        report,
                        ref errorCount);
                }
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void AuditBodyAndWeaponProfile(
            CharacterDefinition definition,
            GameObject pandaPrefab,
            GameObject equippedBlaster,
            List<string> report,
            ref int errorCount)
        {
            if (definition != null)
            {
                Check(
                    Mathf.Abs(definition.visualHeightMeters - 1.75f) <= 0.001f,
                    $"Panda visual height is {definition.visualHeightMeters:0.00} m.",
                    $"Panda visual height is {definition.visualHeightMeters:0.00} m; expected 1.75 m.",
                    report,
                    ref errorCount);
                Check(
                    Mathf.Abs(definition.loreWeightKg - 110f) <= 0.01f
                        && Mathf.Abs(definition.gameplayMass - 100f) <= 0.01f,
                    $"Panda weight profile is {definition.loreWeightKg:0} kg lore / {definition.gameplayMass:0} kg gameplay.",
                    $"Panda weight profile is {definition.loreWeightKg:0} kg lore / {definition.gameplayMass:0} kg gameplay; expected 110/100 kg.",
                    report,
                    ref errorCount);
                Check(
                    Mathf.Abs(definition.approximateWidthMeters - 0.85f) <= 0.001f,
                    $"Panda body width is {definition.approximateWidthMeters:0.00} m.",
                    $"Panda body width is {definition.approximateWidthMeters:0.00} m; expected 0.85 m.",
                    report,
                    ref errorCount);
            }

            if (pandaPrefab != null)
            {
                CharacterBodyPhysics bodyPhysics = pandaPrefab.GetComponent<CharacterBodyPhysics>();
                CharacterController controller = pandaPrefab.GetComponent<CharacterController>();
                CharacterTraversalController traversal = pandaPrefab.GetComponent<CharacterTraversalController>();
                ThirdPersonMotor motor = pandaPrefab.GetComponent<ThirdPersonMotor>();
                EnergyWeapon energyWeapon = pandaPrefab.GetComponent<EnergyWeapon>();
                WeaponLoadout weaponLoadout = pandaPrefab.GetComponent<WeaponLoadout>();
                Check(
                    bodyPhysics != null
                        && Mathf.Abs(bodyPhysics.VisualHeightMeters - 1.75f) <= 0.001f
                        && Mathf.Abs(bodyPhysics.GameplayMass - 100f) <= 0.01f
                        && bodyPhysics.AnimationInertiaMultiplier > 1f,
                    bodyPhysics != null
                        ? $"Runtime body profile preserves 1.75 m, 100 kg and {bodyPhysics.AnimationInertiaMultiplier:0.00}x animation inertia."
                        : string.Empty,
                    bodyPhysics == null
                        ? "Gameplay Panda has no CharacterBodyPhysics component."
                        : "Gameplay Panda body profile does not preserve its height, mass or heavy animation inertia.",
                    report,
                    ref errorCount);
                Check(
                    bodyPhysics != null
                        && Mathf.Abs(bodyPhysics.ApproximateSingleArmMassKg - 5.5f) <= 0.01f
                        && Mathf.Abs(bodyPhysics.ApproximateSingleLegMassKg - 16f) <= 0.01f
                        && Mathf.Abs(bodyPhysics.ApproximateCoreMassKg - 57f) <= 0.01f,
                    bodyPhysics != null
                        ? $"Panda limb mass model is {bodyPhysics.ApproximateSingleArmMassKg:0.0} kg/arm, {bodyPhysics.ApproximateSingleLegMassKg:0.0} kg/leg and {bodyPhysics.ApproximateCoreMassKg:0.0} kg core."
                        : string.Empty,
                    "Gameplay Panda limb mass distribution no longer totals its 100 kg gameplay mass.",
                    report,
                    ref errorCount);
                Check(
                    controller != null
                        && Mathf.Abs(controller.height - 1.75f) <= 0.001f
                        && Mathf.Abs(controller.radius - 0.38f) <= 0.001f
                        && Mathf.Abs(controller.center.y - 0.875f) <= 0.001f,
                    "Panda CharacterController is 1.75 m tall with a 0.38 m radius.",
                    "Panda CharacterController dimensions no longer match its approved body profile.",
                    report,
                    ref errorCount);
                Check(
                    traversal != null
                        && Mathf.Abs(traversal.MaximumStepOverHeight - 0.48f) <= 0.001f
                        && Mathf.Abs(traversal.MaximumVaultHeight - 0.96f) <= 0.001f
                        && Mathf.Abs(traversal.MaximumMantleHeight - 1.42f) <= 0.001f
                        && traversal.StepOverDuration >= 0.48f
                        && traversal.StepOverDuration <= 0.58f
                        && traversal.VaultDuration >= 0.68f
                        && traversal.VaultDuration <= 0.82f
                        && traversal.MantleDuration >= 0.88f
                        && traversal.MantleDuration <= 1.05f,
                    traversal != null
                        ? "Panda traversal distinguishes 0.48 m step-over, 0.96 m vault and 1.42 m mantle profiles."
                        : string.Empty,
                    traversal == null
                        ? "Gameplay Panda has no CharacterTraversalController component."
                        : "Panda traversal thresholds or timing no longer match the approved obstacle profiles.",
                    report,
                    ref errorCount);
                if (motor != null)
                {
                    SerializedObject serializedMotor = new SerializedObject(motor);
                    float acceleration = serializedMotor.FindProperty("groundAcceleration")?.floatValue ?? float.NaN;
                    float deceleration = serializedMotor.FindProperty("groundDeceleration")?.floatValue ?? float.NaN;
                    float reversal = serializedMotor.FindProperty("reversalAcceleration")?.floatValue ?? float.NaN;
                    float airControl = serializedMotor.FindProperty("airControlMultiplier")?.floatValue ?? float.NaN;
                    float coyote = serializedMotor.FindProperty("coyoteTime")?.floatValue ?? float.NaN;
                    float jumpBuffer = serializedMotor.FindProperty("jumpBufferTime")?.floatValue ?? float.NaN;
                    float minimumHold = serializedMotor.FindProperty("minimumJumpHoldTime")?.floatValue ?? float.NaN;
                    float releaseMultiplier = serializedMotor.FindProperty("jumpReleaseVelocityMultiplier")?.floatValue ?? float.NaN;
                    float apexGravity = serializedMotor.FindProperty("apexGravityMultiplier")?.floatValue ?? float.NaN;
                    float earlyReleaseGravity = serializedMotor.FindProperty("earlyReleaseGravityMultiplier")?.floatValue ?? float.NaN;
                    float fallGravity = serializedMotor.FindProperty("fallGravityMultiplier")?.floatValue ?? float.NaN;
                    float terminalSpeed = serializedMotor.FindProperty("terminalFallSpeed")?.floatValue ?? float.NaN;
                    float ascentAirControl = serializedMotor.FindProperty("ascentAirControlMultiplier")?.floatValue ?? float.NaN;
                    float apexAirControl = serializedMotor.FindProperty("apexAirControlMultiplier")?.floatValue ?? float.NaN;
                    float fallAirControl = serializedMotor.FindProperty("fallAirControlMultiplier")?.floatValue ?? float.NaN;
                    float airReversal = serializedMotor.FindProperty("airReversalControlMultiplier")?.floatValue ?? float.NaN;
                    float minimumRecoveryImpact = serializedMotor.FindProperty("minimumRecoveryImpactSpeed")?.floatValue ?? float.NaN;
                    float fullRecoveryImpact = serializedMotor.FindProperty("fullRecoveryImpactSpeed")?.floatValue ?? float.NaN;
                    float minimumRecoveryDrop = serializedMotor.FindProperty("minimumRecoveryDropHeight")?.floatValue ?? float.NaN;
                    float fullRecoveryDrop = serializedMotor.FindProperty("fullRecoveryDropHeight")?.floatValue ?? float.NaN;
                    float softRecovery = serializedMotor.FindProperty("softLandingRecoveryDuration")?.floatValue ?? float.NaN;
                    float heavyRecovery = serializedMotor.FindProperty("heavyLandingRecoveryDuration")?.floatValue ?? float.NaN;
                    float rollRecovery = serializedMotor.FindProperty("rollLandingRecoveryDuration")?.floatValue ?? float.NaN;
                    float bracedThreshold = serializedMotor.FindProperty("bracedLandingThreshold")?.floatValue ?? float.NaN;
                    float rollThreshold = serializedMotor.FindProperty("rollReadyLandingThreshold")?.floatValue ?? float.NaN;
                    float rollMinimumSpeed = serializedMotor.FindProperty("rollReadyMinimumPlanarSpeed")?.floatValue ?? float.NaN;
                    float landingAcceleration = serializedMotor.FindProperty("landingAccelerationMultiplier")?.floatValue ?? float.NaN;
                    float landingReversal = serializedMotor.FindProperty("landingReversalMultiplier")?.floatValue ?? float.NaN;
                    Check(
                        acceleration > 0f
                            && deceleration >= acceleration
                            && reversal >= deceleration
                            && airControl > 0f
                            && airControl < 1f,
                        $"Panda planar response is {acceleration:0.#}/{deceleration:0.#}/{reversal:0.#} m/s2 with {airControl:P0} air control.",
                        "Panda planar acceleration, braking, reversal or air-control settings are invalid.",
                        report,
                        ref errorCount);
                    Check(
                        coyote >= 0.08f
                            && coyote <= 0.2f
                            && jumpBuffer >= 0.08f
                            && jumpBuffer <= 0.22f
                            && minimumHold > 0f
                            && minimumHold < jumpBuffer
                            && releaseMultiplier > 0f
                            && releaseMultiplier < 1f
                            && apexGravity > 0f
                            && apexGravity < 1f
                            && earlyReleaseGravity > 1f
                            && fallGravity > 1f
                            && terminalSpeed >= 25f,
                        $"Panda jump response uses {coyote:0.00}s coyote time, {jumpBuffer:0.00}s buffer and variable-height gravity.",
                        "Panda coyote time, jump buffer, variable-height or fall-gravity settings are invalid.",
                        report,
                        ref errorCount);
                    Check(
                        ascentAirControl > 0f
                            && apexAirControl > ascentAirControl
                            && fallAirControl > 0f
                            && fallAirControl < ascentAirControl
                            && airReversal > 0f
                            && airReversal < 1f,
                        $"Panda air steering favors the apex ({apexAirControl:0.00}) and limits falling/reversal control ({fallAirControl:0.00}/{airReversal:0.00}).",
                        "Panda airborne steering phases or reversal control are invalid.",
                        report,
                        ref errorCount);
                    Check(
                        minimumRecoveryImpact > 0f
                            && fullRecoveryImpact > minimumRecoveryImpact
                            && minimumRecoveryDrop > 0f
                            && fullRecoveryDrop > minimumRecoveryDrop
                            && softRecovery > 0f
                            && heavyRecovery > softRecovery
                            && rollRecovery > heavyRecovery
                            && rollRecovery >= 0.7f
                            && bracedThreshold > 0f
                            && rollThreshold > bracedThreshold
                            && rollThreshold <= 1f
                            && rollMinimumSpeed > 0f
                            && landingAcceleration > 0f
                            && landingAcceleration < 1f
                            && landingReversal > 0f
                            && landingReversal < landingAcceleration,
                        $"Panda landing recovery scales from {softRecovery:0.00}s to {heavyRecovery:0.00}s, with a {rollRecovery:0.00}s authored roll window.",
                        "Panda landing recovery thresholds, durations or control response are invalid.",
                        report,
                        ref errorCount);
                }
                else
                {
                    Check(
                        false,
                        string.Empty,
                        "Gameplay Panda has no ThirdPersonMotor for synchronized planar response.",
                        report,
                        ref errorCount);
                }

                Check(
                    weaponLoadout != null,
                    "Gameplay Panda provisions its EnergyWeapon through WeaponLoadout when the first blaster is collected.",
                    "Gameplay Panda has no WeaponLoadout to provision the timed EnergyWeapon after pickup.",
                    report,
                    ref errorCount);

                GameObject temporaryWeaponProbe = null;
                if (energyWeapon == null)
                {
                    temporaryWeaponProbe = new GameObject("Panda Timed Reload Audit Probe")
                    {
                        hideFlags = HideFlags.HideAndDontSave
                    };
                    energyWeapon = temporaryWeaponProbe.AddComponent<EnergyWeapon>();
                }

                try
                {
                    SerializedObject serializedWeapon = new SerializedObject(energyWeapon);
                    float reloadDuration = serializedWeapon.FindProperty("reloadDuration")?.floatValue ?? float.NaN;
                    float reloadCommit = serializedWeapon.FindProperty("reloadCommitNormalizedTime")?.floatValue ?? float.NaN;
                    Check(
                        reloadDuration >= 1.2f
                            && reloadDuration <= 2f
                            && reloadCommit >= 0.55f
                            && reloadCommit <= 0.8f,
                        $"Neon Blaster reload lasts {reloadDuration:0.00}s and commits ammunition at {reloadCommit:P0}.",
                        "Gameplay Panda has invalid reload duration or ammunition commit timing.",
                        report,
                        ref errorCount);
                }
                finally
                {
                    if (temporaryWeaponProbe != null)
                    {
                        UnityEngine.Object.DestroyImmediate(temporaryWeaponProbe);
                    }
                }
            }

            if (equippedBlaster == null)
                return;

            GameObject instance = UnityEngine.Object.Instantiate(equippedBlaster);
            instance.hideFlags = HideFlags.HideAndDontSave;
            try
            {
                bool hasBounds = TryCalculateRendererBounds(instance, out Bounds bounds);
                float weaponLength = hasBounds ? Mathf.Max(bounds.size.x, bounds.size.z) : 0f;
                float heightRatio = weaponLength / 1.75f;
                if (hasBounds)
                {
                    report.Add(
                        $"INFO: Equipped blaster root-space bounds center={bounds.center:F3}, " +
                        $"size={bounds.size:F3}, min={bounds.min:F3}, max={bounds.max:F3}.");
                }

                Check(
                    hasBounds
                        && Mathf.Abs(weaponLength - WeaponVisualController.EquippedVisualLengthMeters) <= 0.035f,
                    $"Equipped blaster length is {weaponLength:0.000} m ({heightRatio:P1} of Panda height).",
                    hasBounds
                        ? $"Equipped blaster length is {weaponLength:0.000} m; expected approximately {WeaponVisualController.EquippedVisualLengthMeters:0.00} m."
                        : "Equipped blaster has no measurable renderer bounds.",
                    report,
                    ref errorCount);
                Check(
                    heightRatio >= 0.38f && heightRatio <= 0.44f,
                    $"Blaster-to-Panda proportion is {heightRatio:P1}.",
                    $"Blaster-to-Panda proportion is {heightRatio:P1}; expected 38-44%.",
                    report,
                    ref errorCount);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(instance);
            }
        }

        private static bool TryCalculateRendererBounds(GameObject root, out Bounds bounds)
        {
            Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
            bool found = false;
            bounds = default;
            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer renderer = renderers[i];
                if (renderer == null || !renderer.enabled)
                    continue;

                if (!found)
                {
                    bounds = renderer.bounds;
                    found = true;
                }
                else
                {
                    bounds.Encapsulate(renderer.bounds);
                }
            }

            return found;
        }

        private static void AuditRigAndClips(
            GameObject riggedPrefab,
            AnimatorController controller,
            List<string> report,
            ref int errorCount)
        {
            if (riggedPrefab == null || controller == null)
                return;

            GameObject instance = UnityEngine.Object.Instantiate(riggedPrefab);
            instance.hideFlags = HideFlags.HideAndDontSave;
            try
            {
                Animator[] animators = instance.GetComponentsInChildren<Animator>(true);
                Animator animator = animators.FirstOrDefault(candidate =>
                    candidate != null && candidate.transform.Find("Root/Hip") != null);
                Check(
                    animator != null,
                    $"Rig has a compatible Animator ({animator?.name}).",
                    "Rig has no Animator rooted directly above Root/Hip.",
                    report,
                    ref errorCount);
                Check(
                    animators.Length == 1,
                    "Rig contains exactly one Animator.",
                    $"Rig contains {animators.Length} Animator components.",
                    report,
                    ref errorCount);

                if (animator == null)
                    return;

                HashSet<AnimationClip> controllerClips = new HashSet<AnimationClip>(controller.animationClips);
                AnimatorStateMachine stateMachine = controller.layers.Length > 0
                    ? controller.layers[0].stateMachine
                    : null;
                string[] requiredStates =
                {
                    ExpectedStateName,
                    "Armed Locomotion",
                    "Aim Locomotion",
                    "Crouched Locomotion",
                    "Crouched Armed Locomotion",
                    "Crouched Aim Locomotion",
                    "Enter Crouch",
                    "Exit Crouch",
                    "Armed Enter Crouch",
                    "Armed Exit Crouch",
                    "Aim Enter Crouch",
                    "Aim Exit Crouch",
                    "Start Movement",
                    "Stop Movement",
                    "Turn In Place",
                    "Armed Start Movement",
                    "Armed Stop Movement",
                    "Armed Turn In Place",
                    "Jump Takeoff",
                    "Airborne Apex",
                    "Airborne Fall",
                    "Light Landing",
                    "Heavy Landing",
                    "Armed Jump Takeoff",
                    "Armed Airborne Apex",
                    "Armed Airborne Fall",
                    "Armed Light Landing",
                    "Armed Heavy Landing",
                    "Roll Recovery",
                    "Armed Roll Recovery",
                    "Step Over",
                    "Armed Step Over",
                    "Vault",
                    "Armed Vault",
                    "Mantle",
                    "Armed Mantle"
                };
                string[] missingStates = stateMachine == null
                    ? requiredStates
                    : requiredStates.Where(required =>
                        !stateMachine.states.Any(child => child.state != null && child.state.name == required)).ToArray();
                Check(
                    missingStates.Length == 0,
                    "Controller contains directional, crouch, airborne, armed and aiming states.",
                    $"Controller is missing states: {string.Join(", ", missingStates)}.",
                    report,
                    ref errorCount);
                Dictionary<string, AnimatorState> statesByName = stateMachine == null
                    ? new Dictionary<string, AnimatorState>(StringComparer.Ordinal)
                    : stateMachine.states
                        .Where(child => child.state != null)
                        .ToDictionary(child => child.state.name, child => child.state, StringComparer.Ordinal);
                string[] crouchPoseStates =
                {
                    "Crouched Locomotion", "Crouched Armed Locomotion", "Crouched Aim Locomotion",
                    "Enter Crouch", "Exit Crouch", "Armed Enter Crouch", "Armed Exit Crouch",
                    "Aim Enter Crouch", "Aim Exit Crouch"
                };
                bool allCrouchStatesTagged = crouchPoseStates.All(stateName =>
                    statesByName.TryGetValue(stateName, out AnimatorState state)
                    && state.tag == "Crouch");
                Check(
                    allCrouchStatesTagged,
                    "All crouched locomotion and transition states carry the Crouch tag.",
                    "One or more crouched states are missing the Crouch tag.",
                    report,
                    ref errorCount);
                string[] enterCrouchStates = { "Enter Crouch", "Armed Enter Crouch", "Aim Enter Crouch" };
                string[] exitCrouchStates = { "Exit Crouch", "Armed Exit Crouch", "Aim Exit Crouch" };
                bool standingStatesReachEnter = new[]
                    {
                        ExpectedStateName, "Armed Locomotion", "Aim Locomotion"
                    }
                    .All(stateName => HasTransitionToAny(statesByName, stateName, enterCrouchStates));
                bool crouchedStatesReachExit = new[]
                    {
                        "Crouched Locomotion", "Crouched Armed Locomotion", "Crouched Aim Locomotion"
                    }
                    .All(stateName => HasTransitionToAny(statesByName, stateName, exitCrouchStates));
                bool enterStatesReachCrouch = enterCrouchStates.All(stateName =>
                    HasTransitionToAny(
                        statesByName,
                        stateName,
                        new[] { "Crouched Locomotion", "Crouched Armed Locomotion", "Crouched Aim Locomotion" }));
                bool exitStatesReachStanding = exitCrouchStates.All(stateName =>
                    HasTransitionToAny(
                        statesByName,
                        stateName,
                        new[] { ExpectedStateName, "Armed Locomotion", "Aim Locomotion" }));
                Check(
                    standingStatesReachEnter && crouchedStatesReachExit
                        && enterStatesReachCrouch && exitStatesReachStanding,
                    "Authored crouch enter/exit states are connected in both directions.",
                    "Authored crouch enter/exit state routing is incomplete.",
                    report,
                    ref errorCount);
                bool hasCrouchedParameter = controller.parameters.Any(parameter =>
                    parameter.name == "Crouched"
                    && parameter.type == AnimatorControllerParameterType.Bool);
                Check(
                    hasCrouchedParameter,
                    "Controller exposes the Crouched parameter.",
                    "Controller is missing the Crouched bool parameter.",
                    report,
                    ref errorCount);
                string[] transitionParameters =
                {
                    "TransitionX", "TransitionY", "PivotAmount",
                    "StartMovement", "StopMovement", "Pivot"
                };
                string[] missingTransitionParameters = transitionParameters
                    .Where(required => !controller.parameters.Any(parameter => parameter.name == required))
                    .ToArray();
                Check(
                    missingTransitionParameters.Length == 0,
                    "Controller exposes authored start, stop and turn parameters.",
                    $"Controller is missing transition parameters: {string.Join(", ", missingTransitionParameters)}.",
                    report,
                    ref errorCount);
                string[] gaitParameters = { "GaitPlaybackRate", "Acceleration", "DirectionChange" };
                string[] missingGaitParameters = gaitParameters
                    .Where(required => !controller.parameters.Any(parameter =>
                        parameter.name == required
                        && parameter.type == AnimatorControllerParameterType.Float))
                    .ToArray();
                Check(
                    missingGaitParameters.Length == 0,
                    "Controller exposes cadence, acceleration and direction-change parameters.",
                    $"Controller is missing gait parameters: {string.Join(", ", missingGaitParameters)}.",
                    report,
                    ref errorCount);
                string[] verticalParameters =
                {
                    "VerticalSpeed", "VerticalPhase", "LandingImpact",
                    "LandingDirectionX", "LandingDirectionY", "LandingPlanarSpeed"
                };
                string[] missingVerticalParameters = verticalParameters
                    .Where(required => !controller.parameters.Any(parameter =>
                        parameter.name == required
                        && parameter.type == AnimatorControllerParameterType.Float))
                    .ToArray();
                Check(
                    missingVerticalParameters.Length == 0,
                    "Controller exposes speed, phase, impact and direction signals for vertical locomotion.",
                    $"Controller is missing vertical parameters: {string.Join(", ", missingVerticalParameters)}.",
                    report,
                    ref errorCount);
                bool hasRollRecoveryParameter = controller.parameters.Any(parameter =>
                    parameter.name == "RollRecovery"
                    && parameter.type == AnimatorControllerParameterType.Bool);
                Check(
                    hasRollRecoveryParameter,
                    "Controller exposes the tactical RollRecovery signal.",
                    "Controller is missing the RollRecovery bool parameter.",
                    report,
                    ref errorCount);
                bool hasTraversalParameters = controller.parameters.Any(parameter =>
                        parameter.name == "Traversing"
                        && parameter.type == AnimatorControllerParameterType.Bool)
                    && controller.parameters.Any(parameter =>
                        parameter.name == "TraversalKind"
                        && parameter.type == AnimatorControllerParameterType.Int);
                Check(
                    hasTraversalParameters,
                    "Controller exposes Traversing and TraversalKind with the correct types.",
                    "Controller is missing the typed traversal parameters.",
                    report,
                    ref errorCount);
                string[] lightLandingStates = { "Light Landing", "Armed Light Landing" };
                string[] heavyLandingStates = { "Heavy Landing", "Armed Heavy Landing" };
                bool landingProfilesReady = lightLandingStates.All(stateName =>
                        statesByName.TryGetValue(stateName, out AnimatorState state)
                        && state.tag == "Landing"
                        && state.speed >= 1f)
                    && heavyLandingStates.All(stateName =>
                        statesByName.TryGetValue(stateName, out AnimatorState state)
                        && state.tag == "Landing"
                        && state.speed < 1f);
                Check(
                    landingProfilesReady,
                    "Light and heavy landing states use distinct tagged playback profiles.",
                    "Landing states are missing their light/heavy tags or playback profile.",
                    report,
                    ref errorCount);
                string[] rollStates = { "Roll Recovery", "Armed Roll Recovery" };
                bool rollProfilesReady = rollStates.All(stateName =>
                    statesByName.TryGetValue(stateName, out AnimatorState state)
                    && state.tag == "RollRecovery"
                    && !state.speedParameterActive);
                bool airborneStatesReachRoll = new[]
                    {
                        "Jump Takeoff", "Airborne Apex", "Airborne Fall",
                        "Armed Jump Takeoff", "Armed Airborne Apex", "Armed Airborne Fall"
                    }
                    .All(stateName => HasTransitionToAny(statesByName, stateName, rollStates));
                bool rollStatesReachGround = rollStates.All(stateName =>
                    HasTransitionToAny(
                        statesByName,
                        stateName,
                        new[]
                        {
                            ExpectedStateName, "Armed Locomotion", "Aim Locomotion",
                            "Crouched Locomotion", "Crouched Armed Locomotion",
                            "Crouched Aim Locomotion"
                        }));
                Check(
                    rollProfilesReady && airborneStatesReachRoll && rollStatesReachGround,
                    "Authored armed/unarmed roll states are tagged and connected end to end.",
                    "Tactical roll states, tags or Animator routing are incomplete.",
                    report,
                    ref errorCount);
                string[] traversalStates =
                {
                    "Step Over", "Armed Step Over",
                    "Vault", "Armed Vault",
                    "Mantle", "Armed Mantle"
                };
                string[] traversalSourceStates =
                {
                    ExpectedStateName, "Armed Locomotion", "Aim Locomotion",
                    "Crouched Locomotion", "Crouched Armed Locomotion", "Crouched Aim Locomotion",
                    "Enter Crouch", "Exit Crouch", "Armed Enter Crouch", "Armed Exit Crouch",
                    "Aim Enter Crouch", "Aim Exit Crouch",
                    "Start Movement", "Stop Movement", "Turn In Place",
                    "Armed Start Movement", "Armed Stop Movement", "Armed Turn In Place"
                };
                string[] traversalGroundDestinations =
                {
                    ExpectedStateName, "Armed Locomotion", "Aim Locomotion",
                    "Crouched Locomotion", "Crouched Armed Locomotion", "Crouched Aim Locomotion"
                };
                bool traversalProfilesReady = traversalStates.All(stateName =>
                    statesByName.TryGetValue(stateName, out AnimatorState state)
                    && state.tag == "Traversal"
                    && !state.speedParameterActive);
                bool groundStatesReachTraversal = traversalSourceStates.All(stateName =>
                    HasTransitionToAny(statesByName, stateName, traversalStates));
                bool traversalStatesReachGround = traversalStates.All(stateName =>
                    HasTransitionToAny(statesByName, stateName, traversalGroundDestinations));
                Check(
                    traversalProfilesReady && groundStatesReachTraversal && traversalStatesReachGround,
                    "Authored armed/unarmed traversal states are tagged and connected end to end.",
                    "Step-over, vault or mantle states, tags, or Animator routing are incomplete.",
                    report,
                    ref errorCount);
                string[] gaitStateNames =
                {
                    ExpectedStateName,
                    "Armed Locomotion",
                    "Aim Locomotion",
                    "Crouched Locomotion",
                    "Crouched Armed Locomotion",
                    "Crouched Aim Locomotion",
                    "Start Movement",
                    "Armed Start Movement"
                };
                HashSet<string> gaitStateSet = new HashSet<string>(gaitStateNames, StringComparer.Ordinal);
                AnimatorState[] cadenceDrivenStates = statesByName.Values
                    .Where(state => state.speedParameterActive && state.speedParameter == "GaitPlaybackRate")
                    .ToArray();
                bool allGaitStatesUseCadence = gaitStateNames.All(stateName =>
                    statesByName.TryGetValue(stateName, out AnimatorState state)
                    && state.speedParameterActive
                    && state.speedParameter == "GaitPlaybackRate")
                    && cadenceDrivenStates.Length == gaitStateNames.Length
                    && cadenceDrivenStates.All(state => gaitStateSet.Contains(state.name));
                Check(
                    allGaitStatesUseCadence,
                    "The six looping locomotion states and two start states synchronize playback cadence to gameplay speed.",
                    "Cadence synchronization is missing from locomotion/start states or leaks into an unrelated transition state.",
                    report,
                    ref errorCount);

                var amplitudes = new Dictionary<string, MotionAmplitude>(StringComparer.Ordinal);
                foreach (string clipName in ClipNames)
                {
                    string path = ResolveClipPath(clipName);
                    AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
                    if (clip == null)
                    {
                        Check(false, string.Empty, $"Missing stable clip: {clipName}.", report, ref errorCount);
                        continue;
                    }

                    EditorCurveBinding[] rotationBindings = AnimationUtility.GetCurveBindings(clip)
                        .Where(binding => binding.propertyName.StartsWith("m_LocalRotation.", StringComparison.Ordinal))
                        .ToArray();
                    string[] bindingPaths = rotationBindings
                        .Select(binding => binding.path)
                        .Distinct()
                        .ToArray();
                    string[] missingPaths = bindingPaths
                        .Where(bindingPath => animator.transform.Find(bindingPath) == null)
                        .ToArray();
                    bool hasUnsafePositionCurves = HasUnsafePositionCurves(clip, out string positionCurveIssue);
                    MotionAmplitude amplitude = MeasureMotionAmplitude(animator, clip, bindingPaths);
                    amplitudes[clipName] = amplitude;

                    Check(
                        controllerClips.Contains(clip),
                        $"{clipName}: controller reference present.",
                        $"{clipName}: controller does not reference this stable clip.",
                        report,
                        ref errorCount);
                    Check(
                        rotationBindings.Length > 0 && missingPaths.Length == 0,
                        $"{clipName}: {bindingPaths.Length} animated bone paths resolve on the rig.",
                        $"{clipName}: {missingPaths.Length} binding path(s) do not resolve: {string.Join(", ", missingPaths)}",
                        report,
                        ref errorCount);
                    Check(
                        !hasUnsafePositionCurves,
                        $"{clipName}: position curves are in-place and bounded.",
                        $"{clipName}: {positionCurveIssue}",
                        report,
                        ref errorCount);
                    if (clipName.Contains("Walk", StringComparison.Ordinal))
                    {
                        bool deliberateWalk = clipName.StartsWith("Crouch", StringComparison.Ordinal)
                            || clipName.StartsWith("Aim", StringComparison.Ordinal);
                        float minimumLength = deliberateWalk ? 1.15f : 0.9f;
                        float maximumLength = deliberateWalk ? 1.45f : 1.2f;
                        Check(
                            clip.length >= minimumLength && clip.length <= maximumLength,
                            $"{clipName}: cadence length is {clip.length:0.00}s.",
                            $"{clipName}: cadence length {clip.length:0.00}s is outside " +
                            $"the {minimumLength:0.00}-{maximumLength:0.00}s walk range.",
                            report,
                            ref errorCount);
                    }
                    else if (clipName.Contains("Run", StringComparison.Ordinal))
                    {
                        Check(
                            clip.length >= 0.65f && clip.length <= 0.85f,
                            $"{clipName}: cadence length is {clip.length:0.00}s.",
                            $"{clipName}: cadence length {clip.length:0.00}s is outside the 0.65-0.85s run range.",
                            report,
                            ref errorCount);
                    }
                    else if (clipName.EndsWith("RollRecovery", StringComparison.Ordinal))
                    {
                        AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
                        Check(
                            clip.length >= 0.72f
                                && clip.length <= 0.9f
                                && !settings.loopTime
                                && !settings.loopBlend,
                            $"{clipName}: authored in-place roll lasts {clip.length:0.00}s and does not loop.",
                            $"{clipName}: expected a non-looping 0.72-0.90s tactical roll.",
                            report,
                            ref errorCount);
                    }
                    else if (clipName.EndsWith("StepOver", StringComparison.Ordinal)
                        || clipName.EndsWith("Vault", StringComparison.Ordinal)
                        || clipName.EndsWith("Mantle", StringComparison.Ordinal))
                    {
                        AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
                        float expectedMinimum = clipName.EndsWith("StepOver", StringComparison.Ordinal)
                            ? 0.48f
                            : clipName.EndsWith("Vault", StringComparison.Ordinal)
                                ? 0.68f
                                : 0.88f;
                        float expectedMaximum = clipName.EndsWith("StepOver", StringComparison.Ordinal)
                            ? 0.58f
                            : clipName.EndsWith("Vault", StringComparison.Ordinal)
                                ? 0.82f
                                : 1.02f;
                        Check(
                            clip.length >= expectedMinimum
                                && clip.length <= expectedMaximum
                                && !settings.loopTime
                                && !settings.loopBlend,
                            $"{clipName}: authored traversal lasts {clip.length:0.00}s and does not loop.",
                            $"{clipName}: expected a non-looping {expectedMinimum:0.00}-{expectedMaximum:0.00}s traversal.",
                            report,
                            ref errorCount);
                    }
                    bool isIdle = clipName.EndsWith("Idle", StringComparison.Ordinal);
                    int minimumMeaningfulBones = isIdle ? 0 : 6;
                    float minimumPeakAngle = isIdle ? 0.25f : 8f;
                    Check(
                        amplitude.MeaningfulBoneCount >= minimumMeaningfulBones
                            && amplitude.PeakAngle >= minimumPeakAngle,
                        $"{clipName}: {amplitude.MeaningfulBoneCount} bones exceed 2 degrees; " +
                        $"peak motion {amplitude.PeakAngle:0.00} degrees.",
                        $"{clipName}: insufficient visible motion. " +
                        $"Bones>=2deg: {amplitude.MeaningfulBoneCount}, peak={amplitude.PeakAngle:0.00}deg.",
                        report,
                        ref errorCount);
                    if (isIdle)
                    {
                        MotionAmplitude lowerBodyIdleAmplitude = MeasureMotionAmplitude(
                            animator,
                            clip,
                            LowerBodyRotationPaths);
                        Check(
                            lowerBodyIdleAmplitude.PeakAngle <= 0.1f,
                            $"{clipName}: lower body remains stable while the upper body breathes.",
                            $"{clipName}: lower body moves {lowerBodyIdleAmplitude.PeakAngle:0.00} degrees " +
                            "during idle breathing.",
                            report,
                            ref errorCount);
                    }
                }

                AuditMirroredMotion(amplitudes, report, ref errorCount);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(instance);
            }
        }

        private static string ResolveClipPath(string clipName)
        {
            return $"{CustomAnimationRoot}/NR_Panda_Custom_V1_{clipName}.anim";
        }

        private static void AuditMirroredMotion(
            IReadOnlyDictionary<string, MotionAmplitude> amplitudes,
            ICollection<string> report,
            ref int errorCount)
        {
            string[][] pairs =
            {
                new[] { "WalkLeft", "WalkRight" },
                new[] { "RunLeft", "RunRight" },
                new[] { "CrouchWalkLeft", "CrouchWalkRight" },
                new[] { "CrouchArmedWalkLeft", "CrouchArmedWalkRight" },
                new[] { "CrouchAimWalkLeft", "CrouchAimWalkRight" },
                new[] { "ArmedWalkLeft", "ArmedWalkRight" },
                new[] { "ArmedRunLeft", "ArmedRunRight" },
                new[] { "AimWalkLeft", "AimWalkRight" }
            };
            foreach (string[] pair in pairs)
            {
                if (!amplitudes.TryGetValue(pair[0], out MotionAmplitude left)
                    || !amplitudes.TryGetValue(pair[1], out MotionAmplitude right))
                {
                    Check(false, string.Empty, $"Missing mirrored amplitude data for {pair[0]}/{pair[1]}.", report, ref errorCount);
                    continue;
                }

                float peakRatio = Mathf.Min(left.PeakAngle, right.PeakAngle)
                    / Mathf.Max(0.001f, Mathf.Max(left.PeakAngle, right.PeakAngle));
                int boneDifference = Mathf.Abs(left.MeaningfulBoneCount - right.MeaningfulBoneCount);
                Check(
                    peakRatio >= 0.9f && boneDifference <= 2,
                    $"{pair[0]}/{pair[1]}: mirrored motion is balanced " +
                    $"(peak ratio {peakRatio:0.00}, bone delta {boneDifference}).",
                    $"{pair[0]}/{pair[1]}: lateral motion is asymmetric " +
                    $"(peak ratio {peakRatio:0.00}, bone delta {boneDifference}).",
                    report,
                    ref errorCount);
            }
        }

        private static bool HasTransitionToAny(
            IReadOnlyDictionary<string, AnimatorState> statesByName,
            string sourceStateName,
            IReadOnlyCollection<string> destinationStateNames)
        {
            return statesByName.TryGetValue(sourceStateName, out AnimatorState sourceState)
                && sourceState.transitions.Any(transition =>
                    transition.destinationState != null
                    && destinationStateNames.Contains(transition.destinationState.name));
        }

        private static bool HasUnsafePositionCurves(AnimationClip clip, out string issue)
        {
            EditorCurveBinding[] positionBindings = AnimationUtility.GetCurveBindings(clip)
                .Where(binding => binding.propertyName.StartsWith("m_LocalPosition.", StringComparison.Ordinal))
                .ToArray();
            foreach (EditorCurveBinding binding in positionBindings)
            {
                bool isRoot = binding.path == "Root";
                bool isHip = binding.path == "Root/Hip";
                bool isSecondaryMotion = binding.path.EndsWith("/Belly_Lower", StringComparison.Ordinal)
                    || binding.path.EndsWith("/Belly_C", StringComparison.Ordinal)
                    || binding.path.EndsWith("/Belly_L", StringComparison.Ordinal)
                    || binding.path.EndsWith("/Belly_R", StringComparison.Ordinal)
                    || binding.path.EndsWith("/Chest_C", StringComparison.Ordinal);
                if (!isRoot && !isHip && !isSecondaryMotion)
                {
                    issue = $"position curve targets unexpected path '{binding.path}'.";
                    return true;
                }

                AnimationCurve curve = AnimationUtility.GetEditorCurve(clip, binding);
                if (curve == null || curve.length == 0)
                    continue;

                float minimum = curve.keys.Min(key => key.value);
                float maximum = curve.keys.Max(key => key.value);
                bool isAirClip = clip.name.EndsWith("Jump", StringComparison.Ordinal)
                    || clip.name.EndsWith("Fall", StringComparison.Ordinal)
                    || clip.name.EndsWith("Land", StringComparison.Ordinal);
                bool isRollClip = clip.name.EndsWith("RollRecovery", StringComparison.Ordinal);
                bool isTraversalClip = clip.name.EndsWith("StepOver", StringComparison.Ordinal)
                    || clip.name.EndsWith("Vault", StringComparison.Ordinal)
                    || clip.name.EndsWith("Mantle", StringComparison.Ordinal);
                bool isCrouchClip = clip.name.Contains("Crouch", StringComparison.Ordinal);
                bool isCrouchTransition = isCrouchClip
                    && (clip.name.EndsWith("Enter", StringComparison.Ordinal)
                        || clip.name.EndsWith("Exit", StringComparison.Ordinal));
                float allowedRange = isRoot
                    ? 0.0005f
                    : isSecondaryMotion
                        ? 0.04f
                        : isHip && isCrouchTransition
                            ? 0.06f
                        : isHip && isCrouchClip
                            ? 0.04f
                            : isRollClip && isHip
                                ? 2.1f
                                : isTraversalClip && isHip
                                    ? 0.22f
                                : isAirClip ? 0.1f : 0.025f;
                if (maximum - minimum > allowedRange)
                {
                    issue = $"{binding.path} translation range {maximum - minimum:0.0000}m " +
                        $"exceeds {allowedRange:0.0000}m.";
                    return true;
                }
            }

            issue = string.Empty;
            return false;
        }

        private static MotionAmplitude MeasureMotionAmplitude(
            Animator animator,
            AnimationClip clip,
            IReadOnlyList<string> paths)
        {
            if (animator == null || clip == null || clip.length <= 0f)
                return default;

            var sampledRotations = new Dictionary<string, List<Quaternion>>();
            for (int i = 0; i < paths.Count; i++)
            {
                Transform bone = animator.transform.Find(paths[i]);
                if (bone != null)
                    sampledRotations[paths[i]] = new List<Quaternion>();
            }

            const int sampleCount = 33;
            for (int sample = 0; sample < sampleCount; sample++)
            {
                float time = clip.length * sample / (sampleCount - 1f);
                clip.SampleAnimation(animator.gameObject, time);
                foreach (KeyValuePair<string, List<Quaternion>> pair in sampledRotations)
                {
                    Transform bone = animator.transform.Find(pair.Key);
                    if (bone != null)
                        pair.Value.Add(bone.localRotation);
                }
            }

            var maximumAngles = sampledRotations.ToDictionary(pair => pair.Key, pair => 0f);
            foreach (KeyValuePair<string, List<Quaternion>> pair in sampledRotations)
            {
                for (int first = 0; first < pair.Value.Count - 1; first++)
                {
                    for (int second = first + 1; second < pair.Value.Count; second++)
                    {
                        maximumAngles[pair.Key] = Mathf.Max(
                            maximumAngles[pair.Key],
                            Quaternion.Angle(pair.Value[first], pair.Value[second]));
                    }
                }
            }

            return new MotionAmplitude(
                maximumAngles.Count(pair => pair.Value >= 2f),
                maximumAngles.Count > 0 ? maximumAngles.Values.Max() : 0f);
        }

        private readonly struct MotionAmplitude
        {
            public MotionAmplitude(int meaningfulBoneCount, float peakAngle)
            {
                MeaningfulBoneCount = meaningfulBoneCount;
                PeakAngle = peakAngle;
            }

            public int MeaningfulBoneCount { get; }
            public float PeakAngle { get; }
        }

        private static void AuditPendingLegacyInstallers(List<string> report, ref int errorCount)
        {
            string[] legacyMarkers =
            {
                "Temp/InstallPandaAdvancedRigV7Gameplay.marker",
                "Temp/InstallPandaMixamoAnimations.marker",
                "Temp/InstallPandaAdvancedRigV7Animations.marker"
            };
            string[] pending = legacyMarkers.Where(File.Exists).ToArray();
            Check(
                pending.Length == 0,
                "No legacy Panda installer marker is pending.",
                $"Legacy installer marker(s) can overwrite Blender Custom V1 locomotion: {string.Join(", ", pending)}",
                report,
                ref errorCount);
        }

        private static void Check(
            bool condition,
            string success,
            string failure,
            ICollection<string> report,
            ref int errorCount)
        {
            if (condition)
            {
                report.Add("PASS: " + success);
                return;
            }

            errorCount++;
            report.Add("ERROR: " + failure);
        }
    }
}
