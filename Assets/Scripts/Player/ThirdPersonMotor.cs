using NeonRoyale.Combat;
using NeonRoyale.Core;
using UnityEngine;

namespace NeonRoyale.Player
{
    [RequireComponent(typeof(CharacterController))]
    public sealed class ThirdPersonMotor : MonoBehaviour
    {
        [SerializeField] private Transform cameraTransform;
        [SerializeField] private float moveSpeed = 6f;
        [SerializeField] private float sprintSpeed = 9f;
        [SerializeField] private float crouchSpeedMultiplier = 0.55f;
        [SerializeField] private float aimSpeedMultiplier = 0.72f;
        [SerializeField] private float jumpHeight = 1.4f;
        [SerializeField] private float gravity = -24f;
        [SerializeField] private float turnSmoothTime = 0.08f;
        [SerializeField] private float aimTurnSpeed = 18f;
        [SerializeField] private float crouchHeightMultiplier = 0.62f;
        [SerializeField] private float crouchBlendSpeed = 12f;

        private CharacterController controller;
        private Transform bodyVisual;
        private Transform headVisual;
        private Transform muzzle;
        private Transform weaponVisual;
        private CombatantStatusEffects statusEffects;
        private CharacterGameplayProfile gameplayProfile;
        private LocalPlayerMarker localPlayer;
        private Vector3 standingCenter;
        private float standingHeight;
        private Vector3 bodyStandingPosition;
        private Vector3 bodyStandingScale;
        private Vector3 headStandingPosition;
        private Vector3 muzzleStandingPosition;
        private Vector3 weaponStandingPosition;
        private float verticalVelocity;
        private float turnSmoothVelocity;
        private bool isCrouched;
        private bool sprintToggleActive;
        private float crouchBlend;

        public bool IsCrouched => isCrouched;
        public bool IsAiming { get; private set; }

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            statusEffects = GetComponent<CombatantStatusEffects>();
            gameplayProfile = GetComponent<CharacterGameplayProfile>();
            localPlayer = GetComponent<LocalPlayerMarker>();
            standingHeight = controller.height;
            standingCenter = controller.center;

            if (cameraTransform == null && Camera.main != null)
            {
                cameraTransform = Camera.main.transform;
            }

            RefreshStandingShape();
        }

        public void RefreshStandingShape()
        {
            if (controller == null)
            {
                controller = GetComponent<CharacterController>();
            }

            if (controller == null)
            {
                return;
            }

            standingHeight = controller.height;
            standingCenter = controller.center;
            bodyVisual = transform.Find("Cartoon Body");
            headVisual = transform.Find("Big Head");
            muzzle = transform.Find("Muzzle");
            weaponVisual = transform.Find("Equipped Energy Blaster");

            if (bodyVisual != null)
            {
                bodyStandingPosition = bodyVisual.localPosition;
                bodyStandingScale = bodyVisual.localScale;
            }

            if (headVisual != null)
            {
                headStandingPosition = headVisual.localPosition;
            }

            if (muzzle != null)
            {
                muzzleStandingPosition = muzzle.localPosition;
            }

            if (weaponVisual != null)
            {
                weaponStandingPosition = weaponVisual.localPosition;
            }
        }

        private void Update()
        {
            if (localPlayer == null)
            {
                localPlayer = GetComponent<LocalPlayerMarker>();
            }

            if (localPlayer != null && GameplayCursorLock.IsGameplayInputBlocked)
            {
                IsAiming = false;
                sprintToggleActive = false;
                ApplyBlockedInputMotion();
                return;
            }

            UpdateAimAndCrouchState();

            Vector2 input = GameInput.ReadMove();
            Vector3 inputDirection = new Vector3(input.x, 0f, input.y).normalized;
            bool isGrounded = controller.isGrounded;

            if (isGrounded && verticalVelocity < 0f)
            {
                verticalVelocity = -2f;
            }

            if (isGrounded && !isCrouched && GameInput.JumpDown)
            {
                verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);
            }

            verticalVelocity += gravity * Time.deltaTime;

            Vector3 move = ResolveMoveDirection(inputDirection);
            float speed = ResolveMoveSpeed(input);
            Vector3 velocity = move.normalized * speed;
            velocity.y = verticalVelocity;
            controller.Move(velocity * Time.deltaTime);

            ApplyCrouchShape();
        }

        private void ApplyBlockedInputMotion()
        {
            bool isGrounded = controller.isGrounded;
            if (isGrounded && verticalVelocity < 0f)
            {
                verticalVelocity = -2f;
            }

            verticalVelocity += gravity * Time.deltaTime;
            controller.Move(Vector3.up * verticalVelocity * Time.deltaTime);
            ApplyCrouchShape();
        }

        public void ApplyStats(float newMoveSpeed, float newSprintSpeed)
        {
            moveSpeed = newMoveSpeed;
            sprintSpeed = newSprintSpeed;
        }

        private void UpdateAimAndCrouchState()
        {
            IsAiming = GameInput.AimHeld;

            if (GameInput.CrouchDown)
            {
                if (isCrouched)
                {
                    if (CanStand())
                    {
                        isCrouched = false;
                    }
                }
                else
                {
                    isCrouched = true;
                }
            }
        }

        private Vector3 ResolveMoveDirection(Vector3 inputDirection)
        {
            if (inputDirection.sqrMagnitude <= 0.01f)
            {
                if (IsAiming)
                {
                    RotateTowardCamera();
                }

                return Vector3.zero;
            }

            float targetAngle = Mathf.Atan2(inputDirection.x, inputDirection.z) * Mathf.Rad2Deg;
            if (cameraTransform != null)
            {
                targetAngle += cameraTransform.eulerAngles.y;
            }

            if (IsAiming)
            {
                RotateTowardCamera();
            }
            else
            {
                float angle = Mathf.SmoothDampAngle(transform.eulerAngles.y, targetAngle, ref turnSmoothVelocity, turnSmoothTime);
                transform.rotation = Quaternion.Euler(0f, angle, 0f);
            }

            return Quaternion.Euler(0f, targetAngle, 0f) * Vector3.forward;
        }

        private float ResolveMoveSpeed(Vector2 moveInput)
        {
            bool canSprint = !isCrouched && !IsAiming && ResolveSprintIntent(moveInput);
            float speed = canSprint ? sprintSpeed : moveSpeed;

            if (isCrouched)
            {
                speed *= crouchSpeedMultiplier;
            }

            if (IsAiming)
            {
                speed *= aimSpeedMultiplier;
            }

            if (statusEffects == null)
            {
                statusEffects = GetComponent<CombatantStatusEffects>();
            }

            if (statusEffects != null)
            {
                speed *= statusEffects.SpeedMultiplier;
            }

            if (gameplayProfile == null)
            {
                gameplayProfile = GetComponent<CharacterGameplayProfile>();
            }

            if (gameplayProfile != null)
            {
                speed *= gameplayProfile.ResolveMoveSpeedMultiplier(IsAiming, isCrouched);
            }

            return speed;
        }

        private bool ResolveSprintIntent(Vector2 moveInput)
        {
            bool sprintPressed = GameInput.SprintDown;
            bool sprintHeld = GameInput.SprintHeld;
            bool hasMoveInput = moveInput.sqrMagnitude > 0.01f;
            if (!hasMoveInput || isCrouched || IsAiming)
            {
                sprintToggleActive = false;
                return false;
            }

            if (sprintPressed)
            {
                sprintToggleActive = !sprintToggleActive;
            }

            return sprintHeld || sprintToggleActive;
        }

        private void RotateTowardCamera()
        {
            if (cameraTransform == null)
            {
                return;
            }

            Vector3 forward = cameraTransform.forward;
            forward.y = 0f;
            if (forward.sqrMagnitude <= 0.01f)
            {
                return;
            }

            Quaternion targetRotation = Quaternion.LookRotation(forward.normalized);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, aimTurnSpeed * Time.deltaTime);
        }

        private void ApplyCrouchShape()
        {
            float targetBlend = isCrouched ? 1f : 0f;
            crouchBlend = Mathf.MoveTowards(crouchBlend, targetBlend, crouchBlendSpeed * Time.deltaTime);

            float crouchHeight = standingHeight * crouchHeightMultiplier;
            controller.height = Mathf.Lerp(standingHeight, crouchHeight, crouchBlend);
            controller.center = Vector3.Lerp(standingCenter, new Vector3(standingCenter.x, crouchHeight * 0.5f, standingCenter.z), crouchBlend);

            if (bodyVisual != null)
            {
                Vector3 crouchedScale = new Vector3(bodyStandingScale.x * 1.08f, bodyStandingScale.y * 0.72f, bodyStandingScale.z * 1.08f);
                bodyVisual.localScale = Vector3.Lerp(bodyStandingScale, crouchedScale, crouchBlend);
                bodyVisual.localPosition = Vector3.Lerp(bodyStandingPosition, new Vector3(bodyStandingPosition.x, bodyStandingPosition.y * 0.72f, bodyStandingPosition.z), crouchBlend);
            }

            if (headVisual != null)
            {
                headVisual.localPosition = Vector3.Lerp(headStandingPosition, new Vector3(headStandingPosition.x, headStandingPosition.y * 0.76f, headStandingPosition.z), crouchBlend);
            }

            if (muzzle != null)
            {
                muzzle.localPosition = Vector3.Lerp(muzzleStandingPosition, new Vector3(muzzleStandingPosition.x, muzzleStandingPosition.y * 0.74f, muzzleStandingPosition.z), crouchBlend);
            }

            if (weaponVisual != null)
            {
                WeaponVisualController visualController = GetComponent<WeaponVisualController>();
                if (visualController == null)
                {
                    weaponVisual.localPosition = Vector3.Lerp(weaponStandingPosition, new Vector3(weaponStandingPosition.x, weaponStandingPosition.y * 0.76f, weaponStandingPosition.z), crouchBlend);
                }
            }
        }

        private bool CanStand()
        {
            Vector3 origin = transform.position + Vector3.up * (standingHeight * crouchHeightMultiplier);
            float distance = standingHeight * (1f - crouchHeightMultiplier) + 0.15f;
            RaycastHit[] hits = Physics.SphereCastAll(origin, controller.radius * 0.88f, Vector3.up, distance, ~0, QueryTriggerInteraction.Ignore);
            foreach (RaycastHit hit in hits)
            {
                if (hit.collider.transform.IsChildOf(transform))
                {
                    continue;
                }

                return false;
            }

            return true;
        }
    }
}
