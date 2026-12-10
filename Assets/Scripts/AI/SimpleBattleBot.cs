using NeonRoyale.Combat;
using NeonRoyale.Core;
using NeonRoyale.Player;
using UnityEngine;
using UnityEngine.AI;

namespace NeonRoyale.AI
{
    public sealed class SimpleBattleBot : MonoBehaviour
    {
        [SerializeField] private float moveSpeed = 4.5f;
        [SerializeField] private float sprintSpeed = 7.2f;
        [SerializeField] private float detectionRadius = 220f;
        [SerializeField] private float attackRange = 34f;
        [SerializeField] private float botAimSpreadDegrees = 2.2f;
        [SerializeField] private float preferredCombatDistance = 18f;
        [SerializeField] private float closeCombatDistance = 8.5f;
        [SerializeField] private float legendaryChargeMinDistance = 10f;
        [SerializeField] private float legendaryChargeMaxDistance = 25f;
        [SerializeField] private float legendaryChargeCooldownMin = 1.4f;
        [SerializeField] private float legendaryChargeCooldownMax = 2.8f;
        [SerializeField] private float combatLootPickupRadius = 6.5f;
        [SerializeField] private float emergencyLootPickupRadius = 16f;
        [SerializeField] private float strategicLootSearchRadius = 30f;
        [SerializeField] private float disengageHealthThreshold = 0.32f;
        [SerializeField] private float repathInterval = 0.35f;
        [SerializeField] private float combatDecisionInterval = 0.7f;
        [SerializeField] private float coverSearchRadius = 13f;
        [SerializeField] private float projectileThreatRadius = 7f;
        [SerializeField] private float jumpHeight = 1.35f;
        [SerializeField] private float gravity = -24f;
        [SerializeField] private float jumpCooldown = 0.85f;
        [SerializeField] private float dropProbeDistance = 4.5f;
        [SerializeField] private float safeDropHeight = 9f;
        [SerializeField] private Projectile projectilePrefab;
        [SerializeField] private Transform muzzle;
        [SerializeField] private GameObject muzzleFlashPrefab;

        private CharacterController controller;
        private NavMeshAgent agent;
        private CharacterTraversalController traversal;
        private SimpleHealth self;
        private WeaponLoadout loadout;
        private EnergyWeapon weapon;
        private CombatInventory inventory;
        private CombatantStatusEffects statusEffects;
        private CharacterGameplayProfile gameplayProfile;
        private CharacterActiveAbility activeAbility;
        private WeaponPickup pickupTarget;
        private UtilityPickup utilityTarget;
        private BlasterAmmoPickup ammoTarget;
        private float nextRepathTime;
        private float nextCombatMoveTime;
        private float nextPickupSearchTime;
        private float nextUtilitySearchTime;
        private float nextAmmoSearchTime;
        private float nextUtilityUseTime;
        private float nextActiveAbilityDecisionTime;
        private float nextLegendaryChargeTime;
        private float legendaryChargeStartTime;
        private float legendaryChargeDuration;
        private float nextJumpTime;
        private float nextDropDecisionTime;
        private float verticalVelocity;
        private int strafeSign = 1;
        private Vector3 fallbackDestination;
        private bool hasFallbackDestination;
        private bool isChargingLegendaryShot;

        private bool UsesNavMesh => agent != null && agent.enabled && agent.isOnNavMesh;

        private bool HasUsableWeapon
        {
            get
            {
                if (loadout != null)
                {
                    return loadout.HasWeapon && loadout.ProjectilePrefab != null;
                }

                return projectilePrefab != null;
            }
        }

        private Projectile CurrentProjectile
        {
            get
            {
                if (loadout != null && loadout.HasWeapon && loadout.ProjectilePrefab != null)
                {
                    return loadout.ProjectilePrefab;
                }

                return projectilePrefab;
            }
        }

        private Transform CurrentMuzzle
        {
            get
            {
                if (loadout != null && loadout.Muzzle != null)
                {
                    return loadout.Muzzle;
                }

                return muzzle;
            }
        }

        private GameObject CurrentMuzzleFlash
        {
            get
            {
                if (loadout != null && loadout.MuzzleFlashPrefab != null)
                {
                    return loadout.MuzzleFlashPrefab;
                }

                return muzzleFlashPrefab;
            }
        }

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            self = GetComponent<SimpleHealth>();
            loadout = GetComponent<WeaponLoadout>();
            weapon = GetComponent<EnergyWeapon>();
            inventory = GetComponent<CombatInventory>();
            statusEffects = GetComponent<CombatantStatusEffects>();
            gameplayProfile = GetComponent<CharacterGameplayProfile>();
            activeAbility = GetComponent<CharacterActiveAbility>();
            agent = GetComponent<NavMeshAgent>();
            traversal = GetComponent<CharacterTraversalController>();
            if (controller != null && traversal == null)
            {
                traversal = gameObject.AddComponent<CharacterTraversalController>();
            }

            if (inventory == null)
            {
                inventory = gameObject.AddComponent<CombatInventory>();
            }

            if (loadout != null)
            {
                projectilePrefab = loadout.ProjectilePrefab;
                muzzle = loadout.Muzzle;
                muzzleFlashPrefab = loadout.MuzzleFlashPrefab;
            }

            if (agent != null)
            {
                agent.speed = moveSpeed;
                agent.angularSpeed = 720f;
                agent.acceleration = 22f;
                agent.stoppingDistance = preferredCombatDistance * 0.85f;
                agent.autoBraking = false;
                agent.autoTraverseOffMeshLink = true;
                agent.updateRotation = false;
                agent.obstacleAvoidanceType = ObstacleAvoidanceType.HighQualityObstacleAvoidance;
            }
        }

        private void Update()
        {
            if (self != null && !self.IsAlive)
            {
                CancelLegendaryCharge();
                StopAgent();
                return;
            }

            if (traversal != null && traversal.IsTraversing)
            {
                CancelLegendaryCharge();
                verticalVelocity = 0f;
                return;
            }

            TryUseInventory(null, float.MaxValue, false);

            if (!HasUsableWeapon)
            {
                UpdateWeaponSearch();
                return;
            }

            TryReloadWeaponIfNeeded();

            SimpleHealth target = FindTarget();
            if (target == null)
            {
                CancelLegendaryCharge();
                if (TryMoveToStrategicLoot(null, float.MaxValue, false))
                {
                    return;
                }

                StopAgent();
                if (!UsesNavMesh)
                {
                    ApplyFallbackGravity(Vector3.zero);
                }
                return;
            }

            Vector3 toTarget = target.transform.position - transform.position;
            float horizontalDistance = new Vector2(toTarget.x, toTarget.z).magnitude;
            bool hasLineOfSight = HasLineOfSight(target);

            FaceTarget(toTarget);
            TryUseInventory(target, horizontalDistance, hasLineOfSight);
            TryUseActiveAbility(target, horizontalDistance, hasLineOfSight);

            if (TryMoveToStrategicLoot(target, horizontalDistance, hasLineOfSight))
            {
                return;
            }

            if (UsesNavMesh)
            {
                UpdateNavMeshMovement(target, horizontalDistance, hasLineOfSight);
            }
            else
            {
                UpdateFallbackMovement(target, toTarget, horizontalDistance, hasLineOfSight);
            }

            if (horizontalDistance <= attackRange && hasLineOfSight)
            {
                TryFire(target);
                return;
            }

            CancelLegendaryCharge();
        }

        public void Configure(Projectile projectile, Transform muzzleTransform, GameObject flashPrefab = null)
        {
            projectilePrefab = projectile;
            muzzle = muzzleTransform;
            muzzleFlashPrefab = flashPrefab;
        }

        public void ApplyStats(float walkSpeed, float runSpeed)
        {
            moveSpeed = walkSpeed;
            sprintSpeed = runSpeed;

            if (agent != null)
            {
                agent.speed = ResolveSpeed(moveSpeed);
            }
        }

        private bool TryMoveToStrategicLoot(SimpleHealth target, float horizontalDistance, bool hasLineOfSight)
        {
            if (isChargingLegendaryShot || loadout == null)
            {
                return false;
            }

            bool activeCombat = IsActiveCombatThreat(target, horizontalDistance, hasLineOfSight);
            if (loadout.HasWeapon && loadout.IsOutOfAllAmmo)
            {
                if (TryMoveToAmmoOrEmergencyWeapon(activeCombat ? 90f : 120f))
                {
                    return true;
                }
            }

            if (activeCombat)
            {
                bool underPressure = IsUnderImmediatePressure(horizontalDistance, hasLineOfSight);
                if (self != null && self.NormalizedHealth <= disengageHealthThreshold)
                {
                    UtilityPickup urgentUtility = FindUsefulUtilityPickup(emergencyLootPickupRadius);
                    if (urgentUtility != null && urgentUtility.PickupType == UtilityPickupType.Medkit)
                    {
                        return MoveTowardLoot(urgentUtility.PickupPosition);
                    }
                }

                if (!underPressure)
                {
                    WeaponPickup closeUpgrade = FindWeaponPickup(combatLootPickupRadius);
                    if (closeUpgrade != null && IsMeaningfulCombatUpgrade(closeUpgrade))
                    {
                        return MoveTowardLoot(closeUpgrade.PickupPosition);
                    }

                    if (NeedsImmediateAmmoTopOff())
                    {
                        BlasterAmmoPickup closeAmmo = FindUsefulAmmoPickup(combatLootPickupRadius);
                        if (closeAmmo != null)
                        {
                            return MoveTowardLoot(closeAmmo.PickupPosition);
                        }
                    }
                }

                return false;
            }

            float searchRadius = target != null ? strategicLootSearchRadius : 72f;
            if (NeedsAmmoTopOff())
            {
                BlasterAmmoPickup ammoPickup = FindUsefulAmmoPickup(searchRadius);
                if (ammoPickup != null)
                {
                    return MoveTowardLoot(ammoPickup.PickupPosition);
                }
            }

            WeaponPickup replacementPickup = FindWeaponPickup(searchRadius);
            if (replacementPickup != null)
            {
                return MoveTowardLoot(replacementPickup.PickupPosition);
            }

            UtilityPickup utilityPickup = FindUsefulUtilityPickup(target != null ? searchRadius * 0.65f : searchRadius);
            if (utilityPickup != null)
            {
                return MoveTowardLoot(utilityPickup.PickupPosition);
            }

            return false;
        }

        private bool TryMoveToAmmoOrEmergencyWeapon(float searchRadius)
        {
            BlasterAmmoPickup ammoPickup = FindUsefulAmmoPickup(searchRadius);
            WeaponPickup weaponPickup = FindWeaponPickup(searchRadius);

            if (ammoPickup == null && weaponPickup == null)
            {
                return false;
            }

            if (ammoPickup != null && weaponPickup != null)
            {
                float ammoDistance = Vector3.Distance(transform.position, ammoPickup.PickupPosition);
                float weaponDistance = Vector3.Distance(transform.position, weaponPickup.PickupPosition);
                return ammoDistance <= weaponDistance
                    ? MoveTowardLoot(ammoPickup.PickupPosition)
                    : MoveTowardLoot(weaponPickup.PickupPosition);
            }

            return ammoPickup != null
                ? MoveTowardLoot(ammoPickup.PickupPosition)
                : MoveTowardLoot(weaponPickup.PickupPosition);
        }

        private bool IsActiveCombatThreat(SimpleHealth target, float horizontalDistance, bool hasLineOfSight)
        {
            if (target == null)
            {
                return false;
            }

            if (horizontalDistance <= attackRange * 0.6f)
            {
                return true;
            }

            return hasLineOfSight && horizontalDistance <= attackRange * 1.15f;
        }

        private bool IsUnderImmediatePressure(float horizontalDistance, bool hasLineOfSight)
        {
            return horizontalDistance <= closeCombatDistance * 1.25f
                || (hasLineOfSight && horizontalDistance <= preferredCombatDistance);
        }

        private bool NeedsImmediateAmmoTopOff()
        {
            return loadout != null
                && loadout.HasWeapon
                && loadout.CanAddReserveAmmo
                && loadout.ReserveAmmo <= 0
                && loadout.CurrentMagazineAmmo <= Mathf.Max(4, loadout.MaxMagazineAmmo / 4);
        }

        private bool NeedsAmmoTopOff()
        {
            return loadout != null
                && loadout.CanAddReserveAmmo
                && (loadout.ReserveAmmo <= BlasterAmmoDefinition.GroundStackAmount
                    || (loadout.HasWeapon && loadout.CurrentStats.ChargedShotEnabled && loadout.ReserveAmmo < 24));
        }

        private bool IsMeaningfulCombatUpgrade(WeaponPickup pickup)
        {
            if (pickup == null || loadout == null || !loadout.HasWeapon)
            {
                return false;
            }

            return (int)pickup.Rarity >= (int)loadout.CurrentRarity + 2
                || pickup.Rarity == LootRarity.Legendary;
        }

        private bool MoveTowardLoot(Vector3 pickupPosition)
        {
            Vector3 toPickup = pickupPosition - transform.position;
            FaceTarget(toPickup);
            MoveTowardPoint(pickupPosition, ResolveSpeed(sprintSpeed), 0.8f, true);
            return true;
        }

        private void UpdateWeaponSearch()
        {
            WeaponPickup pickup = FindWeaponPickup();
            if (pickup == null)
            {
                StopAgent();
                if (!UsesNavMesh)
                {
                    ApplyFallbackGravity(Vector3.zero);
                }
                return;
            }

            Vector3 toPickup = pickup.PickupPosition - transform.position;
            FaceTarget(toPickup);
            MoveTowardPoint(pickup.PickupPosition, ResolveSpeed(sprintSpeed), 0.8f, true);
        }

        private WeaponPickup FindWeaponPickup()
        {
            return FindWeaponPickup(float.MaxValue);
        }

        private WeaponPickup FindWeaponPickup(float maxSearchDistance)
        {
            if (pickupTarget != null
                && pickupTarget.CanBeCollectedBy(gameObject)
                && IsUsefulWeaponPickup(pickupTarget)
                && IsWithinSearchDistance(pickupTarget.PickupPosition, maxSearchDistance))
            {
                return pickupTarget;
            }

            if (Time.time < nextPickupSearchTime)
            {
                return pickupTarget != null
                    && pickupTarget.CanBeCollectedBy(gameObject)
                    && IsUsefulWeaponPickup(pickupTarget)
                    && IsWithinSearchDistance(pickupTarget.PickupPosition, maxSearchDistance)
                    ? pickupTarget
                    : null;
            }

            nextPickupSearchTime = Time.time + 0.65f;
            WeaponPickup[] pickups = FindObjectsByType<WeaponPickup>();
            WeaponPickup best = null;
            float bestDistance = float.MaxValue;

            foreach (WeaponPickup pickup in pickups)
            {
                if (pickup == null || !pickup.CanBeCollectedBy(gameObject) || !IsUsefulWeaponPickup(pickup))
                {
                    continue;
                }

                float distance = Vector3.Distance(transform.position, pickup.PickupPosition);
                if (distance > maxSearchDistance)
                {
                    continue;
                }

                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    best = pickup;
                }
            }

            pickupTarget = best;
            return pickupTarget;
        }

        private bool IsUsefulWeaponPickup(WeaponPickup pickup)
        {
            if (pickup == null || loadout == null || !pickup.CanBeCollectedBy(gameObject))
            {
                return false;
            }

            if (pickup.MagazineAmmo <= 0)
            {
                return false;
            }

            if (!loadout.HasWeapon || loadout.IsOutOfAllAmmo)
            {
                return true;
            }

            return (int)pickup.Rarity > (int)loadout.CurrentRarity;
        }

        private BlasterAmmoPickup FindUsefulAmmoPickup()
        {
            return FindUsefulAmmoPickup(float.MaxValue);
        }

        private BlasterAmmoPickup FindUsefulAmmoPickup(float maxSearchDistance)
        {
            if (ammoTarget != null
                && ammoTarget.IsAvailable
                && IsUsefulAmmoPickup(ammoTarget)
                && IsWithinSearchDistance(ammoTarget.PickupPosition, maxSearchDistance))
            {
                return ammoTarget;
            }

            if (Time.time < nextAmmoSearchTime)
            {
                return ammoTarget != null
                    && ammoTarget.IsAvailable
                    && IsUsefulAmmoPickup(ammoTarget)
                    && IsWithinSearchDistance(ammoTarget.PickupPosition, maxSearchDistance)
                    ? ammoTarget
                    : null;
            }

            nextAmmoSearchTime = Time.time + 0.75f;
            BlasterAmmoPickup[] pickups = FindObjectsByType<BlasterAmmoPickup>();
            BlasterAmmoPickup best = null;
            float bestScore = float.MaxValue;

            foreach (BlasterAmmoPickup pickup in pickups)
            {
                if (pickup == null || !pickup.IsAvailable || !IsUsefulAmmoPickup(pickup))
                {
                    continue;
                }

                float distance = Vector3.Distance(transform.position, pickup.PickupPosition);
                float maxDistance = loadout != null && loadout.CurrentMagazineAmmo <= 0 && loadout.ReserveAmmo <= 0 ? 90f : 42f;
                maxDistance = Mathf.Min(maxDistance, maxSearchDistance);
                if (distance > maxDistance)
                {
                    continue;
                }

                float urgency = loadout != null && loadout.ReserveAmmo <= BlasterAmmoDefinition.GroundStackAmount ? 0.72f : 1f;
                float score = distance * urgency;
                if (score < bestScore)
                {
                    bestScore = score;
                    best = pickup;
                }
            }

            ammoTarget = best;
            return ammoTarget;
        }

        private bool IsUsefulAmmoPickup(BlasterAmmoPickup pickup)
        {
            return pickup != null
                && loadout != null
                && loadout.CanAddReserveAmmo;
        }

        private UtilityPickup FindUsefulUtilityPickup()
        {
            return FindUsefulUtilityPickup(float.MaxValue);
        }

        private UtilityPickup FindUsefulUtilityPickup(float maxSearchDistance)
        {
            if (utilityTarget != null
                && utilityTarget.IsAvailable
                && IsUsefulUtilityPickup(utilityTarget)
                && IsWithinSearchDistance(utilityTarget.PickupPosition, maxSearchDistance))
            {
                return utilityTarget;
            }

            if (Time.time < nextUtilitySearchTime)
            {
                return utilityTarget != null
                    && utilityTarget.IsAvailable
                    && IsUsefulUtilityPickup(utilityTarget)
                    && IsWithinSearchDistance(utilityTarget.PickupPosition, maxSearchDistance)
                    ? utilityTarget
                    : null;
            }

            nextUtilitySearchTime = Time.time + 0.8f;
            UtilityPickup[] pickups = FindObjectsByType<UtilityPickup>();
            UtilityPickup best = null;
            float bestScore = float.MaxValue;

            foreach (UtilityPickup pickup in pickups)
            {
                if (pickup == null || !pickup.IsAvailable || !IsUsefulUtilityPickup(pickup))
                {
                    continue;
                }

                float distance = Vector3.Distance(transform.position, pickup.PickupPosition);
                float maxDistance = pickup.PickupType == UtilityPickupType.Medkit ? 72f : 26f;
                maxDistance = Mathf.Min(maxDistance, maxSearchDistance);
                if (distance > maxDistance)
                {
                    continue;
                }

                float score = pickup.PickupType == UtilityPickupType.Medkit ? distance * 0.65f : distance;
                if (score < bestScore)
                {
                    bestScore = score;
                    best = pickup;
                }
            }

            utilityTarget = best;
            return utilityTarget;
        }

        private bool IsWithinSearchDistance(Vector3 pickupPosition, float maxSearchDistance)
        {
            if (maxSearchDistance >= float.MaxValue * 0.5f)
            {
                return true;
            }

            return Vector3.Distance(transform.position, pickupPosition) <= maxSearchDistance;
        }

        private bool IsUsefulUtilityPickup(UtilityPickup pickup)
        {
            if (pickup == null || self == null || !self.IsAlive)
            {
                return false;
            }

            if (inventory == null)
            {
                inventory = GetComponent<CombatInventory>();
            }

            if (inventory != null && !inventory.CanAddUtility(pickup.PickupType, pickup.Rarity))
            {
                return false;
            }

            if (statusEffects == null)
            {
                statusEffects = GetComponent<CombatantStatusEffects>();
            }

            switch (pickup.PickupType)
            {
                case UtilityPickupType.Medkit:
                    return self.NormalizedHealth < 0.82f || (inventory != null && inventory.MedkitCount == 0);
                case UtilityPickupType.Shield:
                    return statusEffects == null || !statusEffects.HasShield || (inventory != null && inventory.ShieldCount == 0);
                case UtilityPickupType.SpeedBoost:
                    return statusEffects == null || !statusEffects.HasSpeedBoost || (inventory != null && inventory.SpeedBoostCount == 0);
                default:
                    return false;
            }
        }

        private void TryReloadWeaponIfNeeded()
        {
            if (loadout == null || !loadout.HasWeapon || loadout.ReserveAmmo <= 0)
            {
                return;
            }

            bool emptyMagazine = loadout.CurrentMagazineAmmo <= 0;
            bool needsChargeAmmo = loadout.CurrentStats.ChargedShotEnabled && loadout.CurrentMagazineAmmo < 4;
            if (emptyMagazine || needsChargeAmmo)
            {
                CancelLegendaryCharge();
                EnergyWeapon weaponToReload = ResolveWeapon();
                if (weaponToReload != null)
                {
                    weaponToReload.TryStartReload(true);
                }
            }
        }

        private void TryUseInventory(SimpleHealth target, float horizontalDistance, bool hasLineOfSight)
        {
            if (inventory == null || Time.time < nextUtilityUseTime)
            {
                return;
            }

            if (statusEffects == null)
            {
                statusEffects = GetComponent<CombatantStatusEffects>();
            }

            if (self != null && self.NormalizedHealth < 0.48f && inventory.UseUtility(UtilityPickupType.Medkit))
            {
                nextUtilityUseTime = Time.time + Random.Range(0.9f, 1.4f);
                return;
            }

            bool inCombat = target != null && hasLineOfSight && horizontalDistance <= attackRange * 1.2f;
            if (inCombat && (statusEffects == null || !statusEffects.HasShield) && inventory.UseUtility(UtilityPickupType.Shield))
            {
                nextUtilityUseTime = Time.time + Random.Range(1.3f, 2.1f);
                return;
            }

            bool needsSpeed = target != null && horizontalDistance > attackRange * 1.25f;
            bool isRetreating = self != null && self.NormalizedHealth < 0.35f;
            if ((needsSpeed || isRetreating) && (statusEffects == null || !statusEffects.HasSpeedBoost) && inventory.UseUtility(UtilityPickupType.SpeedBoost))
            {
                nextUtilityUseTime = Time.time + Random.Range(1.6f, 2.5f);
            }
        }

        private void TryUseActiveAbility(SimpleHealth target, float horizontalDistance, bool hasLineOfSight)
        {
            if (target == null || Time.time < nextActiveAbilityDecisionTime)
            {
                return;
            }

            if (activeAbility == null)
            {
                activeAbility = GetComponent<CharacterActiveAbility>();
            }

            if (activeAbility == null || !activeAbility.CanActivate)
            {
                nextActiveAbilityDecisionTime = Time.time + Random.Range(0.45f, 0.85f);
                return;
            }

            nextActiveAbilityDecisionTime = Time.time + Random.Range(0.55f, 1.05f);
            bool shouldActivate = false;
            bool inWeaponRange = hasLineOfSight && horizontalDistance <= attackRange;
            float health = self != null ? self.NormalizedHealth : 1f;

            switch (activeAbility.AbilityRole)
            {
                case CharacterAbilityRole.Infiltrator:
                    shouldActivate = inWeaponRange
                        && horizontalDistance <= preferredCombatDistance * 1.25f
                        && (health < 0.78f || Random.value > 0.55f);
                    break;
                case CharacterAbilityRole.Tank:
                    shouldActivate = horizontalDistance <= closeCombatDistance * 1.35f
                        || (health < 0.55f && horizontalDistance <= preferredCombatDistance);
                    break;
                case CharacterAbilityRole.Speedster:
                    shouldActivate = horizontalDistance > preferredCombatDistance * 1.2f
                        || health < 0.35f
                        || (!hasLineOfSight && horizontalDistance <= attackRange * 1.3f);
                    break;
                case CharacterAbilityRole.Attacker:
                    shouldActivate = inWeaponRange && horizontalDistance <= preferredCombatDistance * 0.95f;
                    break;
                case CharacterAbilityRole.Defender:
                    shouldActivate = hasLineOfSight && (health < 0.7f || horizontalDistance <= closeCombatDistance * 1.4f);
                    break;
                default:
                    shouldActivate = hasLineOfSight
                        && horizontalDistance <= attackRange * 1.1f
                        && (health < 0.82f || Random.value > 0.62f);
                    break;
            }

            if (!shouldActivate)
            {
                return;
            }

            if (activeAbility.TryActivate(target))
            {
                nextActiveAbilityDecisionTime = Time.time + Random.Range(1.4f, 2.2f);
            }
        }

        private void UpdateNavMeshMovement(SimpleHealth target, float horizontalDistance, bool hasLineOfSight)
        {
            if (TryFindDodgeDestination(out Vector3 dodgeDestination))
            {
                MoveTowardPoint(dodgeDestination, ResolveSpeed(sprintSpeed), 0.5f, true);
                return;
            }

            if (hasLineOfSight && horizontalDistance <= attackRange)
            {
                UpdateCombatMovement(target, horizontalDistance);
                return;
            }

            float speed = ResolveSpeed(ShouldSprint(horizontalDistance, hasLineOfSight) ? sprintSpeed : moveSpeed);
            float stoppingDistance = hasLineOfSight ? preferredCombatDistance * 0.85f : 1.2f;
            MoveTowardPoint(target.transform.position, speed, stoppingDistance, false);
        }

        private void UpdateFallbackMovement(SimpleHealth target, Vector3 toTarget, float horizontalDistance, bool hasLineOfSight)
        {
            if (hasLineOfSight && horizontalDistance <= attackRange)
            {
                if (Time.time >= nextCombatMoveTime || !hasFallbackDestination)
                {
                    nextCombatMoveTime = Time.time + combatDecisionInterval + Random.Range(-0.15f, 0.25f);
                    hasFallbackDestination = TryFindCombatDestination(target, horizontalDistance, out fallbackDestination);
                }

                if (hasFallbackDestination)
                {
                    MoveTowardPoint(fallbackDestination, ResolveSpeed(sprintSpeed), 0.6f, true);
                    return;
                }
            }

            Vector3 direction = toTarget;
            direction.y = 0f;
            direction = direction.sqrMagnitude > 0.01f ? direction.normalized : Vector3.zero;
            TryJumpOrDrop(direction, target.transform.position);

            Vector3 move = Vector3.zero;
            if (horizontalDistance > preferredCombatDistance * 1.05f || !hasLineOfSight)
            {
                float speed = ResolveSpeed(ShouldSprint(horizontalDistance, hasLineOfSight) ? sprintSpeed : moveSpeed);
                move = direction * speed;
            }

            ApplyFallbackGravity(move);
        }

        private void UpdateCombatMovement(SimpleHealth target, float horizontalDistance)
        {
            if (Time.time < nextCombatMoveTime && agent.hasPath)
            {
                return;
            }

            nextCombatMoveTime = Time.time + combatDecisionInterval + Random.Range(-0.15f, 0.25f);
            if (TryFindCombatDestination(target, horizontalDistance, out Vector3 destination))
            {
                float speed = ResolveSpeed(self != null && self.NormalizedHealth < 0.35f ? sprintSpeed : moveSpeed);
                MoveTowardPoint(destination, speed, 0.6f, true);
                return;
            }

            StopAgent();
        }

        private bool TryFindCombatDestination(SimpleHealth target, float horizontalDistance, out Vector3 destination)
        {
            if (TryFindDodgeDestination(out destination))
            {
                return true;
            }

            if (self != null && self.NormalizedHealth < 0.38f && TryFindCoverDestination(target, out destination))
            {
                return true;
            }

            if (horizontalDistance < closeCombatDistance && TryFindRetreatDestination(target, out destination))
            {
                return true;
            }

            return TryFindStrafeDestination(target, horizontalDistance, out destination);
        }

        private bool TryFindDodgeDestination(out Vector3 destination)
        {
            Projectile[] projectiles = FindObjectsByType<Projectile>();
            foreach (Projectile projectile in projectiles)
            {
                if (projectile == null || projectile.Owner == gameObject || projectile.Velocity.sqrMagnitude < 0.01f)
                {
                    continue;
                }

                Vector3 toBot = transform.position + Vector3.up - projectile.transform.position;
                float distance = toBot.magnitude;
                if (distance > projectileThreatRadius)
                {
                    continue;
                }

                float approach = Vector3.Dot(projectile.Velocity.normalized, toBot.normalized);
                if (approach < 0.62f)
                {
                    continue;
                }

                Vector3 lateral = Vector3.Cross(Vector3.up, projectile.Velocity.normalized);
                if (Random.value > 0.5f)
                {
                    lateral = -lateral;
                }

                Vector3 requested = transform.position + lateral.normalized * Random.Range(4.5f, 7f);
                if (TrySampleNavPosition(requested, 5f, out destination))
                {
                    return true;
                }
            }

            destination = transform.position;
            return false;
        }

        private bool TryFindCoverDestination(SimpleHealth target, out Vector3 destination)
        {
            Vector3 away = transform.position - target.transform.position;
            away.y = 0f;
            away = away.sqrMagnitude > 0.01f ? away.normalized : -transform.forward;

            for (int i = 0; i < 18; i++)
            {
                float angle = (360f / 18f) * i + Random.Range(-14f, 14f);
                Vector3 direction = Quaternion.Euler(0f, angle, 0f) * away;
                Vector3 requested = transform.position + direction * Random.Range(6f, coverSearchRadius);
                if (TrySampleNavPosition(requested, 5f, out Vector3 candidate) && IsCoveredFromTarget(candidate, target))
                {
                    destination = candidate;
                    return true;
                }
            }

            destination = transform.position;
            return false;
        }

        private bool TryFindRetreatDestination(SimpleHealth target, out Vector3 destination)
        {
            Vector3 away = transform.position - target.transform.position;
            away.y = 0f;
            away = away.sqrMagnitude > 0.01f ? away.normalized : -transform.forward;
            Vector3 side = Vector3.Cross(Vector3.up, away).normalized * Random.Range(-4f, 4f);
            Vector3 requested = transform.position + away * Random.Range(7f, 11f) + side;
            return TrySampleNavPosition(requested, 6f, out destination);
        }

        private bool TryFindStrafeDestination(SimpleHealth target, float horizontalDistance, out Vector3 destination)
        {
            Vector3 toTarget = target.transform.position - transform.position;
            toTarget.y = 0f;
            toTarget = toTarget.sqrMagnitude > 0.01f ? toTarget.normalized : transform.forward;

            if (Random.value > 0.45f)
            {
                strafeSign *= -1;
            }

            Vector3 side = Vector3.Cross(Vector3.up, toTarget).normalized * strafeSign;
            Vector3 spacing = Vector3.zero;
            if (horizontalDistance < preferredCombatDistance * 0.78f)
            {
                spacing = -toTarget * Random.Range(4.5f, 7.5f);
            }
            else if (horizontalDistance > preferredCombatDistance * 1.25f)
            {
                spacing = toTarget * Random.Range(3.5f, 6f);
            }

            Vector3 requested = transform.position + side * Random.Range(5f, 8.5f) + spacing;
            return TrySampleNavPosition(requested, 6f, out destination);
        }

        private bool IsCoveredFromTarget(Vector3 point, SimpleHealth target)
        {
            Vector3 origin = point + Vector3.up * 1.2f;
            Vector3 targetPoint = target.transform.position + Vector3.up * 1.2f;
            Vector3 toTarget = targetPoint - origin;
            RaycastHit[] hits = Physics.RaycastAll(origin, toTarget.normalized, toTarget.magnitude, ~0, QueryTriggerInteraction.Ignore);
            System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

            foreach (RaycastHit hit in hits)
            {
                if (hit.collider.transform.IsChildOf(transform))
                {
                    continue;
                }

                SimpleHealth hitHealth = hit.collider.GetComponentInParent<SimpleHealth>();
                if (hitHealth == target)
                {
                    return false;
                }

                Projectile projectile = hit.collider.GetComponentInParent<Projectile>();
                if (projectile != null)
                {
                    continue;
                }

                return true;
            }

            return false;
        }

        private void MoveTowardPoint(Vector3 point, float speed, float stoppingDistance, bool forceRepath)
        {
            if (UsesNavMesh)
            {
                agent.speed = speed;
                agent.stoppingDistance = stoppingDistance;
                if (forceRepath || Time.time >= nextRepathTime)
                {
                    nextRepathTime = Time.time + repathInterval;
                    TrySetAgentDestination(point, 8f);
                }

                TryJumpOrDropWithAgent(point);
                return;
            }

            Vector3 toPoint = point - transform.position;
            toPoint.y = 0f;
            float distance = toPoint.magnitude;
            Vector3 direction = distance > 0.01f ? toPoint / distance : Vector3.zero;
            TryJumpOrDrop(direction, point);
            Vector3 move = distance > stoppingDistance ? direction * speed : Vector3.zero;
            ApplyFallbackGravity(move);
        }

        private float ResolveSpeed(float baseSpeed)
        {
            if (statusEffects == null)
            {
                statusEffects = GetComponent<CombatantStatusEffects>();
            }

            float speed = statusEffects != null ? baseSpeed * statusEffects.SpeedMultiplier : baseSpeed;
            if (gameplayProfile == null)
            {
                gameplayProfile = GetComponent<CharacterGameplayProfile>();
            }

            if (gameplayProfile != null)
            {
                speed *= gameplayProfile.ResolveMoveSpeedMultiplier(false, false);
            }

            return speed;
        }

        private bool TrySetAgentDestination(Vector3 requestedPosition, float sampleRadius)
        {
            if (!UsesNavMesh || !TrySampleNavPosition(requestedPosition, sampleRadius, out Vector3 destination))
            {
                return false;
            }

            NavMeshPath path = new NavMeshPath();
            if (agent.CalculatePath(destination, path) && path.status != NavMeshPathStatus.PathInvalid)
            {
                agent.isStopped = false;
                agent.SetPath(path);
                return true;
            }

            return false;
        }

        private static bool TrySampleNavPosition(Vector3 requestedPosition, float radius, out Vector3 destination)
        {
            if (NavMesh.SamplePosition(requestedPosition, out NavMeshHit hit, radius, NavMesh.AllAreas))
            {
                destination = hit.position;
                return true;
            }

            destination = requestedPosition;
            return false;
        }

        private SimpleHealth FindTarget()
        {
            SimpleHealth[] candidates = FindObjectsByType<SimpleHealth>();
            SimpleHealth best = null;
            float bestDistance = detectionRadius;

            foreach (SimpleHealth candidate in candidates)
            {
                if (candidate == null || candidate == self || !candidate.IsAlive)
                {
                    continue;
                }

                float distance = Vector3.Distance(transform.position, candidate.transform.position);
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    best = candidate;
                }
            }

            return best;
        }

        private bool ShouldSprint(float distanceToTarget, bool hasLineOfSight)
        {
            if (distanceToTarget > attackRange * 1.5f)
            {
                return true;
            }

            if (!hasLineOfSight && distanceToTarget > attackRange * 0.85f)
            {
                return true;
            }

            return Time.time % 4f > 2.8f && distanceToTarget > attackRange;
        }

        private void TryJumpOrDropWithAgent(Vector3 targetPosition)
        {
            if (Time.time < nextJumpTime || !UsesNavMesh)
            {
                return;
            }

            Vector3 velocity = agent.desiredVelocity;
            velocity.y = 0f;
            if (velocity.sqrMagnitude < 0.01f)
            {
                velocity = targetPosition - transform.position;
                velocity.y = 0f;
                if (velocity.sqrMagnitude < 0.01f)
                {
                    return;
                }
            }

            Vector3 direction = velocity.normalized;
            float approachSpeed = Mathf.Max(moveSpeed, agent.velocity.magnitude);
            if (traversal != null && traversal.TryStart(direction, approachSpeed, true))
            {
                verticalVelocity = 0f;
                nextJumpTime = Time.time + jumpCooldown;
                return;
            }

            if (ShouldDropDown(direction, targetPosition))
            {
                TemporarilyDisableAgent();
                Jump(0.75f);
                nextDropDecisionTime = Time.time + 1.4f;
                return;
            }

        }

        private void TryJumpOrDrop(Vector3 direction, Vector3 targetPosition)
        {
            if (controller == null || !controller.isGrounded || Time.time < nextJumpTime || direction.sqrMagnitude < 0.01f)
            {
                return;
            }

            float approachSpeed = Mathf.Max(moveSpeed, new Vector2(controller.velocity.x, controller.velocity.z).magnitude);
            if (traversal != null && traversal.TryStart(direction, approachSpeed, true))
            {
                verticalVelocity = 0f;
                nextJumpTime = Time.time + jumpCooldown;
                return;
            }

            if (ShouldDropDown(direction, targetPosition))
            {
                Jump(0.75f);
                nextDropDecisionTime = Time.time + 1.4f;
                return;
            }

        }

        private bool ShouldDropDown(Vector3 direction, Vector3 targetPosition)
        {
            if (Time.time < nextDropDecisionTime)
            {
                return false;
            }

            float verticalDifference = transform.position.y - targetPosition.y;
            if (verticalDifference < 2.2f)
            {
                return false;
            }

            Vector3 forwardProbe = transform.position + direction.normalized * dropProbeDistance + Vector3.up * 0.5f;
            if (Physics.Raycast(forwardProbe, Vector3.down, out RaycastHit hit, safeDropHeight + 2f, ~0, QueryTriggerInteraction.Ignore))
            {
                float dropDistance = transform.position.y - hit.point.y;
                return dropDistance > 1.5f && dropDistance <= safeDropHeight;
            }

            return false;
        }

        private void Jump(float multiplier)
        {
            verticalVelocity = Mathf.Sqrt(jumpHeight * multiplier * -2f * gravity);
            nextJumpTime = Time.time + jumpCooldown;
        }

        private void TemporarilyDisableAgent()
        {
            if (agent == null)
            {
                return;
            }

            if (agent.isOnNavMesh)
            {
                agent.ResetPath();
            }

            verticalVelocity = Mathf.Max(verticalVelocity, -1f);
            agent.enabled = false;
        }

        private void TryReenableAgent()
        {
            if (agent == null || agent.enabled || controller == null || !controller.isGrounded)
            {
                return;
            }

            if (NavMesh.SamplePosition(transform.position, out NavMeshHit hit, 2.5f, NavMesh.AllAreas))
            {
                agent.enabled = true;
                agent.Warp(hit.position);
                agent.ResetPath();
            }
        }

        private void TryFire(SimpleHealth target)
        {
            EnergyWeapon weaponToFire = ResolveWeapon();
            if (weaponToFire == null || target == null)
            {
                CancelLegendaryCharge();
                return;
            }

            if (TryUpdateLegendaryCharge(weaponToFire, target))
            {
                return;
            }

            FireAtTarget(weaponToFire, target, 1);
        }

        private bool TryUpdateLegendaryCharge(EnergyWeapon weaponToFire, SimpleHealth target)
        {
            if (!CanUseLegendaryCharge(target))
            {
                CancelLegendaryCharge();
                return false;
            }

            if (!isChargingLegendaryShot)
            {
                if (Time.time < nextLegendaryChargeTime)
                {
                    return false;
                }

                StartLegendaryCharge(target);
                SyncLegendaryChargeVisual(true, 0f);
                return true;
            }

            if (Time.time - legendaryChargeStartTime < legendaryChargeDuration)
            {
                FaceTarget(target.transform.position - transform.position);
                SyncLegendaryChargeVisual(true, Time.time - legendaryChargeStartTime);
                return true;
            }

            float chargeSeconds = Time.time - legendaryChargeStartTime;
            int damageMultiplier = loadout.CurrentStats.GetAffordableChargedDamageMultiplier(chargeSeconds, loadout.CurrentMagazineAmmo);
            bool fired = damageMultiplier > 0 && FireAtTarget(weaponToFire, target, damageMultiplier);
            nextLegendaryChargeTime = Time.time + Random.Range(legendaryChargeCooldownMin, legendaryChargeCooldownMax);
            CancelLegendaryCharge();
            return fired;
        }

        private bool FireAtTarget(EnergyWeapon weaponToFire, SimpleHealth target, int damageMultiplier)
        {
            Vector3 targetPoint = target.transform.position + Vector3.up * 1.2f;
            if (weaponToFire.TryFireAt(targetPoint, ResolveAimSpread(target, damageMultiplier), damageMultiplier))
            {
                return true;
            }

            return false;
        }

        private float ResolveAimSpread(SimpleHealth target, int damageMultiplier)
        {
            float spread = botAimSpreadDegrees;
            float horizontalDistance = 0f;
            if (target != null)
            {
                Vector3 toTarget = target.transform.position - transform.position;
                horizontalDistance = new Vector2(toTarget.x, toTarget.z).magnitude;
                spread += Mathf.InverseLerp(preferredCombatDistance, attackRange, horizontalDistance) * 1.15f;
                if (horizontalDistance < closeCombatDistance)
                {
                    spread += 0.35f;
                }
            }

            if (UsesNavMesh && agent.velocity.sqrMagnitude > moveSpeed * moveSpeed * 0.3f)
            {
                spread += 0.25f;
            }

            if (loadout != null && loadout.HasWeapon)
            {
                switch (loadout.CurrentRarity)
                {
                    case LootRarity.Legendary:
                        spread -= 0.3f;
                        break;
                    case LootRarity.Epic:
                        spread -= 0.24f;
                        break;
                    case LootRarity.Rare:
                        spread -= 0.14f;
                        break;
                }
            }

            if (gameplayProfile == null)
            {
                gameplayProfile = GetComponent<CharacterGameplayProfile>();
            }

            if (gameplayProfile != null)
            {
                bool isMoving = UsesNavMesh && agent.velocity.sqrMagnitude > moveSpeed * moveSpeed * 0.16f;
                spread *= gameplayProfile.ResolveAimSpreadMultiplier(true, isMoving);
            }

            if (damageMultiplier >= 8)
            {
                spread += 0.35f;
            }
            else if (damageMultiplier >= 4)
            {
                spread += 0.18f;
            }

            return Mathf.Clamp(spread, 0.7f, 4.2f);
        }

        private bool CanUseLegendaryCharge(SimpleHealth target)
        {
            if (target == null
                || !target.IsAlive
                || loadout == null
                || !loadout.HasWeapon
                || !loadout.CurrentStats.ChargedShotEnabled
                || loadout.CurrentMagazineAmmo < 4)
            {
                return false;
            }

            if (self != null && self.NormalizedHealth < 0.38f)
            {
                return false;
            }

            Vector3 toTarget = target.transform.position - transform.position;
            float horizontalDistance = new Vector2(toTarget.x, toTarget.z).magnitude;
            if (horizontalDistance < legendaryChargeMinDistance || horizontalDistance > legendaryChargeMaxDistance)
            {
                return false;
            }

            int totalAmmo = loadout.CurrentMagazineAmmo + loadout.ReserveAmmo;
            return totalAmmo > 8 || target.NormalizedHealth <= 0.45f;
        }

        private void StartLegendaryCharge(SimpleHealth target)
        {
            isChargingLegendaryShot = true;
            legendaryChargeStartTime = Time.time;
            legendaryChargeDuration = ChooseLegendaryChargeDuration(target);
        }

        private float ChooseLegendaryChargeDuration(SimpleHealth target)
        {
            int magazineAmmo = loadout != null ? loadout.CurrentMagazineAmmo : 0;
            int reserveAmmo = loadout != null ? loadout.ReserveAmmo : 0;
            float targetHealth = target != null ? target.NormalizedHealth : 1f;
            float targetDistance = target != null
                ? new Vector2(target.transform.position.x - transform.position.x, target.transform.position.z - transform.position.z).magnitude
                : preferredCombatDistance;

            if (magazineAmmo >= 12
                && reserveAmmo >= 20
                && targetHealth > 0.72f
                && targetDistance > preferredCombatDistance * 1.1f
                && Random.value > 0.72f)
            {
                return Random.Range(2.85f, 3.15f);
            }

            if (magazineAmmo >= 8
                && targetHealth > 0.52f
                && targetDistance > preferredCombatDistance * 0.85f
                && Random.value > 0.42f)
            {
                return Random.Range(1.9f, 2.25f);
            }

            return Random.Range(1.02f, 1.3f);
        }

        private void CancelLegendaryCharge()
        {
            SyncLegendaryChargeVisual(false, 0f);
            isChargingLegendaryShot = false;
            legendaryChargeStartTime = 0f;
            legendaryChargeDuration = 0f;
        }

        private void SyncLegendaryChargeVisual(bool active, float chargeSeconds)
        {
            WeaponVisualController weaponVisual = GetComponent<WeaponVisualController>();
            if (weaponVisual == null)
            {
                return;
            }

            int damageMultiplier = 1;
            if (active && loadout != null && loadout.HasWeapon)
            {
                damageMultiplier = loadout.CurrentStats.GetAffordableChargedDamageMultiplier(chargeSeconds, loadout.CurrentMagazineAmmo);
            }

            weaponVisual.SetExternalChargePreview(active, chargeSeconds, damageMultiplier);
            BlasterAudioFeedback audioFeedback = BlasterAudioFeedback.Ensure(gameObject);
            if (audioFeedback != null)
            {
                LootRarity rarity = loadout != null && loadout.HasWeapon ? loadout.CurrentRarity : LootRarity.Legendary;
                audioFeedback.SetChargeState(active, rarity, chargeSeconds, damageMultiplier);
            }
        }

        private EnergyWeapon ResolveWeapon()
        {
            if (weapon == null)
            {
                weapon = GetComponent<EnergyWeapon>();
            }

            Projectile projectileToFire = CurrentProjectile;
            if (projectileToFire == null)
            {
                return weapon;
            }

            if (weapon == null)
            {
                weapon = gameObject.AddComponent<EnergyWeapon>();
            }

            weapon.Configure(projectileToFire, CurrentMuzzle, CurrentMuzzleFlash);
            if (loadout != null && loadout.HasWeapon)
            {
                weapon.ApplyStats(loadout.CurrentStats);
            }

            return weapon;
        }

        private bool HasLineOfSight(SimpleHealth target)
        {
            Transform firePoint = CurrentMuzzle != null ? CurrentMuzzle : transform;
            Vector3 targetPoint = target.transform.position + Vector3.up * 1.2f;
            Vector3 toTarget = targetPoint - firePoint.position;
            RaycastHit[] hits = Physics.RaycastAll(firePoint.position, toTarget.normalized, toTarget.magnitude, ~0, QueryTriggerInteraction.Ignore);
            System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

            foreach (RaycastHit hit in hits)
            {
                if (hit.collider.transform.IsChildOf(transform))
                {
                    continue;
                }

                SimpleHealth hitHealth = hit.collider.GetComponentInParent<SimpleHealth>();
                return hitHealth == target;
            }

            return true;
        }

        private bool HasBlockingHit(Vector3 origin, Vector3 direction, float distance)
        {
            RaycastHit[] hits = Physics.RaycastAll(origin, direction.normalized, distance, ~0, QueryTriggerInteraction.Ignore);
            System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

            foreach (RaycastHit hit in hits)
            {
                if (hit.collider.transform.IsChildOf(transform))
                {
                    continue;
                }

                Projectile projectile = hit.collider.GetComponentInParent<Projectile>();
                if (projectile != null)
                {
                    continue;
                }

                return true;
            }

            return false;
        }

        private void FaceTarget(Vector3 toTarget)
        {
            toTarget.y = 0f;
            if (toTarget.sqrMagnitude > 0.1f)
            {
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(toTarget), 8f * Time.deltaTime);
            }
        }

        private void StopAgent()
        {
            if (agent != null && agent.enabled && agent.isOnNavMesh)
            {
                agent.isStopped = true;
                agent.ResetPath();
            }
        }

        private void ApplyFallbackGravity(Vector3 horizontalVelocity)
        {
            if (controller == null)
            {
                return;
            }

            if (controller.isGrounded && verticalVelocity < 0f)
            {
                verticalVelocity = -2f;
                TryReenableAgent();
            }

            verticalVelocity += gravity * Time.deltaTime;
            horizontalVelocity.y = verticalVelocity;
            controller.Move(horizontalVelocity * Time.deltaTime);
        }
    }
}
