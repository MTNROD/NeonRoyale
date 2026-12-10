using UnityEngine;
using NeonRoyale.Player;
using UnityEngine.Rendering;

namespace NeonRoyale.Combat
{
    [RequireComponent(typeof(Collider))]
    public sealed class Projectile : MonoBehaviour
    {
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        [SerializeField] private float lifeTime = 3f;
        [SerializeField] private float collisionRadius = 0.075f;
        [SerializeField] private GameObject impactEffectPrefab;

        private Vector3 velocity;
        private float damage;
        private GameObject owner;
        private LootRarity rarity = LootRarity.Common;
        private int visualDamageMultiplier = 1;
        private Renderer projectileRenderer;
        private TrailRenderer trailRenderer;
        private Light projectileLight;
        private MaterialPropertyBlock propertyBlock;

        public Vector3 Velocity => velocity;
        public GameObject Owner => owner;

        public void ConfigureVisuals(LootRarity projectileRarity, int damageMultiplier)
        {
            rarity = projectileRarity;
            visualDamageMultiplier = Mathf.Max(1, damageMultiplier);
            ApplyVisuals();
        }

        public void Launch(Vector3 direction, float speed, float damageAmount, GameObject projectileOwner)
        {
            velocity = direction.normalized * speed;
            damage = damageAmount;
            owner = projectileOwner;
            if (velocity.sqrMagnitude > 0.01f)
            {
                transform.rotation = Quaternion.LookRotation(velocity.normalized);
            }

            ApplyVisuals();
            Destroy(gameObject, lifeTime);
        }

        private void Awake()
        {
            CacheVisuals();
            ApplyVisuals();
        }

        private void Update()
        {
            Vector3 previousPosition = transform.position;
            Vector3 travel = velocity * Time.deltaTime;
            if (travel.sqrMagnitude <= 0.000001f)
            {
                return;
            }

            if (TryResolveTravelImpact(previousPosition, travel))
            {
                return;
            }

            transform.position = previousPosition + travel;
        }

        private void OnTriggerEnter(Collider other)
        {
            ResolveImpact(other, transform.position);
        }

        private bool TryResolveTravelImpact(Vector3 previousPosition, Vector3 travel)
        {
            Vector3 direction = travel.normalized;
            float distance = travel.magnitude;
            RaycastHit[] hits = Physics.SphereCastAll(
                previousPosition,
                Mathf.Max(0.01f, collisionRadius),
                direction,
                distance,
                ~0,
                QueryTriggerInteraction.Collide);
            if (hits == null || hits.Length == 0)
            {
                return false;
            }

            System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
            foreach (RaycastHit hit in hits)
            {
                Collider hitCollider = hit.collider;
                if (hitCollider == null || ShouldIgnoreCollider(hitCollider))
                {
                    continue;
                }

                transform.position = hit.point;
                ResolveImpact(hitCollider, hit.point);
                return true;
            }

            return false;
        }

        private bool ShouldIgnoreCollider(Collider other)
        {
            if (other == null)
            {
                return true;
            }

            if (owner != null && (other.gameObject == owner || other.transform.IsChildOf(owner.transform)))
            {
                return true;
            }

            Projectile otherProjectile = other.GetComponentInParent<Projectile>();
            if (otherProjectile != null && otherProjectile != this)
            {
                return true;
            }

            if (other.isTrigger && other.GetComponentInParent<CharacterHitZone>() == null)
            {
                return true;
            }

            return false;
        }

        private void ResolveImpact(Collider other, Vector3 impactPosition)
        {
            if (other == null || ShouldIgnoreCollider(other))
            {
                return;
            }

            CharacterHitZone hitZone = other.GetComponentInParent<CharacterHitZone>();
            SimpleHealth health = hitZone != null ? hitZone.OwnerHealth : other.GetComponentInParent<SimpleHealth>();
            bool confirmedDamage = false;
            if (health != null)
            {
                CharacterHitboxProfile hitboxProfile = health.GetComponent<CharacterHitboxProfile>();
                if (hitboxProfile != null)
                {
                    hitZone = hitboxProfile.ResolveZone(other, impactPosition);
                }

                bool wasAlive = health.IsAlive;
                float resolvedDamage = ResolveDamageForTarget(health, hitZone);
                float appliedDamage = health.ApplyDamage(
                    resolvedDamage,
                    owner,
                    impactPosition,
                    velocity.sqrMagnitude > 0.0001f ? velocity.normalized : Vector3.zero,
                    visualDamageMultiplier,
                    ResolveHitZoneLabel(hitZone),
                    IsCriticalHit(hitZone));
                confirmedDamage = appliedDamage > 0f;
                if (owner != null && owner.GetComponent<LocalPlayerMarker>() != null)
                {
                    if (confirmedDamage)
                    {
                        CombatFeedbackEvents.RaiseHitConfirmed(appliedDamage, rarity, visualDamageMultiplier, ResolveHitZoneLabel(hitZone), IsCriticalHit(hitZone));
                        PlayLocalHitConfirmImpulse(appliedDamage);
                        if (wasAlive && !health.IsAlive)
                        {
                            CombatFeedbackEvents.RaiseEliminationConfirmed(health.name, appliedDamage, rarity, visualDamageMultiplier, ResolveHitZoneLabel(hitZone), IsCriticalHit(hitZone));
                        }
                    }
                }
            }

            if (impactEffectPrefab != null)
            {
                Quaternion impactRotation = velocity.sqrMagnitude > 0.01f
                    ? Quaternion.LookRotation(-velocity.normalized)
                    : Quaternion.identity;
                GameObject impact = Instantiate(impactEffectPrefab, impactPosition, impactRotation);
                ImpactEffect impactEffect = impact.GetComponent<ImpactEffect>();
                if (impactEffect != null)
                {
                    impactEffect.Configure(rarity, visualDamageMultiplier, confirmedDamage);
                }
            }

            BlasterAudioFeedback.PlayImpactAt(impactPosition, rarity, visualDamageMultiplier);
            Destroy(gameObject);
        }

        private float ResolveDamageForTarget(SimpleHealth target, CharacterHitZone hitZone)
        {
            float resolvedDamage = damage;
            if (owner == null)
            {
                return ResolveHitZoneDamage(resolvedDamage, hitZone);
            }

            CharacterGameplayProfile profile = owner.GetComponent<CharacterGameplayProfile>();
            if (profile != null)
            {
                resolvedDamage *= profile.ResolveOutgoingDamageMultiplier(target);
            }

            return ResolveHitZoneDamage(resolvedDamage, hitZone);
        }

        private static float ResolveHitZoneDamage(float baseDamage, CharacterHitZone hitZone)
        {
            return hitZone != null ? baseDamage * hitZone.DamageMultiplier : baseDamage;
        }

        private static string ResolveHitZoneLabel(CharacterHitZone hitZone)
        {
            return hitZone != null ? hitZone.FeedbackLabel : string.Empty;
        }

        private static bool IsCriticalHit(CharacterHitZone hitZone)
        {
            return hitZone != null && hitZone.IsCritical;
        }

        private void PlayLocalHitConfirmImpulse(float appliedDamage)
        {
            Camera mainCamera = Camera.main;
            ThirdPersonCameraRig cameraRig = mainCamera != null ? mainCamera.GetComponent<ThirdPersonCameraRig>() : null;
            if (cameraRig == null)
            {
                return;
            }

            float charge = Mathf.Clamp01((Mathf.Max(1, visualDamageMultiplier) - 1f) / 11f);
            float damageWeight = Mathf.Clamp01(appliedDamage / 90f);
            cameraRig.AddWeaponImpulse(Mathf.Lerp(0.08f, 0.24f, Mathf.Max(charge, damageWeight)), Mathf.Lerp(0.055f, 0.11f, charge));
        }

        private void CacheVisuals()
        {
            if (projectileRenderer == null)
            {
                projectileRenderer = GetComponentInChildren<Renderer>();
            }

            if (trailRenderer == null)
            {
                trailRenderer = GetComponent<TrailRenderer>();
            }

            if (projectileLight == null)
            {
                projectileLight = GetComponent<Light>();
            }
        }

        private void ApplyVisuals()
        {
            CacheVisuals();
            ProjectileVisualSettings settings = ProjectileVisualSettings.From(rarity, visualDamageMultiplier);
            Color color = LootRarityStyle.GetColor(rarity);
            Color hotColor = Color.Lerp(color, Color.white, settings.WhiteMix);

            if (projectileRenderer != null)
            {
                if (propertyBlock == null)
                {
                    propertyBlock = new MaterialPropertyBlock();
                }

                Color surface = hotColor;
                surface.a = 1f;
                Color emission = color * settings.Emission;
                projectileRenderer.GetPropertyBlock(propertyBlock);
                propertyBlock.SetColor(ColorId, surface);
                propertyBlock.SetColor(BaseColorId, surface);
                propertyBlock.SetColor(EmissionColorId, emission);
                projectileRenderer.SetPropertyBlock(propertyBlock);
                projectileRenderer.shadowCastingMode = ShadowCastingMode.Off;
                projectileRenderer.receiveShadows = false;
            }

            if (trailRenderer != null)
            {
                trailRenderer.shadowCastingMode = ShadowCastingMode.Off;
                trailRenderer.receiveShadows = false;
                trailRenderer.time = settings.TrailTime;
                trailRenderer.widthCurve = new AnimationCurve(
                    new Keyframe(0f, settings.TrailWidth),
                    new Keyframe(0.22f, settings.TrailWidth * 0.72f),
                    new Keyframe(1f, 0f));
                trailRenderer.colorGradient = CreateTrailGradient(color, settings.TrailAlpha);
                trailRenderer.numCornerVertices = 4;
                trailRenderer.numCapVertices = 2;
            }

            if (projectileLight != null)
            {
                projectileLight.color = color;
                projectileLight.intensity = settings.LightIntensity;
                projectileLight.range = settings.LightRange;
                projectileLight.shadows = LightShadows.None;
            }
        }

        private static Gradient CreateTrailGradient(Color color, float alpha)
        {
            Gradient gradient = new Gradient();
            gradient.SetKeys(
                new[]
                {
                    new GradientColorKey(Color.white, 0f),
                    new GradientColorKey(Color.Lerp(color, Color.white, 0.18f), 0.18f),
                    new GradientColorKey(color, 1f)
                },
                new[]
                {
                    new GradientAlphaKey(alpha, 0f),
                    new GradientAlphaKey(alpha * 0.58f, 0.45f),
                    new GradientAlphaKey(0f, 1f)
                });
            return gradient;
        }

        private readonly struct ProjectileVisualSettings
        {
            public ProjectileVisualSettings(
                float trailTime,
                float trailWidth,
                float trailAlpha,
                float lightIntensity,
                float lightRange,
                float emission,
                float whiteMix)
            {
                TrailTime = trailTime;
                TrailWidth = trailWidth;
                TrailAlpha = trailAlpha;
                LightIntensity = lightIntensity;
                LightRange = lightRange;
                Emission = emission;
                WhiteMix = whiteMix;
            }

            public float TrailTime { get; }
            public float TrailWidth { get; }
            public float TrailAlpha { get; }
            public float LightIntensity { get; }
            public float LightRange { get; }
            public float Emission { get; }
            public float WhiteMix { get; }

            public static ProjectileVisualSettings From(LootRarity rarity, int damageMultiplier)
            {
                float charge = Mathf.Clamp01((Mathf.Max(1, damageMultiplier) - 1f) / 11f);
                float rarityWeight = rarity == LootRarity.Legendary ? 1f : rarity == LootRarity.Epic ? 0.72f : rarity == LootRarity.Rare ? 0.48f : 0.28f;
                return new ProjectileVisualSettings(
                    Mathf.Lerp(0.055f + rarityWeight * 0.018f, 0.12f, charge),
                    Mathf.Lerp(0.075f + rarityWeight * 0.032f, 0.22f, charge),
                    Mathf.Lerp(0.68f + rarityWeight * 0.12f, 0.95f, charge),
                    Mathf.Lerp(1.5f + rarityWeight * 0.95f, 4.6f, charge),
                    Mathf.Lerp(2.5f + rarityWeight * 0.95f, 5.8f, charge),
                    Mathf.Lerp(2.3f + rarityWeight * 0.95f, 5.6f, charge),
                    Mathf.Lerp(0.1f, 0.34f, charge));
            }
        }
    }
}
