using System;
using UnityEngine;
using UnityEngine.UI;

namespace Prototype
{
    /// <summary>
    /// Pure view for the HUD: bars, speedometer and pause panel. It holds no gameplay references;
    /// <see cref="HudBinder"/> feeds it values.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class HudView : MonoBehaviour
    {
        [Header("Bars")]
        [SerializeField] private Image healthFill;
        [SerializeField] private Image staminaFill;

        [Header("Speedometer")]
        [SerializeField] private GameObject speedRoot;
        [SerializeField] private Text speedText;

        [Header("Pause")]
        [SerializeField] private GameObject pausePanel;
        [SerializeField] private Button resumeButton;

        /// <summary>Raised when the player presses Resume.</summary>
        public event Action OnResumeRequested;

        private string[] speedStrings;

        private void Awake()
        {
            speedStrings = new string[301];
            for (int i = 0; i < speedStrings.Length; i++) speedStrings[i] = i + " km/h";
            if (speedRoot) speedRoot.SetActive(false);
            if (pausePanel) pausePanel.SetActive(false);
        }

        private void OnEnable()
        {
            if (resumeButton) resumeButton.onClick.AddListener(HandleResumeClicked);
        }

        private void OnDisable()
        {
            if (resumeButton) resumeButton.onClick.RemoveListener(HandleResumeClicked);
        }

        private void HandleResumeClicked() => OnResumeRequested?.Invoke();

        /// <summary>Updates the health bar.</summary>
        public void SetHealth(float current, float max)
        {
            if (healthFill) healthFill.fillAmount = max > 0f ? Mathf.Clamp01(current / max) : 0f;
        }

        /// <summary>Updates the stamina bar.</summary>
        public void SetStamina(float current, float max)
        {
            if (staminaFill) staminaFill.fillAmount = max > 0f ? Mathf.Clamp01(current / max) : 0f;
        }

        /// <summary>Shows or hides the speedometer.</summary>
        public void ShowSpeedometer(bool visible)
        {
            if (speedRoot) speedRoot.SetActive(visible);
        }

        /// <summary>Sets the speedometer value in km/h.</summary>
        public void SetSpeed(float kmh)
        {
            if (!speedText) return;
            int index = Mathf.Clamp(Mathf.RoundToInt(kmh), 0, speedStrings.Length - 1);
            speedText.text = speedStrings[index];
        }

        /// <summary>Shows or hides the pause panel.</summary>
        public void SetPauseVisible(bool visible)
        {
            if (pausePanel) pausePanel.SetActive(visible);
        }
    }
}
