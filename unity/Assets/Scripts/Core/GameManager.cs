using System;
using UnityEngine;

namespace Prototype
{
    /// <summary>High-level game state.</summary>
    public enum GameState
    {
        /// <summary>Normal play.</summary>
        Playing,
        /// <summary>Paused (Time.timeScale = 0).</summary>
        Paused
    }

    /// <summary>
    /// Core service: owns pause state and mobile performance settings. Other systems listen to
    /// <see cref="OnGameStateChanged"/>; nothing here knows about player, vehicles or UI.
    /// Keyboard: Escape toggles pause (Editor/desktop only).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class GameManager : MonoBehaviour
    {
        [Header("Performance (Android/iOS)")]
        [Tooltip("Frame rate cap on mobile devices.")]
        [SerializeField, Range(30, 120)] private int mobileTargetFrameRate = 60;

        [Header("Input (Editor/desktop)")]
        [SerializeField] private KeyCode pauseKey = KeyCode.Escape;

        /// <summary>The active manager, or null before the scene starts.</summary>
        public static GameManager Instance { get; private set; }

        /// <summary>Raised whenever the state changes.</summary>
        public event Action<GameState> OnGameStateChanged;

        /// <summary>Current state.</summary>
        public GameState State { get; private set; } = GameState.Playing;

        /// <summary>True while paused.</summary>
        public bool IsPaused => State == GameState.Paused;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Instance = null;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Debug.LogWarning("GameManager: a second instance was found and removed.", this);
                Destroy(gameObject);
                return;
            }
            Instance = this;
#if UNITY_ANDROID || UNITY_IOS
            Application.targetFrameRate = mobileTargetFrameRate;
            QualitySettings.vSyncCount = 0;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
#endif
        }

        private void Update()
        {
#if UNITY_EDITOR || UNITY_STANDALONE
            if (Input.GetKeyDown(pauseKey)) TogglePause();
#endif
        }

        private void OnDestroy()
        {
            if (Instance != this) return;
            Time.timeScale = 1f;
            Instance = null;
        }

        /// <summary>Pauses or resumes the game.</summary>
        public void SetPaused(bool paused)
        {
            GameState next = paused ? GameState.Paused : GameState.Playing;
            if (next == State) return;
            State = next;
            Time.timeScale = paused ? 0f : 1f;
            OnGameStateChanged?.Invoke(State);
        }

        /// <summary>Toggles pause (pause button hook).</summary>
        public void TogglePause() => SetPaused(!IsPaused);
    }
}
