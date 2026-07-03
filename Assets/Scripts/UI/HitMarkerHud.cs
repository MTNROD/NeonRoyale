using NeonRoyale.Combat;
using UnityEngine;
using UnityEngine.UI;

namespace NeonRoyale.UI
{
    public sealed class HitMarkerHud : MonoBehaviour
    {
        [SerializeField] private Text hitMarkerLabel;
        [SerializeField] private float visibleDuration = 0.12f;

        private float hideTime;

        private void OnEnable()
        {
            CombatFeedbackEvents.HitConfirmed += Show;
            Hide();
        }

        private void OnDisable()
        {
            CombatFeedbackEvents.HitConfirmed -= Show;
        }

        private void Update()
        {
            if (hitMarkerLabel != null && hitMarkerLabel.enabled && Time.time >= hideTime)
            {
                Hide();
            }
        }

        private void Show()
        {
            if (hitMarkerLabel == null)
            {
                return;
            }

            hitMarkerLabel.enabled = true;
            hideTime = Time.time + visibleDuration;
        }

        private void Hide()
        {
            if (hitMarkerLabel != null)
            {
                hitMarkerLabel.enabled = false;
            }
        }
    }
}

