using System.Collections.Generic;
using NeonRoyale.Core;
using NeonRoyale.Player;
using UnityEngine;
using UnityEngine.AI;

namespace NeonRoyale.Combat
{
    public sealed class CharacterActiveAbility : MonoBehaviour
    {
        [SerializeField] private CharacterDefinition definition;
        [SerializeField] private LayerMask impactMask = -1;
        [SerializeField] private float stompRadius = 6.2f;
        [SerializeField] private float stompDamage = 15f;
        [SerializeField] private float dashDistance = 6.2f;

        private readonly HashSet<SimpleHealth> affectedTargets = new HashSet<SimpleHealth>();
        private SimpleHealth self;
        private CombatantStatusEffects statusEffects;
        private CharacterController controller;
        private NavMeshAgent agent;
        private LocalPlayerMarker localPlayer;
        private float cooldownEndTime;
        private float activeEndTime;
        private float lastActivatedTime = -999f;
        private CharacterAbilityActiveVfx activeVfx;

        public CharacterDefinition Definition => definition;
        public CharacterAbilityRole AbilityRole => definition != null ? definition.abilityRole : CharacterAbilityRole.Leader;
        public string AbilityName => GetAbilityName(AbilityRole);
        public float CooldownDuration => GetCooldownDuration(AbilityRole);
        public float ActiveDuration => GetActiveDuration(AbilityRole);
        public float CooldownRemaining => Mathf.Max(0f, cooldownEndTime - Time.time);
        public float ActiveRemaining => Mathf.Max(0f, activeEndTime - Time.time);
        public bool IsActive => Time.time < activeEndTime;
        public bool IsReady => CooldownRemaining <= 0f;
        public bool CanActivate => IsReady && (self == null || self.IsAlive);
        public float LastActivatedTime => lastActivatedTime;
        public float CooldownNormalized => CooldownDuration > 0f ? Mathf.Clamp01(CooldownRemaining / CooldownDuration) : 0f;
        public float ActiveNormalized => ActiveDuration > 0f ? Mathf.Clamp01(ActiveRemaining / ActiveDuration) : 0f;
        public Color AbilityColor => ResolveAbilityColor();

        private void Awake()
        {
            self = GetComponent<SimpleHealth>();
            statusEffects = GetComponent<CombatantStatusEffects>();
            controller = GetComponent<CharacterController>();
            agent = GetComponent<NavMeshAgent>();
            localPlayer = GetComponent<LocalPlayerMarker>();
        }

        private void Update()
        {
            if (localPlayer == null)
            {
                localPlayer = GetComponent<LocalPlayerMarker>();
            }

            if (localPlayer != null
                && !GameplayCursorLock.IsGameplayInputBlocked
                && GameInput.ActiveAbilityDown)
            {
                TryActivate(null);
            }

            UpdateActiveVisual();
        }

        public void Configure(CharacterDefinition characterDefinition)
        {
            definition = characterDefinition;
        }

        public bool TryActivate(SimpleHealth target)
        {
            RefreshReferences();
            if (!CanActivate)
            {
                return false;
            }

            bool activated;
            switch (AbilityRole)
            {
                case CharacterAbilityRole.Infiltrator:
                    activated = ActivateHoloInterference();
                    break;
                case CharacterAbilityRole.Tank:
                    activated = ActivateNeonStomp();
                    break;
                case CharacterAbilityRole.Speedster:
                    activated = ActivateGlideBurst(target);
                    break;
                case CharacterAbilityRole.Attacker:
                    activated = ActivateHuntFrenzy();
                    break;
                case CharacterAbilityRole.Defender:
                    activated = ActivateTacticalShell();
                    break;
                default:
                    activated = ActivateZenPulse();
                    break;
            }

            if (!activated)
            {
                return false;
            }

            cooldownEndTime = Time.time + CooldownDuration;
            lastActivatedTime = Time.time;
            EnsureActiveVisual();
            CharacterAbilityAudioFeedback.PlayActivation(gameObject, AbilityRole);
            CharacterAbilityTransientVisual.SpawnActivationBurst(transform, AbilityRole, AbilityColor);
            UpdateActiveVisual(true);
            return true;
        }

        public float ResolveIncomingDamageMultiplier(GameObject damageSource)
        {
            if (!IsActive)
            {
                return 1f;
            }

            switch (AbilityRole)
            {
                case CharacterAbilityRole.Leader:
                    return 0.85f;
                case CharacterAbilityRole.Defender:
                    return IsDamageFromFront(damageSource) ? 0.55f : 0.78f;
                default:
                    return 1f;
            }
        }

        public float ResolveOutgoingDamageMultiplier(SimpleHealth target)
        {
            if (!IsActive || AbilityRole != CharacterAbilityRole.Attacker || target == null)
            {
                return 1f;
            }

            float distance = Vector3.Distance(transform.position, target.transform.position);
            return distance <= 13f ? Mathf.Lerp(1.12f, 1.02f, Mathf.InverseLerp(5f, 13f, distance)) : 1f;
        }

        public float ResolveAimSpreadMultiplier(bool isAiming, bool isMoving)
        {
            if (!IsActive)
            {
                return 1f;
            }

            switch (AbilityRole)
            {
                case CharacterAbilityRole.Leader:
                    return 0.8f;
                case CharacterAbilityRole.Infiltrator:
                    return isAiming ? 0.86f : 0.92f;
                case CharacterAbilityRole.Speedster:
                    return isMoving ? 0.72f : 0.82f;
                case CharacterAbilityRole.Defender:
                    return isAiming ? 0.9f : 1f;
                default:
                    return 1f;
            }
        }

        public float ResolveMoveSpeedMultiplier(bool isAiming, bool isCrouched)
        {
            if (!IsActive)
            {
                return 1f;
            }

            switch (AbilityRole)
            {
                case CharacterAbilityRole.Speedster:
                    return 1.06f;
                case CharacterAbilityRole.Defender:
                    return 0.8f;
                default:
                    return 1f;
            }
        }

        public float ResolveFireRateMultiplier()
        {
            return IsActive && AbilityRole == CharacterAbilityRole.Leader ? 1.12f : 1f;
        }

        private bool ActivateZenPulse()
        {
            StartTimedAbility(5f);
            return true;
        }

        private bool ActivateHoloInterference()
        {
            StartTimedAbility(4f);
            EnsureStatusEffects();
            if (statusEffects != null)
            {
                statusEffects.ApplySpeedBoost(1.2f, 2f);
            }

            SpawnHoloDecoy(4f);
            return true;
        }

        private bool ActivateNeonStomp()
        {
            StartTimedAbility(5f);
            EnsureStatusEffects();
            if (statusEffects != null)
            {
                statusEffects.ApplyShield(0.75f, 5f);
            }

            ApplyStompImpact();
            CharacterAbilityTransientVisual.SpawnGroundRing(transform.position, AbilityColor, 0.7f, stompRadius, 0.42f, 0.12f, 0f, 220f);
            return true;
        }

        private bool ActivateGlideBurst(SimpleHealth target)
        {
            StartTimedAbility(3f);
            Vector3 startPosition = transform.position;
            Dash(target);
            CharacterAbilityTransientVisual.SpawnDashTrail(startPosition + Vector3.up * 1.05f, transform.position + Vector3.up * 1.05f, AbilityColor);
            return true;
        }

        private bool ActivateHuntFrenzy()
        {
            StartTimedAbility(4f);
            EnsureStatusEffects();
            if (statusEffects != null)
            {
                statusEffects.ApplySpeedBoost(1.15f, 4f);
            }

            return true;
        }

        private bool ActivateTacticalShell()
        {
            StartTimedAbility(5f);
            return true;
        }

        private void StartTimedAbility(float duration)
        {
            activeEndTime = Mathf.Max(activeEndTime, Time.time + Mathf.Max(0.1f, duration));
        }

        private void Dash(SimpleHealth target)
        {
            Vector3 direction = ResolveDashDirection(target);
            if (direction.sqrMagnitude <= 0.01f)
            {
                direction = transform.forward;
            }

            direction.y = 0f;
            direction.Normalize();
            float distance = dashDistance;
            Vector3 origin = transform.position + Vector3.up * 0.9f;
            if (Physics.SphereCast(origin, 0.42f, direction, out RaycastHit hit, dashDistance, impactMask, QueryTriggerInteraction.Ignore))
            {
                distance = Mathf.Max(0.5f, hit.distance - 0.55f);
            }

            Vector3 destination = transform.position + direction * distance;
            if (agent == null)
            {
                agent = GetComponent<NavMeshAgent>();
            }

            if (agent != null && agent.enabled && agent.isOnNavMesh)
            {
                if (NavMesh.SamplePosition(destination, out NavMeshHit navHit, 2.5f, NavMesh.AllAreas))
                {
                    agent.Warp(navHit.position);
                    return;
                }
            }

            if (controller == null)
            {
                controller = GetComponent<CharacterController>();
            }

            if (controller != null && controller.enabled)
            {
                controller.Move(destination - transform.position);
            }
            else
            {
                transform.position = destination;
            }
        }

        private Vector3 ResolveDashDirection(SimpleHealth target)
        {
            if (localPlayer == null)
            {
                localPlayer = GetComponent<LocalPlayerMarker>();
            }

            if (localPlayer != null)
            {
                Vector2 input = GameInput.ReadMove();
                if (input.sqrMagnitude > 0.01f)
                {
                    Vector3 inputDirection = new Vector3(input.x, 0f, input.y).normalized;
                    if (Camera.main != null)
                    {
                        inputDirection = Quaternion.Euler(0f, Camera.main.transform.eulerAngles.y, 0f) * inputDirection;
                    }

                    return inputDirection;
                }

                return transform.forward;
            }

            if (target != null)
            {
                Vector3 toTarget = target.transform.position - transform.position;
                toTarget.y = 0f;
                if (self != null && self.NormalizedHealth < 0.35f)
                {
                    toTarget = -toTarget;
                }

                return toTarget;
            }

            return transform.forward;
        }

        private void ApplyStompImpact()
        {
            affectedTargets.Clear();
            Collider[] hits = Physics.OverlapSphere(transform.position, stompRadius, impactMask, QueryTriggerInteraction.Ignore);
            foreach (Collider hit in hits)
            {
                if (hit == null || hit.transform.IsChildOf(transform))
                {
                    continue;
                }

                SimpleHealth targetHealth = hit.GetComponentInParent<SimpleHealth>();
                if (targetHealth == null || targetHealth == self || !targetHealth.IsAlive || affectedTargets.Contains(targetHealth))
                {
                    continue;
                }

                affectedTargets.Add(targetHealth);
                targetHealth.ApplyDamage(stompDamage, gameObject);
                PushTarget(targetHealth);
            }
        }

        private void PushTarget(SimpleHealth targetHealth)
        {
            Vector3 away = targetHealth.transform.position - transform.position;
            away.y = 0f;
            if (away.sqrMagnitude <= 0.01f)
            {
                away = transform.forward;
            }

            away.Normalize();
            float pushMultiplier = ResolvePushMultiplier(targetHealth);
            CharacterController targetController = targetHealth.GetComponent<CharacterController>();
            if (targetController != null && targetController.enabled)
            {
                targetController.Move(away * (2.4f * pushMultiplier) + Vector3.up * 0.15f);
            }

            NavMeshAgent targetAgent = targetHealth.GetComponent<NavMeshAgent>();
            if (targetAgent != null && targetAgent.enabled && targetAgent.isOnNavMesh)
            {
                Vector3 requested = targetHealth.transform.position + away * (3.2f * pushMultiplier);
                if (NavMesh.SamplePosition(requested, out NavMeshHit navHit, 3.5f, NavMesh.AllAreas))
                {
                    targetAgent.Warp(navHit.position);
                }
            }
        }

        private static float ResolvePushMultiplier(SimpleHealth targetHealth)
        {
            CharacterBodyPhysics bodyPhysics = targetHealth != null ? targetHealth.GetComponent<CharacterBodyPhysics>() : null;
            return bodyPhysics != null ? bodyPhysics.PushResistanceMultiplier : 1f;
        }

        private void SpawnHoloDecoy(float duration)
        {
            Vector3 side = Vector3.Cross(Vector3.up, transform.forward).normalized;
            if (side.sqrMagnitude <= 0.01f)
            {
                side = transform.right;
            }

            Vector3 position = transform.position - transform.forward * 1.6f + side * 1.2f;
            GameObject decoy = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            decoy.name = "Holo Decoy";
            decoy.transform.position = position;
            decoy.transform.rotation = transform.rotation;
            decoy.transform.localScale = new Vector3(0.92f, 1.08f, 0.92f);

            SimpleHealth decoyHealth = decoy.AddComponent<SimpleHealth>();
            decoyHealth.ApplyMaxHealth(1f);

            Renderer renderer = decoy.GetComponent<Renderer>();
            if (renderer != null)
            {
                Material material = new Material(Shader.Find("Standard"));
                Color color = AbilityColor;
                color.a = 0.42f;
                material.color = color;
                material.SetColor("_EmissionColor", new Color(color.r * 3.1f, color.g * 3.1f, color.b * 3.1f, 1f));
                material.EnableKeyword("_EMISSION");
                material.SetFloat("_Mode", 3f);
                material.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                material.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                material.SetInt("_ZWrite", 0);
                material.renderQueue = 3000;
                renderer.material = material;
            }

            CharacterAbilityTransientVisual.EnhanceHoloDecoy(decoy, AbilityColor, duration);

            Destroy(decoy, duration + 0.2f);
        }

        private bool IsDamageFromFront(GameObject damageSource)
        {
            if (damageSource == null)
            {
                return true;
            }

            Vector3 toSource = damageSource.transform.position - transform.position;
            toSource.y = 0f;
            if (toSource.sqrMagnitude <= 0.01f)
            {
                return true;
            }

            return Vector3.Dot(transform.forward, toSource.normalized) >= -0.05f;
        }

        private void RefreshReferences()
        {
            if (self == null)
            {
                self = GetComponent<SimpleHealth>();
            }

            if (controller == null)
            {
                controller = GetComponent<CharacterController>();
            }

            if (agent == null)
            {
                agent = GetComponent<NavMeshAgent>();
            }
        }

        private void EnsureStatusEffects()
        {
            if (statusEffects == null)
            {
                statusEffects = GetComponent<CombatantStatusEffects>();
            }
        }

        private void EnsureActiveVisual()
        {
            if (activeVfx == null)
            {
                activeVfx = GetComponent<CharacterAbilityActiveVfx>();
            }

            if (activeVfx == null)
            {
                activeVfx = gameObject.AddComponent<CharacterAbilityActiveVfx>();
            }

            activeVfx.Configure(AbilityRole, AbilityColor);
        }

        private void UpdateActiveVisual()
        {
            UpdateActiveVisual(false);
        }

        private void UpdateActiveVisual(bool force)
        {
            if (activeVfx == null && !IsActive)
            {
                return;
            }

            EnsureActiveVisual();
            activeVfx.SetActiveVisual(IsActive, ActiveNormalized, force);
        }

        private Color ResolveAbilityColor()
        {
            if (definition != null)
            {
                Color color = Color.Lerp(definition.primaryNeonColor, definition.secondaryNeonColor, 0.35f);
                color.a = 1f;
                return color;
            }

            return CharacterAbilityVisualPalette.GetRoleColor(AbilityRole);
        }

        private static Material CreateAbilityMaterial(Color color, float emission)
        {
            Material material = new Material(Shader.Find("Standard"));
            color.a = 0.42f;
            material.color = color;
            material.SetColor("_EmissionColor", new Color(color.r * emission, color.g * emission, color.b * emission, 1f));
            material.EnableKeyword("_EMISSION");
            CharacterAbilityVisualPalette.ConfigureTransparentMaterial(material);
            return material;
        }

        private static string GetAbilityName(CharacterAbilityRole role)
        {
            switch (role)
            {
                case CharacterAbilityRole.Infiltrator:
                    return "Interferencia Holo";
                case CharacterAbilityRole.Tank:
                    return "Pisoton Neon";
                case CharacterAbilityRole.Speedster:
                    return "Impulso Rasante";
                case CharacterAbilityRole.Attacker:
                    return "Frenesi de Caza";
                case CharacterAbilityRole.Defender:
                    return "Caparazon Tactico";
                default:
                    return "Pulso Zen";
            }
        }

        private static float GetCooldownDuration(CharacterAbilityRole role)
        {
            switch (role)
            {
                case CharacterAbilityRole.Infiltrator:
                    return 30f;
                case CharacterAbilityRole.Tank:
                    return 32f;
                case CharacterAbilityRole.Speedster:
                    return 22f;
                case CharacterAbilityRole.Attacker:
                    return 26f;
                case CharacterAbilityRole.Defender:
                    return 34f;
                default:
                    return 28f;
            }
        }

        private static float GetActiveDuration(CharacterAbilityRole role)
        {
            switch (role)
            {
                case CharacterAbilityRole.Infiltrator:
                case CharacterAbilityRole.Attacker:
                    return 4f;
                case CharacterAbilityRole.Speedster:
                    return 3f;
                default:
                    return 5f;
            }
        }
    }
}
