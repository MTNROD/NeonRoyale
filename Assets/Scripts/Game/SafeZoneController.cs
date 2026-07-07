using NeonRoyale.Combat;
using NeonRoyale.Core;
using UnityEngine;

namespace NeonRoyale.Game
{
    public sealed class SafeZoneController : MonoBehaviour
    {
        [SerializeField] private float initialRadius = 90f;
        [SerializeField] private float finalRadius = 12f;
        [SerializeField] private float shrinkDuration = 300f;
        [SerializeField] private float damagePerSecondOutside = 8f;
        [SerializeField] private float visualHeight = 0.002f;
        [SerializeField] private float visualYPosition = 0.006f;

        private float startTime;

        public float CurrentRadius { get; private set; }

        private void Start()
        {
            if (CharacterSelectionState.IsTrainingMode)
            {
                gameObject.SetActive(false);
                return;
            }

            startTime = Time.time;
            CurrentRadius = initialRadius;
        }

        private void Update()
        {
            float progress = Mathf.Clamp01((Time.time - startTime) / shrinkDuration);
            CurrentRadius = Mathf.Lerp(initialRadius, finalRadius, progress);
            transform.position = new Vector3(transform.position.x, visualYPosition, transform.position.z);
            transform.localScale = new Vector3(CurrentRadius * 2f, visualHeight, CurrentRadius * 2f);

            SimpleHealth[] players = FindObjectsByType<SimpleHealth>();
            foreach (SimpleHealth player in players)
            {
                float distance = Vector3.Distance(transform.position, player.transform.position);
                if (distance > CurrentRadius)
                {
                    player.TakeDamage(damagePerSecondOutside * Time.deltaTime);
                }
            }
        }
    }
}
