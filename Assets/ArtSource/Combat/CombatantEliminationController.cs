using NeonRoyale.AI;
using NeonRoyale.Player;
using UnityEngine;
using UnityEngine.AI;

namespace NeonRoyale.Combat
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(SimpleHealth))]
    public sealed class CombatantEliminationController : MonoBehaviour
    {
        [SerializeField] private float presentationDuration = 1.45f;
        [SerializeField] private bool dropEquippedWeapon = true;

        private SimpleHealth health;

        public float PresentationDuration => Mathf.Max(0.1f, presentationDuration);
        public bool DropEquippedWeapon => dropEquippedWeapon;
        public bool HasHandledElimination { get; private set; }
        public WeaponPickup DroppedWeapon { get; private set; }

        private void Awake()
        {
            ResolveHealth();
            ApplyHealthDelay();
        }

        private void OnEnable()
        {
            HasHandledElimination = false;
            DroppedWeapon = null;
            ResolveHealth();
            ApplyHealthDelay();
            if (health != null)
            {
                health.Eliminated -= HandleEliminated;
                health.Eliminated += HandleEliminated;
            }
        }

        private void OnDisable()
        {
            if (health != null)
            {
                health.Eliminated -= HandleEliminated;
            }
        }

        public void Configure(float durationSeconds, bool shouldDropEquippedWeapon = true)
        {
            presentationDuration = Mathf.Max(0.1f, durationSeconds);
            dropEquippedWeapon = shouldDropEquippedWeapon;
            ResolveHealth();
            ApplyHealthDelay();
        }

        private void HandleEliminated(SimpleHealth eliminatedHealth)
        {
            if (HasHandledElimination)
            {
                return;
            }

            HasHandledElimination = true;
            StopCombatAndMovement();
            DropCurrentWeapon();
        }

        private void StopCombatAndMovement()
        {
            EnergyWeapon weapon = GetComponent<EnergyWeapon>();
            if (weapon != null)
            {
                weapon.CancelReload();
                weapon.enabled = false;
            }

            CharacterActiveAbility ability = GetComponent<CharacterActiveAbility>();
            if (ability != null)
            {
                ability.enabled = false;
            }

            ThirdPersonMotor motor = GetComponent<ThirdPersonMotor>();
            if (motor != null)
            {
                motor.enabled = false;
            }

            PickupInteractor interactor = GetComponent<PickupInteractor>();
            if (interactor != null)
            {
                interactor.enabled = false;
            }

            SimpleBattleBot bot = GetComponent<SimpleBattleBot>();
            if (bot != null)
            {
                bot.enabled = false;
            }

            NavMeshAgent agent = GetComponent<NavMeshAgent>();
            if (agent != null && agent.enabled)
            {
                if (agent.isOnNavMesh)
                {
                    agent.isStopped = true;
                    agent.ResetPath();
                }

                agent.velocity = Vector3.zero;
                agent.enabled = false;
            }

            Rigidbody body = GetComponent<Rigidbody>();
            if (body != null && !body.isKinematic)
            {
                body.linearVelocity = Vector3.zero;
                body.angularVelocity = Vector3.zero;
            }
        }

        private void DropCurrentWeapon()
        {
            WeaponLoadout loadout = GetComponent<WeaponLoadout>();
            if (loadout == null || !loadout.HasWeapon)
            {
                return;
            }

            Projectile projectile = loadout.ProjectilePrefab;
            GameObject flashPrefab = loadout.MuzzleFlashPrefab;
            LootRarity rarity = loadout.CurrentRarity;
            int magazineAmmo = loadout.CurrentMagazineAmmo;
            if (dropEquippedWeapon)
            {
                DroppedWeapon = WeaponPickupSpawner.SpawnDroppedWeapon(
                    gameObject,
                    projectile,
                    flashPrefab,
                    rarity,
                    magazineAmmo);
            }

            loadout.ClearWeapon(false);
        }

        private void ResolveHealth()
        {
            health ??= GetComponent<SimpleHealth>();
        }

        private void ApplyHealthDelay()
        {
            if (health != null)
            {
                health.ConfigureEliminationDisableDelay(PresentationDuration);
            }
        }
    }
}
