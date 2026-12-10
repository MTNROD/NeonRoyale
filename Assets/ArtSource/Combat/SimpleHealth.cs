using System;
using System.Collections;
using UnityEngine;

namespace NeonRoyale.Combat
{
    public readonly struct DamageEvent
    {
        public DamageEvent(
            float requestedDamage,
            float appliedDamage,
            GameObject source,
            SimpleHealth attacker,
            Vector3 impactPoint,
            Vector3 impactDirection,
            int damageMultiplier,
            string hitZoneLabel,
            bool isCriticalHit)
        {
            RequestedDamage = requestedDamage;
            AppliedDamage = appliedDamage;
            Source = source;
            Attacker = attacker;
            ImpactPoint = impactPoint;
            ImpactDirection = impactDirection.sqrMagnitude > 0.0001f
                ? impactDirection.normalized
                : Vector3.zero;
            DamageMultiplier = Mathf.Max(1, damageMultiplier);
            HitZoneLabel = hitZoneLabel ?? string.Empty;
            IsCriticalHit = isCriticalHit;
        }

        public float RequestedDamage { get; }
        public float AppliedDamage { get; }
        public GameObject Source { get; }
        public SimpleHealth Attacker { get; }
        public Vector3 ImpactPoint { get; }
        public Vector3 ImpactDirection { get; }
        public int DamageMultiplier { get; }
        public string HitZoneLabel { get; }
        public bool IsCriticalHit { get; }
        public bool HasImpactDirection => ImpactDirection.sqrMagnitude > 0.0001f;
    }

    public sealed class SimpleHealth : MonoBehaviour
    {
        [SerializeField] private float maxHealth = 100f;
        [SerializeField] private float eliminationDisableDelay;

        public event Action<SimpleHealth> Eliminated;
        public event Action<SimpleHealth> HealthChanged;
        public event Action<SimpleHealth, float> Damaged;
        public event Action<SimpleHealth, float, SimpleHealth> DamagedDetailed;
        public event Action<SimpleHealth, DamageEvent> DamagedWithContext;

        public float CurrentHealth { get; private set; }
        public float MaxHealth => maxHealth;
        public float NormalizedHealth => maxHealth > 0f ? CurrentHealth / maxHealth : 0f;
        public bool IsAlive => CurrentHealth > 0f;
        public SimpleHealth LastDamageDealer { get; private set; }
        public DamageEvent LastDamageEvent { get; private set; }
        public float EliminationDisableDelay => Mathf.Max(0f, eliminationDisableDelay);

        private Coroutine disableAfterEliminationRoutine;
        private bool eliminationRaised;

        private void Awake()
        {
            CurrentHealth = maxHealth;
        }

        public void ApplyMaxHealth(float value)
        {
            if (disableAfterEliminationRoutine != null)
            {
                StopCoroutine(disableAfterEliminationRoutine);
                disableAfterEliminationRoutine = null;
            }

            maxHealth = Mathf.Max(1f, value);
            CurrentHealth = maxHealth;
            eliminationRaised = false;
            LastDamageDealer = null;
            LastDamageEvent = default;
            HealthChanged?.Invoke(this);
        }

        public void ConfigureEliminationDisableDelay(float seconds)
        {
            eliminationDisableDelay = Mathf.Max(0f, seconds);
        }

        public bool Heal(float amount)
        {
            if (!IsAlive || CurrentHealth >= maxHealth)
            {
                return false;
            }

            float previousHealth = CurrentHealth;
            CurrentHealth = Mathf.Min(maxHealth, CurrentHealth + Mathf.Max(0f, amount));
            if (CurrentHealth <= previousHealth)
            {
                return false;
            }

            HealthChanged?.Invoke(this);
            return true;
        }

        public void TakeDamage(float amount)
        {
            ApplyDamage(amount, null);
        }

        public void TakeDamage(float amount, GameObject damageSource)
        {
            ApplyDamage(amount, damageSource);
        }

        public float ApplyDamage(float amount, GameObject damageSource)
        {
            Vector3 impactPoint = transform.position + Vector3.up * 0.9f;
            Vector3 impactDirection = ResolveFallbackImpactDirection(damageSource);
            return ApplyDamage(
                amount,
                damageSource,
                impactPoint,
                impactDirection,
                1,
                string.Empty,
                false);
        }

        public float ApplyDamage(
            float amount,
            GameObject damageSource,
            Vector3 impactPoint,
            Vector3 impactDirection,
            int damageMultiplier,
            string hitZoneLabel,
            bool isCriticalHit)
        {
            if (!IsAlive)
            {
                return 0f;
            }

            float appliedDamage = Mathf.Max(0f, amount);
            CombatantStatusEffects statusEffects = GetComponent<CombatantStatusEffects>();
            if (statusEffects != null)
            {
                appliedDamage *= statusEffects.IncomingDamageMultiplier;
            }

            CharacterGameplayProfile gameplayProfile = GetComponent<CharacterGameplayProfile>();
            if (gameplayProfile != null)
            {
                appliedDamage *= gameplayProfile.ResolveIncomingDamageMultiplier(damageSource);
            }

            if (appliedDamage <= 0f)
            {
                return 0f;
            }

            LastDamageDealer = damageSource != null
                ? damageSource.GetComponentInParent<SimpleHealth>()
                : null;

            if (impactDirection.sqrMagnitude <= 0.0001f)
            {
                impactDirection = ResolveFallbackImpactDirection(damageSource);
            }

            CurrentHealth = Mathf.Max(0f, CurrentHealth - appliedDamage);
            LastDamageEvent = new DamageEvent(
                amount,
                appliedDamage,
                damageSource,
                LastDamageDealer,
                impactPoint,
                impactDirection,
                damageMultiplier,
                hitZoneLabel,
                isCriticalHit);
            DamagedWithContext?.Invoke(this, LastDamageEvent);
            DamagedDetailed?.Invoke(this, appliedDamage, LastDamageDealer);
            Damaged?.Invoke(this, appliedDamage);
            HealthChanged?.Invoke(this);
            if (CurrentHealth <= 0f && !eliminationRaised)
            {
                eliminationRaised = true;
                Eliminated?.Invoke(this);
                float delay = EliminationDisableDelay;
                if (delay <= 0f)
                {
                    gameObject.SetActive(false);
                }
                else
                {
                    disableAfterEliminationRoutine = StartCoroutine(DisableAfterElimination(delay));
                }
            }

            return appliedDamage;
        }

        private Vector3 ResolveFallbackImpactDirection(GameObject damageSource)
        {
            if (damageSource != null)
            {
                Vector3 direction = transform.position - damageSource.transform.position;
                direction.y = 0f;
                if (direction.sqrMagnitude > 0.0001f)
                {
                    return direction.normalized;
                }
            }

            return -transform.forward;
        }

        private IEnumerator DisableAfterElimination(float delay)
        {
            yield return new WaitForSeconds(Mathf.Max(0.01f, delay));
            disableAfterEliminationRoutine = null;
            gameObject.SetActive(false);
        }
    }
}
