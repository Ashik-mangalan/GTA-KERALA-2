using UnityEngine;

namespace Prototype
{
    /// <summary>
    /// Orchestrator on the player: forwards sprint state to <see cref="PlayerStats"/> and stamina
    /// exhaustion back to <see cref="ThirdPersonController"/>, so those two never reference each other.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PlayerStatsLink : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private ThirdPersonController controller;
        [SerializeField] private PlayerStats stats;

        private bool valid;

        private void Awake()
        {
            if (!controller) controller = GetComponent<ThirdPersonController>();
            if (!stats) stats = GetComponent<PlayerStats>();
            valid = controller && stats;
            if (!valid)
            {
                Debug.LogError("PlayerStatsLink needs a ThirdPersonController and a PlayerStats on the player. Disabling.", this);
                enabled = false;
            }
        }

        private void OnEnable()
        {
            if (!valid) return;
            controller.OnSprintChanged += stats.SetSprinting;
            stats.OnSprintAllowedChanged += controller.SetSprintAllowed;
        }

        private void OnDisable()
        {
            if (!valid) return;
            controller.OnSprintChanged -= stats.SetSprinting;
            stats.OnSprintAllowedChanged -= controller.SetSprintAllowed;
        }
    }
}
