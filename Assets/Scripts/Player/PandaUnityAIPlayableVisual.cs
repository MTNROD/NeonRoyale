using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using NeonRoyale.Animation;
using UnityEngine;
using UnityEngine.Rendering;

namespace NeonRoyale.Player
{
    [DefaultExecutionOrder(-1000)]
    [DisallowMultipleComponent]
    public sealed class PandaUnityAIPlayableVisual : MonoBehaviour
    {
        private static readonly int LocomotionStateHash = Animator.StringToHash("Base Layer.Directional Locomotion V3");
        private static readonly string[] RuntimeSampleBonePaths =
        {
            "Root/Hip",
            "Root/Hip/Pelvis/L_Thigh",
            "Root/Hip/Pelvis/R_Thigh",
            "Root/Hip/Waist/Spine01/Spine02",
            "Root/Hip/Waist/Spine01/Spine02/L_Clavicle/L_Upperarm",
            "Root/Hip/Waist/Spine01/Spine02/R_Clavicle/R_Upperarm"
        };

        private const string RuntimeAuditFileName = "NeonRoyalePandaLocomotionRuntime.log";
        private const string WardrobeRootName = "Wardrobe Slots";

        [SerializeField] private GameObject riggedVisualPrefab;
        [SerializeField] private GameObject appearancePreviewPrefab;
        [SerializeField] private RuntimeAnimatorController locomotionController;
        [SerializeField] private string visualRootName = "Final Panda 3D Visual";
        [SerializeField] private float targetHeightMeters = 1.75f;
        [SerializeField] private float walkReferenceSpeed = 6f;
        [SerializeField] private float sprintReferenceSpeed = 9f;
        [SerializeField] private bool enableProceduralArmPolish = true;
        [SerializeField] private bool enableRuntimeAnimationPolish = true;
        [SerializeField] private bool enableWeaponGripRig = true;
        [SerializeField] private bool enableWeaponActionPolish = true;
        [SerializeField] private bool enableDamageReactionPolish = true;
        [SerializeField] private bool enableTerrainFootIK = true;
        [SerializeField] private bool enableSlopeLocomotionPolish = true;
        [SerializeField] private bool enableFootstepFeedback = true;
        [SerializeField] private bool enableVerticalLocomotionPolish = true;
        [SerializeField] private bool enableTraversalContactPolish = true;
        [SerializeField] private float visualYawOffsetDegrees;

        private GameObject animatedInstance;
        private Animator activeAnimator;

        public GameObject AppearancePreviewPrefab => appearancePreviewPrefab != null
            ? appearancePreviewPrefab
            : riggedVisualPrefab;
        public bool WeaponActionPolishEnabled => enableWeaponActionPolish;
        public bool DamageReactionPolishEnabled => enableDamageReactionPolish;
        public bool SlopeLocomotionPolishEnabled => enableSlopeLocomotionPolish;
        public bool FootstepFeedbackEnabled => enableFootstepFeedback;
        public bool VerticalLocomotionPolishEnabled => enableVerticalLocomotionPolish;
        public bool TraversalContactPolishEnabled => enableTraversalContactPolish;
        public GameObject ActiveAnimatedInstance => animatedInstance;
        public bool ManagesVisualHeight => riggedVisualPrefab != null;

        private void Awake()
        {
            DisableCompetingLocomotion();
            InstallAnimatedVisual();
        }

        private void Start()
        {
            if (animatedInstance == null)
            {
                InstallAnimatedVisual();
            }

            if (activeAnimator != null)
            {
                StartCoroutine(ValidateAnimatorNextFrame(activeAnimator));
            }
        }

        public void Configure(
            GameObject visualPrefab,
            RuntimeAnimatorController controller,
            float heightMeters,
            float walkSpeed,
            float sprintSpeed,
            GameObject previewPrefab = null,
            bool useProceduralArmPolish = true,
            float yawOffsetDegrees = 0f,
            bool useRuntimeAnimationPolish = true,
            bool useWeaponGripRig = true,
            bool useTerrainFootIK = true,
            bool useWeaponActionPolish = true,
            bool useDamageReactionPolish = true,
            bool useFootstepFeedback = true,
            bool useSlopeLocomotionPolish = true,
            bool useVerticalLocomotionPolish = true,
            bool useTraversalContactPolish = true)
        {
            riggedVisualPrefab = visualPrefab;
            appearancePreviewPrefab = previewPrefab;
            locomotionController = controller;
            targetHeightMeters = Mathf.Max(0.1f, heightMeters);
            walkReferenceSpeed = Mathf.Max(0.1f, walkSpeed);
            sprintReferenceSpeed = Mathf.Max(walkReferenceSpeed + 0.1f, sprintSpeed);
            enableProceduralArmPolish = useProceduralArmPolish;
            enableRuntimeAnimationPolish = useRuntimeAnimationPolish;
            enableWeaponGripRig = useWeaponGripRig;
            enableTerrainFootIK = useTerrainFootIK;
            enableWeaponActionPolish = useWeaponActionPolish;
            enableDamageReactionPolish = useDamageReactionPolish;
            enableFootstepFeedback = useFootstepFeedback;
            enableSlopeLocomotionPolish = useSlopeLocomotionPolish;
            enableVerticalLocomotionPolish = useVerticalLocomotionPolish;
            enableTraversalContactPolish = useTraversalContactPolish;
            visualYawOffsetDegrees = yawOffsetDegrees;
        }

        public void InstallAnimatedVisual()
        {
            if (animatedInstance != null)
            {
                return;
            }

            if (riggedVisualPrefab == null || locomotionController == null)
            {
                Debug.LogError(
                    $"{name}: Panda animated visual cannot start. " +
                    $"Rigged prefab assigned={riggedVisualPrefab != null}, controller assigned={locomotionController != null}.",
                    this);
                return;
            }

            DisableCompetingLocomotion();

            Transform visualRoot = transform.Find(visualRootName);
            if (visualRoot == null)
            {
                GameObject visualRootObject = new GameObject(visualRootName);
                visualRoot = visualRootObject.transform;
                visualRoot.SetParent(transform, false);
            }

            CharacterProceduralLocomotion proceduralLocomotion = GetComponent<CharacterProceduralLocomotion>();
            if (proceduralLocomotion != null)
            {
                proceduralLocomotion.enabled = false;
            }

            List<GameObject> previousVisuals = new List<GameObject>();
            for (int i = 0; i < visualRoot.childCount; i++)
            {
                Transform child = visualRoot.GetChild(i);
                if (child.name != WardrobeRootName)
                {
                    previousVisuals.Add(child.gameObject);
                }
            }

            visualRoot.localPosition = Vector3.zero;
            visualRoot.localRotation = Quaternion.identity;
            visualRoot.localScale = Vector3.one;

            animatedInstance = Instantiate(riggedVisualPrefab, visualRoot, false);
            if (animatedInstance == null)
            {
                return;
            }

            animatedInstance.name = "Panda Current Animated Gameplay Visual";
            animatedInstance.SetActive(false);
            animatedInstance.transform.localPosition = Vector3.zero;
            animatedInstance.transform.localRotation = Quaternion.Euler(0f, visualYawOffsetDegrees, 0f);
            animatedInstance.transform.localScale = Vector3.one;
            SetHierarchyLayer(animatedInstance, gameObject.layer);
            RemoveImportedPhysics(animatedInstance);
            NormalizeVisual(animatedInstance.transform, targetHeightMeters, visualRoot.position.y);

            Animator[] animators = animatedInstance.GetComponentsInChildren<Animator>(true);
            Animator animator = FindCompatibleAnimator(animators);
            if (animator == null)
            {
                Debug.LogError(
                    $"{name}: Panda rig has no Animator whose hierarchy contains Root/Hip. " +
                    "The V3 stable-rig clips cannot bind to this model.",
                    this);
                animatedInstance.SetActive(false);
                Destroy(animatedInstance);
                animatedInstance = null;
                return;
            }

            for (int i = 0; i < animators.Length; i++)
            {
                if (animators[i] == null || animators[i] == animator)
                {
                    continue;
                }

                animators[i].enabled = false;
                Destroy(animators[i]);
            }

            // Stable-rig clips animate the Panda's original transform hierarchy.
            // Assigning a Humanoid Avatar makes Unity ignore those Generic curves.
            animator.enabled = true;
            animator.speed = 1f;
            animator.avatar = null;
            animator.runtimeAnimatorController = locomotionController;
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            animator.updateMode = AnimatorUpdateMode.Normal;

            PandaMeshyAnimatorDriver[] existingDrivers = animatedInstance.GetComponentsInChildren<PandaMeshyAnimatorDriver>(true);
            for (int i = 0; i < existingDrivers.Length; i++)
            {
                if (existingDrivers[i] != null && existingDrivers[i].gameObject != animator.gameObject)
                {
                    existingDrivers[i].enabled = false;
                    Destroy(existingDrivers[i]);
                }
            }

            PandaMeshyAnimatorDriver driver = animator.GetComponent<PandaMeshyAnimatorDriver>();
            if (driver == null)
            {
                driver = animator.gameObject.AddComponent<PandaMeshyAnimatorDriver>();
            }

            driver.Configure(transform, walkReferenceSpeed, sprintReferenceSpeed);

            if (enableRuntimeAnimationPolish)
            {
                PandaDirectionalLocomotionPolish directionalPolish = GetOrAdd<PandaDirectionalLocomotionPolish>(animator.gameObject);
                directionalPolish.Configure(transform);

                PandaNaturalMotionPolish naturalMotion = GetOrAdd<PandaNaturalMotionPolish>(animator.gameObject);
                naturalMotion.Configure(transform);

                PandaMovementTransitionPolish transitionPolish = GetOrAdd<PandaMovementTransitionPolish>(animator.gameObject);
                transitionPolish.Configure(transform);

                PandaPivotLandingPolish pivotLandingPolish = GetOrAdd<PandaPivotLandingPolish>(animator.gameObject);
                pivotLandingPolish.Configure(transform);

                if (enableProceduralArmPolish)
                {
                    PandaArmSwingPolish armSwingPolish = GetOrAdd<PandaArmSwingPolish>(animator.gameObject);
                    armSwingPolish.Configure(transform);
                }
                else
                {
                    RemoveRuntimeComponent<PandaArmSwingPolish>(animator.gameObject);
                }

            }
            else
            {
                RemoveRuntimeComponent<PandaDirectionalLocomotionPolish>(animator.gameObject);
                RemoveRuntimeComponent<PandaNaturalMotionPolish>(animator.gameObject);
                RemoveRuntimeComponent<PandaMovementTransitionPolish>(animator.gameObject);
                RemoveRuntimeComponent<PandaPivotLandingPolish>(animator.gameObject);
                RemoveRuntimeComponent<PandaArmSwingPolish>(animator.gameObject);
            }

            if (enableVerticalLocomotionPolish)
            {
                PandaVerticalLocomotionPolish verticalLocomotion =
                    GetOrAdd<PandaVerticalLocomotionPolish>(animator.gameObject);
                verticalLocomotion.Configure(transform);
            }
            else
            {
                RemoveRuntimeComponent<PandaVerticalLocomotionPolish>(animator.gameObject);
            }

            if (enableTerrainFootIK)
            {
                PandaFootPlacementPolish footPlacement = GetOrAdd<PandaFootPlacementPolish>(animator.gameObject);
                footPlacement.Configure(transform);
            }
            else
            {
                RemoveRuntimeComponent<PandaFootPlacementPolish>(animator.gameObject);
            }

            if (enableSlopeLocomotionPolish && enableTerrainFootIK)
            {
                PandaSlopeLocomotionPolish slopePolish = GetOrAdd<PandaSlopeLocomotionPolish>(animator.gameObject);
                slopePolish.Configure(transform);
            }
            else
            {
                RemoveRuntimeComponent<PandaSlopeLocomotionPolish>(animator.gameObject);
            }

            if (enableFootstepFeedback && enableTerrainFootIK)
            {
                PandaFootstepFeedback footstepFeedback = GetOrAdd<PandaFootstepFeedback>(animator.gameObject);
                footstepFeedback.Configure(transform);
            }
            else
            {
                RemoveRuntimeComponent<PandaFootstepFeedback>(animator.gameObject);
            }

            if (enableWeaponGripRig)
            {
                PandaWeaponGripPolish weaponGripPolish = GetOrAdd<PandaWeaponGripPolish>(animator.gameObject);
                weaponGripPolish.Configure(transform);
            }
            else
            {
                RemoveRuntimeComponent<PandaWeaponGripPolish>(animator.gameObject);
            }

            if (enableTraversalContactPolish)
            {
                PandaTraversalContactPolish traversalContact =
                    GetOrAdd<PandaTraversalContactPolish>(animator.gameObject);
                traversalContact.Configure(transform);
            }
            else
            {
                RemoveRuntimeComponent<PandaTraversalContactPolish>(animator.gameObject);
            }

            if (enableWeaponActionPolish)
            {
                PandaWeaponActionPolish weaponActionPolish = GetOrAdd<PandaWeaponActionPolish>(animator.gameObject);
                weaponActionPolish.Configure(transform);
            }
            else
            {
                RemoveRuntimeComponent<PandaWeaponActionPolish>(animator.gameObject);
            }

            if (enableDamageReactionPolish)
            {
                PandaDamageReactionPolish damageReactionPolish = GetOrAdd<PandaDamageReactionPolish>(animator.gameObject);
                damageReactionPolish.Configure(transform);
            }
            else
            {
                RemoveRuntimeComponent<PandaDamageReactionPolish>(animator.gameObject);
            }

            Renderer[] animatedRenderers = animatedInstance.GetComponentsInChildren<Renderer>(true);
            bool[] rendererStates = new bool[animatedRenderers.Length];
            for (int i = 0; i < animatedRenderers.Length; i++)
            {
                rendererStates[i] = animatedRenderers[i] != null && animatedRenderers[i].enabled;
                if (animatedRenderers[i] != null)
                    animatedRenderers[i].enabled = false;
            }

            animatedInstance.SetActive(true);
            animator.Rebind();
            if (animator.HasState(0, LocomotionStateHash))
            {
                animator.Play(LocomotionStateHash, 0, 0f);
                animator.Update(1f / 60f);
            }
            else
            {
                Debug.LogError(
                    $"{name}: controller {locomotionController.name} does not contain the expected V3 locomotion state.",
                    this);
            }

            for (int i = 0; i < animatedRenderers.Length; i++)
            {
                if (animatedRenderers[i] != null)
                    animatedRenderers[i].enabled = rendererStates[i];
            }

            activeAnimator = animator;

            for (int i = 0; i < previousVisuals.Count; i++)
            {
                GameObject previousVisual = previousVisuals[i];
                if (previousVisual == null || previousVisual == animatedInstance)
                {
                    continue;
                }

                previousVisual.SetActive(false);
                Destroy(previousVisual);
            }

            CharacterWardrobeController wardrobe = GetComponent<CharacterWardrobeController>();
            if (wardrobe != null)
            {
                wardrobe.SetVisualRoot(visualRoot);
            }

            if (!EnsureRenderableVisual(out string visibilityError))
            {
                Debug.LogError($"{name}: {visibilityError}", this);
            }
        }

        private void DisableCompetingLocomotion()
        {
            CharacterProceduralLocomotion[] proceduralComponents =
                GetComponentsInChildren<CharacterProceduralLocomotion>(true);
            for (int i = 0; i < proceduralComponents.Length; i++)
            {
                if (proceduralComponents[i] != null)
                {
                    proceduralComponents[i].enabled = false;
                }
            }
        }

        private static Animator FindCompatibleAnimator(IReadOnlyList<Animator> animators)
        {
            if (animators == null)
            {
                return null;
            }

            for (int i = 0; i < animators.Count; i++)
            {
                Animator candidate = animators[i];
                if (candidate != null && candidate.transform.Find("Root/Hip") != null)
                {
                    return candidate;
                }
            }

            return null;
        }

        private IEnumerator ValidateAnimatorNextFrame(Animator animator)
        {
            yield return null;
            yield return null;

            if (animator == null || !animator.isActiveAndEnabled || animator.runtimeAnimatorController == null)
            {
                FailRuntimeAudit("Panda Animator became inactive or lost its controller after installation.");
                yield break;
            }

            if (!animator.HasState(0, LocomotionStateHash))
            {
                FailRuntimeAudit("Panda Animator cannot resolve the V3 locomotion state at runtime.");
                yield break;
            }

            AnimatorClipInfo[] clips = animator.GetCurrentAnimatorClipInfo(0);
            if (clips.Length == 0 || clips[0].clip == null)
            {
                FailRuntimeAudit("Panda Animator is active but no animation clip is playing on layer 0.");
                yield break;
            }

            var initialRotations = new Dictionary<string, Quaternion>();
            for (int i = 0; i < RuntimeSampleBonePaths.Length; i++)
            {
                Transform bone = animator.transform.Find(RuntimeSampleBonePaths[i]);
                if (bone != null)
                {
                    initialRotations[RuntimeSampleBonePaths[i]] = bone.localRotation;
                }
            }

            yield return new WaitForSecondsRealtime(0.5f);

            int movingBones = 0;
            foreach (KeyValuePair<string, Quaternion> pair in initialRotations)
            {
                Transform bone = animator.transform.Find(pair.Key);
                if (bone != null && Quaternion.Angle(pair.Value, bone.localRotation) > 0.03f)
                {
                    movingBones++;
                }
            }

            if (movingBones == 0)
            {
                FailRuntimeAudit(
                    $"Panda Animator is playing {clips[0].clip.name}, but sampled rig bones remain static.");
                yield break;
            }

            if (!ValidateAnimationAuthorities(animator, out string authorityError))
            {
                FailRuntimeAudit(authorityError);
                yield break;
            }

            if (!ValidateWardrobeBindings(
                    animator,
                    out int wardrobeRendererCount,
                    out int staticWardrobeRendererCount,
                    out int equippedPieceCount,
                    out string wardrobeError))
            {
                FailRuntimeAudit(wardrobeError);
                yield break;
            }

            if (!EnsureRenderableVisual(out string visibilityError)
                || !TryGetRenderableVisualBounds(
                    out Bounds visualBounds,
                    out int visibleRendererCount,
                    out visibilityError))
            {
                FailRuntimeAudit(visibilityError);
                yield break;
            }

            clips = animator.GetCurrentAnimatorClipInfo(0);
            AnimationClip dominantClip = null;
            float dominantWeight = -1f;
            for (int i = 0; i < clips.Length; i++)
            {
                if (clips[i].clip != null && clips[i].weight > dominantWeight)
                {
                    dominantClip = clips[i].clip;
                    dominantWeight = clips[i].weight;
                }
            }

            float runtimeSpeed = animator.GetFloat("Speed");
            float runtimeMoveX = animator.GetFloat("MoveX");
            float runtimeMoveY = animator.GetFloat("MoveY");
            string message =
                $"Panda locomotion runtime ready. Animator={animator.name}, " +
                $"controller={animator.runtimeAnimatorController.name}, clip={dominantClip?.name ?? "none"}, " +
                $"movingBones={movingBones}, equippedPieces={equippedPieceCount}, " +
                $"wardrobeRenderers={wardrobeRendererCount}, staticWardrobeRenderers={staticWardrobeRendererCount}, " +
                $"visibleRenderers={visibleRendererCount}, " +
                $"visualHeight={visualBounds.size.y.ToString("0.000", CultureInfo.InvariantCulture)}, " +
                $"visualScale={animatedInstance.transform.lossyScale.y.ToString("0.000", CultureInfo.InvariantCulture)}, " +
                $"speed={runtimeSpeed.ToString("0.000", CultureInfo.InvariantCulture)}, " +
                $"moveX={runtimeMoveX.ToString("0.000", CultureInfo.InvariantCulture)}, " +
                $"moveY={runtimeMoveY.ToString("0.000", CultureInfo.InvariantCulture)}.";
            Debug.Log($"{name}: {message}", this);
            WriteRuntimeAudit("PASS", message);
        }

        private bool ValidateAnimationAuthorities(Animator animator, out string error)
        {
            error = string.Empty;
            Animator[] animators = GetComponentsInChildren<Animator>(true);
            int enabledAnimatorCount = 0;
            for (int i = 0; i < animators.Length; i++)
            {
                if (animators[i] != null && animators[i].isActiveAndEnabled)
                {
                    enabledAnimatorCount++;
                }
            }

            if (enabledAnimatorCount != 1)
            {
                error = $"Panda has {enabledAnimatorCount} active Animators; exactly one animation authority is required.";
                return false;
            }

            PandaMeshyAnimatorDriver[] drivers = GetComponentsInChildren<PandaMeshyAnimatorDriver>(true);
            int enabledDriverCount = 0;
            for (int i = 0; i < drivers.Length; i++)
            {
                if (drivers[i] != null && drivers[i].isActiveAndEnabled)
                {
                    enabledDriverCount++;
                }
            }

            if (enabledDriverCount != 1 || animator.GetComponent<PandaMeshyAnimatorDriver>() == null)
            {
                error = $"Panda has {enabledDriverCount} active locomotion drivers, or the driver is not attached to the active Animator.";
                return false;
            }

            CharacterProceduralLocomotion[] legacyLocomotion =
                GetComponentsInChildren<CharacterProceduralLocomotion>(true);
            for (int i = 0; i < legacyLocomotion.Length; i++)
            {
                if (legacyLocomotion[i] != null && legacyLocomotion[i].isActiveAndEnabled)
                {
                    error = "Legacy CharacterProceduralLocomotion is still active and can overwrite Panda movement.";
                    return false;
                }
            }

            Behaviour[] bonePolishComponents =
            {
                animator.GetComponent<PandaDirectionalLocomotionPolish>(),
                animator.GetComponent<PandaNaturalMotionPolish>(),
                animator.GetComponent<PandaMovementTransitionPolish>(),
                animator.GetComponent<PandaPivotLandingPolish>(),
                animator.GetComponent<PandaArmSwingPolish>()
            };
            for (int i = 0; i < bonePolishComponents.Length; i++)
            {
                Behaviour polish = bonePolishComponents[i];
                if (polish != null && polish.isActiveAndEnabled)
                {
                    error = $"Runtime bone polish {polish.GetType().Name} is active and can overwrite Panda animation clips.";
                    return false;
                }
            }

            PandaVerticalLocomotionPolish verticalLocomotion =
                animator.GetComponent<PandaVerticalLocomotionPolish>();
            bool verticalLocomotionActive = verticalLocomotion != null
                && verticalLocomotion.isActiveAndEnabled;
            if (verticalLocomotionActive != enableVerticalLocomotionPolish)
            {
                error = enableVerticalLocomotionPolish
                    ? "Panda vertical locomotion polish is configured but is not active on the Animator."
                    : "Panda vertical locomotion polish is active even though it is disabled in the playable visual.";
                return false;
            }

            if (verticalLocomotionActive && !verticalLocomotion.IsRigReady)
            {
                error = "Panda vertical locomotion polish is active but its hip, torso or head binding is incomplete.";
                return false;
            }

            if (verticalLocomotionActive && !verticalLocomotion.IsDirectionalLandingReady)
            {
                error = "Panda vertical locomotion is active but its directional landing signals are incomplete.";
                return false;
            }

            PandaFootPlacementPolish terrainFootIK = animator.GetComponent<PandaFootPlacementPolish>();
            bool terrainFootIKActive = terrainFootIK != null && terrainFootIK.isActiveAndEnabled;
            if (terrainFootIKActive != enableTerrainFootIK)
            {
                error = enableTerrainFootIK
                    ? "Panda terrain foot IK is configured but is not active on the Animator."
                    : "Panda terrain foot IK is active even though it is disabled in the playable visual.";
                return false;
            }

            if (terrainFootIKActive && !terrainFootIK.AdaptivePlantingEnabled)
            {
                error = "Panda terrain foot IK is active, but adaptive foot planting is not configured.";
                return false;
            }

            if (terrainFootIKActive
                && enableVerticalLocomotionPolish
                && !terrainFootIK.IsVerticalCoordinationReady)
            {
                error = "Panda terrain foot IK is active but is not coordinated with vertical locomotion.";
                return false;
            }

            PandaSlopeLocomotionPolish slopePolish = animator.GetComponent<PandaSlopeLocomotionPolish>();
            bool slopePolishActive = slopePolish != null && slopePolish.isActiveAndEnabled;
            bool expectedSlopePolish = enableSlopeLocomotionPolish && enableTerrainFootIK;
            if (slopePolishActive != expectedSlopePolish)
            {
                error = expectedSlopePolish
                    ? "Panda slope locomotion polish is configured but is not active on the Animator."
                    : "Panda slope locomotion polish is active even though it is disabled in the playable visual.";
                return false;
            }

            if (slopePolishActive && !slopePolish.IsGroundingSourceReady)
            {
                error = "Panda slope locomotion polish is active but has no ready terrain foot IK source.";
                return false;
            }

            PandaFootstepFeedback footstepFeedback = animator.GetComponent<PandaFootstepFeedback>();
            bool footstepFeedbackActive = footstepFeedback != null && footstepFeedback.isActiveAndEnabled;
            bool expectedFootstepFeedback = enableFootstepFeedback && enableTerrainFootIK;
            if (footstepFeedbackActive != expectedFootstepFeedback)
            {
                error = expectedFootstepFeedback
                    ? "Panda footstep feedback is configured but is not active on the Animator."
                    : "Panda footstep feedback is active even though it is disabled in the playable visual.";
                return false;
            }

            if (footstepFeedbackActive
                && (!footstepFeedback.IsFootPlantSubscribed
                    || !footstepFeedback.HasRuntimeAudioSource
                    || !footstepFeedback.HasParticlePool
                    || (enableVerticalLocomotionPolish
                        && !footstepFeedback.IsLandingSourceSubscribed)))
            {
                error = "Panda footstep feedback is active but its IK, landing, audio or particle runtime binding is incomplete.";
                return false;
            }

            PandaWeaponGripPolish weaponGrip = animator.GetComponent<PandaWeaponGripPolish>();
            bool weaponGripActive = weaponGrip != null && weaponGrip.isActiveAndEnabled;
            if (weaponGripActive != enableWeaponGripRig)
            {
                error = enableWeaponGripRig
                    ? "Panda weapon grip IK is configured but is not active on the Animator."
                    : "Panda weapon grip IK is active even though it is disabled in the playable visual.";
                return false;
            }

            PandaTraversalContactPolish traversalContact =
                animator.GetComponent<PandaTraversalContactPolish>();
            bool traversalContactActive = traversalContact != null
                && traversalContact.isActiveAndEnabled;
            if (traversalContactActive != enableTraversalContactPolish)
            {
                error = enableTraversalContactPolish
                    ? "Panda traversal contact polish is configured but is not active on the Animator."
                    : "Panda traversal contact polish is active even though it is disabled in the playable visual.";
                return false;
            }

            if (traversalContactActive && !traversalContact.IsRigReady)
            {
                error = "Panda traversal contact polish is active but its body, arm or lead-foot binding is incomplete.";
                return false;
            }

            PandaWeaponActionPolish weaponAction = animator.GetComponent<PandaWeaponActionPolish>();
            bool weaponActionActive = weaponAction != null && weaponAction.isActiveAndEnabled;
            if (weaponActionActive != enableWeaponActionPolish)
            {
                error = enableWeaponActionPolish
                    ? "Panda weapon action polish is configured but is not active on the Animator."
                    : "Panda weapon action polish is active even though it is disabled in the playable visual.";
                return false;
            }

            PandaDamageReactionPolish damageReaction = animator.GetComponent<PandaDamageReactionPolish>();
            bool damageReactionActive = damageReaction != null && damageReaction.isActiveAndEnabled;
            if (damageReactionActive != enableDamageReactionPolish)
            {
                error = enableDamageReactionPolish
                    ? "Panda damage reaction polish is configured but is not active on the Animator."
                    : "Panda damage reaction polish is active even though it is disabled in the playable visual.";
                return false;
            }

            if (damageReactionActive && !damageReaction.IsHealthSubscribed)
            {
                error = "Panda damage reaction polish is active but is not subscribed to SimpleHealth.";
                return false;
            }

            if (animator.applyRootMotion)
            {
                error = "Panda Animator has root motion enabled and can fight the gameplay motor.";
                return false;
            }

            if (animator.avatar != null)
            {
                error = "Panda Animator has a Humanoid Avatar assigned; the V3 Generic transform curves may be ignored.";
                return false;
            }

            if (animator.runtimeAnimatorController != locomotionController)
            {
                error = "Panda Animator controller was replaced after the playable visual was installed.";
                return false;
            }

            return true;
        }

        private bool ValidateWardrobeBindings(
            Animator animator,
            out int rendererCount,
            out int staticRendererCount,
            out int equippedPieceCount,
            out string error)
        {
            rendererCount = 0;
            staticRendererCount = 0;
            CharacterWardrobeController wardrobe = GetComponent<CharacterWardrobeController>();
            equippedPieceCount = wardrobe != null ? wardrobe.EquippedPieceCount : 0;
            error = string.Empty;
            Transform wardrobeRoot = transform.Find($"{visualRootName}/{WardrobeRootName}");
            if (wardrobeRoot == null)
            {
                return true;
            }

            SkinnedMeshRenderer[] renderers = wardrobeRoot.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            rendererCount = renderers.Length;
            MeshRenderer[] staticRenderers = wardrobeRoot.GetComponentsInChildren<MeshRenderer>(true);
            for (int i = 0; i < staticRenderers.Length; i++)
            {
                if (staticRenderers[i] != null && staticRenderers[i].enabled)
                {
                    staticRendererCount++;
                }
            }
            for (int rendererIndex = 0; rendererIndex < renderers.Length; rendererIndex++)
            {
                SkinnedMeshRenderer renderer = renderers[rendererIndex];
                Transform[] bones = renderer.bones;
                for (int boneIndex = 0; boneIndex < bones.Length; boneIndex++)
                {
                    Transform bone = bones[boneIndex];
                    if (bone != null && !bone.IsChildOf(animator.transform))
                    {
                        error =
                            $"Wardrobe renderer {renderer.name} remains bound to the inactive skeleton " +
                            $"through bone {bone.name}.";
                        return false;
                    }
                }

                Mesh mesh = renderer.sharedMesh;
                if (mesh == null || mesh.bindposes == null || mesh.bindposes.Length != bones.Length)
                {
                    error =
                        $"Wardrobe renderer {renderer.name} has {bones.Length} bones but " +
                        $"{(mesh != null && mesh.bindposes != null ? mesh.bindposes.Length : 0)} bind poses.";
                    return false;
                }
            }

            if (wardrobe != null && wardrobe.DefaultPreset != null && equippedPieceCount == 0)
            {
                error = "Panda has a default wardrobe preset, but no wardrobe pieces finished equipping.";
                return false;
            }

            if (staticRendererCount > 0)
            {
                error =
                    $"Panda wardrobe still contains {staticRendererCount} enabled static renderers; " +
                    "they cannot follow the animated skeleton.";
                return false;
            }

            return true;
        }

        public bool TryGetRenderableVisualBounds(
            out Bounds bounds,
            out int rendererCount,
            out string error)
        {
            Transform visualRoot = transform.Find(visualRootName);
            if (visualRoot == null)
            {
                bounds = default;
                rendererCount = 0;
                error = $"Panda visual root '{visualRootName}' is missing.";
                return false;
            }

            return TryGetRenderableBounds(visualRoot.gameObject, out bounds, out rendererCount, out error);
        }

        private bool EnsureRenderableVisual(out string error)
        {
            if (TryGetRenderableVisualBounds(out _, out _, out error))
            {
                return true;
            }

            if (animatedInstance == null)
            {
                error = "Panda animated gameplay visual was not instantiated.";
                return false;
            }

            animatedInstance.SetActive(true);
            SetHierarchyLayer(animatedInstance, gameObject.layer);

            CharacterWardrobeController wardrobe = GetComponent<CharacterWardrobeController>();
            bool hasEquippedWardrobe = wardrobe != null && wardrobe.EquippedPieceCount > 0;
            Transform wardrobeRoot = transform.Find($"{visualRootName}/{WardrobeRootName}");
            if (hasEquippedWardrobe && wardrobeRoot != null)
            {
                RestoreRenderableGeometry(wardrobeRoot.gameObject);
            }

            if (!TryGetRenderableVisualBounds(out _, out _, out error))
            {
                RestoreRenderableGeometry(animatedInstance);
            }

            if (TryGetRenderableVisualBounds(out _, out _, out error))
            {
                return true;
            }

            error = "Panda has no active renderer with a valid mesh, material and finite bounds after visibility recovery. " + error;
            return false;
        }

        private static bool TryGetRenderableBounds(
            GameObject root,
            out Bounds bounds,
            out int rendererCount,
            out string error)
        {
            bounds = default;
            rendererCount = 0;
            error = string.Empty;
            if (root == null || !root.activeInHierarchy)
            {
                error = "Panda visual hierarchy is inactive.";
                return false;
            }

            Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer renderer = renderers[i];
                if (!IsRenderableGeometry(renderer))
                {
                    continue;
                }

                Bounds rendererBounds = renderer.bounds;
                if (!IsFinite(rendererBounds.center)
                    || !IsFinite(rendererBounds.size)
                    || rendererBounds.size.sqrMagnitude <= 0.000001f)
                {
                    continue;
                }

                if (rendererCount == 0)
                {
                    bounds = rendererBounds;
                }
                else
                {
                    bounds.Encapsulate(rendererBounds);
                }

                rendererCount++;
            }

            if (rendererCount > 0)
            {
                return true;
            }

            error = $"Panda visual hierarchy contains {renderers.Length} renderer component(s), but none can render geometry.";
            return false;
        }

        private static bool IsRenderableGeometry(Renderer renderer)
        {
            if (renderer == null
                || !renderer.enabled
                || renderer.forceRenderingOff
                || !renderer.gameObject.activeInHierarchy
                || renderer.shadowCastingMode == ShadowCastingMode.ShadowsOnly)
            {
                return false;
            }

            bool hasMesh = renderer is SkinnedMeshRenderer skinnedRenderer
                ? skinnedRenderer.sharedMesh != null
                : renderer is MeshRenderer meshRenderer
                    && meshRenderer.GetComponent<MeshFilter>() != null
                    && meshRenderer.GetComponent<MeshFilter>().sharedMesh != null;
            if (!hasMesh)
            {
                return false;
            }

            Material[] materials = renderer.sharedMaterials;
            for (int i = 0; i < materials.Length; i++)
            {
                if (materials[i] != null && materials[i].shader != null)
                {
                    return true;
                }
            }

            return false;
        }

        private static void RestoreRenderableGeometry(GameObject root)
        {
            if (root == null)
            {
                return;
            }

            Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer renderer = renderers[i];
                if (renderer == null)
                {
                    continue;
                }

                bool hasMesh = renderer is SkinnedMeshRenderer skinnedRenderer
                    ? skinnedRenderer.sharedMesh != null
                    : renderer is MeshRenderer meshRenderer
                        && meshRenderer.GetComponent<MeshFilter>() != null
                        && meshRenderer.GetComponent<MeshFilter>().sharedMesh != null;
                if (!hasMesh || renderer.sharedMaterials == null || renderer.sharedMaterials.Length == 0)
                {
                    continue;
                }

                Transform current = renderer.transform;
                while (current != null && current.IsChildOf(root.transform))
                {
                    current.gameObject.SetActive(true);
                    if (current == root.transform)
                    {
                        break;
                    }

                    current = current.parent;
                }

                renderer.enabled = true;
                renderer.forceRenderingOff = false;
                if (renderer is SkinnedMeshRenderer skinned)
                {
                    skinned.updateWhenOffscreen = true;
                }
            }
        }

        private static bool IsFinite(Vector3 value)
        {
            return IsFinite(value.x) && IsFinite(value.y) && IsFinite(value.z);
        }

        private static bool IsFinite(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value);
        }

        private void FailRuntimeAudit(string message)
        {
            Debug.LogError($"{name}: {message}", this);
            WriteRuntimeAudit("FAIL", message);
        }

        private static void WriteRuntimeAudit(string status, string message)
        {
            try
            {
                string projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
                string tempFolder = Path.Combine(projectRoot, "Temp");
                Directory.CreateDirectory(tempFolder);
                File.WriteAllText(
                    Path.Combine(tempFolder, RuntimeAuditFileName),
                    $"{status}: {message}{System.Environment.NewLine}");
            }
            catch (System.Exception exception)
            {
                Debug.LogWarning("Could not write Panda runtime locomotion audit: " + exception.Message);
            }
        }

        private static void NormalizeVisual(Transform model, float targetHeight, float groundY)
        {
            if (!TryGetRendererBounds(model.gameObject, out Bounds bounds) || bounds.size.y <= 0.001f)
            {
                return;
            }

            float scale = targetHeight / bounds.size.y;
            model.localScale *= scale;
            if (!TryGetRendererBounds(model.gameObject, out bounds))
            {
                return;
            }

            float groundOffset = groundY - bounds.min.y;
            model.position += Vector3.up * groundOffset;
        }

        private static bool TryGetRendererBounds(GameObject root, out Bounds bounds)
        {
            Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
            bool found = false;
            bounds = default;
            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer renderer = renderers[i];
                if (renderer == null || !renderer.enabled)
                {
                    continue;
                }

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

        private static void RemoveImportedPhysics(GameObject root)
        {
            Collider[] colliders = root.GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < colliders.Length; i++)
            {
                Destroy(colliders[i]);
            }

            Rigidbody[] rigidbodies = root.GetComponentsInChildren<Rigidbody>(true);
            for (int i = 0; i < rigidbodies.Length; i++)
            {
                Destroy(rigidbodies[i]);
            }
        }

        private static void SetHierarchyLayer(GameObject root, int layer)
        {
            if (root == null)
            {
                return;
            }

            Transform[] transforms = root.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < transforms.Length; i++)
            {
                transforms[i].gameObject.layer = layer;
            }
        }

        private static T GetOrAdd<T>(GameObject target) where T : Component
        {
            T component = target.GetComponent<T>();
            return component != null ? component : target.AddComponent<T>();
        }

        private static void RemoveRuntimeComponent<T>(GameObject target) where T : Behaviour
        {
            T component = target.GetComponent<T>();
            if (component == null)
            {
                return;
            }

            component.enabled = false;
            Destroy(component);
        }
    }
}
