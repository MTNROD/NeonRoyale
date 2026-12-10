using NeonRoyale.Core;
using NeonRoyale.Player;
using UnityEngine;
using UnityEngine.AI;

namespace NeonRoyale.Combat
{
    public sealed class CharacterBodyPhysics : MonoBehaviour
    {
        [SerializeField] private CharacterDefinition definition;
        [SerializeField] private float visualHeightMeters = 1.75f;
        [SerializeField] private float loreWeightKg = 100f;
        [SerializeField] private float approximateWidthMeters = 0.75f;
        [SerializeField] private float gameplayMass = 100f;
        [SerializeField] private float colliderHeight = 1.75f;
        [SerializeField] private float colliderRadius = 0.38f;
        [SerializeField] private float colliderCenterY = 0.875f;
        [SerializeField] private string visualRootName = "Final Panda 3D Visual";
        [SerializeField] private bool normalizeVisualHeight = true;

        public CharacterDefinition Definition => definition;
        public float VisualHeightMeters => visualHeightMeters;
        public float LoreWeightKg => loreWeightKg;
        public float ApproximateWidthMeters => approximateWidthMeters;
        public float GameplayMass => Mathf.Max(1f, gameplayMass);
        public float ColliderHeight => colliderHeight;
        public float ColliderRadius => colliderRadius;
        public float ColliderCenterY => colliderCenterY;
        public float PushResistanceMultiplier => Mathf.Clamp(100f / GameplayMass, 0.55f, 1.35f);
        public float AnimationInertiaMultiplier => Mathf.Clamp(
            Mathf.Sqrt(Mathf.Max(GameplayMass, loreWeightKg * 0.9f) / 80f),
            0.8f,
            1.35f);
        public float ApproximateSingleArmMassKg => GameplayMass * 0.055f;
        public float ApproximateSingleLegMassKg => GameplayMass * 0.16f;
        public float ApproximateCoreMassKg => Mathf.Max(
            1f,
            GameplayMass - 2f * (ApproximateSingleArmMassKg + ApproximateSingleLegMassKg));
        public float UpperLimbInertiaMultiplier => Mathf.Clamp(
            Mathf.Sqrt(ApproximateSingleArmMassKg / 4.4f),
            0.8f,
            1.35f);
        public float LowerLimbInertiaMultiplier => Mathf.Clamp(
            Mathf.Sqrt(ApproximateSingleLegMassKg / 12.8f),
            0.8f,
            1.35f);
        public float LocomotionInertiaMultiplier => Mathf.Max(
            AnimationInertiaMultiplier,
            LowerLimbInertiaMultiplier);

        public static CharacterBodyPhysics Ensure(GameObject owner, CharacterDefinition characterDefinition)
        {
            if (owner == null)
            {
                return null;
            }

            CharacterBodyPhysics bodyPhysics = owner.GetComponent<CharacterBodyPhysics>();
            if (bodyPhysics == null)
            {
                bodyPhysics = owner.AddComponent<CharacterBodyPhysics>();
            }

            bodyPhysics.Configure(characterDefinition);
            return bodyPhysics;
        }

        public void Configure(CharacterDefinition characterDefinition)
        {
            definition = characterDefinition;
            if (definition != null)
            {
                visualHeightMeters = Mathf.Max(0.1f, definition.visualHeightMeters);
                loreWeightKg = Mathf.Max(0f, definition.loreWeightKg);
                approximateWidthMeters = Mathf.Max(0.1f, definition.approximateWidthMeters);
                gameplayMass = Mathf.Max(1f, definition.gameplayMass);
                colliderHeight = Mathf.Max(0.1f, definition.colliderHeight);
                colliderRadius = Mathf.Max(0.05f, definition.colliderRadius);
                colliderCenterY = definition.colliderCenterY;
            }

            ApplyToCharacterController();
            ApplyToNavMeshAgent();
            ApplyToRigidbody();
            ApplyToHitboxes();
            ApplyToVisualHeight();
            RefreshMotorCache();
        }

        public void ConfigureRaw(float visualHeight, float loreWeight, float approximateWidth, float mass, float height, float radius, float centerY)
        {
            visualHeightMeters = Mathf.Max(0.1f, visualHeight);
            loreWeightKg = Mathf.Max(0f, loreWeight);
            approximateWidthMeters = Mathf.Max(0.1f, approximateWidth);
            gameplayMass = Mathf.Max(1f, mass);
            colliderHeight = Mathf.Max(0.1f, height);
            colliderRadius = Mathf.Max(0.05f, radius);
            colliderCenterY = centerY;

            ApplyToCharacterController();
            ApplyToNavMeshAgent();
            ApplyToRigidbody();
            ApplyToHitboxesRaw();
            ApplyToVisualHeight();
            RefreshMotorCache();
        }

        private void ApplyToCharacterController()
        {
            CharacterController controller = GetComponent<CharacterController>();
            if (controller == null)
            {
                return;
            }

            controller.height = colliderHeight;
            controller.radius = colliderRadius;
            controller.center = new Vector3(0f, colliderCenterY, 0f);
            controller.stepOffset = Mathf.Clamp(colliderHeight * 0.2f, 0.24f, 0.45f);
        }

        private void ApplyToNavMeshAgent()
        {
            NavMeshAgent agent = GetComponent<NavMeshAgent>();
            if (agent == null)
            {
                return;
            }

            agent.height = Mathf.Max(colliderHeight, colliderRadius * 2f);
            agent.radius = colliderRadius;
            agent.baseOffset = 0f;
        }

        private void ApplyToRigidbody()
        {
            Rigidbody body = GetComponent<Rigidbody>();
            if (body != null)
            {
                body.mass = GameplayMass;
            }
        }

        private void ApplyToVisualHeight()
        {
            if (!normalizeVisualHeight || visualHeightMeters <= 0.01f)
            {
                return;
            }

            // The playable Panda visual normalizes its dynamic rig during Awake. Re-scaling its
            // parent from live skinned bounds can collapse the gameplay model toward zero.
            PandaUnityAIPlayableVisual playableVisual = GetComponent<PandaUnityAIPlayableVisual>();
            if (playableVisual != null && playableVisual.ManagesVisualHeight)
            {
                return;
            }

            Transform visualRoot = ResolveVisualRoot();
            if (visualRoot == null || !TryCalculateRendererBounds(visualRoot, out Bounds bounds) || bounds.size.y <= 0.001f)
            {
                return;
            }

            float scaleFactor = Mathf.Clamp(visualHeightMeters / bounds.size.y, 0.05f, 20f);
            visualRoot.localScale *= scaleFactor;

            if (TryCalculateRendererBounds(visualRoot, out Bounds fittedBounds))
            {
                float footOffset = fittedBounds.min.y - transform.position.y;
                visualRoot.position -= Vector3.up * footOffset;
            }

            CharacterProceduralLocomotion locomotion = GetComponent<CharacterProceduralLocomotion>();
            if (locomotion != null)
            {
                locomotion.RefreshBasePose();
            }
        }

        private Transform ResolveVisualRoot()
        {
            if (string.IsNullOrWhiteSpace(visualRootName))
            {
                return null;
            }

            return transform.Find(visualRootName);
        }

        private static bool TryCalculateRendererBounds(Transform root, out Bounds bounds)
        {
            Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
            bool hasBounds = false;
            bounds = new Bounds(root.position, Vector3.zero);
            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer renderer = renderers[i];
                if (renderer == null || !renderer.enabled)
                {
                    continue;
                }

                if (!hasBounds)
                {
                    bounds = renderer.bounds;
                    hasBounds = true;
                }
                else
                {
                    bounds.Encapsulate(renderer.bounds);
                }
            }

            return hasBounds;
        }

        private void ApplyToHitboxes()
        {
            CharacterHitboxProfile hitboxProfile = GetComponent<CharacterHitboxProfile>();
            if (hitboxProfile == null)
            {
                hitboxProfile = gameObject.AddComponent<CharacterHitboxProfile>();
            }

            hitboxProfile.Configure(definition);
        }

        private void ApplyToHitboxesRaw()
        {
            CharacterHitboxProfile hitboxProfile = GetComponent<CharacterHitboxProfile>();
            if (hitboxProfile == null)
            {
                hitboxProfile = gameObject.AddComponent<CharacterHitboxProfile>();
            }

            hitboxProfile.ConfigureRaw(visualHeightMeters, approximateWidthMeters, colliderRadius);
        }

        private void RefreshMotorCache()
        {
            ThirdPersonMotor motor = GetComponent<ThirdPersonMotor>();
            if (motor != null)
            {
                motor.RefreshStandingShape();
            }
        }
    }
}
