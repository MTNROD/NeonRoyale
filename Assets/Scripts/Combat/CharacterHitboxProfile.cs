using NeonRoyale.Core;
using UnityEngine;

namespace NeonRoyale.Combat
{
    public sealed class CharacterHitboxProfile : MonoBehaviour
    {
        private const float HeadDamageMultiplier = 1.35f;
        private const float TorsoDamageMultiplier = 1f;
        private const float BodyDamageMultiplier = 0.82f;

        [SerializeField] private CharacterDefinition definition;
        [SerializeField] private float visualHeightMeters = 1.75f;
        [SerializeField] private float approximateWidthMeters = 0.75f;
        [SerializeField] private float colliderRadius = 0.38f;

        private CharacterHitZone headZone;
        private CharacterHitZone torsoZone;
        private CharacterHitZone bodyZone;

        public CharacterHitZone HeadZone => headZone;
        public CharacterHitZone TorsoZone => torsoZone;
        public CharacterHitZone BodyZone => bodyZone;

        public static CharacterHitboxProfile Ensure(GameObject owner, CharacterDefinition characterDefinition)
        {
            if (owner == null)
            {
                return null;
            }

            CharacterHitboxProfile profile = owner.GetComponent<CharacterHitboxProfile>();
            if (profile == null)
            {
                profile = owner.AddComponent<CharacterHitboxProfile>();
            }

            profile.Configure(characterDefinition);
            return profile;
        }

        public void Configure(CharacterDefinition characterDefinition)
        {
            definition = characterDefinition;
            if (definition != null)
            {
                visualHeightMeters = Mathf.Max(0.1f, definition.visualHeightMeters);
                approximateWidthMeters = Mathf.Max(0.1f, definition.approximateWidthMeters);
                colliderRadius = Mathf.Max(0.05f, definition.colliderRadius);
            }

            BuildOrUpdateZones();
        }

        public void ConfigureRaw(float visualHeight, float approximateWidth, float radius)
        {
            visualHeightMeters = Mathf.Max(0.1f, visualHeight);
            approximateWidthMeters = Mathf.Max(0.1f, approximateWidth);
            colliderRadius = Mathf.Max(0.05f, radius);
            BuildOrUpdateZones();
        }

        public CharacterHitZone ResolveZone(Collider hitCollider, Vector3 impactPosition)
        {
            CharacterHitZone directZone = hitCollider != null ? hitCollider.GetComponentInParent<CharacterHitZone>() : null;
            if (directZone != null && directZone.OwnerHealth == GetComponent<SimpleHealth>())
            {
                return directZone;
            }

            return ResolveZone(impactPosition);
        }

        public CharacterHitZone ResolveZone(Vector3 impactPosition)
        {
            float normalizedY = visualHeightMeters > 0.01f
                ? Mathf.Clamp01(transform.InverseTransformPoint(impactPosition).y / visualHeightMeters)
                : 0.5f;

            if (normalizedY >= 0.76f)
            {
                return headZone;
            }

            if (normalizedY >= 0.38f)
            {
                return torsoZone;
            }

            return bodyZone;
        }

        private void BuildOrUpdateZones()
        {
            SimpleHealth health = GetComponent<SimpleHealth>();
            float width = Mathf.Max(0.18f, approximateWidthMeters);
            float depth = Mathf.Max(0.18f, colliderRadius * 1.65f);

            float headHeight = Mathf.Clamp(visualHeightMeters * 0.22f, 0.28f, 0.46f);
            float headCenterY = Mathf.Max(headHeight * 0.5f, visualHeightMeters - headHeight * 0.5f);
            headZone = ConfigureZone(
                "HitZone_Head",
                CharacterHitZoneType.Head,
                HeadDamageMultiplier,
                new Vector3(0f, headCenterY, 0.02f),
                new Vector3(width * 0.62f, headHeight, depth * 0.92f),
                health);

            float torsoBottom = visualHeightMeters * 0.38f;
            float torsoTop = visualHeightMeters * 0.77f;
            float torsoHeight = Mathf.Max(0.24f, torsoTop - torsoBottom);
            torsoZone = ConfigureZone(
                "HitZone_Torso",
                CharacterHitZoneType.Torso,
                TorsoDamageMultiplier,
                new Vector3(0f, torsoBottom + torsoHeight * 0.5f, 0f),
                new Vector3(width * 0.88f, torsoHeight, depth),
                health);

            float bodyBottom = visualHeightMeters * 0.08f;
            float bodyTop = visualHeightMeters * 0.4f;
            float bodyHeight = Mathf.Max(0.24f, bodyTop - bodyBottom);
            bodyZone = ConfigureZone(
                "HitZone_Body",
                CharacterHitZoneType.Body,
                BodyDamageMultiplier,
                new Vector3(0f, bodyBottom + bodyHeight * 0.5f, 0f),
                new Vector3(width * 0.78f, bodyHeight, depth * 0.88f),
                health);
        }

        private CharacterHitZone ConfigureZone(string name, CharacterHitZoneType zoneType, float multiplier, Vector3 center, Vector3 size, SimpleHealth health)
        {
            Transform zoneTransform = transform.Find(name);
            if (zoneTransform == null)
            {
                GameObject zoneObject = new GameObject(name);
                zoneObject.layer = gameObject.layer;
                zoneTransform = zoneObject.transform;
                zoneTransform.SetParent(transform, false);
            }

            zoneTransform.localPosition = Vector3.zero;
            zoneTransform.localRotation = Quaternion.identity;
            zoneTransform.localScale = Vector3.one;

            BoxCollider collider = zoneTransform.GetComponent<BoxCollider>();
            if (collider == null)
            {
                collider = zoneTransform.gameObject.AddComponent<BoxCollider>();
            }

            collider.isTrigger = true;
            collider.center = center;
            collider.size = size;

            CharacterHitZone zone = zoneTransform.GetComponent<CharacterHitZone>();
            if (zone == null)
            {
                zone = zoneTransform.gameObject.AddComponent<CharacterHitZone>();
            }

            zone.Configure(health, zoneType, multiplier);
            return zone;
        }
    }
}
