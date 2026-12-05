using System;
using UnityEngine;

namespace Prototype
{
    /// <summary>
    /// Health and stamina. Knows nothing about movement: something else tells it when the player is
    /// sprinting (<see cref="SetSprinting"/>) and listens to <see cref="OnSprintAllowedChanged"/>.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PlayerStats : MonoBehaviour, IDamageable
    {
        [Header("Health")]
        [SerializeField, Min(1f)] private float maxHealth = 100f;

        [Header("Stamina")]
        [SerializeField, Min(1f)] private float maxStamina = 100f;
        [Tooltip("Stamina lost per second while sprinting.")]
        [SerializeField, Min(0f)] private float drainPerSecond = 18f;
        [Tooltip("Stamina regained per second when not sprinting.")]
        [SerializeField, Min(0f)] private float regenPerSecond = 14f;
        [Tooltip("Seconds after sprinting stops before regeneration starts.")]
        [SerializeField, Min(0f)] private float regenDelay = 1f;
        [Tooltip("After exhaustion, sprinting is allowed again once stamina passes this fraction.")]
        [SerializeField, Range(0.05f, 1f)] private float recoverFraction = 0.25f;

        /// <summary>Raised when health changes: (current, max).</summary>
        public event Action<float, float> OnHealthChanged;
        /// <summary>Raised when stamina changes: (current, max).</summary>
        public event Action<float, float> OnStaminaChanged;
        /// <summary>Raised once when health reaches zero.</summary>
        public event Action OnDied;
        /// <summary>Raised when sprinting becomes allowed/forbidden because of stamina.</summary>
        public event Action<bool> OnSprintAllowedChanged;

        private float health;
        private float stamina;
        private bool sprinting;
        private bool canSprint = true;
        private float lastSprintTime;

        /// <summary>Current health.</summary>
        public float Health => health;
        /// <summary>Maximum health.</summary>
        public float MaxHealth => maxHealth;
        /// <summary>Current stamina.</summary>
        public float Stamina => stamina;
        /// <summary>Maximum stamina.</summary>
        public float MaxStamina => maxStamina;
        /// <summary>True when health is zero.</summary>
        public bool IsDead => health <= 0f;
        /// <summary>False while exhausted.</summary>
        public bool CanSprint => canSprint;

        private void Awake()
        {
            health = maxHealth;
            stamina = maxStamina;
        }

        private void Start()
        {
            OnHealthChanged?.Invoke(health, maxHealth);
            OnStaminaChanged?.Invoke(stamina, maxStamina);
        }

        private void Update()
        {
            if (IsDead) return;
            float before = stamina;
            if (sprinting)
            {
                stamina = Mathf.Max(0f, stamina - drainPerSecond * Time.deltaTime);
                lastSprintTime = Time.time;
            }
            else if (stamina < maxStamina && Time.time - lastSprintTime >= regenDelay)
            {
                stamina = Mathf.Min(maxStamina, stamina + regenPerSecond * Time.deltaTime);
            }
            if (Mathf.Approximately(before, stamina)) return;

            OnStaminaChanged?.Invoke(stamina, maxStamina);
            if (canSprint && stamina <= 0f)
            {
                canSprint = false;
                OnSprintAllowedChanged?.Invoke(false);
            }
            else if (!canSprint && stamina >= maxStamina * recoverFraction)
            {
                canSprint = true;
                OnSprintAllowedChanged?.Invoke(true);
            }
        }

        /// <summary>Tells the stats whether the player is currently sprinting.</summary>
        public void SetSprinting(bool value) => sprinting = value;

        /// <summary>Applies damage; raises <see cref="OnDied"/> at zero.</summary>
        public void TakeDamage(float amount)
        {
            if (IsDead || amount <= 0f) return;
            health = Mathf.Max(0f, health - amount);
            OnHealthChanged?.Invoke(health, maxHealth);
            if (health <= 0f) OnDied?.Invoke();
        }

        /// <summary>Restores health.</summary>
        public void Heal(float amount)
        {
            if (IsDead || amount <= 0f) return;
            health = Mathf.Min(maxHealth, health + amount);
            OnHealthChanged?.Invoke(health, maxHealth);
        }

        /// <summary>Resets health and stamina to full (respawn).</summary>
        public void ResetStats()
        {
            health = maxHealth;
            stamina = maxStamina;
            canSprint = true;
            OnHealthChanged?.Invoke(health, maxHealth);
            OnStaminaChanged?.Invoke(stamina, maxStamina);
            OnSprintAllowedChanged?.Invoke(true);
        }
    }
}
