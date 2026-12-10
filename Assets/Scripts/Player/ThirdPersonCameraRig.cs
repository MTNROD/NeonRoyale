using System;
using NeonRoyale.Core;
using UnityEngine;

namespace NeonRoyale.Player
{
    public sealed class ThirdPersonCameraRig : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField] private Vector3 offset = new Vector3(0f, 0.7f, -4.1f);
        [SerializeField] private Vector3 aimOffset = new Vector3(0.9f, 0.45f, -2.65f);
        [SerializeField] private float followSmooth = 12f;
        [SerializeField] private float rotationSmooth = 18f;
        [SerializeField] private float mouseSensitivity = 3f;
        [SerializeField] private float stickSensitivity = 92f;
        [SerializeField] private float normalFieldOfView = 55f;
        [SerializeField] private float aimFieldOfView = 46f;
        [SerializeField] private float normalPivotHeight = 1.18f;
        [SerializeField] private float crouchPivotHeight = 0.83f;
        [SerializeField] private float minPitch = -68f;
        [SerializeField] private float maxPitch = 72f;
        [SerializeField] private float cameraCollisionRadius = 0.28f;
        [SerializeField] private float cameraCollisionPadding = 0.18f;
        [SerializeField] private float minCameraDistance = 1.15f;
        [SerializeField] private float weaponShakePosition = 0.075f;
        [SerializeField] private float weaponShakeRotation = 1.35f;
        [SerializeField] private float damageShakePosition = 0.055f;
        [SerializeField] private float damageShakeRotation = 2.4f;
        [SerializeField] private float damageFieldOfViewKick = 1.65f;
        [SerializeField] private float locomotionStepPosition = 0.014f;
        [SerializeField] private float locomotionLandingPosition = 0.03f;
        [SerializeField] private float locomotionStepRotation = 0.32f;
        [SerializeField] private float locomotionLandingRotation = 0.72f;
        [SerializeField, Range(0f, 0.35f)] private float traversalPivotLift = 0.16f;

        private Camera rigCamera;
        private ThirdPersonMotor targetMotor;
        private CharacterTraversalController targetTraversal;
        private float yaw;
        private float pitch = 12f;
        private float shakeStartTime;
        private float shakeEndTime;
        private float shakeDuration = 0.1f;
        private float shakeAmplitude;
        private float shakeSeed;
        private float damageStartTime;
        private float damageEndTime;
        private float damageDuration = 0.18f;
        private float damageAmplitude;
        private float damageSeed;
        private Vector3 damageWorldDirection = Vector3.forward;
        private float locomotionStartTime;
        private float locomotionEndTime;
        private float locomotionDuration = 0.12f;
        private float locomotionAmplitude;
        private float locomotionSeed;
        private bool locomotionIsLanding;
        private Vector2 locomotionLocalDirection;
        private bool wasTraversing;
        private CharacterTraversalKind previousTraversalKind;

        public int ObservedDamageImpulseCount { get; private set; }
        public float LastDamageImpulseSeverity { get; private set; }
        public bool LastDamageImpulseWasElimination { get; private set; }
        public bool IsDamageImpulseActive => Time.time < damageEndTime && damageAmplitude > 0.001f;
        public int ObservedLocomotionImpulseCount { get; private set; }
        public float LastLocomotionImpulseIntensity { get; private set; }
        public bool LastLocomotionImpulseWasLanding { get; private set; }
        public Vector2 LastLocomotionLocalDirection { get; private set; }
        public bool HasObservedStepLocomotionImpulse { get; private set; }
        public bool HasObservedLandingLocomotionImpulse { get; private set; }
        public bool HasObservedDirectionalLandingImpulse { get; private set; }
        public bool IsLocomotionImpulseActive => Time.time < locomotionEndTime
            && locomotionAmplitude > 0.001f;
        public int ObservedTraversalImpulseCount { get; private set; }
        public bool HasObservedTraversalStartImpulse { get; private set; }
        public bool HasObservedTraversalFinishImpulse { get; private set; }

        private void Awake()
        {
            rigCamera = GetComponent<Camera>();
            AudioListener activeListener = FindAnyObjectByType<AudioListener>(FindObjectsInactive.Exclude);
            if (activeListener == null && GetComponent<AudioListener>() == null)
            {
                gameObject.AddComponent<AudioListener>();
            }
        }

        private void LateUpdate()
        {
            if (target == null)
            {
                return;
            }

            Vector2 look = ReadLookInput();
            yaw += look.x;
            pitch -= look.y;
            pitch = Mathf.Clamp(pitch, minPitch, maxPitch);

            bool isAiming = targetMotor != null && targetMotor.IsAiming;
            bool isCrouched = targetMotor != null && targetMotor.IsCrouched;
            UpdateTraversalFeedback();
            Vector3 activeOffset = Vector3.Lerp(offset, aimOffset, isAiming ? 1f : 0f);
            float pivotHeight = isCrouched ? crouchPivotHeight : normalPivotHeight;
            if (targetTraversal != null && targetTraversal.IsTraversing)
            {
                float kindWeight = Mathf.InverseLerp(
                    (float)CharacterTraversalKind.StepOver,
                    (float)CharacterTraversalKind.Mantle,
                    (float)targetTraversal.ActiveKind);
                float envelope = Mathf.Sin(targetTraversal.NormalizedTime * Mathf.PI);
                pivotHeight += traversalPivotLift * Mathf.Lerp(0.55f, 1f, kindWeight) * envelope;
            }

            Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
            Vector3 pivot = target.position + Vector3.up * pivotHeight;
            Vector3 desiredPosition = pivot + rotation * activeOffset;
            Vector3 resolvedPosition = ResolveCameraCollision(pivot, desiredPosition);
            bool hasCollision = (resolvedPosition - desiredPosition).sqrMagnitude > 0.001f;
            float positionBlend = hasCollision ? 1f : followSmooth * Time.deltaTime;
            EvaluateWeaponShake(out Vector3 weaponShakeOffset, out Vector3 weaponShakeEuler);
            EvaluateDamageShake(out Vector3 damageShakeOffset, out Vector3 damageShakeEuler, out float damageFovKick);
            EvaluateLocomotionImpulse(out Vector3 locomotionOffset, out Vector3 locomotionEuler);
            Vector3 cameraPosition = resolvedPosition
                + rotation * (weaponShakeOffset + damageShakeOffset + locomotionOffset);
            Quaternion cameraRotation = rotation
                * Quaternion.Euler(weaponShakeEuler + damageShakeEuler + locomotionEuler);
            transform.position = Vector3.Lerp(transform.position, cameraPosition, positionBlend);
            transform.rotation = Quaternion.Slerp(transform.rotation, cameraRotation, rotationSmooth * Time.deltaTime);

            if (rigCamera != null)
            {
                float targetFov = (isAiming ? aimFieldOfView : normalFieldOfView) + damageFovKick;
                rigCamera.fieldOfView = Mathf.Lerp(rigCamera.fieldOfView, targetFov, followSmooth * Time.deltaTime);
            }
        }

        private Vector3 ResolveCameraCollision(Vector3 pivot, Vector3 desiredPosition)
        {
            Vector3 toDesired = desiredPosition - pivot;
            float desiredDistance = toDesired.magnitude;
            if (desiredDistance <= 0.01f)
            {
                return desiredPosition;
            }

            Vector3 direction = toDesired / desiredDistance;
            RaycastHit[] hits = Physics.SphereCastAll(
                pivot,
                cameraCollisionRadius,
                direction,
                desiredDistance + cameraCollisionPadding,
                ~0,
                QueryTriggerInteraction.Ignore);
            Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

            foreach (RaycastHit hit in hits)
            {
                if (target != null && hit.collider.transform.IsChildOf(target))
                {
                    continue;
                }

                float resolvedDistance = Mathf.Clamp(
                    hit.distance - cameraCollisionPadding,
                    minCameraDistance,
                    desiredDistance);
                return pivot + direction * resolvedDistance;
            }

            return desiredPosition;
        }

        public void SetTarget(Transform newTarget)
        {
            target = newTarget;
            targetMotor = target != null ? target.GetComponent<ThirdPersonMotor>() : null;
            targetTraversal = target != null ? target.GetComponent<CharacterTraversalController>() : null;
            wasTraversing = targetTraversal != null && targetTraversal.IsTraversing;
            previousTraversalKind = wasTraversing
                ? targetTraversal.ActiveKind
                : CharacterTraversalKind.None;
            if (target != null)
            {
                yaw = target.eulerAngles.y;
            }
        }

        private void UpdateTraversalFeedback()
        {
            if (targetTraversal == null && target != null)
            {
                targetTraversal = target.GetComponent<CharacterTraversalController>();
            }

            bool traversing = targetTraversal != null && targetTraversal.IsTraversing;
            CharacterTraversalKind kind = traversing
                ? targetTraversal.ActiveKind
                : previousTraversalKind;
            if (traversing && !wasTraversing)
            {
                float intensity = kind == CharacterTraversalKind.Mantle
                    ? 0.34f
                    : kind == CharacterTraversalKind.Vault ? 0.27f : 0.2f;
                AddLocomotionImpulse(intensity, false);
                ObservedTraversalImpulseCount++;
                HasObservedTraversalStartImpulse = true;
            }
            else if (!traversing && wasTraversing)
            {
                float intensity = kind == CharacterTraversalKind.Mantle
                    ? 0.5f
                    : kind == CharacterTraversalKind.Vault ? 0.4f : 0.3f;
                AddLocomotionImpulse(intensity, true, Vector2.up);
                ObservedTraversalImpulseCount++;
                HasObservedTraversalFinishImpulse = true;
            }

            wasTraversing = traversing;
            previousTraversalKind = traversing ? targetTraversal.ActiveKind : kind;
        }

        public void AddWeaponImpulse(float amplitude, float duration)
        {
            shakeAmplitude = Mathf.Clamp(Mathf.Max(shakeAmplitude * 0.55f, amplitude), 0f, 1.2f);
            shakeDuration = Mathf.Clamp(duration, 0.04f, 0.28f);
            shakeStartTime = Time.time;
            shakeEndTime = Time.time + shakeDuration;
            shakeSeed = UnityEngine.Random.Range(0.2f, 42f);
        }

        public void AddDamageImpulse(Vector3 impactWorldDirection, float normalizedSeverity, bool eliminated)
        {
            float severity = eliminated ? 1f : Mathf.Clamp01(normalizedSeverity);
            damageAmplitude = Mathf.Clamp(
                Mathf.Max(damageAmplitude * 0.42f, Mathf.Lerp(0.24f, 1f, severity)),
                0f,
                1.15f);
            damageDuration = Mathf.Lerp(0.14f, eliminated ? 0.34f : 0.25f, severity);
            damageStartTime = Time.time;
            damageEndTime = Time.time + damageDuration;
            damageSeed = UnityEngine.Random.Range(43f, 91f);
            if (impactWorldDirection.sqrMagnitude > 0.0001f)
            {
                damageWorldDirection = impactWorldDirection.normalized;
            }
            else if (target != null)
            {
                damageWorldDirection = -target.forward;
            }

            ObservedDamageImpulseCount++;
            LastDamageImpulseSeverity = severity;
            LastDamageImpulseWasElimination = eliminated;
        }

        public void AddLocomotionImpulse(float normalizedIntensity, bool landing)
        {
            AddLocomotionImpulse(normalizedIntensity, landing, Vector2.zero);
        }

        public void AddLocomotionImpulse(
            float normalizedIntensity,
            bool landing,
            Vector2 localDirection)
        {
            float intensity = Mathf.Clamp01(normalizedIntensity);
            if (intensity <= 0.001f)
            {
                return;
            }

            locomotionAmplitude = Mathf.Clamp(
                Mathf.Max(locomotionAmplitude * 0.34f, intensity),
                0f,
                1f);
            locomotionDuration = landing
                ? Mathf.Lerp(0.15f, 0.24f, intensity)
                : Mathf.Lerp(0.075f, 0.12f, intensity);
            locomotionStartTime = Time.time;
            locomotionEndTime = Time.time + locomotionDuration;
            locomotionSeed = UnityEngine.Random.Range(101f, 173f);
            locomotionIsLanding = landing;
            locomotionLocalDirection = landing
                ? Vector2.ClampMagnitude(localDirection, 1f)
                : Vector2.zero;
            ObservedLocomotionImpulseCount++;
            LastLocomotionImpulseIntensity = intensity;
            LastLocomotionImpulseWasLanding = landing;
            LastLocomotionLocalDirection = locomotionLocalDirection;
            HasObservedStepLocomotionImpulse |= !landing;
            HasObservedLandingLocomotionImpulse |= landing;
            HasObservedDirectionalLandingImpulse |= landing
                && locomotionLocalDirection.sqrMagnitude >= 0.01f;
        }

        private Vector2 ReadLookInput()
        {
            if (GameplayCursorLock.IsGameplayInputBlocked)
            {
                return Vector2.zero;
            }

            float mouseX = Input.GetAxis("Mouse X") * mouseSensitivity;
            float mouseY = Input.GetAxis("Mouse Y") * mouseSensitivity;

            Vector2 stick = GameInput.ReadLookStick();

            return new Vector2(mouseX, mouseY) + stick * (stickSensitivity * Time.deltaTime);
        }

        private void EvaluateWeaponShake(out Vector3 offset, out Vector3 euler)
        {
            offset = Vector3.zero;
            euler = Vector3.zero;
            if (Time.time >= shakeEndTime || shakeAmplitude <= 0.001f)
            {
                return;
            }

            float normalized = Mathf.Clamp01((Time.time - shakeStartTime) / Mathf.Max(0.01f, shakeDuration));
            float envelope = Mathf.Pow(1f - normalized, 2f) * shakeAmplitude;
            float noiseTime = Time.time * 41f;
            float x = Mathf.PerlinNoise(shakeSeed, noiseTime) * 2f - 1f;
            float y = Mathf.PerlinNoise(shakeSeed + 7.7f, noiseTime * 0.92f) * 2f - 1f;
            float roll = Mathf.PerlinNoise(shakeSeed + 13.1f, noiseTime * 0.8f) * 2f - 1f;
            offset = new Vector3(x * weaponShakePosition, y * weaponShakePosition * 0.72f, 0f) * envelope;
            euler = new Vector3(-Mathf.Abs(y) * weaponShakeRotation * 0.42f, x * weaponShakeRotation * 0.28f, roll * weaponShakeRotation) * envelope;
        }

        private void EvaluateDamageShake(out Vector3 offset, out Vector3 euler, out float fieldOfViewKick)
        {
            offset = Vector3.zero;
            euler = Vector3.zero;
            fieldOfViewKick = 0f;
            if (!IsDamageImpulseActive)
            {
                return;
            }

            float normalized = Mathf.Clamp01((Time.time - damageStartTime) / Mathf.Max(0.01f, damageDuration));
            float attack = Mathf.Clamp01(normalized / 0.16f);
            float decay = Mathf.Pow(1f - normalized, 2.15f);
            float envelope = Mathf.Sin(attack * Mathf.PI * 0.5f) * decay * damageAmplitude;

            Vector3 sourceDirection = -damageWorldDirection;
            sourceDirection.y = 0f;
            if (sourceDirection.sqrMagnitude <= 0.0001f)
            {
                sourceDirection = transform.forward;
            }
            sourceDirection.Normalize();

            Vector3 cameraRight = transform.right;
            Vector3 cameraForward = transform.forward;
            cameraRight.y = 0f;
            cameraForward.y = 0f;
            cameraRight.Normalize();
            cameraForward.Normalize();
            float side = Mathf.Clamp(Vector3.Dot(sourceDirection, cameraRight), -1f, 1f);
            float front = Mathf.Clamp(Vector3.Dot(sourceDirection, cameraForward), -1f, 1f);
            float noiseTime = Time.time * 32f;
            float jitter = (Mathf.PerlinNoise(damageSeed, noiseTime) * 2f - 1f) * 0.22f;

            offset = new Vector3(
                -side * damageShakePosition,
                -Mathf.Abs(front) * damageShakePosition * 0.28f,
                front * damageShakePosition * 0.22f) * envelope;
            euler = new Vector3(
                (-front * 0.42f + jitter * 0.25f) * damageShakeRotation,
                side * damageShakeRotation * 0.32f,
                -side * damageShakeRotation) * envelope;
            fieldOfViewKick = damageFieldOfViewKick * envelope;
        }

        private void EvaluateLocomotionImpulse(out Vector3 offset, out Vector3 euler)
        {
            offset = Vector3.zero;
            euler = Vector3.zero;
            if (!IsLocomotionImpulseActive)
            {
                return;
            }

            float normalized = Mathf.Clamp01(
                (Time.time - locomotionStartTime) / Mathf.Max(0.01f, locomotionDuration));
            float attack = Mathf.Clamp01(normalized / (locomotionIsLanding ? 0.18f : 0.28f));
            float decay = Mathf.Pow(1f - normalized, locomotionIsLanding ? 1.75f : 2.35f);
            float envelope = Mathf.Sin(attack * Mathf.PI * 0.5f) * decay * locomotionAmplitude;
            float direction = Mathf.Sin(locomotionSeed) >= 0f ? 1f : -1f;
            float randomLateralWave = Mathf.Sin(normalized * Mathf.PI) * direction;
            float directionalWeight = locomotionIsLanding
                ? Mathf.Clamp01(locomotionLocalDirection.magnitude)
                : 0f;
            float lateralWave = Mathf.Lerp(
                randomLateralWave,
                locomotionLocalDirection.x,
                directionalWeight * 0.78f);
            float forwardBias = locomotionLocalDirection.y * directionalWeight;
            float positionStrength = locomotionIsLanding
                ? locomotionLandingPosition
                : locomotionStepPosition;
            float rotationStrength = locomotionIsLanding
                ? locomotionLandingRotation
                : locomotionStepRotation;

            offset = new Vector3(
                lateralWave * positionStrength * (locomotionIsLanding ? 0.2f : 0.36f),
                -positionStrength * (locomotionIsLanding ? 1f : 0.38f),
                positionStrength * (locomotionIsLanding ? 0.16f + forwardBias * 0.12f : 0.08f)) * envelope;
            euler = new Vector3(
                rotationStrength * (locomotionIsLanding ? 1f + Mathf.Abs(forwardBias) * 0.18f : 0.42f),
                lateralWave * rotationStrength * (locomotionIsLanding ? 0.16f : 0.12f),
                -lateralWave * rotationStrength * 0.34f) * envelope;
        }
    }
}
