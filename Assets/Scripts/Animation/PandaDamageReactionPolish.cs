using System;
using NeonRoyale.Combat;
using UnityEngine;
using UnityEngine.Animations.Rigging;

namespace NeonRoyale.Animation
{
    [DefaultExecutionOrder(650)]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Animator))]
    public sealed class PandaDamageReactionPolish : MonoBehaviour
    {
        [Header("Hit response")]
        [SerializeField] private float lightReactionDuration = 0.24f;
        [SerializeField] private float heavyReactionDuration = 0.42f;
        [SerializeField] private float maximumChestPitchDegrees = 10.5f;
        [SerializeField] private float maximumChestYawDegrees = 8f;
        [SerializeField] private float maximumChestRollDegrees = 9.5f;
        [SerializeField] private float criticalHeadSnapDegrees = 5.5f;
        [Header("Elimination")]
        [SerializeField] private float eliminationCollapseDuration = 1.18f;
        [SerializeField] private float eliminationHipDropMeters = 0.18f;
        [SerializeField] private float eliminationTravelMeters = 0.12f;
        [SerializeField] private float eliminationPitchDegrees = 68f;
        [SerializeField] private float eliminationRollDegrees = 21f;

        private Animator animator;
        private Transform motionRoot;
        private SimpleHealth health;
        private CharacterBodyPhysics bodyPhysics;
        private EnergyWeapon weapon;
        private Transform hip;
        private Transform pelvis;
        private Transform waist;
        private Transform spine01;
        private Transform chest;
        private Transform neck;
        private Transform head;
        private Transform leftClavicle;
        private Transform rightClavicle;
        private Transform leftThigh;
        private Transform rightThigh;
        private Vector3 localImpactDirection = Vector3.back;
        private float reactionStartTime = float.NegativeInfinity;
        private float reactionDuration;
        private float reactionStrength;
        private bool criticalReaction;
        private bool eliminationActive;
        private float eliminationStartTime;
        private Vector3 appliedHipLocalOffset;

        public int ObservedDamageCount { get; private set; }
        public bool HasObservedDirectionalReaction { get; private set; }
        public bool HasObservedHeavyReaction { get; private set; }
        public bool HasObservedElimination { get; private set; }
        public float PeakReactionDegrees { get; private set; }
        public float LastReactionStrength { get; private set; }
        public float CurrentDeathBlend { get; private set; }
        public string LastImpactDirectionLabel { get; private set; } = "NONE";
        public bool IsHealthSubscribed => health != null;

        private void Awake()
        {
            animator = GetComponent<Animator>();
            ResolveReferences();
        }

        private void OnEnable()
        {
            ObservedDamageCount = 0;
            HasObservedDirectionalReaction = false;
            HasObservedHeavyReaction = false;
            HasObservedElimination = false;
            PeakReactionDegrees = 0f;
            LastReactionStrength = 0f;
            CurrentDeathBlend = 0f;
            LastImpactDirectionLabel = "NONE";
            eliminationActive = false;
            ResolveReferences();
            RefreshHealthSubscription();
        }

        private void OnDisable()
        {
            ClearHipOffset();
            if (health != null)
            {
                health.DamagedWithContext -= HandleDamaged;
                health.Eliminated -= HandleEliminated;
                health = null;
            }
        }

        public void Configure(Transform newMotionRoot)
        {
            motionRoot = newMotionRoot;
            ResolveReferences();
            RefreshHealthSubscription();
        }

        private void Update()
        {
            ClearHipOffset();
            ResolveReferences();
            RefreshHealthSubscription();
            if (eliminationActive)
            {
                float elapsed = Time.time - eliminationStartTime;
                CurrentDeathBlend = Mathf.SmoothStep(
                    0f,
                    1f,
                    Mathf.Clamp01(elapsed / Mathf.Max(0.1f, eliminationCollapseDuration)));
            }
        }

        private void LateUpdate()
        {
            if (!ResolveReferences())
            {
                return;
            }

            if (eliminationActive)
            {
                ApplyEliminationCollapse(CurrentDeathBlend);
                return;
            }

            float normalized = (Time.time - reactionStartTime) / Mathf.Max(0.05f, reactionDuration);
            if (normalized < 0f || normalized >= 1f || reactionStrength <= 0f)
            {
                return;
            }

            float enter = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0f, 0.16f, normalized));
            float exit = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.34f, 1f, normalized));
            float envelope = enter * exit * reactionStrength;
            ApplyHitReaction(envelope);
        }

        private void HandleDamaged(SimpleHealth damagedHealth, DamageEvent damageEvent)
        {
            if (damageEvent.AppliedDamage <= 0f || motionRoot == null)
            {
                return;
            }

            Vector3 worldDirection = damageEvent.HasImpactDirection
                ? damageEvent.ImpactDirection
                : -motionRoot.forward;
            worldDirection.y = 0f;
            if (worldDirection.sqrMagnitude <= 0.0001f)
            {
                worldDirection = -motionRoot.forward;
            }

            localImpactDirection = motionRoot.InverseTransformDirection(worldDirection.normalized);
            localImpactDirection.y = 0f;
            localImpactDirection.Normalize();

            float healthWeight = Mathf.Clamp01(damageEvent.AppliedDamage / Mathf.Max(1f, damagedHealth.MaxHealth * 0.34f));
            float chargedWeight = damageEvent.DamageMultiplier >= 12
                ? 1f
                : damageEvent.DamageMultiplier >= 8
                    ? 0.8f
                    : damageEvent.DamageMultiplier >= 4
                        ? 0.58f
                        : 0f;
            float criticalWeight = damageEvent.IsCriticalHit ? 0.24f : 0f;
            float massDamping = bodyPhysics != null
                ? 1f / Mathf.Max(1f, bodyPhysics.AnimationInertiaMultiplier)
                : 1f;
            float priorityWeight = ResolveActionPriorityWeight(damageEvent.DamageMultiplier);
            float strength = Mathf.Clamp(
                (0.24f + healthWeight * 0.76f + chargedWeight * 0.36f + criticalWeight)
                    * massDamping
                    * priorityWeight,
                0.2f,
                1.15f);

            reactionStrength = Mathf.Max(reactionStrength * 0.42f, strength);
            reactionDuration = Mathf.Lerp(
                lightReactionDuration,
                heavyReactionDuration,
                Mathf.Clamp01(Mathf.Max(healthWeight, chargedWeight)));
            reactionStartTime = Time.time;
            criticalReaction = damageEvent.IsCriticalHit;

            ObservedDamageCount++;
            HasObservedDirectionalReaction = true;
            HasObservedHeavyReaction |= damageEvent.DamageMultiplier >= 4 || healthWeight >= 0.72f;
            LastReactionStrength = strength;
            LastImpactDirectionLabel = ResolveDirectionLabel(-localImpactDirection);
        }

        private void HandleEliminated(SimpleHealth eliminatedHealth)
        {
            eliminationActive = true;
            eliminationStartTime = Time.time;
            CurrentDeathBlend = 0f;
            HasObservedElimination = true;
            ReleaseAnimationRigs();
        }

        private void ApplyHitReaction(float envelope)
        {
            float side = Mathf.Clamp(localImpactDirection.x, -1f, 1f);
            float forward = Mathf.Clamp(localImpactDirection.z, -1f, 1f);
            float pitch = -forward * maximumChestPitchDegrees * envelope;
            float yaw = -side * maximumChestYawDegrees * envelope;
            float roll = -side * maximumChestRollDegrees * envelope;
            float headSnap = criticalReaction ? criticalHeadSnapDegrees * envelope : 0f;

            ApplyLocalRotation(pelvis, pitch * 0.16f, yaw * 0.2f, roll * 0.16f);
            ApplyLocalRotation(waist, pitch * 0.32f, yaw * 0.36f, roll * 0.3f);
            ApplyLocalRotation(spine01, pitch * 0.34f, yaw * 0.32f, roll * 0.3f);
            ApplyLocalRotation(chest, pitch * 0.54f, yaw * 0.56f, roll * 0.56f);
            ApplyLocalRotation(neck, -pitch * 0.12f, -yaw * 0.12f, -roll * 0.1f);
            ApplyLocalRotation(head, -pitch * 0.2f - headSnap * forward, -yaw * 0.24f, -roll * 0.22f + headSnap * side);
            ApplyLocalRotation(leftClavicle, pitch * 0.08f, yaw * 0.14f, roll * 0.16f);
            ApplyLocalRotation(rightClavicle, pitch * 0.08f, yaw * 0.14f, roll * 0.16f);

            PeakReactionDegrees = Mathf.Max(PeakReactionDegrees, Mathf.Max(Mathf.Abs(pitch), Mathf.Abs(roll)));
        }

        private void ApplyEliminationCollapse(float blend)
        {
            float eased = Mathf.SmoothStep(0f, 1f, blend);
            float side = Mathf.Clamp(localImpactDirection.x, -1f, 1f);
            float forward = Mathf.Clamp(localImpactDirection.z, -1f, 1f);
            if (Mathf.Abs(forward) < 0.22f)
            {
                forward = -0.42f;
            }

            float pitch = -forward * eliminationPitchDegrees * eased;
            float roll = -side * eliminationRollDegrees * eased;
            float yaw = -side * 10f * eased;
            ApplyLocalRotation(hip, pitch * 0.18f, yaw * 0.25f, roll * 0.22f);
            ApplyLocalRotation(pelvis, pitch * 0.3f, yaw * 0.32f, roll * 0.34f);
            ApplyLocalRotation(waist, pitch * 0.42f, yaw * 0.42f, roll * 0.45f);
            ApplyLocalRotation(spine01, pitch * 0.46f, yaw * 0.38f, roll * 0.48f);
            ApplyLocalRotation(chest, pitch * 0.58f, yaw * 0.5f, roll * 0.62f);
            ApplyLocalRotation(neck, -pitch * 0.12f, -yaw * 0.18f, -roll * 0.14f);
            ApplyLocalRotation(head, -pitch * 0.18f, -yaw * 0.24f, -roll * 0.2f);

            float kneeFold = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.15f, 0.82f, blend)) * 18f;
            ApplyLocalRotation(leftThigh, kneeFold + side * 4f, 0f, side * 3f);
            ApplyLocalRotation(rightThigh, kneeFold - side * 4f, 0f, side * 3f);

            Vector3 offset = new Vector3(
                localImpactDirection.x * eliminationTravelMeters * eased,
                -eliminationHipDropMeters * eased,
                localImpactDirection.z * eliminationTravelMeters * eased);
            hip.localPosition += offset;
            appliedHipLocalOffset = offset;
            PeakReactionDegrees = Mathf.Max(PeakReactionDegrees, Mathf.Abs(pitch));
        }

        private float ResolveActionPriorityWeight(int damageMultiplier)
        {
            if (damageMultiplier >= 4)
            {
                return 1f;
            }

            float weight = 1f;
            if (animator != null)
            {
                if (HasBoolParameter("Aiming") && animator.GetBool("Aiming"))
                {
                    weight *= 0.86f;
                }

                if (HasBoolParameter("Grounded") && !animator.GetBool("Grounded"))
                {
                    weight *= 0.9f;
                }

                if (HasBoolParameter("Crouched") && animator.GetBool("Crouched"))
                {
                    weight *= 0.92f;
                }
            }

            if (weapon != null && weapon.IsReloading)
            {
                weight *= 0.74f;
            }

            return weight;
        }

        private bool ResolveReferences()
        {
            animator ??= GetComponent<Animator>();
            motionRoot ??= transform.root;
            if (motionRoot != null)
            {
                bodyPhysics ??= motionRoot.GetComponent<CharacterBodyPhysics>();
                weapon ??= motionRoot.GetComponent<EnergyWeapon>();
            }

            hip ??= FindDescendant("Hip");
            pelvis ??= FindDescendant("Pelvis");
            waist ??= FindDescendant("Waist");
            spine01 ??= FindDescendant("Spine01");
            chest ??= FindDescendant("Spine02");
            neck ??= FindDescendant("NeckTwist02") ?? FindDescendant("NeckTwist01");
            head ??= FindDescendant("Head");
            leftClavicle ??= FindDescendant("L_Clavicle");
            rightClavicle ??= FindDescendant("R_Clavicle");
            leftThigh ??= FindDescendant("L_Thigh");
            rightThigh ??= FindDescendant("R_Thigh");
            return animator != null
                && motionRoot != null
                && hip != null
                && waist != null
                && chest != null;
        }

        private void RefreshHealthSubscription()
        {
            SimpleHealth resolved = motionRoot != null ? motionRoot.GetComponent<SimpleHealth>() : null;
            if (resolved == health)
            {
                return;
            }

            if (health != null)
            {
                health.DamagedWithContext -= HandleDamaged;
                health.Eliminated -= HandleEliminated;
            }

            health = resolved;
            if (health != null)
            {
                health.DamagedWithContext += HandleDamaged;
                health.Eliminated += HandleEliminated;
            }
        }

        private void ReleaseAnimationRigs()
        {
            Rig[] rigs = GetComponentsInChildren<Rig>(true);
            for (int i = 0; i < rigs.Length; i++)
            {
                Rig rig = rigs[i];
                if (rig != null
                    && (rig.name == PandaWeaponGripPolish.RigObjectName
                        || rig.name == PandaFootPlacementPolish.RigObjectName
                        || rig.name == PandaTraversalContactPolish.RigObjectName))
                {
                    rig.weight = 0f;
                }
            }

            PandaWeaponActionPolish actionPolish = GetComponent<PandaWeaponActionPolish>();
            if (actionPolish != null)
            {
                actionPolish.enabled = false;
            }

            PandaWeaponGripPolish gripPolish = GetComponent<PandaWeaponGripPolish>();
            if (gripPolish != null)
            {
                gripPolish.enabled = false;
            }

            PandaFootPlacementPolish footPolish = GetComponent<PandaFootPlacementPolish>();
            if (footPolish != null)
            {
                footPolish.enabled = false;
            }

            PandaTraversalContactPolish traversalPolish = GetComponent<PandaTraversalContactPolish>();
            if (traversalPolish != null)
            {
                traversalPolish.enabled = false;
            }
        }

        private bool HasBoolParameter(string parameterName)
        {
            if (animator == null)
            {
                return false;
            }

            int hash = Animator.StringToHash(parameterName);
            AnimatorControllerParameter[] parameters = animator.parameters;
            for (int i = 0; i < parameters.Length; i++)
            {
                AnimatorControllerParameter parameter = parameters[i];
                if (parameter.nameHash == hash && parameter.type == AnimatorControllerParameterType.Bool)
                {
                    return true;
                }
            }

            return false;
        }

        private Transform FindDescendant(string targetName)
        {
            Transform[] transforms = GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < transforms.Length; i++)
            {
                if (string.Equals(transforms[i].name, targetName, StringComparison.OrdinalIgnoreCase))
                {
                    return transforms[i];
                }
            }

            return null;
        }

        private void ClearHipOffset()
        {
            if (hip != null && appliedHipLocalOffset.sqrMagnitude > 0f)
            {
                hip.localPosition -= appliedHipLocalOffset;
            }

            appliedHipLocalOffset = Vector3.zero;
        }

        private static void ApplyLocalRotation(Transform bone, float pitch, float yaw, float roll)
        {
            if (bone == null)
            {
                return;
            }

            bone.localRotation = Quaternion.Euler(pitch, yaw, roll) * bone.localRotation;
        }

        private static string ResolveDirectionLabel(Vector3 localSourceDirection)
        {
            if (Mathf.Abs(localSourceDirection.x) > Mathf.Abs(localSourceDirection.z))
            {
                return localSourceDirection.x >= 0f ? "RIGHT" : "LEFT";
            }

            return localSourceDirection.z >= 0f ? "FRONT" : "BACK";
        }
    }
}
