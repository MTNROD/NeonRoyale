using NeonRoyale.Core;
using NeonRoyale.Player;
using UnityEngine;

namespace NeonRoyale.Combat
{
    public sealed class CharacterGameplayProfile : MonoBehaviour
    {
        [SerializeField] private CharacterDefinition definition;

        private CharacterActiveAbility activeAbility;

        public CharacterDefinition Definition => definition;
        public CharacterAbilityRole AbilityRole => definition != null ? definition.abilityRole : CharacterAbilityRole.Leader;

        public void Configure(CharacterDefinition characterDefinition)
        {
            definition = characterDefinition;
            ActiveAbility?.Configure(characterDefinition);
        }

        public float ResolveIncomingDamageMultiplier(GameObject damageSource)
        {
            float multiplier = 1f;
            if (damageSource == null)
            {
                return 1f;
            }

            switch (AbilityRole)
            {
                case CharacterAbilityRole.Leader:
                    multiplier *= 0.98f;
                    break;
                case CharacterAbilityRole.Tank:
                    multiplier *= 0.94f;
                    break;
                case CharacterAbilityRole.Defender:
                    multiplier *= IsDefensiveStance() ? 0.88f : 0.96f;
                    break;
            }

            CharacterActiveAbility ability = ActiveAbility;
            return multiplier * (ability != null ? ability.ResolveIncomingDamageMultiplier(damageSource) : 1f);
        }

        public float ResolveOutgoingDamageMultiplier(SimpleHealth target)
        {
            if (AbilityRole != CharacterAbilityRole.Attacker || target == null)
            {
                return 1f;
            }

            float multiplier = 1f;
            float distance = Vector3.Distance(transform.position, target.transform.position);
            if (distance <= 12f)
            {
                multiplier *= Mathf.Lerp(1.08f, 1f, Mathf.InverseLerp(6f, 12f, distance));
            }

            CharacterActiveAbility ability = ActiveAbility;
            return multiplier * (ability != null ? ability.ResolveOutgoingDamageMultiplier(target) : 1f);
        }

        public float ResolveWeaponHoldMultiplier()
        {
            switch (AbilityRole)
            {
                case CharacterAbilityRole.Infiltrator:
                    return 0.72f;
                case CharacterAbilityRole.Speedster:
                    return 0.9f;
                case CharacterAbilityRole.Leader:
                    return 0.92f;
                default:
                    return 1f;
            }
        }

        public float ResolveAimSpreadMultiplier(bool isAiming, bool isMoving)
        {
            float multiplier = 1f;
            switch (AbilityRole)
            {
                case CharacterAbilityRole.Leader:
                    multiplier *= 0.95f;
                    break;
                case CharacterAbilityRole.Speedster:
                    multiplier *= isMoving ? 0.82f : 0.92f;
                    break;
                case CharacterAbilityRole.Defender:
                    multiplier *= isAiming ? 0.94f : 1f;
                    break;
                case CharacterAbilityRole.Infiltrator:
                    multiplier *= isAiming ? 0.96f : 1f;
                    break;
            }

            CharacterActiveAbility ability = ActiveAbility;
            return multiplier * (ability != null ? ability.ResolveAimSpreadMultiplier(isAiming, isMoving) : 1f);
        }

        public float ResolveMoveSpeedMultiplier(bool isAiming, bool isCrouched)
        {
            float multiplier = 1f;
            switch (AbilityRole)
            {
                case CharacterAbilityRole.Speedster:
                    multiplier *= isAiming ? 1.08f : 1f;
                    break;
                case CharacterAbilityRole.Infiltrator:
                    multiplier *= isCrouched ? 1.18f : 1f;
                    break;
                case CharacterAbilityRole.Defender:
                    multiplier *= isAiming || isCrouched ? 0.96f : 1f;
                    break;
            }

            CharacterActiveAbility ability = ActiveAbility;
            return multiplier * (ability != null ? ability.ResolveMoveSpeedMultiplier(isAiming, isCrouched) : 1f);
        }

        public float ResolveFireRateMultiplier()
        {
            CharacterActiveAbility ability = ActiveAbility;
            return ability != null ? ability.ResolveFireRateMultiplier() : 1f;
        }

        private bool IsDefensiveStance()
        {
            ThirdPersonMotor motor = GetComponent<ThirdPersonMotor>();
            return motor != null && (motor.IsAiming || motor.IsCrouched);
        }

        private CharacterActiveAbility ActiveAbility
        {
            get
            {
                if (activeAbility == null)
                {
                    activeAbility = GetComponent<CharacterActiveAbility>();
                }

                return activeAbility;
            }
        }
    }
}
