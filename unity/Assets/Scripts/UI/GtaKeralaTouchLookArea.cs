using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[RequireComponent(typeof(Image))]
public class GtaKeralaTouchLookArea : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
{
    [SerializeField] float sensitivity = 1f;
    GtaKeralaFollowCamera followCamera;
    int activePointerId = int.MinValue;
    Vector2 previousPosition;

    public void Initialize(GtaKeralaFollowCamera target) => followCamera = target;

    public void OnPointerDown(PointerEventData eventData)
    {
        if (activePointerId != int.MinValue) return;
        activePointerId = eventData.pointerId;
        previousPosition = eventData.position;
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (eventData.pointerId != activePointerId) return;
        Vector2 delta = eventData.position - previousPosition;
        previousPosition = eventData.position;
        if (followCamera) followCamera.AddLookInput(delta * sensitivity);
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (eventData.pointerId == activePointerId) activePointerId = int.MinValue;
    }

    void OnDisable() => activePointerId = int.MinValue;
}
