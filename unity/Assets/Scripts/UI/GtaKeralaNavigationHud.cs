using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public class GtaKeralaNavigationHud : MonoBehaviour
{
    [SerializeField] Transform player;
    Text navigationText;
    GtaKeralaMissionTrigger currentTarget;
    float nextTargetRefresh;

    void Awake()
    {
        if (!player)
        {
            GtaKeralaPlayerController controller = FindFirstObjectByType<GtaKeralaPlayerController>();
            if (controller) player = controller.transform;
        }
        BuildHud();
    }

    void Update()
    {
        if (!navigationText || !player) return;

        if (Time.unscaledTime >= nextTargetRefresh)
        {
            nextTargetRefresh = Time.unscaledTime + 0.25f;
            currentTarget = null;
            GtaKeralaMissionTrigger[] markers = FindObjectsByType<GtaKeralaMissionTrigger>(FindObjectsSortMode.None);
            foreach (GtaKeralaMissionTrigger marker in markers)
            {
                if (marker && marker.isActiveAndEnabled && marker.IsCurrentObjective)
                {
                    currentTarget = marker;
                    break;
                }
            }
        }

        if (!currentTarget)
        {
            GtaKeralaMissionManager missions = FindFirstObjectByType<GtaKeralaMissionManager>();
            navigationText.text = missions && missions.IsMissionCompleted
                ? "MALAVARA  •  FREE ROAM"
                : "OBJECTIVE  •  FIND THE MARKER";
            return;
        }

        Vector3 direction = currentTarget.transform.position - player.position;
        direction.y = 0f;
        float distance = direction.magnitude;
        float angle = Vector3.SignedAngle(player.forward, direction, Vector3.up);
        string bearing = Mathf.Abs(angle) < 25f ? "STRAIGHT" : (angle > 0f ? "RIGHT" : "LEFT");
        navigationText.text = "OBJECTIVE  •  " + bearing + "  •  " + Mathf.RoundToInt(distance) + " m";
    }

    void BuildHud()
    {
        GameObject canvasObject = GameObject.Find("GTA KERALA Navigation HUD");
        if (!canvasObject)
        {
            canvasObject = new GameObject("GTA KERALA Navigation HUD");
            Canvas canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 19;
            CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            canvasObject.AddComponent<GraphicRaycaster>();
        }

        GameObject label = new GameObject("Objective Navigation");
        label.transform.SetParent(canvasObject.transform, false);
        RectTransform rect = label.AddComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 1f);
        rect.anchorMax = new Vector2(0.5f, 1f);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.anchoredPosition = new Vector2(0f, -24f);
        rect.sizeDelta = new Vector2(620f, 54f);
        navigationText = label.AddComponent<Text>();
        navigationText.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        navigationText.fontSize = 24;
        navigationText.fontStyle = FontStyle.Bold;
        navigationText.alignment = TextAnchor.MiddleCenter;
        navigationText.color = Color.white;
        navigationText.raycastTarget = false;
    }
}
