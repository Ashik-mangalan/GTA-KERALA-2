using UnityEngine;
using UnityEngine.UI;

namespace Prototype
{
    /// <summary>
    /// Orchestrator that connects on-screen controls to the player and the vehicle being driven.
    /// On foot: joystick = move, Jump, Sprint. In a vehicle: joystick X = steer, Gas, Brake/Reverse, Handbrake.
    /// The Interact button enters/exits vehicles and only shows when a vehicle is near or being driven.
    /// Event-driven: nothing runs per frame.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class MobileControls : MonoBehaviour
    {
        [Header("Gameplay")]
        [SerializeField] private ThirdPersonController playerController;
        [SerializeField] private VehicleInteraction vehicleInteraction;
        [Tooltip("Optional; needed only for the pause button.")]
        [SerializeField] private GameManager gameManager;

        [Header("Controls")]
        [SerializeField] private VirtualJoystick joystick;
        [SerializeField] private TouchButton jumpButton;
        [SerializeField] private TouchButton sprintButton;
        [SerializeField] private TouchButton interactButton;
        [SerializeField] private TouchButton pauseButton;
        [SerializeField] private TouchButton gasButton;
        [SerializeField] private TouchButton brakeButton;
        [SerializeField] private TouchButton handbrakeButton;

        [Header("Groups")]
        [SerializeField] private GameObject onFootGroup;
        [SerializeField] private GameObject drivingGroup;
        [Tooltip("Optional label on the interact button (ENTER / EXIT).")]
        [SerializeField] private Text interactLabel;

        private IDriveable vehicle;
        private bool nearVehicle;
        private bool gasHeld;
        private bool brakeHeld;
        private bool handbrakeHeld;
        private bool valid;

        private void Awake()
        {
            valid = playerController && vehicleInteraction && joystick;
            if (!valid)
            {
                Debug.LogError("MobileControls needs playerController, vehicleInteraction and joystick assigned. Disabling.", this);
                enabled = false;
            }
        }

        private void OnEnable()
        {
            if (!valid) return;
            joystick.OnValueChanged += OnJoystickChanged;
            vehicleInteraction.OnNearVehicleChanged += OnNearVehicleChanged;
            vehicleInteraction.OnVehicleEntered += OnVehicleEntered;
            vehicleInteraction.OnVehicleExited += OnVehicleExited;
            if (jumpButton) jumpButton.OnPressed += OnJumpPressed;
            if (sprintButton) sprintButton.OnPressed += OnSprintPressed;
            if (interactButton) interactButton.OnPressed += OnInteractPressed;
            if (pauseButton) pauseButton.OnPressed += OnPausePressed;
            if (gasButton) { gasButton.OnPressed += OnGasPressed; gasButton.OnReleased += OnGasReleased; }
            if (brakeButton) { brakeButton.OnPressed += OnBrakePressed; brakeButton.OnReleased += OnBrakeReleased; }
            if (handbrakeButton) { handbrakeButton.OnPressed += OnHandbrakePressed; handbrakeButton.OnReleased += OnHandbrakeReleased; }
            vehicle = vehicleInteraction.CurrentVehicle;
            nearVehicle = vehicleInteraction.NearVehicle != null;
            RefreshGroups();
        }

        private void OnDisable()
        {
            if (!valid) return;
            joystick.OnValueChanged -= OnJoystickChanged;
            vehicleInteraction.OnNearVehicleChanged -= OnNearVehicleChanged;
            vehicleInteraction.OnVehicleEntered -= OnVehicleEntered;
            vehicleInteraction.OnVehicleExited -= OnVehicleExited;
            if (jumpButton) jumpButton.OnPressed -= OnJumpPressed;
            if (sprintButton) sprintButton.OnPressed -= OnSprintPressed;
            if (interactButton) interactButton.OnPressed -= OnInteractPressed;
            if (pauseButton) pauseButton.OnPressed -= OnPausePressed;
            if (gasButton) { gasButton.OnPressed -= OnGasPressed; gasButton.OnReleased -= OnGasReleased; }
            if (brakeButton) { brakeButton.OnPressed -= OnBrakePressed; brakeButton.OnReleased -= OnBrakeReleased; }
            if (handbrakeButton) { handbrakeButton.OnPressed -= OnHandbrakePressed; handbrakeButton.OnReleased -= OnHandbrakeReleased; }
        }

        // ---------- Joystick ----------

        private void OnJoystickChanged(Vector2 value)
        {
            if (vehicle != null) ApplyDriveInput();
            else playerController.SetMoveInput(value);
        }

        // ---------- On-foot buttons ----------

        private void OnJumpPressed() => playerController.RequestJump();
        private void OnSprintPressed() => playerController.ToggleSprint();
        private void OnInteractPressed() => vehicleInteraction.RequestInteract();

        private void OnPausePressed()
        {
            if (gameManager) gameManager.TogglePause();
        }

        // ---------- Driving buttons ----------

        private void OnGasPressed() { gasHeld = true; ApplyDriveInput(); }
        private void OnGasReleased() { gasHeld = false; ApplyDriveInput(); }
        private void OnBrakePressed() { brakeHeld = true; ApplyDriveInput(); }
        private void OnBrakeReleased() { brakeHeld = false; ApplyDriveInput(); }
        private void OnHandbrakePressed() { handbrakeHeld = true; ApplyDriveInput(); }
        private void OnHandbrakeReleased() { handbrakeHeld = false; ApplyDriveInput(); }

        private void ApplyDriveInput()
        {
            if (vehicle == null) return;
            float throttle = (gasHeld ? 1f : 0f) - (brakeHeld ? 1f : 0f);   // brake button doubles as reverse
            vehicle.SetThrottle(throttle);
            vehicle.SetSteer(joystick.Value.x);
            vehicle.SetHandbrake(handbrakeHeld);
        }

        // ---------- Vehicle state ----------

        private void OnNearVehicleChanged(bool near)
        {
            nearVehicle = near;
            RefreshGroups();
        }

        private void OnVehicleEntered(IDriveable entered)
        {
            vehicle = entered;
            playerController.SetMoveInput(Vector2.zero);
            RefreshGroups();
            ApplyDriveInput();
        }

        private void OnVehicleExited(IDriveable exited)
        {
            if (exited != null)
            {
                exited.SetThrottle(0f);
                exited.SetBrake(0f);
                exited.SetSteer(0f);
                exited.SetHandbrake(false);
            }
            vehicle = null;
            RefreshGroups();
            playerController.SetMoveInput(joystick.Value);
        }

        private void RefreshGroups()
        {
            bool driving = vehicle != null;
            if (onFootGroup) onFootGroup.SetActive(!driving);
            if (drivingGroup) drivingGroup.SetActive(driving);
            if (interactButton) interactButton.gameObject.SetActive(driving || nearVehicle);
            if (interactLabel) interactLabel.text = driving ? "EXIT" : "ENTER";
        }
    }
}
