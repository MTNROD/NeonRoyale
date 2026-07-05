using System;
using UnityEngine;

namespace NeonRoyale.Combat
{
    public sealed class SimpleHealth : MonoBehaviour
    {
        [SerializeField] private float maxHealth = 100f;

        public event Action<SimpleHealth> Eliminated;
        public event Action<SimpleHealth> HealthChanged;
        public event Action<SimpleHealth, float> Damaged;
        public event Action<SimpleHealth, float, SimpleHealth> DamagedDetailed;

        public float CurrentHealth { get; private set; }
        public float MaxHealth => maxHealth;
        public float NormalizedHealth => maxHealth > 0f ? CurrentHealth / maxHealth : 0f;
        public bool IsAlive => CurrentHealth > 0f;
        public SimpleHealth LastDamageDealer { get; private set; }

        private void Awake()
        {
            CurrentHealth = maxHealth;
        }

        public void ApplyMaxHealth(float value)
        {
            maxHealth = Mathf.Max(1f, value);
            CurrentHealth = maxHealth;
            HealthChanged?.Invoke(this);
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

            if (damageSource != null)
            {
                LastDamageDealer = damageSource.GetComponentInParent<SimpleHealth>();
            }
            else
            {
                LastDamageDealer = null;
            }

            CurrentHealth = Mathf.Max(0f, CurrentHealth - appliedDamage);
            DamagedDetailed?.Invoke(this, appliedDamage, LastDamageDealer);
            Damaged?.Invoke(this, appliedDamage);
            HealthChanged?.Invoke(this);
            if (CurrentHealth <= 0f)
            {
                Eliminated?.Invoke(this);
                gameObject.SetActive(false);
            }

            return appliedDamage;
        }
    }
}
