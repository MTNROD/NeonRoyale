using UnityEngine;
using UnityEngine.AI;

namespace NeonRoyale.Player
{
    [DisallowMultipleComponent]
    public sealed class CharacterProceduralLocomotion : MonoBehaviour
    {
        [SerializeField] private Transform visualRoot;
        [SerializeField] private string preferredVisualName = "Final Panda 3D Visual";
        [SerializeField] private float idleBreathAmplitude = 0.008f;
        [SerializeField] private float idleBreathSpeed = 1.15f;
        [SerializeField] private float walkBobAmplitude = 0.018f;
        [SerializeField] private float sprintBobAmplitude = 0.034f;
        [SerializeField] private float strideSpeed = 7.6f;
        [SerializeField] private float maxForwardLean = 5.5f;
        [SerializeField] private float maxSideLean = 4.2f;
        [SerializeField] private float landingCompression = 0.055f;
        [SerializeField] private float crouchScaleY = 0.84f;
        [SerializeField] private float crouchScaleXZ = 1.035f;
        [SerializeField] private float blendSpeed = 13f;

        private CharacterController controller;
        private ThirdPersonMotor motor;
        private NavMeshAgent agent;
        private Vector3 baseLocalPosition;
        private Vector3 baseLocalScale;
        private Quaternion baseLocalRotation;
        private Vector3 previousPosition;
        private float stridePhase;
        private float visualBlend;
        private float crouchBlend;
        private float landingBlend;
        private float previousVerticalVelocity;
        private bool hadPreviousPosition;
        private bool wasGrounded;

        private void Awake()
        {
            CacheComponents();
            ResolveVisualRoot();
            CaptureBasePose();
        }

        private void OnEnable()
        {
            previousPosition = transform.position;
            hadPreviousPosition = true;
            wasGrounded = IsGrounded();
        }

        private void OnDisable()
        {
            ResetVisualPose();
        }

        private void LateUpdate()
        {
            if (visualRoot == null)
            {
                ResolveVisualRoot();
                CaptureBasePose();
            }

            if (visualRoot == null)
            {
                return;
            }

            float deltaTime = Mathf.Max(Time.deltaTime, 0.0001f);
            Vector3 currentPosition = transform.position;
            if (!hadPreviousPosition)
            {
                previousPosition = currentPosition;
                hadPreviousPosition = true;
            }

            Vector3 worldDelta = currentPosition - previousPosition;
            Vector3 planarVelocity = new Vector3(worldDelta.x, 0f, worldDelta.z) / deltaTime;
            float verticalVelocity = worldDelta.y / deltaTime;
            float speed = planarVelocity.magnitude;
            bool grounded = IsGrounded();
            bool aiming = motor != null && motor.IsAiming;
            bool crouched = motor != null && motor.IsCrouched;

            if (!wasGrounded && grounded)
            {
                landingBlend = Mathf.Clamp01(Mathf.Abs(previousVerticalVelocity) / 8f);
            }

            float locomotionAmount = Mathf.InverseLerp(0.2f, 8.5f, speed);
            float aimMultiplier = aiming ? 0.35f : 1f;
            float crouchMultiplier = crouched ? 0.55f : 1f;
            visualBlend = Mathf.MoveTowards(visualBlend, locomotionAmount, blendSpeed * deltaTime);
            crouchBlend = Mathf.MoveTowards(crouchBlend, crouched ? 1f : 0f, blendSpeed * deltaTime);
            landingBlend = Mathf.MoveTowards(landingBlend, 0f, blendSpeed * 1.35f * deltaTime);

            float strideRate = Mathf.Lerp(strideSpeed * 0.62f, strideSpeed, locomotionAmount);
            stridePhase += deltaTime * strideRate * Mathf.Lerp(0.65f, 1.15f, visualBlend);

            Vector3 localVelocity = speed > 0.05f
                ? transform.InverseTransformDirection(planarVelocity.normalized)
                : Vector3.zero;

            float bobAmplitude = Mathf.Lerp(walkBobAmplitude, sprintBobAmplitude, Mathf.InverseLerp(5.8f, 9.2f, speed));
            bobAmplitude *= visualBlend * aimMultiplier * crouchMultiplier;
            float stepWave = Mathf.Sin(stridePhase);
            float bobY = Mathf.Abs(stepWave) * bobAmplitude;
            float sideSway = stepWave * bobAmplitude * 0.42f;
            float idleBreath = Mathf.Sin(Time.time * idleBreathSpeed) * idleBreathAmplitude * (1f - visualBlend * 0.65f);
            float landingY = -landingBlend * landingCompression;

            Vector3 targetPosition = baseLocalPosition + new Vector3(sideSway, bobY + idleBreath + landingY, 0f);
            float pitch = localVelocity.z * maxForwardLean * visualBlend * aimMultiplier;
            float roll = -localVelocity.x * maxSideLean * visualBlend * aimMultiplier;
            float yaw = stepWave * 1.15f * visualBlend * aimMultiplier * crouchMultiplier;
            Quaternion targetRotation = baseLocalRotation * Quaternion.Euler(pitch, yaw, roll);

            float breatheScale = 1f + Mathf.Sin(Time.time * idleBreathSpeed) * 0.0035f * (1f - visualBlend);
            Vector3 targetScale = new Vector3(
                baseLocalScale.x * Mathf.Lerp(breatheScale, crouchScaleXZ, crouchBlend),
                baseLocalScale.y * Mathf.Lerp(1f, crouchScaleY, crouchBlend),
                baseLocalScale.z * Mathf.Lerp(breatheScale, crouchScaleXZ, crouchBlend));
            targetScale.y *= 1f - landingBlend * 0.045f;
            targetScale.x *= 1f + landingBlend * 0.025f;
            targetScale.z *= 1f + landingBlend * 0.025f;

            float poseBlend = 1f - Mathf.Exp(-blendSpeed * deltaTime);
            visualRoot.localPosition = Vector3.Lerp(visualRoot.localPosition, targetPosition, poseBlend);
            visualRoot.localRotation = Quaternion.Slerp(visualRoot.localRotation, targetRotation, poseBlend);
            visualRoot.localScale = Vector3.Lerp(visualRoot.localScale, targetScale, poseBlend);

            previousPosition = currentPosition;
            previousVerticalVelocity = verticalVelocity;
            wasGrounded = grounded;
        }

        public void SetVisualRoot(Transform newVisualRoot)
        {
            visualRoot = newVisualRoot;
            CaptureBasePose();
        }

        public void RefreshBasePose()
        {
            CacheComponents();
            ResolveVisualRoot();
            CaptureBasePose();
        }

        public void ConfigureMotionProfile(
            float idleAmplitude,
            float walkAmplitude,
            float sprintAmplitude,
            float strideRate,
            float forwardLean,
            float sideLean,
            float landingAmount)
        {
            idleBreathAmplitude = Mathf.Max(0f, idleAmplitude);
            walkBobAmplitude = Mathf.Max(0f, walkAmplitude);
            sprintBobAmplitude = Mathf.Max(walkBobAmplitude, sprintAmplitude);
            strideSpeed = Mathf.Max(0.1f, strideRate);
            maxForwardLean = Mathf.Max(0f, forwardLean);
            maxSideLean = Mathf.Max(0f, sideLean);
            landingCompression = Mathf.Max(0f, landingAmount);
            CaptureBasePose();
        }

        private void CacheComponents()
        {
            controller = GetComponent<CharacterController>();
            motor = GetComponent<ThirdPersonMotor>();
            agent = GetComponent<NavMeshAgent>();
        }

        private void ResolveVisualRoot()
        {
            if (visualRoot != null)
            {
                return;
            }

            Transform preferred = transform.Find(preferredVisualName);
            if (preferred != null)
            {
                visualRoot = preferred;
                return;
            }

            visualRoot = null;
        }

        private void CaptureBasePose()
        {
            if (visualRoot == null)
            {
                return;
            }

            baseLocalPosition = visualRoot.localPosition;
            baseLocalRotation = visualRoot.localRotation;
            baseLocalScale = visualRoot.localScale;
        }

        private void ResetVisualPose()
        {
            if (visualRoot == null)
            {
                return;
            }

            visualRoot.localPosition = baseLocalPosition;
            visualRoot.localRotation = baseLocalRotation;
            visualRoot.localScale = baseLocalScale;
        }

        private bool IsGrounded()
        {
            if (controller != null && controller.enabled)
            {
                return controller.isGrounded;
            }

            if (agent != null && agent.enabled)
            {
                return agent.isOnNavMesh;
            }

            return true;
        }
    }
}
