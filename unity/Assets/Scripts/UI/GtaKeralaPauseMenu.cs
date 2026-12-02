using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[DisallowMultipleComponent]
public class GtaKeralaPauseMenu : MonoBehaviour
{
    GameObject panel;
    bool isPaused;

    void Awake()
    {
        EnsureEventSystem();
        BuildMenu();
        SetPaused(false);
    }

    void Update()
    {
#if UNITY_EDITOR || UNITY_STANDALONE
        if (Input.GetKeyDown(KeyCode.Escape)) TogglePause();
#endif
    }

    public void TogglePause() => SetPaused(!isPaused);

    public void Resume() => SetPaused(false);

    void SetPaused(bool paused)
    {
        isPaused = paused;
        Time.timeScale = paused ? 0f : 1f;
        if (panel) panel.SetActive(paused);
    }

    void EnsureEventSystem()
    {
        EventSystem eventSystem = FindFirstObjectByType<EventSystem>();
        if (!eventSystem)
        {
            GameObject eventObject = new GameObject("EventSystem");
            eventSystem = eventObject.AddComponent<EventSystem>();
        }
        if (!eventSystem.GetComponent<BaseInputModule>())
            eventSystem.gameObject.AddComponent<StandaloneInputModule>();
    }

    void BuildMenu()
    {
        GameObject canvasObject = new GameObject("GTA KERALA Pause Menu");
        Canvas canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 40;
        CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        canvasObject.AddComponent<GraphicRaycaster>();

        panel = new GameObject("Pause Panel");
        panel.transform.SetParent(canvasObject.transform, false);
        RectTransform panelRect = panel.AddComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(0.5f, 0.5f);
        panelRect.anchorMax = new Vector2(0.5f, 0.5f);
        panelRect.pivot = new Vector2(0.5f, 0.5f);
        panelRect.sizeDelta = new Vector2(560f, 540f);
        Image panelImage = panel.AddComponent<Image>();
        panelImage.color = new Color(0.025f, 0.055f, 0.075f, 0.96f);

        CreateText(panel.transform, "PAUSED", new Vector2(0f, 175f), new Vector2(500f, 80f), 42);
        CreateButton(panel.transform, "RESUME", new Vector2(0f, 70f), Resume);
        CreateButton(panel.transform, "SAVE GAME", new Vector2(0f, -35f), Save);
        CreateButton(panel.transform, "LOAD GAME", new Vector2(0f, -110f), Load);
        CreateButton(panel.transform, "SETTINGS", new Vector2(0f, -205f), OpenSettings);
        panel.SetActive(false);
    }

    void CreateButton(Transform parent, string label, Vector2 position, UnityEngine.Events.UnityAction action)
    {
        GameObject buttonObject = new GameObject(label + " Button");
        buttonObject.transform.SetParent(parent, false);
        RectTransform rect = buttonObject.AddComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = new Vector2(360f, 72f);
        Image image = buttonObject.AddComponent<Image>();
        image.color = new Color(0.08f, 0.28f, 0.34f, 1f);
        Button button = buttonObject.AddComponent<Button>();
        button.targetGraphic = image;
        button.onClick.AddListener(action);
        CreateText(buttonObject.transform, label, Vector2.zero, new Vector2(340f, 64f), 25);
    }

    void CreateText(Transform parent, string value, Vector2 position, Vector2 size, int fontSize)
    {
        GameObject textObject = new GameObject(value + " Text");
        textObject.transform.SetParent(parent, false);
        RectTransform rect = textObject.AddComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        Text text = textObject.AddComponent<Text>();
        text.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        if (!text.font) text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.text = value;
        text.fontSize = fontSize;
        text.fontStyle = FontStyle.Bold;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = Color.white;
        text.raycastTarget = false;
    }

    void OpenSettings()
    {
        GtaKeralaSettingsMenu settings = FindFirstObjectByType<GtaKeralaSettingsMenu>();
        if (settings) settings.TogglePanel();
    }

    void Save()
    {
        GtaKeralaGameManager manager = FindFirstObjectByType<GtaKeralaGameManager>();
        if (manager) manager.SaveGame();
    }

    void Load()
    {
        GtaKeralaGameManager manager = FindFirstObjectByType<GtaKeralaGameManager>();
        if (manager) manager.LoadGame();
    }

    void OnDestroy()
    {
        Time.timeScale = 1f;
    }
}
