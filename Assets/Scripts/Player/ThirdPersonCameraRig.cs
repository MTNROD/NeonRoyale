using System;
using UnityEngine;

namespace NeonRoyale.Player
{
    public sealed class ThirdPersonCameraRig : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField] private Vector3 offset = new Vector3(0f, 2.4f, -6.2f);
        [SerializeField] private Vector3 aimOffset = new Vector3(1.35f, 1.35f, -3.65f);
        [SerializeField] private float followSmooth = 12f;
        [SerializeField] private float rotationSmooth = 18f;
        [SerializeField] private float mouseSensitivity = 3f;
        [SerializeField] private float stickSensitivity = 92f;
        [SerializeField] private float normalFieldOfView = 60f;
        [SerializeField] private float aimFieldOfView = 48f;
        [SerializeField] private float normalPivotHeight = 1.5f;
        [SerializeField] private float crouchPivotHeight = 1.05f;
        [SerializeField] private float minPitch = -68f;
        [SerializeField] private float maxPitch = 72f;
        [SerializeField] private float cameraCollisionRadius = 0.28f;
        [SerializeField] private float cameraCollisionPadding = 0.18f;
        [SerializeField] private float minCameraDistance = 1.15f;

        private Camera rigCamera;
        private ThirdPersonMotor targetMotor;
        private float yaw;
        private float pitch = 18f;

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
            transform.position = Vector3.Lerp(transform.position, resolvedPosition, positionBlend);
            transform.rotation = Quaternion.Slerp(transform.rotation, rotation, rotationSmooth * Time.deltaTime);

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

        private Vector2 ReadLookInput()
        {
            if (GameplayCursorLock.IsGameplayInputBlocked)
            {
                return Vector2.zero;
            }

            float mouseX = Input.GetAxis("Mouse X") * mouseSensitivity;
            float mouseY = Input.GetAxis("Mouse Y") * mouseSensitivity;

            float stickX = ReadOptionalAxis("AimHorizontal");
            float stickY = ReadOptionalAxis("AimVertical");
            Vector2 stick = new Vector2(stickX, stickY);
            if (stick.sqrMagnitude > 1f)
            {
                stick.Normalize();
            }

            return new Vector2(mouseX, mouseY) + stick * (stickSensitivity * Time.deltaTime);
        }

        private static float ReadOptionalAxis(string axisName)
        {
            try
            {
                return Input.GetAxis(axisName);
            }
            catch (ArgumentException)
            {
                return 0f;
            }
        }
    }
}
