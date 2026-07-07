using System;
using NeonRoyale.Core;
using UnityEngine;

namespace NeonRoyale.Player
{
    public sealed class ThirdPersonCameraRig : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField] private Vector3 offset = new Vector3(0f, 2.05f, -5.45f);
        [SerializeField] private Vector3 aimOffset = new Vector3(1.15f, 1.12f, -3.15f);
        [SerializeField] private float followSmooth = 12f;
        [SerializeField] private float rotationSmooth = 18f;
        [SerializeField] private float mouseSensitivity = 3f;
        [SerializeField] private float stickSensitivity = 92f;
        [SerializeField] private float normalFieldOfView = 60f;
        [SerializeField] private float aimFieldOfView = 48f;
        [SerializeField] private float normalPivotHeight = 1.32f;
        [SerializeField] private float crouchPivotHeight = 0.92f;
        [SerializeField] private float minPitch = -68f;
        [SerializeField] private float maxPitch = 72f;
        [SerializeField] private float cameraCollisionRadius = 0.28f;
        [SerializeField] private float cameraCollisionPadding = 0.18f;
        [SerializeField] private float minCameraDistance = 1.15f;
        [SerializeField] private float weaponShakePosition = 0.075f;
        [SerializeField] private float weaponShakeRotation = 1.35f;

        private Camera rigCamera;
        private ThirdPersonMotor targetMotor;
        private float yaw;
        private float pitch = 18f;
        private float shakeStartTime;
        private float shakeEndTime;
        private float shakeDuration = 0.1f;
        private float shakeAmplitude;
        private float shakeSeed;

        private void Awake()
        {
            rigCamera = GetComponent<Camera>();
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
            Vector3 activeOffset = Vector3.Lerp(offset, aimOffset, isAiming ? 1f : 0f);
            float pivotHeight = isCrouched ? crouchPivotHeight : normalPivotHeight;

            Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
            Vector3 pivot = target.position + Vector3.up * pivotHeight;
            Vector3 desiredPosition = pivot + rotation * activeOffset;
            Vector3 resolvedPosition = ResolveCameraCollision(pivot, desiredPosition);
            bool hasCollision = (resolvedPosition - desiredPosition).sqrMagnitude > 0.001f;
            float positionBlend = hasCollision ? 1f : followSmooth * Time.deltaTime;
            EvaluateWeaponShake(out Vector3 shakeOffset, out Vector3 shakeEuler);
            Vector3 cameraPosition = resolvedPosition + rotation * shakeOffset;
            Quaternion cameraRotation = rotation * Quaternion.Euler(shakeEuler);
            transform.position = Vector3.Lerp(transform.position, cameraPosition, positionBlend);
            transform.rotation = Quaternion.Slerp(transform.rotation, cameraRotation, rotationSmooth * Time.deltaTime);

            if (rigCamera != null)
            {
                float targetFov = isAiming ? aimFieldOfView : normalFieldOfView;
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
            if (target != null)
            {
                yaw = target.eulerAngles.y;
            }
        }

        public void AddWeaponImpulse(float amplitude, float duration)
        {
            shakeAmplitude = Mathf.Clamp(Mathf.Max(shakeAmplitude * 0.55f, amplitude), 0f, 1.2f);
            shakeDuration = Mathf.Clamp(duration, 0.04f, 0.28f);
            shakeStartTime = Time.time;
            shakeEndTime = Time.time + shakeDuration;
            shakeSeed = UnityEngine.Random.Range(0.2f, 42f);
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
    }
}
