using NeonRoyale.Combat;
using NeonRoyale.Core;
using NeonRoyale.Game;
using NeonRoyale.Player;
using NeonRoyale.UI;
using NeonRoyale.World;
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

            bool trainingMode = CharacterSelectionState.IsTrainingMode;
            if (trainingMode)
            {
                TrainingTraversalCourse.EnsureForCurrentMode();
            }

            Vector3 fallbackPosition = trainingMode
                ? TrainingTraversalCourse.SpawnPosition
                : spawnPoint != null ? spawnPoint.position : transform.position;
            bool useRandomSpawn = randomizeSpawn && !trainingMode;
            Vector3 position = useRandomSpawn
                ? MatchSpawnResolver.FindRandomSpawn(spawnCenter, spawnRadius, fallbackPosition, minimumSpawnSeparation, maximumSpawnHeight)
                : trainingMode
                    ? fallbackPosition
                    : MatchSpawnResolver.ResolveNearestValidSpawn(fallbackPosition, maximumSpawnHeight, minimumSpawnSeparation);
            Quaternion rotation = trainingMode
                ? TrainingTraversalCourse.SpawnRotation
                : useRandomSpawn
                    ? Quaternion.Euler(0f, Random.Range(0f, 360f), 0f)
                    : spawnPoint != null ? spawnPoint.rotation : transform.rotation;

            if (!useRandomSpawn)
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
            ConfigureWardrobe(character, selected);
            CharacterBodyPhysics.Ensure(character, selected);
            ConfigureGameplayProfile(character, selected);
            ConfigureActiveAbility(character, selected);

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

            if (character.GetComponent<CharacterAbilityHud>() == null)
            {
                character.AddComponent<CharacterAbilityHud>();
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

        private static void ConfigureActiveAbility(GameObject character, CharacterDefinition selected)
        {
            CharacterActiveAbility activeAbility = character.GetComponent<CharacterActiveAbility>();
            if (activeAbility == null)
            {
                activeAbility = character.AddComponent<CharacterActiveAbility>();
            }

            activeAbility.Configure(selected);
        }

        private static void ConfigureWardrobe(GameObject character, CharacterDefinition selected)
        {
            CharacterWardrobeController wardrobe = character.GetComponent<CharacterWardrobeController>();
            if (wardrobe == null || selected == null)
            {
                return;
            }

            if (wardrobe.DefaultPreset != null)
            {
                wardrobe.ApplyPreset(wardrobe.DefaultPreset);
            }

            WardrobeCatalogDefinition catalog = LoadWardrobeCatalog(selected.id);
            if (catalog == null)
            {
                return;
            }

            WardrobeSlot[] slots = (WardrobeSlot[])System.Enum.GetValues(typeof(WardrobeSlot));
            foreach (WardrobeSlot slot in slots)
            {
                if (!CharacterSelectionState.TryGetWardrobePiece(selected.id, slot, out string pieceId))
                {
                    continue;
                }

                if (CharacterSelectionState.IsWardrobeSlotCleared(pieceId))
                {
                    wardrobe.ClearSlot(slot);
                    continue;
                }

                WardrobePieceDefinition piece = FindPiece(catalog, slot, pieceId);
                if (piece != null)
                {
                    wardrobe.Equip(piece);
                }
            }
        }

        private static WardrobeCatalogDefinition LoadWardrobeCatalog(CharacterId characterId)
        {
            return characterId == CharacterId.Panda
                ? Resources.Load<WardrobeCatalogDefinition>("Characters/Panda/Wardrobe/Definitions/NR_Panda_Wardrobe_Catalog")
                : null;
        }

        private static WardrobePieceDefinition FindPiece(WardrobeCatalogDefinition catalog, WardrobeSlot slot, string pieceId)
        {
            System.Collections.Generic.IReadOnlyList<WardrobePieceDefinition> pieces = catalog.Pieces;
            for (int i = 0; i < pieces.Count; i++)
            {
                WardrobePieceDefinition piece = pieces[i];
                if (piece != null && piece.Slot == slot && piece.PieceId == pieceId)
                {
                    return piece;
                }
            }

            return null;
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
