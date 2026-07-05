using NeonRoyale.Combat;
using NeonRoyale.Core;
using NeonRoyale.Game;
using NeonRoyale.Player;
using NeonRoyale.UI;
using UnityEngine;

namespace NeonRoyale.Bootstrap
{
    public sealed class SelectedCharacterSpawner : MonoBehaviour
    {
        [SerializeField] private CharacterRoster roster;
        [SerializeField] private Transform spawnPoint;
        [SerializeField] private ThirdPersonCameraRig cameraRig;
        [SerializeField] private BattleRoyaleGameMode gameMode;
        [SerializeField] private bool randomizeSpawn = true;
        [SerializeField] private Vector3 spawnCenter = Vector3.zero;
        [SerializeField] private float spawnRadius = 62f;
        [SerializeField] private float minimumSpawnSeparation = 18f;
        [SerializeField] private float maximumSpawnHeight = 1.25f;

        private void Start()
        {
            CharacterDefinition selected = ResolveSelectedCharacter();
            if (selected == null || selected.prefab == null)
            {
                Debug.LogWarning("No selected character prefab configured.");
                return;
            }

            Vector3 fallbackPosition = spawnPoint != null ? spawnPoint.position : transform.position;
            Vector3 position = randomizeSpawn
                ? MatchSpawnResolver.FindRandomSpawn(spawnCenter, spawnRadius, fallbackPosition, minimumSpawnSeparation, maximumSpawnHeight)
                : MatchSpawnResolver.ResolveNearestValidSpawn(fallbackPosition, maximumSpawnHeight, minimumSpawnSeparation);
            Quaternion rotation = randomizeSpawn
                ? Quaternion.Euler(0f, Random.Range(0f, 360f), 0f)
                : spawnPoint != null ? spawnPoint.rotation : transform.rotation;

            if (!randomizeSpawn)
            {
                MatchSpawnResolver.Reserve(position);
            }

            if (spawnPoint != null)
            {
                spawnPoint.position = position;
                spawnPoint.rotation = rotation;
            }

            GameObject character = Instantiate(selected.prefab, position, rotation);
            character.name = "Player_" + selected.displayName;
            ConfigureGameplayProfile(character, selected);

            if (character.GetComponent<LocalPlayerMarker>() == null)
            {
                character.AddComponent<LocalPlayerMarker>();
            }

            if (character.GetComponent<CombatInventory>() == null)
            {
                character.AddComponent<CombatInventory>();
            }

            if (character.GetComponent<PickupInteractor>() == null)
            {
                character.AddComponent<PickupInteractor>();
            }

            if (character.GetComponent<InventoryHotbarHud>() == null)
            {
                character.AddComponent<InventoryHotbarHud>();
            }

            ThirdPersonMotor motor = character.GetComponent<ThirdPersonMotor>();
            if (motor != null)
            {
                motor.ApplyStats(selected.moveSpeed, selected.sprintSpeed);
            }

            FallRespawn fallRespawn = character.GetComponent<FallRespawn>();
            if (fallRespawn == null)
            {
                fallRespawn = character.AddComponent<FallRespawn>();
            }

            fallRespawn.SetRespawnPoint(spawnPoint);

            SimpleHealth health = character.GetComponent<SimpleHealth>();
            if (health != null)
            {
                health.ApplyMaxHealth(selected.maxHealth);
                if (gameMode != null)
                {
                    gameMode.RegisterPlayer(health);
                }
            }

            if (cameraRig != null)
            {
                cameraRig.SetTarget(character.transform);
            }
        }

        private static void ConfigureGameplayProfile(GameObject character, CharacterDefinition selected)
        {
            CharacterGameplayProfile profile = character.GetComponent<CharacterGameplayProfile>();
            if (profile == null)
            {
                profile = character.AddComponent<CharacterGameplayProfile>();
            }

            profile.Configure(selected);
        }

        private CharacterDefinition ResolveSelectedCharacter()
        {
            CharacterRoster activeRoster = ResolveRoster();
            if (activeRoster == null)
            {
                Debug.LogWarning("No character roster configured for player spawn.");
                return null;
            }

            CharacterDefinition selected = activeRoster.Get(CharacterSelectionState.SelectedCharacter);
            if (selected != null && selected.prefab != null)
            {
                return selected;
            }

            CharacterDefinition fallback = activeRoster.GetFirstPlayable();
            if (fallback != null)
            {
                CharacterSelectionState.SelectedCharacter = fallback.id;
                Debug.LogWarning("Selected character was unavailable. Falling back to " + fallback.displayName + ".");
            }

            return fallback;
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
    }
}
