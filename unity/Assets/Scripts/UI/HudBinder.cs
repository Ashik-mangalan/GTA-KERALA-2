using UnityEngine;

namespace Prototype
{
    /// <summary>
    /// Orchestrator that feeds <see cref="HudView"/> from <see cref="PlayerStats"/>, the vehicle being driven
    /// and <see cref="GameManager"/>. Event-driven; nothing runs per frame.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class HudBinder : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private HudView view;
        [SerializeField] private PlayerStats stats;
        [SerializeField] private VehicleInteraction vehicleInteraction;
        [SerializeField] private GameManager gameManager;

        private IDriveable vehicle;
        private bool valid;

        private void Awake()
        {
            valid = view && stats && vehicleInteraction && gameManager;
            if (!valid)
            {
                Debug.LogError("HudBinder needs view, stats, vehicleInteraction and gameManager assigned. Disabling.", this);
                enabled = false;
            }
        }

        private void OnEnable()
        {
            if (!valid) return;
            stats.OnHealthChanged += view.SetHealth;
            stats.OnStaminaChanged += view.SetStamina;
            vehicleInteraction.OnVehicleEntered += OnVehicleEntered;
            vehicleInteraction.OnVehicleExited += OnVehicleExited;
            gameManager.OnGameStateChanged += OnGameStateChanged;
            view.OnResumeRequested += OnResumeRequested;
            view.SetHealth(stats.Health, stats.MaxHealth);
            view.SetStamina(stats.Stamina, stats.MaxStamina);
            view.SetPauseVisible(gameManager.IsPaused);
        }

        private void OnDisable()
        {
            if (!valid) return;
            stats.OnHealthChanged -= view.SetHealth;
            stats.OnStaminaChanged -= view.SetStamina;
            vehicleInteraction.OnVehicleEntered -= OnVehicleEntered;
            vehicleInteraction.OnVehicleExited -= OnVehicleExited;
            gameManager.OnGameStateChanged -= OnGameStateChanged;
            view.OnResumeRequested -= OnResumeRequested;
            if (vehicle != null) vehicle.OnSpeedChanged -= view.SetSpeed;
            vehicle = null;
        }

        private void OnVehicleEntered(IDriveable entered)
        {
            if (vehicle != null) vehicle.OnSpeedChanged -= view.SetSpeed;
            vehicle = entered;
            if (vehicle != null) vehicle.OnSpeedChanged += view.SetSpeed;
            view.SetSpeed(0f);
            view.ShowSpeedometer(true);
        }

        private void OnVehicleExited(IDriveable exited)
        {
            if (vehicle != null) vehicle.OnSpeedChanged -= view.SetSpeed;
            vehicle = null;
            view.ShowSpeedometer(false);
        }

        private void OnGameStateChanged(GameState state) => view.SetPauseVisible(state == GameState.Paused);

        private void OnResumeRequested() => gameManager.SetPaused(false);
    }
}
