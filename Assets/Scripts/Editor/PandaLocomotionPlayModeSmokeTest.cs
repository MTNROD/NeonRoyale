using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NeonRoyale.Animation;
using NeonRoyale.Combat;
using NeonRoyale.Core;
using NeonRoyale.Player;
using UnityEditor;
using UnityEngine;
using UnityEngine.Animations.Rigging;

namespace NeonRoyale.EditorTools
{
    [InitializeOnLoad]
    internal static class PandaLocomotionPlayModeSmokeTest
    {
        private const string MarkerPath = "Temp/SmokeTestPandaLocomotion.request";
        private const string RuntimeLogPath = "Temp/NeonRoyalePandaLocomotionSmoke.log";
        private const string PandaPrefabPath = "Assets/Prefabs/Characters/Panda.prefab";
        private const string CharacterRosterPath = "Assets/Data/CharacterRoster.asset";
        private const string ActiveKey = "NeonRoyale.PandaLocomotionSmoke.Active";
        private const string EnteredKey = "NeonRoyale.PandaLocomotionSmoke.Entered";
        private const string StartTimeKey = "NeonRoyale.PandaLocomotionSmoke.StartTime";
        private const string SmokeInstanceName = "Panda Locomotion Structural Smoke Test";
        private const string DamageSmokeInstanceName = "Panda Damage Reaction Structural Smoke Target";
        private const double SlowGaitProbeDurationSeconds = 1.25d;
        private const double SmokeValidationTimeoutSeconds = 16d;
        private const float SlowGaitProbeSpeed = 0.12f;
        private const float RampStartZ = 2f;
        private const float RampEndZ = 10f;
        private const float RampAngleDegrees = 10f;
        private const float BankStartZ = 12f;
        private const float BankEndZ = 20f;
        private const float BankAngleDegrees = 8f;
        private const float ProbeSurfaceWidth = 16f;
        private const float ElevatedExitEndZ = 220f;
        private const double LightVerticalProbeStartSeconds = 5.6d;
        private const double LightVerticalProbeDurationSeconds = 0.68d;
        private const float LightVerticalProbeHeightMeters = 0.9f;
        private const double HeavyVerticalProbeStartSeconds = 7.1d;
        private const double HeavyVerticalProbeDurationSeconds = 1.02d;
        private const float HeavyVerticalProbeHeightMeters = 3.2f;
        private const float HeavyVerticalProbePlanarSpeed = 6.5f;
        private static readonly float ElevatedSurfaceY = Mathf.Tan(RampAngleDegrees * Mathf.Deg2Rad)
            * (RampEndZ - RampStartZ);
        private static readonly string[] SampleBonePaths =
        {
            "Root/Hip",
            "Root/Hip/Pelvis/L_Thigh",
            "Root/Hip/Pelvis/R_Thigh",
            "Root/Hip/Waist/Spine01/Spine02",
            "Root/Hip/Waist/Spine01/Spine02/L_Clavicle/L_Upperarm",
            "Root/Hip/Waist/Spine01/Spine02/R_Clavicle/R_Upperarm"
        };
        private static readonly int ArmedHash = Animator.StringToHash("Armed");
        private const float MaximumGripGapMeters = 0.10f;

        private static double simulatedElapsedSeconds;
        private static int lastSimulationFrame;
        private static double sampleStartTime;
        private static Animator smokeAnimator;
        private static Dictionary<string, Quaternion> sampledRotations;
        private static float sampledNormalizedTime;
        private static bool normalCombatShotTriggered;
        private static bool chargedCombatShotTriggered;
        private static bool reloadTriggered;
        private static bool reloadBlockedFireVerified;
        private static bool reloadAmmoStableBeforeCommit;
        private static bool reloadCommitAmmoVerified;
        private static bool postReloadShotTriggered;
        private static bool postReloadFireVerified;
        private static int reloadStartMagazine;
        private static int reloadStartReserve;
        private static GameObject damageSmokeInstance;
        private static PandaDamageReactionPolish damageReactionProbe;
        private static CombatantEliminationController eliminationProbe;
        private static CombatantDamageFeedback damageFeedbackProbe;
        private static bool lightDamageReactionTriggered;
        private static bool heavyDamageReactionTriggered;
        private static bool damageReactionVerified;
        private static bool eliminationTriggered;
        private static bool eliminationVerified;
        private static ThirdPersonCameraRig locomotionCameraProbe;
        private static bool remoteSpatialAudioVerified;

        static PandaLocomotionPlayModeSmokeTest()
        {
            EditorApplication.update -= Poll;
            EditorApplication.update += Poll;
            EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
        }

        [MenuItem("Neon Royale/Characters/Unity AI/Smoke Test Panda Locomotion In Play Mode")]
        private static void RunFromMenu()
        {
            Begin();
        }

        private static void Poll()
        {
            if (File.Exists(MarkerPath)
                && !EditorApplication.isCompiling
                && !EditorApplication.isUpdating
                && !EditorApplication.isPlayingOrWillChangePlaymode)
            {
                File.Delete(MarkerPath);
                Begin();
                return;
            }

            if (!SessionState.GetBool(ActiveKey, false) || !EditorApplication.isPlaying)
                return;

            MoveSmokeInstance();
            ProbeSmokeInstance();

            DateTime startTime = ReadStartTime();
            bool hasResult = File.Exists(RuntimeLogPath);
            bool timedOut = (DateTime.UtcNow - startTime).TotalSeconds >= 90d;
            if (hasResult || timedOut)
            {
                EditorApplication.ExitPlaymode();
            }
        }

        private static void Begin()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                return;

            if (File.Exists(RuntimeLogPath))
                File.Delete(RuntimeLogPath);

            SessionState.SetBool(ActiveKey, true);
            SessionState.SetBool(EnteredKey, false);
            SessionState.SetString(StartTimeKey, DateTime.UtcNow.ToString("O"));
            ResetProbeState();
            EditorApplication.EnterPlaymode();
        }

        private static void ResetProbeState()
        {
            smokeAnimator = null;
            sampledRotations = null;
            sampledNormalizedTime = 0f;
            sampleStartTime = 0d;
            normalCombatShotTriggered = false;
            chargedCombatShotTriggered = false;
            reloadTriggered = false;
            reloadBlockedFireVerified = false;
            reloadAmmoStableBeforeCommit = true;
            reloadCommitAmmoVerified = false;
            postReloadShotTriggered = false;
            postReloadFireVerified = false;
            reloadStartMagazine = 0;
            reloadStartReserve = 0;
            damageSmokeInstance = null;
            damageReactionProbe = null;
            eliminationProbe = null;
            damageFeedbackProbe = null;
            lightDamageReactionTriggered = false;
            heavyDamageReactionTriggered = false;
            damageReactionVerified = false;
            eliminationTriggered = false;
            eliminationVerified = false;
            locomotionCameraProbe = null;
            remoteSpatialAudioVerified = false;
            simulatedElapsedSeconds = 0d;
            lastSimulationFrame = -1;
        }

        private static void OnPlayModeStateChanged(PlayModeStateChange state)
        {
            if (!SessionState.GetBool(ActiveKey, false))
                return;

            if (state == PlayModeStateChange.EnteredPlayMode)
            {
                SessionState.SetBool(EnteredKey, true);
                SessionState.SetString(StartTimeKey, DateTime.UtcNow.ToString("O"));
                Application.runInBackground = true;
                Time.timeScale = 1f;
                ResetProbeState();
                lastSimulationFrame = Time.frameCount;
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PandaPrefabPath);
                if (prefab == null)
                {
                    File.WriteAllText(RuntimeLogPath, "FAIL: Gameplay Panda prefab is missing.\n");
                    return;
                }

                GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
                floor.name = "Panda Locomotion Smoke Floor";
                floor.transform.position = new Vector3(0f, -0.1f, 0f);
                floor.transform.localScale = new Vector3(220f, 0.2f, 220f);
                Renderer floorRenderer = floor.GetComponent<Renderer>();
                if (floorRenderer != null)
                    floorRenderer.enabled = false;

                GameObject step = GameObject.CreatePrimitive(PrimitiveType.Cube);
                step.name = "Panda Locomotion Smoke Step";
                step.transform.position = new Vector3(0f, 0.06f, 1.1f);
                step.transform.localScale = new Vector3(4f, 0.12f, 1.2f);
                Renderer stepRenderer = step.GetComponent<Renderer>();
                if (stepRenderer != null)
                    stepRenderer.enabled = false;

                CreateSlopeProbeSurfaces();

                GameObject instance = UnityEngine.Object.Instantiate(prefab, Vector3.zero, Quaternion.identity);
                instance.name = SmokeInstanceName;
                if (instance.GetComponent<LocalPlayerMarker>() == null)
                    instance.AddComponent<LocalPlayerMarker>();

                CharacterRoster roster = AssetDatabase.LoadAssetAtPath<CharacterRoster>(CharacterRosterPath);
                CharacterDefinition pandaDefinition = roster != null ? roster.Get(CharacterId.Panda) : null;
                if (pandaDefinition == null)
                {
                    WriteRuntimeResult("FAIL: Panda definition is missing from the gameplay character roster.");
                    return;
                }

                // Reproduce the same post-instantiation body setup used by SelectedCharacterSpawner.
                CharacterBodyPhysics.Ensure(instance, pandaDefinition);

                GameObject cameraObject = new GameObject(
                    "Panda Locomotion Smoke Camera",
                    typeof(Camera),
                    typeof(ThirdPersonCameraRig));
                locomotionCameraProbe = cameraObject.GetComponent<ThirdPersonCameraRig>();
                locomotionCameraProbe.SetTarget(instance.transform);
                ThirdPersonMotor smokeMotor = instance.GetComponent<ThirdPersonMotor>();
                if (smokeMotor != null)
                    smokeMotor.enabled = false;

                CharacterController smokeController = instance.GetComponent<CharacterController>();
                if (smokeController != null)
                    smokeController.enabled = false;

                Collider stepCollider = step.GetComponent<Collider>();
                if (stepCollider != null)
                {
                    Collider[] characterColliders = instance.GetComponentsInChildren<Collider>(true);
                    for (int i = 0; i < characterColliders.Length; i++)
                    {
                        Collider characterCollider = characterColliders[i];
                        if (characterCollider != null)
                            Physics.IgnoreCollision(characterCollider, stepCollider, true);
                    }
                }

                smokeAnimator = FindSmokeAnimator(instance);
                WeaponLoadout loadout = instance.GetComponent<WeaponLoadout>();
                if (loadout == null
                    || !loadout.GrantWeapon(loadout.ProjectilePrefab, loadout.MuzzleFlashPrefab, LootRarity.Legendary))
                {
                    WriteRuntimeResult("FAIL: Panda could not equip its configured Neon Blaster during the smoke test.");
                }
                else if (loadout.AddReserveAmmo(20) != 20)
                {
                    WriteRuntimeResult("FAIL: Panda could not receive the reserve ammunition required by the reload smoke test.");
                }

                CreateDamageReactionTarget(prefab);

                // Measure the slow-gait window only after prefab setup and weapon binding finish.
                SessionState.SetString(StartTimeKey, DateTime.UtcNow.ToString("O"));
                simulatedElapsedSeconds = 0d;
                lastSimulationFrame = Time.frameCount;

                return;
            }

            if (state != PlayModeStateChange.EnteredEditMode || !SessionState.GetBool(EnteredKey, false))
                return;

            string result = File.Exists(RuntimeLogPath)
                ? File.ReadAllText(RuntimeLogPath).Trim()
                : "FAIL: Runtime audit did not produce a result before timeout.";
            if (result.StartsWith("PASS", StringComparison.Ordinal)
                && (!TryReadMetric(result, "speed", out float speed) || speed <= 0.05f
                    || !TryReadMetric(result, "moveX", out float moveX)
                    || !TryReadMetric(result, "moveY", out float moveY)
                    || new Vector2(moveX, moveY).magnitude <= 0.01f
                    || !TryReadMetric(result, "gaitPlaybackRate", out float gaitPlaybackRate)
                    || gaitPlaybackRate < 0.74f
                    || gaitPlaybackRate > 1.26f))
            {
                result = "FAIL: Animator played, but movement or gait synchronization parameters were invalid. " + result;
            }

            SessionState.EraseBool(ActiveKey);
            SessionState.EraseBool(EnteredKey);
            SessionState.EraseString(StartTimeKey);

            if (result.StartsWith("PASS", StringComparison.Ordinal))
                Debug.Log("Panda Play Mode structural smoke test passed. " + result);
            else
                Debug.LogError("Panda Play Mode structural smoke test failed. " + result);
        }

        private static void MoveSmokeInstance()
        {
            GameObject instance = GameObject.Find(SmokeInstanceName);
            if (instance == null || Time.frameCount == lastSimulationFrame)
                return;

            lastSimulationFrame = Time.frameCount;
            float deltaTime = Mathf.Clamp(Time.deltaTime, 0f, 0.1f);
            simulatedElapsedSeconds += deltaTime;
            float probeSpeed = simulatedElapsedSeconds < SlowGaitProbeDurationSeconds
                ? SlowGaitProbeSpeed
                : 6f;
            Vector3 moveDirection = instance.transform.forward;
            if (IsHeavyVerticalProbeAirborne(simulatedElapsedSeconds))
            {
                moveDirection = (instance.transform.right * 0.92f
                    + instance.transform.forward * 0.2f).normalized;
                probeSpeed = HeavyVerticalProbePlanarSpeed;
            }

            Vector3 nextPosition = instance.transform.position
                + moveDirection * (probeSpeed * deltaTime);
            float surfaceHeight = ResolveSmokeSurfaceHeight(nextPosition.z);
            nextPosition.y = surfaceHeight + ResolveVerticalProbeHeight(simulatedElapsedSeconds);
            instance.transform.position = nextPosition;
        }

        private static float ResolveVerticalProbeHeight(double elapsed)
        {
            float lightHeight = ResolveVerticalArc(
                elapsed,
                LightVerticalProbeStartSeconds,
                LightVerticalProbeDurationSeconds,
                LightVerticalProbeHeightMeters);
            float heavyHeight = ResolveVerticalArc(
                elapsed,
                HeavyVerticalProbeStartSeconds,
                HeavyVerticalProbeDurationSeconds,
                HeavyVerticalProbeHeightMeters);
            return Mathf.Max(lightHeight, heavyHeight);
        }

        private static float ResolveVerticalArc(
            double elapsed,
            double start,
            double duration,
            float height)
        {
            double age = elapsed - start;
            if (age <= 0d || age >= duration)
            {
                return 0f;
            }

            float progress = Mathf.Clamp01((float)(age / duration));
            return 4f * height * progress * (1f - progress);
        }

        private static bool IsHeavyVerticalProbeAirborne(double elapsed)
        {
            double age = elapsed - HeavyVerticalProbeStartSeconds;
            return age > 0d && age < HeavyVerticalProbeDurationSeconds;
        }

        private static void CreateSlopeProbeSurfaces()
        {
            const float thickness = 0.2f;
            float halfThickness = thickness * 0.5f;
            float rampLength = RampEndZ - RampStartZ;
            Quaternion rampRotation = Quaternion.Euler(-RampAngleDegrees, 0f, 0f);
            Vector3 rampNormal = rampRotation * Vector3.up;
            float rampCenterZ = (RampStartZ + RampEndZ) * 0.5f;
            float rampCenterY = -rampNormal.y * halfThickness
                + rampNormal.z / Mathf.Max(0.001f, rampNormal.y)
                * (RampStartZ - rampCenterZ - rampNormal.z * halfThickness);
            CreateHiddenSurface(
                "Panda Locomotion Smoke Uphill Ramp",
                new Vector3(0f, rampCenterY, rampCenterZ),
                new Vector3(
                    ProbeSurfaceWidth,
                    thickness,
                    rampLength / Mathf.Cos(RampAngleDegrees * Mathf.Deg2Rad)),
                rampRotation);

            CreateHiddenSurface(
                "Panda Locomotion Smoke Elevated Approach",
                new Vector3(0f, ElevatedSurfaceY - halfThickness, (RampEndZ + BankStartZ) * 0.5f),
                new Vector3(ProbeSurfaceWidth, thickness, BankStartZ - RampEndZ),
                Quaternion.identity);

            Quaternion bankRotation = Quaternion.Euler(0f, 0f, BankAngleDegrees);
            Vector3 bankNormal = bankRotation * Vector3.up;
            float bankCenterY = ElevatedSurfaceY - halfThickness / Mathf.Max(0.001f, bankNormal.y);
            CreateHiddenSurface(
                "Panda Locomotion Smoke Cross Slope",
                new Vector3(0f, bankCenterY, (BankStartZ + BankEndZ) * 0.5f),
                new Vector3(
                    ProbeSurfaceWidth / Mathf.Cos(BankAngleDegrees * Mathf.Deg2Rad),
                    thickness,
                    BankEndZ - BankStartZ),
                bankRotation);

            CreateHiddenSurface(
                "Panda Locomotion Smoke Elevated Exit",
                new Vector3(
                    0f,
                    ElevatedSurfaceY - halfThickness,
                    (BankEndZ + ElevatedExitEndZ) * 0.5f),
                new Vector3(ProbeSurfaceWidth, thickness, ElevatedExitEndZ - BankEndZ),
                Quaternion.identity);
        }

        private static void CreateHiddenSurface(
            string surfaceName,
            Vector3 position,
            Vector3 scale,
            Quaternion rotation)
        {
            GameObject surface = GameObject.CreatePrimitive(PrimitiveType.Cube);
            surface.name = surfaceName;
            surface.transform.SetPositionAndRotation(position, rotation);
            surface.transform.localScale = scale;
            Renderer renderer = surface.GetComponent<Renderer>();
            if (renderer != null)
            {
                renderer.enabled = false;
            }
        }

        private static float ResolveSmokeSurfaceHeight(float forwardPosition)
        {
            if (forwardPosition <= RampStartZ)
            {
                return 0f;
            }

            if (forwardPosition < RampEndZ)
            {
                return Mathf.Tan(RampAngleDegrees * Mathf.Deg2Rad)
                    * (forwardPosition - RampStartZ);
            }

            return ElevatedSurfaceY;
        }

        private static void ProbeSmokeInstance()
        {
            if (File.Exists(RuntimeLogPath))
                return;

            GameObject instance = GameObject.Find(SmokeInstanceName);
            double elapsed = simulatedElapsedSeconds;
            if (instance == null)
            {
                if (elapsed >= 1d)
                    WriteRuntimeResult("FAIL: Panda smoke instance was destroyed before its Animator could be sampled.");
                return;
            }

            DriveCombatAnimationProbe(instance, elapsed);
            DriveDamageReactionProbe(instance, elapsed);

            if (smokeAnimator == null)
                smokeAnimator = FindSmokeAnimator(instance);

            if (smokeAnimator == null)
            {
                if (elapsed >= 2d)
                {
                    PandaUnityAIPlayableVisual visual = instance.GetComponent<PandaUnityAIPlayableVisual>();
                    string visualStatus = visual == null ? "missing" : "present";
                    WriteRuntimeResult(
                        $"FAIL: Panda has no active Animator with a controller after installation; playableVisual={visualStatus}.");
                }
                return;
            }

            if (!smokeAnimator.isActiveAndEnabled || !smokeAnimator.isInitialized)
                return;

            if (sampledRotations == null)
            {
                AnimatorClipInfo[] clips = smokeAnimator.GetCurrentAnimatorClipInfo(0);
                if (clips.Length == 0 || clips[0].clip == null)
                    return;

                sampledRotations = new Dictionary<string, Quaternion>();
                for (int i = 0; i < SampleBonePaths.Length; i++)
                {
                    Transform bone = smokeAnimator.transform.Find(SampleBonePaths[i]);
                    if (bone != null)
                        sampledRotations[SampleBonePaths[i]] = bone.localRotation;
                }

                sampleStartTime = EditorApplication.timeSinceStartup;
                sampledNormalizedTime = smokeAnimator.GetCurrentAnimatorStateInfo(0).normalizedTime;
                return;
            }

            if (EditorApplication.timeSinceStartup - sampleStartTime < 0.75d)
                return;

            PandaVerticalLocomotionPolish verticalStabilityProbe =
                smokeAnimator.GetComponent<PandaVerticalLocomotionPolish>();
            bool airbornePoseStillActive = verticalStabilityProbe != null
                && (verticalStabilityProbe.CurrentPhase == PandaVerticalMotionPhase.Takeoff
                    || verticalStabilityProbe.CurrentPhase == PandaVerticalMotionPhase.Ascending
                    || verticalStabilityProbe.CurrentPhase == PandaVerticalMotionPhase.Apex
                    || verticalStabilityProbe.CurrentPhase == PandaVerticalMotionPhase.Falling);
            if (airbornePoseStillActive && elapsed < SmokeValidationTimeoutSeconds)
                return;

            Rig activeWeaponRig = FindWeaponRig(smokeAnimator);
            if ((activeWeaponRig == null || activeWeaponRig.weight < 0.78f) && elapsed < 7d)
                return;

            int movingBones = 0;
            foreach (KeyValuePair<string, Quaternion> sample in sampledRotations)
            {
                Transform bone = smokeAnimator.transform.Find(sample.Key);
                if (bone != null && Quaternion.Angle(sample.Value, bone.localRotation) > 0.03f)
                    movingBones++;
            }

            AnimatorClipInfo[] currentClips = smokeAnimator.GetCurrentAnimatorClipInfo(0);
            AnimationClip dominantClip = null;
            float dominantWeight = -1f;
            for (int i = 0; i < currentClips.Length; i++)
            {
                if (currentClips[i].clip != null && currentClips[i].weight > dominantWeight)
                {
                    dominantClip = currentClips[i].clip;
                    dominantWeight = currentClips[i].weight;
                }
            }

            float speed = smokeAnimator.GetFloat("Speed");
            float moveX = smokeAnimator.GetFloat("MoveX");
            float moveY = smokeAnimator.GetFloat("MoveY");
            bool gaitParametersReady = HasFloatParameter(smokeAnimator, "GaitPlaybackRate")
                && HasFloatParameter(smokeAnimator, "Acceleration")
                && HasFloatParameter(smokeAnimator, "DirectionChange");
            float gaitPlaybackRate = gaitParametersReady
                ? smokeAnimator.GetFloat("GaitPlaybackRate")
                : float.NaN;
            PandaMeshyAnimatorDriver gaitDriver = smokeAnimator.GetComponent<PandaMeshyAnimatorDriver>();
            bool slowGaitReady = gaitDriver != null && gaitDriver.HasObservedResponsiveSlowGait;
            float physicalNormalizedSpeed = gaitDriver != null
                ? gaitDriver.CurrentPhysicalNormalizedSpeed
                : float.NaN;
            float animationBlendSpeed = gaitDriver != null
                ? gaitDriver.CurrentAnimationBlendSpeed
                : float.NaN;
            float peakSlowGaitBlendAdvantage = gaitDriver != null
                ? gaitDriver.PeakSlowGaitBlendAdvantage
                : 0f;
            float minimumSlowGaitPlaybackRate = gaitDriver != null
                ? gaitDriver.MinimumObservedSlowGaitPlaybackRate
                : float.NaN;
            PandaWeaponActionPolish weaponAction = smokeAnimator.GetComponent<PandaWeaponActionPolish>();
            bool weaponActionReady = weaponAction != null
                && weaponAction.IsWeaponSubscribed
                && weaponAction.HasObservedShot
                && weaponAction.HasObservedChargePose
                && weaponAction.HasObservedReloadPose
                && weaponAction.HasObservedReloadCommit
                && weaponAction.HasObservedReloadComplete
                && weaponAction.ObservedShotCount >= 3
                && weaponAction.ObservedReloadCount >= 1
                && weaponAction.MaximumObservedDamageMultiplier >= 12
                && weaponAction.PeakBodyRecoilDegrees >= 1f
                && weaponAction.PeakReloadWeaponOffsetMeters >= 0.04f;
            PandaFootstepFeedback footstepFeedback = smokeAnimator.GetComponent<PandaFootstepFeedback>();
            bool footstepFeedbackReady = TryProbeFootstepFeedback(
                footstepFeedback,
                locomotionCameraProbe,
                out string footstepFeedbackDetails);
            bool verticalLocomotionReady = TryProbeVerticalLocomotion(
                out string verticalLocomotionDetails);
            bool reloadTimingReady = reloadTriggered
                && reloadBlockedFireVerified
                && reloadAmmoStableBeforeCommit
                && reloadCommitAmmoVerified
                && postReloadShotTriggered
                && postReloadFireVerified;
            bool damageResponseReady = TryProbeDamageReaction(out string damageReactionDetails);
            string controllerName = smokeAnimator.runtimeAnimatorController != null
                ? smokeAnimator.runtimeAnimatorController.name
                : "none";
            AnimatorStateInfo stateInfo = smokeAnimator.GetCurrentAnimatorStateInfo(0);
            bool weaponReady = TryProbeWeaponGrip(
                instance,
                out int rigLayerCount,
                out float rightGripGap,
                out float leftGripGap,
                out string gripDetails);
            bool terrainIKReady = TryProbeTerrainIK(
                out int plantedFeet,
                out int lockedFeet,
                out float terrainRigWeight,
                out float pelvisOffset,
                out float peakPelvisAdjustment,
                out float peakTerrainElevation,
                out float peakFootConstraintWeight,
                out float peakFlatGroundFootConstraintWeight,
                out bool observedFlatGround,
                out bool observedFootLock,
                out float peakFootLockWeight,
                out float peakPreventedFootSlip,
                out float peakAdaptiveStrideCorrection,
                out float peakLockedFootDrift,
                out string terrainDetails);
            bool slopeLocomotionReady = TryProbeSlopeLocomotion(
                out string slopeLocomotionDetails);
            bool visualReady = TryProbeRenderableVisual(
                instance,
                locomotionCameraProbe != null ? locomotionCameraProbe.GetComponent<Camera>() : null,
                out string visualDetails);
            if ((movingBones == 0
                || !visualReady
                || !weaponReady
                || !terrainIKReady
                || !slopeLocomotionReady
                || !slowGaitReady
                || !weaponActionReady
                || !reloadTimingReady
                || !damageResponseReady
                || !footstepFeedbackReady
                || !verticalLocomotionReady) && elapsed < SmokeValidationTimeoutSeconds)
            {
                return;
            }

            string result =
                $"Animator={smokeAnimator.name}, controller={controllerName}, " +
                $"clip={dominantClip?.name ?? "none"}, movingBones={movingBones}, " +
                $"normalizedStart={sampledNormalizedTime.ToString("0.000", CultureInfo.InvariantCulture)}, " +
                $"normalizedEnd={stateInfo.normalizedTime.ToString("0.000", CultureInfo.InvariantCulture)}, " +
                $"animatorSpeed={smokeAnimator.speed.ToString("0.000", CultureInfo.InvariantCulture)}, " +
                $"timeScale={Time.timeScale.ToString("0.000", CultureInfo.InvariantCulture)}, " +
                $"updateMode={smokeAnimator.updateMode}, " +
                $"speed={speed.ToString("0.000", CultureInfo.InvariantCulture)}, " +
                $"moveX={moveX.ToString("0.000", CultureInfo.InvariantCulture)}, " +
                $"moveY={moveY.ToString("0.000", CultureInfo.InvariantCulture)}, " +
                $"visualReady={visualReady}, " +
                $"gaitPlaybackRate={gaitPlaybackRate.ToString("0.000", CultureInfo.InvariantCulture)}, " +
                $"gaitParametersReady={gaitParametersReady}, " +
                $"slowGaitReady={slowGaitReady}, " +
                $"physicalNormalizedSpeed={physicalNormalizedSpeed.ToString("0.000", CultureInfo.InvariantCulture)}, " +
                $"animationBlendSpeed={animationBlendSpeed.ToString("0.000", CultureInfo.InvariantCulture)}, " +
                $"peakSlowGaitBlendAdvantage={peakSlowGaitBlendAdvantage.ToString("0.000", CultureInfo.InvariantCulture)}, " +
                $"minimumSlowGaitPlaybackRate={minimumSlowGaitPlaybackRate.ToString("0.000", CultureInfo.InvariantCulture)}, " +
                $"weaponReady={weaponReady}, terrainIKReady={terrainIKReady}, " +
                $"slopeLocomotionReady={slopeLocomotionReady}, " +
                $"weaponActionReady={weaponActionReady}, " +
                $"combatShots={(weaponAction != null ? weaponAction.ObservedShotCount : 0)}, " +
                $"maximumCombatMultiplier={(weaponAction != null ? weaponAction.MaximumObservedDamageMultiplier : 0)}, " +
                $"peakBodyRecoil={(weaponAction != null ? weaponAction.PeakBodyRecoilDegrees : 0f).ToString("0.000", CultureInfo.InvariantCulture)}, " +
                $"observedChargePose={(weaponAction != null && weaponAction.HasObservedChargePose)}, " +
                $"reloadTimingReady={reloadTimingReady}, " +
                $"reloadBlockedFire={reloadBlockedFireVerified}, " +
                $"reloadAmmoStableBeforeCommit={reloadAmmoStableBeforeCommit}, " +
                $"reloadStartAmmo={reloadStartMagazine}/{reloadStartReserve}, " +
                $"reloadCommitAmmoVerified={reloadCommitAmmoVerified}, " +
                $"postReloadFireVerified={postReloadFireVerified}, " +
                $"reloadCount={(weaponAction != null ? weaponAction.ObservedReloadCount : 0)}, " +
                $"peakReloadWeaponOffset={(weaponAction != null ? weaponAction.PeakReloadWeaponOffsetMeters : 0f).ToString("0.000", CultureInfo.InvariantCulture)}, " +
                $"damageResponseReady={damageResponseReady}, " +
                $"verticalLocomotionReady={verticalLocomotionReady}, " +
                $"footstepFeedbackReady={footstepFeedbackReady}, " +
                $"footstepCount={(footstepFeedback != null ? footstepFeedback.ObservedFootstepCount : 0)}, " +
                $"landingFeedbackCount={(footstepFeedback != null ? footstepFeedback.ObservedLandingCount : 0)}, " +
                $"lastFootstepIntensity={(footstepFeedback != null ? footstepFeedback.LastFootstepIntensity : 0f).ToString("0.000", CultureInfo.InvariantCulture)}, " +
                $"lastLandingIntensity={(footstepFeedback != null ? footstepFeedback.LastLandingIntensity : 0f).ToString("0.000", CultureInfo.InvariantCulture)}, " +
                $"armed={smokeAnimator.GetBool(ArmedHash)}, rigLayers={rigLayerCount}, " +
                $"rightGripGap={rightGripGap.ToString("0.000", CultureInfo.InvariantCulture)}, " +
                $"leftGripGap={leftGripGap.ToString("0.000", CultureInfo.InvariantCulture)}, " +
                $"plantedFeet={plantedFeet}, " +
                $"lockedFeet={lockedFeet}, " +
                $"terrainRigWeight={terrainRigWeight.ToString("0.000", CultureInfo.InvariantCulture)}, " +
                $"pelvisOffset={pelvisOffset.ToString("0.000", CultureInfo.InvariantCulture)}, " +
                $"peakPelvisAdjustment={peakPelvisAdjustment.ToString("0.000", CultureInfo.InvariantCulture)}, " +
                $"peakTerrainElevation={peakTerrainElevation.ToString("0.000", CultureInfo.InvariantCulture)}, " +
                $"peakFootConstraintWeight={peakFootConstraintWeight.ToString("0.000", CultureInfo.InvariantCulture)}, " +
                $"peakFlatGroundFootConstraintWeight={peakFlatGroundFootConstraintWeight.ToString("0.000", CultureInfo.InvariantCulture)}, " +
                $"observedFlatGround={observedFlatGround}, " +
                $"observedFootLock={observedFootLock}, " +
                $"peakFootLockWeight={peakFootLockWeight.ToString("0.000", CultureInfo.InvariantCulture)}, " +
                $"peakPreventedFootSlip={peakPreventedFootSlip.ToString("0.000", CultureInfo.InvariantCulture)}, " +
                $"peakAdaptiveStrideCorrection={peakAdaptiveStrideCorrection.ToString("0.000000", CultureInfo.InvariantCulture)}, " +
                $"peakLockedFootDrift={peakLockedFootDrift.ToString("0.000", CultureInfo.InvariantCulture)}, " +
                $"rootPosition={FormatVector(instance.transform.position)}, " +
                visualDetails + ", " + gripDetails + ", " + terrainDetails + ", " + slopeLocomotionDetails + ", " +
                verticalLocomotionDetails + ", " + damageReactionDetails + ", " + footstepFeedbackDetails;
            bool passed = movingBones > 0
                && visualReady
                && weaponReady
                && terrainIKReady
                && slopeLocomotionReady
                && weaponActionReady
                && reloadTimingReady
                && damageResponseReady
                && verticalLocomotionReady
                && footstepFeedbackReady
                && gaitParametersReady
                && slowGaitReady
                && peakSlowGaitBlendAdvantage >= 0.025f
                && minimumSlowGaitPlaybackRate >= 0.35f
                && minimumSlowGaitPlaybackRate <= 0.72f
                && gaitPlaybackRate >= 0.74f
                && gaitPlaybackRate <= 1.26f;
            WriteRuntimeResult(passed
                ? "PASS: " + result
                : "FAIL: Panda visual, locomotion, vertical phases, slope posture, terrain IK, footstep feedback, weapon grip or combat action did not become structurally valid. " + result);
        }

        private static bool TryProbeVerticalLocomotion(out string details)
        {
            if (smokeAnimator == null)
            {
                details = "verticalLocomotion=unavailable";
                return false;
            }

            PandaVerticalLocomotionPolish vertical =
                smokeAnimator.GetComponent<PandaVerticalLocomotionPolish>();
            PandaMeshyAnimatorDriver driver = smokeAnimator.GetComponent<PandaMeshyAnimatorDriver>();
            details = vertical == null
                ? "verticalLocomotion=missing"
                : $"verticalLocomotion=active, verticalPhase={vertical.CurrentPhase}, " +
                    $"takeoffObserved={vertical.HasObservedTakeoff}, " +
                    $"ascentObserved={vertical.HasObservedAscent}, " +
                    $"apexObserved={vertical.HasObservedApex}, " +
                    $"fallObserved={vertical.HasObservedFall}, " +
                    $"landingCount={vertical.ObservedLandingCount}, " +
                    $"landingImpact={vertical.LastLandingImpact.ToString("0.000", CultureInfo.InvariantCulture)}, " +
                    $"landingIntensity={vertical.CurrentLandingIntensity}, " +
                    $"landingDirection={vertical.LastLandingDirectionKind}, " +
                    $"landingDirectionVector={FormatVector2(vertical.LastLandingDirection)}, " +
                    $"landingPlanarSpeed={vertical.LastLandingPlanarSpeedMetersPerSecond.ToString("0.000", CultureInfo.InvariantCulture)}, " +
                    $"lightLandingObserved={vertical.HasObservedLightLanding}, " +
                    $"heavyLandingObserved={vertical.HasObservedHeavyLanding}, " +
                    $"directionalLandingObserved={vertical.HasObservedDirectionalLanding}, " +
                    $"lateralLandingObserved={vertical.HasObservedLateralLanding}, " +
                    $"driverLightLandings={(driver != null ? driver.ObservedLightLandingCount : 0)}, " +
                    $"driverHeavyLandings={(driver != null ? driver.ObservedHeavyLandingCount : 0)}, " +
                    $"rollRecoveryObserved={vertical.HasObservedRollReadyRecovery}, " +
                    $"driverRollRecoveries={(driver != null ? driver.ObservedRollRecoveryCount : 0)}, " +
                    $"peakDownwardSpeed={vertical.PeakDownwardSpeed.ToString("0.000", CultureInfo.InvariantCulture)}, " +
                    $"peakBodyAngle={vertical.PeakAbsoluteBodyAngleDegrees.ToString("0.000", CultureInfo.InvariantCulture)}, " +
                    $"peakDirectionalLandingAngle={vertical.PeakDirectionalLandingAngleDegrees.ToString("0.000", CultureInfo.InvariantCulture)}, " +
                    $"footIkRelease={vertical.HasObservedFootIkRelease}, " +
                    $"footIkReacquire={vertical.HasObservedFootIkReacquire}, " +
                    $"rollFootIkRelease={vertical.HasObservedRollFootIkRelease}, " +
                    $"rollFootIkReacquire={vertical.HasObservedRollFootIkReacquire}";
            return vertical != null
                && vertical.isActiveAndEnabled
                && vertical.IsRigReady
                && vertical.IsDirectionalLandingReady
                && vertical.HasObservedTakeoff
                && vertical.HasObservedAscent
                && vertical.HasObservedApex
                && vertical.HasObservedFall
                && vertical.ObservedLandingCount >= 2
                && vertical.HasObservedLightLanding
                && vertical.HasObservedHeavyLanding
                && vertical.HasObservedRollReadyRecovery
                && vertical.HasObservedDirectionalLanding
                && vertical.HasObservedLateralLanding
                && vertical.HasObservedFootIkRelease
                && vertical.HasObservedFootIkReacquire
                && vertical.HasObservedRollFootIkRelease
                && vertical.HasObservedRollFootIkReacquire
                && vertical.PeakDownwardSpeed >= 9f
                && vertical.PeakAbsoluteBodyAngleDegrees >= 0.75f
                && driver != null
                && driver.ObservedLightLandingCount >= 1
                && driver.ObservedHeavyLandingCount >= 1
                && driver.ObservedRollRecoveryCount >= 1
                && driver.HasObservedDirectionalLanding;
        }

        private static bool TryProbeRenderableVisual(
            GameObject instance,
            Camera gameplayCamera,
            out string details)
        {
            PandaUnityAIPlayableVisual playableVisual = instance != null
                ? instance.GetComponent<PandaUnityAIPlayableVisual>()
                : null;
            if (playableVisual == null)
            {
                details = "visual=missingPlayableVisual";
                return false;
            }

            if (!playableVisual.TryGetRenderableVisualBounds(
                    out Bounds bounds,
                    out int rendererCount,
                    out string visualError))
            {
                details = "visual=notRenderable, visualError=" + visualError;
                return false;
            }

            GameObject animatedInstance = playableVisual.ActiveAnimatedInstance;
            if (animatedInstance == null || !animatedInstance.activeInHierarchy)
            {
                details = "visual=missingAnimatedInstance";
                return false;
            }

            Renderer[] renderers = animatedInstance.GetComponentsInChildren<Renderer>(true);
            int baseRendererCount = 0;
            int cameraLayerRendererCount = 0;
            bool cameraFrustumContainsVisual = false;
            Plane[] cameraPlanes = gameplayCamera != null
                ? GeometryUtility.CalculateFrustumPlanes(gameplayCamera)
                : null;
            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer renderer = renderers[i];
                if (renderer == null
                    || !renderer.enabled
                    || renderer.forceRenderingOff
                    || !renderer.gameObject.activeInHierarchy)
                {
                    continue;
                }

                bool hasMesh = renderer is SkinnedMeshRenderer skinnedRenderer
                    ? skinnedRenderer.sharedMesh != null
                    : renderer is MeshRenderer meshRenderer
                        && meshRenderer.GetComponent<MeshFilter>() != null
                        && meshRenderer.GetComponent<MeshFilter>().sharedMesh != null;
                if (!hasMesh)
                {
                    continue;
                }

                baseRendererCount++;
                if (gameplayCamera != null
                    && (gameplayCamera.cullingMask & (1 << renderer.gameObject.layer)) != 0)
                {
                    cameraLayerRendererCount++;
                    cameraFrustumContainsVisual |= GeometryUtility.TestPlanesAABB(cameraPlanes, renderer.bounds);
                }
            }

            float height = bounds.size.y;
            float groundGap = Mathf.Abs(bounds.min.y - instance.transform.position.y);
            bool heightReady = height >= 1.45f && height <= 2.10f;
            bool groundReady = groundGap <= 0.28f;
            bool cameraReady = gameplayCamera != null
                && cameraLayerRendererCount > 0
                && cameraFrustumContainsVisual;
            details =
                $"visual=renderable, visibleRenderers={rendererCount}, baseRenderers={baseRendererCount}, " +
                $"visualHeight={height.ToString("0.000", CultureInfo.InvariantCulture)}, " +
                $"groundGap={groundGap.ToString("0.000", CultureInfo.InvariantCulture)}, " +
                $"visualScale={FormatVector(animatedInstance.transform.lossyScale)}, " +
                $"cameraLayerRenderers={cameraLayerRendererCount}, cameraFrustum={cameraFrustumContainsVisual}";
            return rendererCount > 0
                && baseRendererCount > 0
                && heightReady
                && groundReady
                && cameraReady;
        }

        private static bool TryProbeFootstepFeedback(
            PandaFootstepFeedback feedback,
            ThirdPersonCameraRig cameraFeedback,
            out string details)
        {
            details = feedback == null
                ? "footstepFeedback=missing"
                : $"footstepFeedback=active, footPlantSubscribed={feedback.IsFootPlantSubscribed}, " +
                    $"localOwnership={feedback.IsLocalPlayerFeedback}, " +
                    $"leftFootObserved={feedback.HasObservedLeftFoot}, " +
                    $"rightFootObserved={feedback.HasObservedRightFoot}, " +
                    $"runStepObserved={feedback.HasObservedRunStep}, " +
                    $"surface={feedback.LastSurfaceKind}, " +
                    $"audioReady={feedback.HasRuntimeAudioSource}, " +
                    $"particlesReady={feedback.HasParticlePool}, " +
                    $"localAudioBlendReady={!feedback.UsesSpatialAudioForRemoteCharacters}, " +
                    $"remoteSpatialAudio={remoteSpatialAudioVerified}, " +
                    $"landingDirection={FormatVector2(feedback.LastLandingDirection)}, " +
                    $"directionalLandingFeedback={feedback.HasObservedDirectionalLandingFeedback}, " +
                    $"cameraImpulseCount={(cameraFeedback != null ? cameraFeedback.ObservedLocomotionImpulseCount : 0)}, " +
                    $"cameraStepObserved={cameraFeedback?.HasObservedStepLocomotionImpulse ?? false}, " +
                    $"cameraLandingObserved={cameraFeedback?.HasObservedLandingLocomotionImpulse ?? false}, " +
                    $"cameraDirectionalLandingObserved={cameraFeedback?.HasObservedDirectionalLandingImpulse ?? false}";
            return feedback != null
                && feedback.isActiveAndEnabled
                && feedback.IsFootPlantSubscribed
                && feedback.HasRuntimeAudioSource
                && feedback.HasParticlePool
                && feedback.IsLocalPlayerFeedback
                && !feedback.UsesSpatialAudioForRemoteCharacters
                && remoteSpatialAudioVerified
                && feedback.ObservedFootstepCount >= 2
                && feedback.HasObservedLeftFoot
                && feedback.HasObservedRightFoot
                && feedback.HasObservedRunStep
                && feedback.ObservedLandingCount >= 2
                && feedback.HasObservedDirectionalLandingFeedback
                && feedback.LastFootstepIntensity > 0.1f
                && feedback.LastLandingIntensity > 0.35f
                && cameraFeedback != null
                && cameraFeedback.ObservedLocomotionImpulseCount >= 2
                && cameraFeedback.HasObservedStepLocomotionImpulse
                && cameraFeedback.HasObservedLandingLocomotionImpulse
                && cameraFeedback.HasObservedDirectionalLandingImpulse;
        }

        private static void DriveCombatAnimationProbe(GameObject instance, double elapsed)
        {
            WeaponLoadout loadout = instance.GetComponent<WeaponLoadout>();
            EnergyWeapon weapon = instance.GetComponent<EnergyWeapon>();
            WeaponVisualController visual = instance.GetComponent<WeaponVisualController>();
            if (loadout == null || weapon == null || visual == null || !loadout.HasWeapon)
            {
                return;
            }

            Vector3 targetPoint = instance.transform.position
                + instance.transform.forward * 18f
                + instance.transform.up * 1.1f;
            if (!normalCombatShotTriggered && elapsed >= 1.45d)
            {
                normalCombatShotTriggered = weapon.TryFireAt(targetPoint, 0f, 1);
            }

            if (elapsed >= 1.72d && elapsed < 2.42d && !chargedCombatShotTriggered)
            {
                float previewSeconds = Mathf.Lerp(1f, 3f, Mathf.InverseLerp(1.72f, 2.42f, (float)elapsed));
                int previewMultiplier = previewSeconds >= 2.55f ? 12 : previewSeconds >= 1.75f ? 8 : 4;
                visual.SetExternalChargePreview(true, previewSeconds, previewMultiplier);
            }

            if (!chargedCombatShotTriggered && elapsed >= 2.42d)
            {
                visual.SetExternalChargePreview(false, 0f, 1);
                chargedCombatShotTriggered = weapon.TryFireAt(targetPoint, 0f, 12);
            }

            if (chargedCombatShotTriggered && !reloadTriggered && elapsed >= 2.78d)
            {
                reloadStartMagazine = loadout.CurrentMagazineAmmo;
                reloadStartReserve = loadout.ReserveAmmo;
                reloadTriggered = weapon.TryStartReload();
            }

            if (reloadTriggered && weapon.IsReloading && !weapon.ReloadAmmoCommitted)
            {
                reloadAmmoStableBeforeCommit &= loadout.CurrentMagazineAmmo == reloadStartMagazine
                    && loadout.ReserveAmmo == reloadStartReserve;
                if (!reloadBlockedFireVerified && weapon.ReloadProgress >= 0.16f)
                {
                    int magazineBeforeBlockedShot = loadout.CurrentMagazineAmmo;
                    reloadBlockedFireVerified = !weapon.TryFireAt(targetPoint, 0f, 1)
                        && loadout.CurrentMagazineAmmo == magazineBeforeBlockedShot;
                }
            }

            if (reloadTriggered && weapon.ReloadAmmoCommitted && !reloadCommitAmmoVerified)
            {
                int expectedLoaded = Mathf.Min(
                    loadout.MaxMagazineAmmo - reloadStartMagazine,
                    reloadStartReserve);
                reloadCommitAmmoVerified = weapon.LastReloadedRounds == expectedLoaded
                    && loadout.CurrentMagazineAmmo == reloadStartMagazine + expectedLoaded
                    && loadout.ReserveAmmo == reloadStartReserve - expectedLoaded;
            }

            if (reloadTriggered
                && reloadCommitAmmoVerified
                && !weapon.IsReloading
                && !postReloadShotTriggered)
            {
                int magazineBeforeShot = loadout.CurrentMagazineAmmo;
                postReloadShotTriggered = weapon.TryFireAt(targetPoint, 0f, 1);
                postReloadFireVerified = postReloadShotTriggered
                    && loadout.CurrentMagazineAmmo == magazineBeforeShot - 1;
            }
        }

        private static void CreateDamageReactionTarget(GameObject prefab)
        {
            damageSmokeInstance = UnityEngine.Object.Instantiate(
                prefab,
                new Vector3(4f, 0f, 0f),
                Quaternion.identity);
            damageSmokeInstance.name = DamageSmokeInstanceName;
            LocalPlayerMarker localMarker = damageSmokeInstance.GetComponent<LocalPlayerMarker>();
            if (localMarker != null)
                UnityEngine.Object.Destroy(localMarker);

            ThirdPersonMotor motor = damageSmokeInstance.GetComponent<ThirdPersonMotor>();
            if (motor != null)
                motor.enabled = false;

            CharacterController controller = damageSmokeInstance.GetComponent<CharacterController>();
            if (controller != null)
                controller.enabled = false;

            WeaponLoadout loadout = damageSmokeInstance.GetComponent<WeaponLoadout>();
            if (loadout == null
                || !loadout.GrantWeapon(
                    loadout.ProjectilePrefab,
                    loadout.MuzzleFlashPrefab,
                    LootRarity.Epic,
                    9))
            {
                WriteRuntimeResult("FAIL: Damage-reaction smoke target could not equip its Neon Blaster.");
            }
        }

        private static void DriveDamageReactionProbe(GameObject attacker, double elapsed)
        {
            if (damageSmokeInstance == null)
            {
                return;
            }

            SimpleHealth health = damageSmokeInstance.GetComponent<SimpleHealth>();
            Animator animator = FindSmokeAnimator(damageSmokeInstance);
            PandaFootstepFeedback remoteFootstepFeedback = animator != null
                ? animator.GetComponent<PandaFootstepFeedback>()
                : null;
            remoteSpatialAudioVerified |= remoteFootstepFeedback != null
                && remoteFootstepFeedback.UsesSpatialAudioForRemoteCharacters;
            damageReactionProbe ??= animator != null
                ? animator.GetComponent<PandaDamageReactionPolish>()
                : null;
            eliminationProbe ??= damageSmokeInstance.GetComponent<CombatantEliminationController>();
            damageFeedbackProbe ??= damageSmokeInstance.GetComponent<CombatantDamageFeedback>();
            if (health == null || damageReactionProbe == null || eliminationProbe == null || damageFeedbackProbe == null)
            {
                return;
            }

            Vector3 impactPoint = damageSmokeInstance.transform.position + Vector3.up * 1.15f;
            Vector3 frontalProjectileDirection = -damageSmokeInstance.transform.forward;
            if (!lightDamageReactionTriggered && elapsed >= 4.7d)
            {
                lightDamageReactionTriggered = health.ApplyDamage(
                    12f,
                    attacker,
                    impactPoint,
                    frontalProjectileDirection,
                    1,
                    "TORSO",
                    false) > 0f;
            }

            if (lightDamageReactionTriggered
                && !heavyDamageReactionTriggered
                && elapsed >= 4.98d)
            {
                Vector3 sideDirection = damageSmokeInstance.transform.right;
                heavyDamageReactionTriggered = health.ApplyDamage(
                    24f,
                    attacker,
                    impactPoint,
                    sideDirection,
                    4,
                    "CABEZA",
                    true) > 0f;
            }

            if (heavyDamageReactionTriggered && elapsed >= 5.2d)
            {
                damageReactionVerified = damageReactionProbe.ObservedDamageCount >= 2
                    && damageReactionProbe.HasObservedDirectionalReaction
                    && damageReactionProbe.HasObservedHeavyReaction
                    && damageReactionProbe.PeakReactionDegrees >= 1f
                    && damageReactionProbe.LastReactionStrength >= 0.2f;
            }

            if (damageReactionVerified && !eliminationTriggered && elapsed >= 5.42d)
            {
                eliminationTriggered = health.ApplyDamage(
                    999f,
                    attacker,
                    impactPoint,
                    frontalProjectileDirection,
                    12,
                    "TORSO",
                    false) > 0f;
            }

            if (eliminationTriggered && elapsed >= 5.58d)
            {
                WeaponLoadout loadout = damageSmokeInstance.GetComponent<WeaponLoadout>();
                eliminationVerified |= !health.IsAlive
                    && damageSmokeInstance.activeInHierarchy
                    && eliminationProbe.HasHandledElimination
                    && eliminationProbe.DroppedWeapon != null
                    && eliminationProbe.DroppedWeapon.MagazineAmmo == 9
                    && loadout != null
                    && !loadout.HasWeapon
                    && damageReactionProbe.HasObservedElimination
                    && damageReactionProbe.CurrentDeathBlend > 0.01f;
            }
        }

        private static bool TryProbeDamageReaction(out string details)
        {
            string direction = damageReactionProbe != null
                ? damageReactionProbe.LastImpactDirectionLabel
                : "NONE";
            details =
                $"damageReactionTriggered={lightDamageReactionTriggered && heavyDamageReactionTriggered}, " +
                $"damageReactionVerified={damageReactionVerified}, " +
                $"observedDamageCount={(damageReactionProbe != null ? damageReactionProbe.ObservedDamageCount : 0)}, " +
                $"lastImpactDirection={direction}, " +
                $"peakDamageReaction={(damageReactionProbe != null ? damageReactionProbe.PeakReactionDegrees : 0f).ToString("0.000", CultureInfo.InvariantCulture)}, " +
                $"eliminationTriggered={eliminationTriggered}, " +
                $"eliminationVerified={eliminationVerified}, " +
                $"deathBlend={(damageReactionProbe != null ? damageReactionProbe.CurrentDeathBlend : 0f).ToString("0.000", CultureInfo.InvariantCulture)}, " +
                $"weaponDropped={(eliminationProbe != null && eliminationProbe.DroppedWeapon != null)}, " +
                $"damageFeedbackCount={(damageFeedbackProbe != null ? damageFeedbackProbe.ObservedFeedbackCount : 0)}, " +
                $"heavyDamageFeedback={(damageFeedbackProbe != null && damageFeedbackProbe.HasObservedHeavyFeedback)}, " +
                $"eliminationDamageFeedback={(damageFeedbackProbe != null && damageFeedbackProbe.HasObservedEliminationFeedback)}, " +
                $"damageFeedbackSeverity={(damageFeedbackProbe != null ? damageFeedbackProbe.LastFeedbackSeverity : 0f).ToString("0.000", CultureInfo.InvariantCulture)}, " +
                $"damageFeedbackAudioReady={(damageFeedbackProbe != null && damageFeedbackProbe.HasRuntimeAudioSource)}";
            bool audiovisualFeedbackReady = damageFeedbackProbe != null
                && damageFeedbackProbe.ObservedFeedbackCount >= 3
                && damageFeedbackProbe.HasObservedHeavyFeedback
                && damageFeedbackProbe.HasObservedEliminationFeedback
                && damageFeedbackProbe.LastFeedbackSeverity >= 0.95f
                && damageFeedbackProbe.HasRuntimeAudioSource;
            return damageReactionVerified && eliminationVerified && audiovisualFeedbackReady;
        }

        private static bool TryProbeWeaponGrip(
            GameObject instance,
            out int rigLayerCount,
            out float rightGripGap,
            out float leftGripGap,
            out string gripDetails)
        {
            rigLayerCount = 0;
            rightGripGap = float.PositiveInfinity;
            leftGripGap = float.PositiveInfinity;
            gripDetails = "gripDetails=unavailable";

            WeaponLoadout loadout = instance.GetComponent<WeaponLoadout>();
            Transform weaponRoot = instance.transform.Find(WeaponVisualController.EquippedVisualName);
            Transform rightAnchor = weaponRoot != null
                ? weaponRoot.Find("Panda Right Hand Grip Anchor")
                : null;
            Transform leftAnchor = weaponRoot != null
                ? weaponRoot.Find("Panda Left Hand Support Anchor")
                : null;
            Transform rightHand = smokeAnimator.transform.Find("Root/Hip/Waist/Spine01/Spine02/R_Clavicle/R_Upperarm/R_Forearm/R_Hand");
            Transform leftHand = smokeAnimator.transform.Find("Root/Hip/Waist/Spine01/Spine02/L_Clavicle/L_Upperarm/L_Forearm/L_Hand");
            PandaWeaponGripPolish grip = smokeAnimator.GetComponent<PandaWeaponGripPolish>();
            RigBuilder rigBuilder = smokeAnimator.GetComponent<RigBuilder>();
            Rig weaponRig = FindWeaponRig(smokeAnimator);
            bool weaponLayerRegistered = rigBuilder != null
                && weaponRig != null
                && rigBuilder.layers.Any(layer => layer.rig == weaponRig);
            if (rigBuilder != null)
            {
                rigLayerCount = rigBuilder.layers.Count;
            }

            if (rightAnchor != null && rightHand != null)
            {
                rightGripGap = Vector3.Distance(rightAnchor.position, rightHand.position);
            }

            if (leftAnchor != null && leftHand != null)
            {
                leftGripGap = Vector3.Distance(leftAnchor.position, leftHand.position);
            }

            if (rightAnchor != null && leftAnchor != null && rightHand != null && leftHand != null)
            {
                Transform rightShoulder = smokeAnimator.transform.Find(
                    "Root/Hip/Waist/Spine01/Spine02/R_Clavicle/R_Upperarm");
                Transform leftShoulder = smokeAnimator.transform.Find(
                    "Root/Hip/Waist/Spine01/Spine02/L_Clavicle/L_Upperarm");
                gripDetails =
                    $"weapon={FormatLocalPoint(instance.transform, weaponRoot.position)}, " +
                    $"rightHand={FormatLocalPoint(instance.transform, rightHand.position)}, " +
                    $"rightAnchor={FormatLocalPoint(instance.transform, rightAnchor.position)}, " +
                    $"rightShoulder={FormatLocalPoint(instance.transform, rightShoulder != null ? rightShoulder.position : Vector3.zero)}, " +
                    $"leftHand={FormatLocalPoint(instance.transform, leftHand.position)}, " +
                    $"leftAnchor={FormatLocalPoint(instance.transform, leftAnchor.position)}, " +
                    $"leftShoulder={FormatLocalPoint(instance.transform, leftShoulder != null ? leftShoulder.position : Vector3.zero)}, " +
                    $"weaponLayerRegistered={weaponLayerRegistered}, " +
                    $"rigWeight={(weaponRig != null ? weaponRig.weight : -1f).ToString("0.000", CultureInfo.InvariantCulture)}, " +
                    $"rollGripObserved={(grip != null && grip.HasObservedRollGrip)}, " +
                    $"peakRollGrip={(grip != null ? grip.PeakRollGripWeight : 0f).ToString("0.000", CultureInfo.InvariantCulture)}";
            }

            return loadout != null
                && loadout.HasWeapon
                && weaponRoot != null
                && weaponRoot.gameObject.activeInHierarchy
                && smokeAnimator.GetBool(ArmedHash)
                && grip != null
                && grip.isActiveAndEnabled
                && grip.HasObservedRollGrip
                && grip.PeakRollGripWeight >= 0.2f
                && weaponLayerRegistered
                && rigLayerCount >= 2
                && float.IsFinite(rightGripGap)
                && float.IsFinite(leftGripGap)
                && rightGripGap <= MaximumGripGapMeters
                && leftGripGap <= MaximumGripGapMeters;
        }

        private static bool TryProbeTerrainIK(
            out int plantedFeet,
            out int lockedFeet,
            out float terrainRigWeight,
            out float pelvisOffset,
            out float peakPelvisAdjustment,
            out float peakTerrainElevation,
            out float peakFootConstraintWeight,
            out float peakFlatGroundFootConstraintWeight,
            out bool observedFlatGround,
            out bool observedFootLock,
            out float peakFootLockWeight,
            out float peakPreventedFootSlip,
            out float peakAdaptiveStrideCorrection,
            out float peakLockedFootDrift,
            out string terrainDetails)
        {
            plantedFeet = 0;
            lockedFeet = 0;
            terrainRigWeight = 0f;
            pelvisOffset = 0f;
            peakPelvisAdjustment = 0f;
            peakTerrainElevation = 0f;
            peakFootConstraintWeight = 0f;
            peakFlatGroundFootConstraintWeight = 0f;
            observedFlatGround = false;
            observedFootLock = false;
            peakFootLockWeight = 0f;
            peakPreventedFootSlip = 0f;
            peakAdaptiveStrideCorrection = 0f;
            peakLockedFootDrift = 0f;
            terrainDetails = "terrainDetails=unavailable";
            if (smokeAnimator == null)
            {
                return false;
            }

            PandaFootPlacementPolish terrainIK = smokeAnimator.GetComponent<PandaFootPlacementPolish>();
            RigBuilder rigBuilder = smokeAnimator.GetComponent<RigBuilder>();
            Rig terrainRig = terrainIK != null ? terrainIK.PlacementRig : null;
            bool layerRegistered = rigBuilder != null
                && terrainRig != null
                && rigBuilder.layers.Any(layer => layer.rig == terrainRig);
            int legConstraintCount = terrainRig != null
                ? terrainRig.GetComponentsInChildren<TwoBoneIKConstraint>(true).Length
                : 0;
            int pelvisConstraintCount = terrainRig != null
                ? terrainRig.GetComponentsInChildren<OverrideTransform>(true).Length
                : 0;

            if (terrainIK != null)
            {
                plantedFeet = terrainIK.GroundedFootCount;
                lockedFeet = terrainIK.LockedFootCount;
                terrainRigWeight = terrainIK.CurrentRigWeight;
                pelvisOffset = terrainIK.CurrentPelvisOffsetMeters;
                peakPelvisAdjustment = terrainIK.PeakAbsolutePelvisAdjustmentMeters;
                peakTerrainElevation = terrainIK.PeakAbsoluteTerrainElevationMeters;
                peakFootConstraintWeight = terrainIK.PeakFootConstraintWeight;
                peakFlatGroundFootConstraintWeight = terrainIK.PeakFlatGroundFootConstraintWeight;
                observedFlatGround = terrainIK.HasObservedFlatGround;
                observedFootLock = terrainIK.HasObservedFootLock;
                peakFootLockWeight = terrainIK.PeakFootLockWeight;
                peakPreventedFootSlip = terrainIK.PeakPreventedFootSlipMeters;
                peakAdaptiveStrideCorrection = terrainIK.PeakAdaptiveStrideCorrectionMeters;
                peakLockedFootDrift = terrainIK.PeakLockedFootDriftMeters;
            }

            terrainDetails =
                $"terrainLayerRegistered={layerRegistered}, " +
                $"terrainContactResolved={terrainIK?.HasResolvedGroundContact ?? false}, " +
                $"legIKConstraints={legConstraintCount}, pelvisConstraints={pelvisConstraintCount}";
            return terrainIK != null
                && terrainIK.isActiveAndEnabled
                && terrainIK.IsRigReady
                && terrainIK.HasResolvedGroundContact
                && terrainRigWeight >= 0.75f
                && peakPelvisAdjustment >= 0.025f
                && peakFootConstraintWeight >= 0.25f
                && observedFlatGround
                && peakFlatGroundFootConstraintWeight >= 0.05f
                && terrainIK.AdaptivePlantingEnabled
                && observedFootLock
                && peakFootLockWeight >= 0.35f
                && peakPreventedFootSlip >= 0.002f
                && peakAdaptiveStrideCorrection >= 0.002f
                && peakLockedFootDrift <= 0.02f
                && layerRegistered
                && legConstraintCount == 2
                && pelvisConstraintCount == 1;
        }

        private static bool TryProbeSlopeLocomotion(out string details)
        {
            if (smokeAnimator == null)
            {
                details = "slopeLocomotion=unavailable";
                return false;
            }

            PandaFootPlacementPolish terrainIK = smokeAnimator.GetComponent<PandaFootPlacementPolish>();
            PandaSlopeLocomotionPolish slopePolish = smokeAnimator.GetComponent<PandaSlopeLocomotionPolish>();
            details = slopePolish == null || terrainIK == null
                ? "slopeLocomotion=missing"
                : $"slopeLocomotion=active, slopeGroundingReady={slopePolish.IsGroundingSourceReady}, " +
                    $"slopeObserved={slopePolish.HasObservedSlopeSupport}, " +
                    $"uphillObserved={slopePolish.HasObservedUphillPosture}, " +
                    $"crossSlopeObserved={slopePolish.HasObservedCrossSlopePosture}, " +
                    $"flatRecoveryObserved={slopePolish.HasRecoveredToFlat}, " +
                    $"peakSlope={slopePolish.PeakObservedSlopeDegrees.ToString("0.000", CultureInfo.InvariantCulture)}, " +
                    $"peakSlopePitch={slopePolish.PeakAbsoluteWaistPitchDegrees.ToString("0.000", CultureInfo.InvariantCulture)}, " +
                    $"peakSlopeRoll={slopePolish.PeakAbsoluteWaistRollDegrees.ToString("0.000", CultureInfo.InvariantCulture)}, " +
                    $"footSlopeObserved={terrainIK.HasObservedSlope}, " +
                    $"footPeakSlope={terrainIK.PeakObservedSlopeAngleDegrees.ToString("0.000", CultureInfo.InvariantCulture)}, " +
                    $"minimumSlopeStrideScale={terrainIK.MinimumObservedSlopeStrideScale.ToString("0.000", CultureInfo.InvariantCulture)}, " +
                    $"peakSlopeCompression={terrainIK.PeakSlopeCompressionMeters.ToString("0.000000", CultureInfo.InvariantCulture)}, " +
                    $"peakSlopeSwingClearance={terrainIK.PeakSlopeSwingClearanceMeters.ToString("0.000000", CultureInfo.InvariantCulture)}";

            return slopePolish != null
                && slopePolish.isActiveAndEnabled
                && terrainIK != null
                && terrainIK.isActiveAndEnabled
                && slopePolish.IsGroundingSourceReady
                && slopePolish.HasObservedSlopeSupport
                && slopePolish.HasObservedUphillPosture
                && slopePolish.HasObservedCrossSlopePosture
                && slopePolish.HasRecoveredToFlat
                && slopePolish.PeakObservedSlopeDegrees >= 5f
                && slopePolish.PeakAbsoluteWaistPitchDegrees >= 0.65f
                && slopePolish.PeakAbsoluteWaistRollDegrees >= 0.45f
                && terrainIK.HasObservedSlope
                && terrainIK.PeakObservedSlopeAngleDegrees >= 5f
                && terrainIK.MinimumObservedSlopeStrideScale <= 0.97f
                && terrainIK.PeakSlopeCompressionMeters >= 0.002f
                && terrainIK.PeakSlopeSwingClearanceMeters >= 0.0005f;
        }

        private static Rig FindWeaponRig(Animator animator)
        {
            return animator != null
                ? animator.GetComponentsInChildren<Rig>(true)
                    .FirstOrDefault(candidate => candidate != null && candidate.name == "Panda Weapon Grip Rig")
                : null;
        }

        private static string FormatLocalPoint(Transform root, Vector3 worldPoint)
        {
            Vector3 point = root.InverseTransformPoint(worldPoint);
            return FormatVector(point);
        }

        private static string FormatVector(Vector3 point)
        {
            return $"({point.x.ToString("0.000", CultureInfo.InvariantCulture)};" +
                $"{point.y.ToString("0.000", CultureInfo.InvariantCulture)};" +
                $"{point.z.ToString("0.000", CultureInfo.InvariantCulture)})";
        }

        private static string FormatVector2(Vector2 point)
        {
            return $"({point.x.ToString("0.000", CultureInfo.InvariantCulture)};" +
                $"{point.y.ToString("0.000", CultureInfo.InvariantCulture)})";
        }

        private static Animator FindSmokeAnimator(GameObject instance)
        {
            Animator[] animators = instance.GetComponentsInChildren<Animator>(true);
            for (int i = 0; i < animators.Length; i++)
            {
                Animator candidate = animators[i];
                if (candidate != null
                    && candidate.isActiveAndEnabled
                    && candidate.runtimeAnimatorController != null
                    && candidate.transform.Find("Root/Hip") != null)
                {
                    return candidate;
                }
            }

            return null;
        }

        private static bool HasFloatParameter(Animator animator, string parameterName)
        {
            return animator != null && animator.parameters.Any(parameter =>
                parameter.name == parameterName
                && parameter.type == AnimatorControllerParameterType.Float);
        }

        private static void WriteRuntimeResult(string result)
        {
            string outcome = result.StartsWith("PASS", StringComparison.Ordinal) ? "PASS" : "FAIL";
            File.WriteAllText(
                RuntimeLogPath,
                result + Environment.NewLine + $"RESULT: {outcome}" + Environment.NewLine);
        }

        private static bool TryReadMetric(string result, string metricName, out float value)
        {
            value = 0f;
            Match match = Regex.Match(
                result,
                $@"(?:^|[ ,]){Regex.Escape(metricName)}=([-+]?[0-9]*\.?[0-9]+)",
                RegexOptions.CultureInvariant);
            if (!match.Success)
                return false;

            return float.TryParse(match.Groups[1].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out value);
        }

        private static DateTime ReadStartTime()
        {
            string value = SessionState.GetString(StartTimeKey, string.Empty);
            return DateTime.TryParse(value, null, System.Globalization.DateTimeStyles.RoundtripKind, out DateTime result)
                ? result
                : DateTime.UtcNow;
        }
    }
}
