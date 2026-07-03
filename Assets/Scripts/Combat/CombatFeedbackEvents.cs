using System;

namespace NeonRoyale.Combat
{
    public static class CombatFeedbackEvents
    {
        public static event Action HitConfirmed;

        public static void RaiseHitConfirmed()
        {
            HitConfirmed?.Invoke();
        }
    }
}

