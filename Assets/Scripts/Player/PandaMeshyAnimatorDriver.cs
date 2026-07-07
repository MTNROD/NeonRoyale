using UnityEngine;

namespace NeonRoyale.Player
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Animator))]
    public sealed class PandaMeshyAnimatorDriver : MonoBehaviour
    {
        private static readonly int SpeedHash = Animator.StringToHash("Speed");
        private static readonly int AimingHash = Animator.StringToHash("Aiming");

        [SerializeField] private Transform motionRoot;
        [SerializeField] private float sprintReferenceSpeed = 9f;
        [SerializeField] private float speedDampTime = 0.12f;

        private Animator animator;
        private ThirdPersonMotor motor;
        private Vector3 previousPosition;
        private bool hasPreviousPosition;

        private void Awake()
        {
            animator = GetComponent<Animator>();
            ResolveReferences();
        }

        private void OnEnable()
        {
            ResolveReferences();
            previousPosition = motionRoot != null ? motionRoot.position : transform.position;
            hasPreviousPosition = true;
        }

        private void Update()
        {
            ResolveReferences();
            if (animator == null || motionRoot == null)
            {
                return;
            }

            float deltaTime = Mathf.Max(Time.deltaTime, 0.0001f);
            if (!hasPreviousPosition)
            {
                previousPosition = motionRoot.position;
                hasPreviousPosition = true;
            }

            Vector3 delta = motionRoot.position - previousPosition;
            delta.y = 0f;
            float normalizedSpeed = Mathf.Clamp01((delta.magnitude / deltaTime) / Mathf.Max(0.1f, sprintReferenceSpeed));
            animator.SetFloat(SpeedHash, normalizedSpeed, speedDampTime, Time.deltaTime);
            animator.SetBool(AimingHash, motor != null && motor.IsAiming);
            previousPosition = motionRoot.position;
        }

        public void SetMotionRoot(Transform newMotionRoot)
        {
            motionRoot = newMotionRoot;
            previousPosition = motionRoot != null ? motionRoot.position : transform.position;
            hasPreviousPosition = motionRoot != null;
        }

        private void ResolveReferences()
        {
            if (animator == null)
            {
                animator = GetComponent<Animator>();
            }

            if (motionRoot == null)
            {
                motionRoot = transform.root;
            }

            if (motor == null)
            {
                motor = GetComponentInParent<ThirdPersonMotor>();
            }
        }
    }
}
