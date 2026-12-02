using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public class GtaKeralaWorldMap : MonoBehaviour
{
    [SerializeField] Transform player;
    [SerializeField] float worldMapHalfExtent = 70f;

    GameObject panel;
    RectTransform mapRect;
    RectTransform playerMarker;
    RectTransform objectiveMarker;
    float nextRefresh;

    void Awake()
    {
        if (!player)
        {
            GtaKeralaPlayerController controller = FindFirstObjectByType<GtaKeralaPlayerController>();
            if (controller) player = controller.transform;
        }
        BuildMap();
    }

    void Update()
    {
        if (!panel || !panel.activeSelf || Time.unscaledTime < nextRefresh) return;
        nextRefresh = Time.unscaledTime + 0.25f;
        UpdateMarker(playerMarker, player ? player.position : Vector3.zero);
        GtaKeralaMissionTrigger[] triggers = FindObjectsByType<GtaKeralaMissionTrigger>(FindObjectsSortMode.None);
        Transform target = null;
        for (int i = 0; i < triggers.Length; i++)
        {
            if (triggers[i] && triggers[i].gameObject.activeInHierarchy)
            {
                target = triggers[i].transform;
                break;
            }
        }
        objectiveMarker.gameObject.SetActive(target != null);
        if (target) UpdateMarker(objectiveMarker, target.position);
    }

    public void ToggleMap()
    {
        if (panel) panel.SetActive(!panel.activeSelf);
    }

    public void CloseMap()
    {
        if (panel) panel.SetActive(false);
    }

    void BuildMap()
    {
        GameObject canvasObject = new GameObject("GTA KERALA World Map");
        Canvas canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 35;
        CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        canvasObject.AddComponent<GraphicRaycaster>();

        panel = new GameObject("World Map Panel");
        panel.transform.SetParent(canvasObject.transform, false);
        RectTransform panelRect = panel.AddComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(0.5f, 0.5f);
        panelRect.anchorMax = new Vector2(0.5f, 0.5f);
        panelRect.sizeDelta = new Vector2(1120f, 760f);
        Image panelImage = panel.AddComponent<Image>();
        panelImage.color = new Color(0.012f, 0.035f, 0.05f, 0.97f);

        CreateText(panel.transform, "MALAVARA  /  VEYRAPURAM CITY MAP",
            new Vector2(0f, 325f), new Vector2(980f, 58f), 34, TextAnchor.MiddleCenter);

        GameObject map = new GameObject("Schematic City Map");
        map.transform.SetParent(panel.transform, false);
        mapRect = map.AddComponent<RectTransform>();
        mapRect.anchorMin = new Vector2(0.5f, 0.5f);
        mapRect.anchorMax = new Vector2(0.5f, 0.5f);
        mapRect.sizeDelta = new Vector2(850f, 560f);
        mapRect.anchoredPosition = new Vector2(-85f, -20f);
        Image mapImage = map.AddComponent<Image>();
        mapImage.color = new Color(0.035f, 0.09f, 0.105f, 1f);

        CreateRoad(mapRect, new Vector2(0f, 0f), new Vector2(700f, 9f), 0f);
        CreateRoad(mapRect, new Vector2(0f, 0f), new Vector2(9f, 460f), 0f);
        CreateRoad(mapRect, new Vector2(-150f, 0f), new Vector2(9f, 420f), 0f);
        CreateRoad(mapRect, new Vector2(150f, 0f), new Vector2(9f, 420f), 0f);
        CreateRoad(mapRect, new Vector2(0f, 145f), new Vector2(700f, 8f), 0f);
        CreateRoad(mapRect, new Vector2(0f, -145f), new Vector2(700f, 8f), 0f);

        CreateDistrict("OLD TOWN", new Vector2(220f, 0f), new Color(0.72f, 0.48f, 0.2f));
        CreateDistrict("HARBOUR", new Vector2(0f, 190f), new Color(0.18f, 0.55f, 0.72f));
        CreateDistrict("DOWNTOWN", new Vector2(-220f, 0f), new Color(0.48f, 0.62f, 0.82f));
        CreateDistrict("RESIDENTIAL", new Vector2(0f, -190f), new Color(0.25f, 0.62f, 0.4f));
        CreateDistrict("INDUSTRIAL", new Vector2(270f, -180f), new Color(0.55f, 0.48f, 0.4f));

        playerMarker = CreateMarker(mapRect, "YOU", new Color(0.2f, 0.95f, 0.75f), 22f);
        objectiveMarker = CreateMarker(mapRect, "TARGET", new Color(1f, 0.72f, 0.2f), 25f);
        CreateText(panel.transform, "● YOU     ● ACTIVE OBJECTIVE",
            new Vector2(-80f, -325f), new Vector2(570f, 42f), 21, TextAnchor.MiddleCenter);
        CreateButton(panel.transform, "CLOSE MAP", new Vector2(420f, 325f), CloseMap);
        panel.SetActive(false);
    }

    void CreateDistrict(string label, Vector2 position, Color color)
    {
        GameObject block = new GameObject(label + " District");
        block.transform.SetParent(mapRect, false);
        RectTransform rect = block.AddComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = new Vector2(150f, 72f);
        Image image = block.AddComponent<Image>();
        image.color = color;
        CreateText(block.transform, label, Vector2.zero, new Vector2(145f, 65f), 17, TextAnchor.MiddleCenter);
    }

    void CreateRoad(RectTransform parent, Vector2 position, Vector2 size, float angle)
    {
        GameObject road = new GameObject("Map Road");
        road.transform.SetParent(parent, false);
        RectTransform rect = road.AddComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        rect.localRotation = Quaternion.Euler(0f, 0f, angle);
        Image image = road.AddComponent<Image>();
        image.color = new Color(0.22f, 0.32f, 0.34f, 1f);
    }

    RectTransform CreateMarker(RectTransform parent, string label, Color color, float size)
    {
        GameObject marker = new GameObject(label + " Map Marker");
        marker.transform.SetParent(parent, false);
        RectTransform rect = marker.AddComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = new Vector2(size, size);
        Image image = marker.AddComponent<Image>();
        image.color = color;
        return rect;
    }

    void UpdateMarker(RectTransform marker, Vector3 worldPosition)
    {
        float x = Mathf.Clamp(worldPosition.x / worldMapHalfExtent, -1f, 1f) * 390f;
        float y = Mathf.Clamp(worldPosition.z / worldMapHalfExtent, -1f, 1f) * 250f;
        marker.anchoredPosition = new Vector2(x, y);
    }

    void CreateButton(Transform parent, string label, Vector2 position, UnityEngine.Events.UnityAction action)
    {
        GameObject go = new GameObject(label);
        go.transform.SetParent(parent, false);
        RectTransform rect = go.AddComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = new Vector2(190f, 58f);
        Image image = go.AddComponent<Image>();
        image.color = new Color(0.08f, 0.28f, 0.34f, 1f);
        Button button = go.AddComponent<Button>();
        button.targetGraphic = image;
        button.onClick.AddListener(action);
        CreateText(go.transform, label, Vector2.zero, new Vector2(180f, 54f), 20, TextAnchor.MiddleCenter);
    }

    void CreateText(Transform parent, string value, Vector2 position, Vector2 size, int fontSize, TextAnchor alignment)
    {
        GameObject go = new GameObject(value + " Text");
        go.transform.SetParent(parent, false);
        RectTransform rect = go.AddComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        Text text = go.AddComponent<Text>();
        text.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        if (!text.font) text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.text = value;
        text.fontSize = fontSize;
        text.fontStyle = FontStyle.Bold;
        text.alignment = alignment;
        text.color = Color.white;
        text.raycastTarget = false;
    }
}