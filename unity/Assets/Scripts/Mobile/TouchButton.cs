using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Prototype
{
    /// <summary>On-screen button that reports press/release. Needs a raycast-target Graphic (Image) on the same object.</summary>
    public sealed class TouchButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        /// <summary>Raised when the button is pressed.</summary>
        public event Action OnPressed;
        /// <summary>Raised when the button is released.</summary>
        public event Action OnReleased;

        /// <summary>True while held.</summary>
        public bool IsHeld { get; private set; }

        private void OnDisable() => Release();

        /// <inheritdoc />
        public void OnPointerDown(PointerEventData eventData)
        {
            if (IsHeld) return;
            IsHeld = true;
            OnPressed?.Invoke();
        }

        /// <inheritdoc />
        public void OnPointerUp(PointerEventData eventData) => Release();

        private void Release()
        {
            if (!IsHeld) return;
            IsHeld = false;
            OnReleased?.Invoke();
        }
    }
}
