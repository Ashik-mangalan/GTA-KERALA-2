using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Prototype
{
    /// <summary>
    /// Fixed on-screen joystick. Put this on a transparent raycast-target Image that covers the touch area;
    /// <c>background</c> is the ring and <c>handle</c> the stick. It only reports a value; an orchestrator
    /// (<see cref="MobileControls"/>) decides what to drive.
    /// </summary>
    public sealed class VirtualJoystick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        [Header("References")]
        [SerializeField] private RectTransform background;
        [SerializeField] private RectTransform handle;

        [Header("Feel")]
        [Tooltip("How far the handle may travel, as a fraction of the ring radius.")]
        [SerializeField, Range(0.1f, 1f)] private float handleRange = 0.6f;
        [SerializeField, Range(0f, 0.5f)] private float deadZone = 0.1f;

        /// <summary>Raised when the stick value changes (each component -1..1).</summary>
        public event Action<Vector2> OnValueChanged;

        /// <summary>Current stick value.</summary>
        public Vector2 Value { get; private set; }

        private void Awake()
        {
            if (!background || !handle)
            {
                Debug.LogError("VirtualJoystick needs 'background' and 'handle' assigned. Disabling.", this);
                enabled = false;
            }
        }

        private void OnDisable() => ResetStick();

        /// <inheritdoc />
        public void OnPointerDown(PointerEventData eventData) => UpdateStick(eventData);

        /// <inheritdoc />
        public void OnDrag(PointerEventData eventData) => UpdateStick(eventData);

        /// <inheritdoc />
        public void OnPointerUp(PointerEventData eventData) => ResetStick();

        private void UpdateStick(PointerEventData eventData)
        {
            if (!enabled) return;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(background, eventData.position, eventData.pressEventCamera, out Vector2 local))
                return;
            float radius = Mathf.Max(1f, background.rect.width * 0.5f);
            Vector2 v = Vector2.ClampMagnitude(local / radius, 1f);
            handle.anchoredPosition = v * radius * handleRange;
            if (v.magnitude < deadZone) v = Vector2.zero;
            SetValue(v);
        }

        private void ResetStick()
        {
            if (handle) handle.anchoredPosition = Vector2.zero;
            SetValue(Vector2.zero);
        }

        private void SetValue(Vector2 v)
        {
            if (v == Value) return;
            Value = v;
            OnValueChanged?.Invoke(v);
        }
    }
}
