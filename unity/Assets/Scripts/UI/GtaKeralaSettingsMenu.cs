using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public class GtaKeralaSettingsMenu : MonoBehaviour
{
    GameObject panel;
    Text qualityValue, shadowValue, volumeValue, sensitivityValue;
    int qualityIndex;
    bool shadowsEnabled;
    float volume;
    float sensitivity;

    void Awake()
    {
        qualityIndex = PlayerPrefs.GetInt("GTAK_Quality", 0);
        shadowsEnabled = PlayerPrefs.GetInt("GTAK_Shadows", 0) == 1;
        volume = PlayerPrefs.GetFloat("GTAK_Volume", 0.8f);
        sensitivity = PlayerPrefs.GetFloat("GTAK_Sensitivity", 0.12f);
        ApplyAll();
        BuildPanel();
        panel.SetActive(false);
    }

    public void TogglePanel()
    {
        if (!panel) return;
        bool show = !panel.activeSelf;
        panel.SetActive(show);
        if (show) RefreshLabels();
    }

    public void ClosePanel()
    {
        if (panel) panel.SetActive(false);
    }

    void BuildPanel()
    {
        GameObject canvasObject = new GameObject("GTA KERALA Settings");
        Canvas canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 50;
        CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        canvasObject.AddComponent<GraphicRaycaster>();

        panel = new GameObject("Settings Panel");
        panel.transform.SetParent(canvasObject.transform, false);
        RectTransform root = panel.AddComponent<RectTransform>();
        root.anchorMin = root.anchorMax = new Vector2(0.5f, 0.5f);
        root.sizeDelta = new Vector2(700f, 700f);
        Image background = panel.AddComponent<Image>();
        background.color = new Color(0.015f, 0.045f, 0.06f, 0.98f);

        MakeText(panel.transform, "GAME SETTINGS", new Vector2(0f, 290f), new Vector2(620f, 60f), 34);
        qualityValue = MakeText(panel.transform, "", new Vector2(-120f, 190f), new Vector2(300f, 55f), 22);
        MakeButton(panel.transform, "QUALITY  -", new Vector2(-210f, 125f), () => ChangeQuality(-1));
        MakeButton(panel.transform, "QUALITY  +", new Vector2(210f, 125f), () => ChangeQuality(1));

        shadowValue = MakeText(panel.transform, "", new Vector2(-120f, 35f), new Vector2(300f, 55f), 22);
        MakeButton(panel.transform, "TOGGLE SHADOWS", new Vector2(210f, 35f), ToggleShadows);

        volumeValue = MakeText(panel.transform, "", new Vector2(-120f, -65f), new Vector2(300f, 55f), 22);
        MakeButton(panel.transform, "VOLUME  -", new Vector2(-210f, -130f), () => ChangeVolume(-0.1f));
        MakeButton(panel.transform, "VOLUME  +", new Vector2(210f, -130f), () => ChangeVolume(0.1f));

        sensitivityValue = MakeText(panel.transform, "", new Vector2(-120f, -220f), new Vector2(300f, 55f), 22);
        MakeButton(panel.transform, "LOOK  -", new Vector2(-210f, -285f), () => ChangeSensitivity(-0.02f));
        MakeButton(panel.transform, "LOOK  +", new Vector2(210f, -285f), () => ChangeSensitivity(0.02f));
        MakeButton(panel.transform, "CLOSE", new Vector2(0f, -310f), ClosePanel);
    }

    void ChangeQuality(int delta)
    {
        qualityIndex = Mathf.Clamp(qualityIndex + delta, 0, 2);
        ApplyQuality();
        Save();
        RefreshLabels();
    }

    void ToggleShadows()
    {
        shadowsEnabled = !shadowsEnabled;
        ApplyShadows();
        Save();
        RefreshLabels();
    }

    void ChangeVolume(float delta)
    {
        volume = Mathf.Clamp01(volume + delta);
        AudioListener.volume = volume;
        Save();
        RefreshLabels();
    }

    void ChangeSensitivity(float delta)
    {
        sensitivity = Mathf.Clamp(sensitivity + delta, 0.04f, 0.3f);
        GtaKeralaFollowCamera follow = FindFirstObjectByType<GtaKeralaFollowCamera>();
        if (follow) follow.SetLookSensitivity(sensitivity);
        Save();
        RefreshLabels();
    }

    void ApplyAll()
    {
        ApplyQuality();
        ApplyShadows();
        AudioListener.volume = volume;
        GtaKeralaFollowCamera follow = FindFirstObjectByType<GtaKeralaFollowCamera>();
        if (follow) follow.SetLookSensitivity(sensitivity);
    }

    void ApplyQuality()
    {
        int count = QualitySettings.names.Length;
        if (count > 0)
        {
            int mapped = qualityIndex == 0 ? 0 : (qualityIndex == 1 ? Mathf.Min(2, count - 1) : count - 1);
            QualitySettings.SetQualityLevel(mapped, true);
        }
        Application.targetFrameRate = qualityIndex == 0 ? 30 : 60;
        QualitySettings.antiAliasing = 0;
    }

    void ApplyShadows()
    {
        QualitySettings.shadows = shadowsEnabled ? ShadowQuality.HardOnly : ShadowQuality.Disable;
    }

    void Save()
    {
        PlayerPrefs.SetInt("GTAK_Quality", qualityIndex);
        PlayerPrefs.SetInt("GTAK_Shadows", shadowsEnabled ? 1 : 0);
        PlayerPrefs.SetFloat("GTAK_Volume", volume);
        PlayerPrefs.SetFloat("GTAK_Sensitivity", sensitivity);
        PlayerPrefs.Save();
    }

    void RefreshLabels()
    {
        if (qualityValue) qualityValue.text = "GRAPHICS: " + (qualityIndex == 0 ? "LOW" : qualityIndex == 1 ? "MEDIUM" : "HIGH");
        if (shadowValue) shadowValue.text = "SHADOWS: " + (shadowsEnabled ? "ON" : "OFF");
        if (volumeValue) volumeValue.text = "VOLUME: " + Mathf.RoundToInt(volume * 100f) + "%";
        if (sensitivityValue) sensitivityValue.text = "CAMERA LOOK: " + sensitivity.ToString("0.00");
    }

    Text MakeText(Transform parent, string value, Vector2 pos, Vector2 size, int fontSize)
    {
        GameObject go = new GameObject(value + " Label");
        go.transform.SetParent(parent, false);
        RectTransform rect = go.AddComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = pos;
        rect.sizeDelta = size;
        Text text = go.AddComponent<Text>();
        text.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        if (!text.font) text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.text = value;
        text.fontSize = fontSize;
        text.fontStyle = FontStyle.Bold;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = Color.white;
        text.raycastTarget = false;
        return text;
    }

    void MakeButton(Transform parent, string label, Vector2 pos, UnityEngine.Events.UnityAction action)
    {
        GameObject go = new GameObject(label + " Button");
        go.transform.SetParent(parent, false);
        RectTransform rect = go.AddComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = pos;
        rect.sizeDelta = new Vector2(190f, 58f);
        Image image = go.AddComponent<Image>();
        image.color = new Color(0.08f, 0.28f, 0.34f, 1f);
        Button button = go.AddComponent<Button>();
        button.targetGraphic = image;
        button.onClick.AddListener(action);
        MakeText(go.transform, label, Vector2.zero, new Vector2(180f, 54f), 18);
    }
}