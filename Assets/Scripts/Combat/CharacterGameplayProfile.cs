using NeonRoyale.Core;
using NeonRoyale.Player;
using UnityEngine;

namespace NeonRoyale.Combat
{
    public sealed class CharacterGameplayProfile : MonoBehaviour
    {
        [SerializeField] private CharacterDefinition definition;

        public CharacterDefinition Definition => definition;
        public CharacterAbilityRole AbilityRole => definition != null ? definition.abilityRole : CharacterAbilityRole.Leader;

        public void Configure(CharacterDefinition characterDefinition)
        {
            definition = characterDefinition;
        }

        public float ResolveIncomingDamageMultiplier(GameObject damageSource)
        {
            if (damageSource == null)
            {
                return 1f;
            }

            switch (AbilityRole)
            {
                case CharacterAbilityRole.Leader:
                    return 0.98f;
                case CharacterAbilityRole.Tank:
                    return 0.94f;
                case CharacterAbilityRole.Defender:
                    return IsDefensiveStance() ? 0.88f : 0.96f;
                default:
                    return 1f;
            }
        }

        public float ResolveOutgoingDamageMultiplier(SimpleHealth target)
        {
            if (AbilityRole != CharacterAbilityRole.Attacker || target == null)
            {
                return 1f;
            }

            float distance = Vector3.Distance(transform.position, target.transform.position);
            return distance <= 12f ? Mathf.Lerp(1.08f, 1f, Mathf.InverseLerp(6f, 12f, distance)) : 1f;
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
            switch (AbilityRole)
            {
                case CharacterAbilityRole.Leader:
                    return 0.95f;
                case CharacterAbilityRole.Speedster:
                    return isMoving ? 0.82f : 0.92f;
                case CharacterAbilityRole.Defender:
                    return isAiming ? 0.94f : 1f;
                case CharacterAbilityRole.Infiltrator:
                    return isAiming ? 0.96f : 1f;
                default:
                    return 1f;
            }
        }

        public float ResolveMoveSpeedMultiplier(bool isAiming, bool isCrouched)
        {
            switch (AbilityRole)
            {
                case CharacterAbilityRole.Speedster:
                    return isAiming ? 1.08f : 1f;
                case CharacterAbilityRole.Infiltrator:
                    return isCrouched ? 1.18f : 1f;
                case CharacterAbilityRole.Defender:
                    return isAiming || isCrouched ? 0.96f : 1f;
                default:
                    return 1f;
            }
        }

        private bool IsDefensiveStance()
        {
            ThirdPersonMotor motor = GetComponent<ThirdPersonMotor>();
            return motor != null && (motor.IsAiming || motor.IsCrouched);
        }
    }
}
