using System;
using UnityEngine;

namespace Prototype
{
    /// <summary>
    /// Camera-relative third-person character movement on a <see cref="CharacterController"/>.
    /// Mobile joysticks/buttons drive it through the public methods; WASD + Shift + Space work in the Editor/desktop.
    /// Pivot is expected at the character's feet.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CharacterController))]
    public sealed class ThirdPersonController : MonoBehaviour
    {
        [Header("References")]
        [Tooltip("Camera used to make movement camera-relative. Falls back to Camera.main in Awake.")]
        [SerializeField] private Transform cameraTransform;

        [Header("Movement")]
        [SerializeField, Min(0.1f)] private float walkSpeed = 4f;
        [SerializeField, Min(0.1f)] private float sprintSpeed = 7.5f;
        [Tooltip("Metres/second² used to smooth speed changes.")]
        [SerializeField, Min(0.1f)] private float acceleration = 28f;
        [Tooltip("Higher = snappier turning.")]
        [SerializeField, Min(0.1f)] private float turnSpeed = 14f;

        [Header("Jump & Gravity")]
        [SerializeField, Min(0.1f)] private float jumpHeight = 1.2f;
        [SerializeField] private float gravity = -22f;
        [SerializeField, Min(0f)] private float coyoteTime = 0.12f;
        [SerializeField, Min(0f)] private float jumpBufferTime = 0.12f;
        [SerializeField, Min(1f)] private float terminalVelocity = 40f;

        [Header("Editor / Desktop Input")]
        [SerializeField] private bool enableKeyboard = true;
        [SerializeField] private KeyCode sprintKey = KeyCode.LeftShift;
        [SerializeField] private KeyCode jumpKey = KeyCode.Space;

        /// <summary>Raised when a jump starts.</summary>
        public event Action OnJumped;
        /// <summary>Raised when the character touches the ground after being airborne.</summary>
        public event Action OnLanded;
        /// <summary>Raised when sprinting starts/stops (true = sprinting).</summary>
        public event Action<bool> OnSprintChanged;

        private CharacterController controller;
        private Vector2 touchMove;
        private Vector2 keyboardMove;
        private bool sprintToggled;
        private bool sprintHeld;
        private bool keyboardSprint;
        private bool sprintingState;
        private bool sprintAllowed = true;
        private Vector3 horizontalVelocity;
        private float verticalVelocity;
        private float lastGroundedTime = -10f;
        private float lastJumpPressedTime = -10f;
        private bool wasGrounded = true;

        /// <summary>True when standing on the ground.</summary>
        public bool IsGrounded => controller && controller.isGrounded;
        /// <summary>True while sprinting.</summary>
        public bool IsSprinting => sprintingState;
        /// <summary>Current horizontal speed in m/s.</summary>
        public float HorizontalSpeed => horizontalVelocity.magnitude;
        /// <summary>Current velocity (horizontal + vertical).</summary>
        public Vector3 Velocity => new Vector3(horizontalVelocity.x, verticalVelocity, horizontalVelocity.z);

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            if (!cameraTransform && Camera.main) cameraTransform = Camera.main.transform;
            if (!cameraTransform)
                Debug.LogWarning("ThirdPersonController: no camera assigned; movement is world-relative.", this);
        }

        private void OnEnable() => ResetMotion();

        // ---------- Public API for mobile UI ----------

        /// <summary>Move stick input (x = right, y = forward), magnitude clamped to 1.</summary>
        public void SetMoveInput(Vector2 value) => touchMove = Vector2.ClampMagnitude(value, 1f);

        /// <summary>Convenience overload for UI sliders/buttons.</summary>
        public void SetMoveInput(float x, float y) => SetMoveInput(new Vector2(x, y));

        /// <summary>Sprint button held (hold-to-sprint).</summary>
        public void SetSprintHeld(bool held) => sprintHeld = held;

        /// <summary>Sprint toggle button. Sprint cancels automatically when the character stops.</summary>
        public void ToggleSprint() => sprintToggled = !sprintToggled;

        /// <summary>Lets an external system (e.g. stamina) forbid sprinting. Cancels any sprint toggle when disallowed.</summary>
        public void SetSprintAllowed(bool allowed)
        {
            sprintAllowed = allowed;
            if (!allowed) sprintToggled = false;
        }

        /// <summary>Jump button pressed. Buffered so slightly early presses still work.</summary>
        public void RequestJump() => lastJumpPressedTime = Time.time;

        /// <summary>Clears velocities (used after teleports and vehicle exit).</summary>
        public void ResetMotion()
        {
            horizontalVelocity = Vector3.zero;
            verticalVelocity = -2f;
            wasGrounded = true;
            touchMove = Vector2.zero;
            sprintToggled = false;
        }

        /// <summary>Safely moves the CharacterController to a new pose.</summary>
        public void Teleport(Vector3 position, Quaternion rotation)
        {
            if (!controller) controller = GetComponent<CharacterController>();
            bool wasEnabled = controller.enabled;
            controller.enabled = false;
            transform.SetPositionAndRotation(position, rotation);
            controller.enabled = wasEnabled;
            ResetMotion();
        }

        // ---------- Update ----------

        private void Update()
        {
            if (!controller.enabled) return;
            float dt = Time.deltaTime;
            ReadKeyboard();

            Vector2 input = keyboardMove.sqrMagnitude > 0.0001f ? keyboardMove : touchMove;
            input = Vector2.ClampMagnitude(input, 1f);
            bool hasInput = input.sqrMagnitude > 0.0004f;
            if (!hasInput) sprintToggled = false;

            bool sprinting = sprintAllowed && hasInput && (sprintToggled || sprintHeld || keyboardSprint);
            if (sprinting != sprintingState)
            {
                sprintingState = sprinting;
                OnSprintChanged?.Invoke(sprinting);
            }

            Vector3 targetVelocity = CameraRelative(input) * (sprinting ? sprintSpeed : walkSpeed);
            horizontalVelocity = Vector3.MoveTowards(horizontalVelocity, targetVelocity, acceleration * dt);

            bool grounded = controller.isGrounded;
            if (grounded)
            {
                lastGroundedTime = Time.time;
                if (!wasGrounded) OnLanded?.Invoke();
                if (verticalVelocity < 0f) verticalVelocity = -2f;
            }
            wasGrounded = grounded;

            if (Time.time - lastJumpPressedTime <= jumpBufferTime && Time.time - lastGroundedTime <= coyoteTime)
            {
                verticalVelocity = Mathf.Sqrt(2f * jumpHeight * -gravity);
                lastJumpPressedTime = -10f;
                lastGroundedTime = -10f;
                OnJumped?.Invoke();
            }

            verticalVelocity = Mathf.Max(verticalVelocity + gravity * dt, -terminalVelocity);
            Vector3 motion = horizontalVelocity;
            motion.y = verticalVelocity;
            controller.Move(motion * dt);

            if (horizontalVelocity.sqrMagnitude > 0.04f)
            {
                Quaternion look = Quaternion.LookRotation(horizontalVelocity);
                transform.rotation = Quaternion.Slerp(transform.rotation, look, 1f - Mathf.Exp(-turnSpeed * dt));
            }
        }

        private Vector3 CameraRelative(Vector2 input)
        {
            Vector3 forward = cameraTransform ? cameraTransform.forward : transform.forward;
            forward.y = 0f;
            if (forward.sqrMagnitude < 0.0001f) forward = transform.forward;
            forward.Normalize();
            Vector3 right = new Vector3(forward.z, 0f, -forward.x);
            return forward * input.y + right * input.x;
        }

        private void ReadKeyboard()
        {
#if UNITY_EDITOR || UNITY_STANDALONE
            if (!enableKeyboard) return;
            keyboardMove.x = Input.GetAxisRaw("Horizontal");
            keyboardMove.y = Input.GetAxisRaw("Vertical");
            keyboardSprint = Input.GetKey(sprintKey);
            if (Input.GetKeyDown(jumpKey)) RequestJump();
#endif
        }

        private void OnValidate()
        {
            if (sprintSpeed < walkSpeed) sprintSpeed = walkSpeed;
        }
    }
}
