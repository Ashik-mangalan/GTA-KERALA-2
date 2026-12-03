using UnityEngine;

namespace Prototype
{
    /// <summary>
    /// Feeds a <see cref="ThirdPersonController"/>'s motion into an Animator (Speed, Grounded, Jump).
    /// Pure listener: the controller knows nothing about animation.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CharacterAnimatorDriver : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Animator animator;
        [SerializeField] private ThirdPersonController controller;

        [Header("Tuning")]
        [Tooltip("Seconds used to smooth the Speed parameter.")]
        [SerializeField, Min(0f)] private float speedDamping = 0.08f;

        private static readonly int SpeedHash = Animator.StringToHash("Speed");
        private static readonly int GroundedHash = Animator.StringToHash("Grounded");
        private static readonly int JumpHash = Animator.StringToHash("Jump");
        private bool valid;

        private void Awake()
        {
            if (!animator) animator = GetComponentInChildren<Animator>();
            if (!controller) controller = GetComponentInParent<ThirdPersonController>();
            valid = animator && controller;
            if (!valid)
            {
                Debug.LogError("CharacterAnimatorDriver needs an Animator and a ThirdPersonController. Disabling.", this);
                enabled = false;
            }
        }

        private void OnEnable()
        {
            if (valid) controller.OnJumped += HandleJumped;
        }

        private void OnDisable()
        {
            if (valid) controller.OnJumped -= HandleJumped;
        }

        private void HandleJumped() => animator.SetTrigger(JumpHash);

        private void Update()
        {
            animator.SetFloat(SpeedHash, controller.HorizontalSpeed, speedDamping, Time.deltaTime);
            animator.SetBool(GroundedHash, controller.IsGrounded);
        }
    }
}
