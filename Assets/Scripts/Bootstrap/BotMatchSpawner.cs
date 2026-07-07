using NeonRoyale.AI;
using NeonRoyale.Combat;
using NeonRoyale.Core;
using NeonRoyale.Game;
using NeonRoyale.Player;
using UnityEngine;
using UnityEngine.AI;

namespace NeonRoyale.Bootstrap
{
    public sealed class BotMatchSpawner : MonoBehaviour
    {
        [SerializeField] private CharacterRoster roster;
        [SerializeField] private BattleRoyaleGameMode gameMode;
        [SerializeField] private int botCount = 9;
        [SerializeField] private float spawnRadius = 62f;
        [SerializeField] private bool randomizeSpawn = true;
        [SerializeField] private bool randomizeCharacters = true;
        [SerializeField] private Vector3 spawnCenter = Vector3.zero;
        [SerializeField] private float minimumSpawnSeparation = 16f;
        [SerializeField] private float maximumSpawnHeight = 1.25f;

        private static readonly Vector3[] PreferredSpawnPositions =
        {
            new Vector3(36f, 0f, 0f),
            new Vector3(-36f, 0f, 0f),
            new Vector3(0f, 0f, 36f),
            new Vector3(0f, 0f, -36f),
            new Vector3(36f, 0f, 36f),
            new Vector3(-36f, 0f, 36f),
            new Vector3(36f, 0f, -36f),
            new Vector3(-36f, 0f, -36f),
            new Vector3(18f, 0f, 0f)
        };

        private void Start()
        {
            roster = ResolveRoster();
            if (roster == null || roster.Characters == null || roster.Characters.Count == 0)
            {
                return;
            }

            int botsToSpawn = CharacterSelectionState.ResolveBotCount(botCount);
            if (botsToSpawn <= 0)
            {
                return;
            }

            for (int i = 0; i < botsToSpawn; i++)
            {
                CharacterDefinition definition = PickBotCharacter(i);
                if (definition == null || definition.prefab == null)
                {
                    continue;
                }

                Vector3 requestedPosition = i < PreferredSpawnPositions.Length
                    ? PreferredSpawnPositions[i]
                    : GetFallbackSpawnPosition(i, botsToSpawn);
                Vector3 position = randomizeSpawn
                    ? MatchSpawnResolver.FindRandomSpawn(spawnCenter, spawnRadius, requestedPosition, minimumSpawnSeparation, maximumSpawnHeight)
                    : MatchSpawnResolver.ResolveNearestValidSpawn(requestedPosition, maximumSpawnHeight, minimumSpawnSeparation);
                if (!randomizeSpawn)
                {
                    MatchSpawnResolver.Reserve(position);
                }

                GameObject bot = Instantiate(definition.prefab, position, Quaternion.identity);
                bot.name = "Bot_" + definition.displayName;
                CharacterBodyPhysics.Ensure(bot, definition);
                ConfigureGameplayProfile(bot, definition);
                ConfigureActiveAbility(bot, definition);

                ThirdPersonMotor motor = bot.GetComponent<ThirdPersonMotor>();
                if (motor != null)
                {
                    Destroy(motor);
                }

                WeaponLoadout loadout = bot.GetComponent<WeaponLoadout>();
                EnergyWeapon existingWeapon = bot.GetComponent<EnergyWeapon>();
                Projectile projectile = loadout != null ? loadout.ProjectilePrefab : null;
                Transform muzzle = loadout != null && loadout.Muzzle != null ? loadout.Muzzle : bot.transform.Find("Muzzle");
                GameObject muzzleFlash = loadout != null ? loadout.MuzzleFlashPrefab : null;
                if (projectile == null && existingWeapon != null)
                {
                    projectile = existingWeapon.ProjectilePrefab;
                }

                if (loadout != null)
                {
                    loadout.ClearWeapon();
                }

                if (existingWeapon != null)
                {
                    Destroy(existingWeapon);
                }

                if (bot.GetComponent<CombatInventory>() == null)
                {
                    bot.AddComponent<CombatInventory>();
                }

                NavMeshAgent agent = bot.GetComponent<NavMeshAgent>();
                if (agent == null)
                {
                    agent = bot.AddComponent<NavMeshAgent>();
                }

                ConfigureAgent(agent, definition);
                if (NavMesh.SamplePosition(bot.transform.position, out NavMeshHit agentHit, 4f, NavMesh.AllAreas))
                {
                    agent.Warp(agentHit.position);
                }

                SimpleBattleBot ai = bot.AddComponent<SimpleBattleBot>();
                ai.Configure(projectile, muzzle, muzzleFlash);
                ai.ApplyStats(definition.moveSpeed, definition.sprintSpeed);

                SimpleHealth health = bot.GetComponent<SimpleHealth>();
                if (health != null)
                {
                    health.ApplyMaxHealth(definition.maxHealth);
                    if (gameMode != null)
                    {
                        gameMode.RegisterPlayer(health);
                    }
                }
            }
        }

        private Vector3 GetFallbackSpawnPosition(int index, int totalBots)
        {
            float angle = (360f / Mathf.Max(1, totalBots)) * index * Mathf.Deg2Rad;
            return new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * spawnRadius;
        }

        private CharacterDefinition PickBotCharacter(int index)
        {
            if (!randomizeCharacters)
            {
                return roster.Characters[index % roster.Characters.Count];
            }

            for (int attempt = 0; attempt < roster.Characters.Count * 2; attempt++)
            {
                CharacterDefinition candidate = roster.Characters[Random.Range(0, roster.Characters.Count)];
                if (candidate != null && candidate.prefab != null)
                {
                    return candidate;
                }
            }

            return roster.Characters[index % roster.Characters.Count];
        }

        private CharacterRoster ResolveRoster()
        {
#if UNITY_EDITOR
            if (roster == null)
            {
                roster = UnityEditor.AssetDatabase.LoadAssetAtPath<CharacterRoster>("Assets/Data/CharacterRoster.asset");
            }
#endif
            return roster;
        }

        private static void ConfigureAgent(NavMeshAgent agent, CharacterDefinition definition)
        {
            agent.speed = definition.moveSpeed;
            agent.angularSpeed = 720f;
            agent.acceleration = 24f;
            agent.stoppingDistance = 12f;
            agent.radius = Mathf.Max(0.1f, definition.colliderRadius);
            agent.height = Mathf.Max(definition.colliderHeight, definition.colliderRadius * 2f);
            agent.baseOffset = 0f;
            agent.autoBraking = false;
            agent.autoTraverseOffMeshLink = true;
            agent.updateRotation = false;
            agent.obstacleAvoidanceType = ObstacleAvoidanceType.HighQualityObstacleAvoidance;
        }

        private static void ConfigureGameplayProfile(GameObject bot, CharacterDefinition definition)
        {
            CharacterGameplayProfile profile = bot.GetComponent<CharacterGameplayProfile>();
            if (profile == null)
            {
                profile = bot.AddComponent<CharacterGameplayProfile>();
            }

            profile.Configure(definition);
        }

        private static void ConfigureActiveAbility(GameObject bot, CharacterDefinition definition)
        {
            CharacterActiveAbility activeAbility = bot.GetComponent<CharacterActiveAbility>();
            if (activeAbility == null)
            {
                activeAbility = bot.AddComponent<CharacterActiveAbility>();
            }

            activeAbility.Configure(definition);
        }
    }
}
