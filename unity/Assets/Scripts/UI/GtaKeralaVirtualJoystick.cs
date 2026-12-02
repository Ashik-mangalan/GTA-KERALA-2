using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[RequireComponent(typeof(Image))]
public class GtaKeralaVirtualJoystick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
{
    [SerializeField] float movementRange = 92f;
    GtaKeralaPlayerController player;
    RectTransform knob;
    RectTransform rectTransform;
    Canvas canvas;
    int activePointerId = int.MinValue;

    public void Initialize(GtaKeralaPlayerController target, RectTransform knobTransform)
    {
        player = target;
        knob = knobTransform;
        rectTransform = transform as RectTransform;
        canvas = GetComponentInParent<Canvas>();
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (activePointerId != int.MinValue) return;
        activePointerId = eventData.pointerId;
        OnDrag(eventData);
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (eventData.pointerId != activePointerId || !rectTransform || !knob) return;
        Camera eventCamera = canvas && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform, eventData.position, eventCamera, out Vector2 local))
        {
            Vector2 value = Vector2.ClampMagnitude(local / movementRange, 1f);
            knob.anchoredPosition = value * movementRange;
            if (player) player.SetMoveInput(value);
        }
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (eventData.pointerId != activePointerId) return;
        activePointerId = int.MinValue;
        if (knob) knob.anchoredPosition = Vector2.zero;
        if (player) player.SetMoveInput(Vector2.zero);
    }

    void OnDisable()
    {
        activePointerId = int.MinValue;
        if (player) player.SetMoveInput(Vector2.zero);
    }
}
