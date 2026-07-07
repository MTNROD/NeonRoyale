using System.Collections.Generic;
using NeonRoyale.Combat;
using NeonRoyale.Core;
using UnityEngine;

namespace NeonRoyale.Game
{
    public sealed class BattleRoyaleGameMode : MonoBehaviour
    {
        [SerializeField] private int maxPlayers = 10;
        [SerializeField] private float matchStartDelay = 3f;

        private readonly List<SimpleHealth> alivePlayers = new List<SimpleHealth>();
        private float startTime;
        private bool matchStarted;
        private string winnerName;

        public int MaxPlayers => CharacterSelectionState.ResolveMaxPlayers(maxPlayers);
        public int AliveCount => alivePlayers.Count;
        public bool MatchStarted => matchStarted;
        public bool HasWinner => !string.IsNullOrEmpty(winnerName);
        public string WinnerName => winnerName;
        public SimpleHealth Winner => HasWinner && alivePlayers.Count > 0 ? alivePlayers[0] : null;

        private void Start()
        {
            EnsureAmmoSpawner();
            startTime = Time.time + matchStartDelay;
            RegisterScenePlayers();
        }

        private void Update()
        {
            if (!matchStarted && Time.time >= startTime)
            {
                matchStarted = true;
            }

            if (!CharacterSelectionState.IsTrainingMode && matchStarted && alivePlayers.Count == 1)
            {
                winnerName = alivePlayers[0].name;
                Debug.Log("Winner: " + winnerName);
                matchStarted = false;
            }
        }

        public void RegisterPlayer(SimpleHealth health)
        {
            if (health == null || alivePlayers.Contains(health) || alivePlayers.Count >= MaxPlayers || !health.IsAlive)
            {
                return;
            }

            alivePlayers.Add(health);
            health.Eliminated += HandlePlayerEliminated;
        }

        private void RegisterScenePlayers()
        {
            SimpleHealth[] players = FindObjectsByType<SimpleHealth>();
            foreach (SimpleHealth player in players)
            {
                RegisterPlayer(player);
            }
        }

        private void EnsureAmmoSpawner()
        {
            if (FindAnyObjectByType<BlasterAmmoPickupSpawner>() != null)
            {
                return;
            }

            GameObject spawnerObject = new GameObject("Blaster Ammo Pickup Spawner");
            spawnerObject.transform.position = Vector3.zero;
            spawnerObject.AddComponent<BlasterAmmoPickupSpawner>();
        }

        private void HandlePlayerEliminated(SimpleHealth health)
        {
            alivePlayers.Remove(health);
            health.Eliminated -= HandlePlayerEliminated;

            if (!CharacterSelectionState.IsTrainingMode && matchStarted && alivePlayers.Count == 1)
            {
                winnerName = alivePlayers[0].name;
                Debug.Log("Winner: " + winnerName);
                matchStarted = false;
            }
        }

        public SimpleHealth GetFirstAlivePlayer()
        {
            foreach (SimpleHealth player in alivePlayers)
            {
                if (player != null && player.IsAlive)
                {
                    return player;
                }
            }

            return null;
        }
    }
}
