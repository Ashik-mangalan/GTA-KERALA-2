using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[RequireComponent(typeof(Image))]
public class GtaKeralaHoldButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
{
    GtaKeralaPlayerController player;
    bool jumpButton;
    bool interactButton;
    bool pressed;

    public void Initialize(GtaKeralaPlayerController target, bool isJumpButton, bool isInteractButton = false)
    {
        player = target;
        jumpButton = isJumpButton;
        interactButton = isInteractButton;
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (pressed) return;
        pressed = true;
        if (!player) return;
        if (interactButton) player.InteractNearby();
        else if (jumpButton) player.RequestJump();
        else player.SetRunHeld(true);
    }

    public void OnPointerUp(PointerEventData eventData) => Release();
    public void OnPointerExit(PointerEventData eventData) => Release();
    void OnDisable() => Release();

    void Release()
    {
        if (!pressed) return;
        pressed = false;
        if (player && !jumpButton && !interactButton) player.SetRunHeld(false);
    }
}
