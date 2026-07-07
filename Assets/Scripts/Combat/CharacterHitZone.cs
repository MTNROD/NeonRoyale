using UnityEngine;

namespace NeonRoyale.Combat
{
    public enum CharacterHitZoneType
    {
        Body,
        Torso,
        Head
    }

    public sealed class CharacterHitZone : MonoBehaviour
    {
        [SerializeField] private CharacterHitZoneType zoneType = CharacterHitZoneType.Torso;
        [SerializeField] private float damageMultiplier = 1f;
        [SerializeField] private SimpleHealth ownerHealth;

        public CharacterHitZoneType ZoneType => zoneType;
        public float DamageMultiplier => Mathf.Max(0.05f, damageMultiplier);
        public SimpleHealth OwnerHealth => ownerHealth != null ? ownerHealth : GetComponentInParent<SimpleHealth>();
        public bool IsCritical => zoneType == CharacterHitZoneType.Head || DamageMultiplier > 1.05f;
        public string FeedbackLabel => GetFeedbackLabel(zoneType);

        public void Configure(SimpleHealth health, CharacterHitZoneType type, float multiplier)
        {
            ownerHealth = health;
            zoneType = type;
            damageMultiplier = Mathf.Max(0.05f, multiplier);
        }

        private static string GetFeedbackLabel(CharacterHitZoneType type)
        {
            switch (type)
            {
                case CharacterHitZoneType.Head:
                    return "CABEZA";
                case CharacterHitZoneType.Body:
                    return "CUERPO";
                default:
                    return "TORSO";
            }
        }
    }
}
