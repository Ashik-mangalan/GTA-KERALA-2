#if UNITY_EDITOR
using Prototype;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Editor-only tool: adds GameManager, PlayerStats, the on-screen controls (joystick, jump, sprint,
/// gas/brake/handbrake, enter/exit, pause) and the HUD (health, stamina, speedometer, pause panel) to the open scene.
/// Menu: Tools ▸ Prototype ▸ Add Controls And HUD (run after "Build Greybox Sandbox").
/// </summary>
public static class PrototypeHudBuilder
{
    private static Sprite knob;
    private static Sprite panel;
    private static Font font;

    [MenuItem("Tools/Prototype/Add Controls And HUD")]
    public static void AddControlsAndHud()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorUtility.DisplayDialog("Add Controls And HUD", "Stop Play mode first (press the Play button again), then run this menu item.", "OK");
            return;
        }
        GameObject player = GameObject.Find("Player");
        ThirdPersonController controller = player ? player.GetComponent<ThirdPersonController>() : null;
        VehicleInteraction interaction = player ? player.GetComponent<VehicleInteraction>() : null;
        if (!controller || !interaction)
        {
            EditorUtility.DisplayDialog("Add Controls And HUD", "No Player with movement + vehicle scripts found.\nRun Tools > Prototype > Build Greybox Sandbox first.", "OK");
            return;
        }

        knob = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
        panel = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
        font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        // Remove a previous run.
        DestroyByName("HUD Canvas");

        GameManager manager = Object.FindFirstObjectByType<GameManager>();
        if (!manager) manager = new GameObject("GameManager").AddComponent<GameManager>();

        PlayerStats stats = player.GetComponent<PlayerStats>();
        if (!stats) stats = player.AddComponent<PlayerStats>();
        PlayerStatsLink link = player.GetComponent<PlayerStatsLink>();
        if (!link) link = player.AddComponent<PlayerStatsLink>();
        SetRefs(link, ("controller", controller), ("stats", stats));

        if (!Object.FindFirstObjectByType<EventSystem>())
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));

        GameObject canvasGo = new GameObject("HUD Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        Transform root = canvasGo.transform;

        // ----- HUD -----
        Image healthFill = MakeBar(root, "Health", new Vector2(40f, -40f), new Color(0.2f, 0.9f, 0.4f));
        Image staminaFill = MakeBar(root, "Stamina", new Vector2(40f, -84f), new Color(0.2f, 0.8f, 1f));

        RectTransform speedRoot = NewRect("Speedometer", root, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 60f), new Vector2(360f, 110f));
        Text speedText = MakeText("Speed", speedRoot, "0 km/h", 64, TextAnchor.MiddleCenter);
        Stretch(speedText.rectTransform);

        RectTransform pausePanel = NewRect("Pause Panel", root, Vector2.zero, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        pausePanel.anchorMin = Vector2.zero;
        pausePanel.anchorMax = Vector2.one;
        pausePanel.offsetMin = Vector2.zero;
        pausePanel.offsetMax = Vector2.zero;
        Image dim = pausePanel.gameObject.AddComponent<Image>();
        dim.color = new Color(0f, 0f, 0.05f, 0.7f);
        Text pausedText = MakeText("Title", pausePanel, "PAUSED", 90, TextAnchor.MiddleCenter);
        SetRect(pausedText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 120f), new Vector2(800f, 140f));
        RectTransform resumeRect = NewRect("Resume", pausePanel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -40f), new Vector2(420f, 120f));
        Image resumeImage = resumeRect.gameObject.AddComponent<Image>();
        resumeImage.sprite = panel;
        resumeImage.type = Image.Type.Sliced;
        resumeImage.color = new Color(0.1f, 0.8f, 1f, 0.9f);
        Button resumeButton = resumeRect.gameObject.AddComponent<Button>();
        Text resumeLabel = MakeText("Label", resumeRect, "RESUME", 52, TextAnchor.MiddleCenter);
        Stretch(resumeLabel.rectTransform);

        HudView view = canvasGo.AddComponent<HudView>();
        SetRefs(view, ("healthFill", healthFill), ("staminaFill", staminaFill), ("speedRoot", speedRoot.gameObject),
            ("speedText", speedText), ("pausePanel", pausePanel.gameObject), ("resumeButton", resumeButton));

        HudBinder binder = canvasGo.AddComponent<HudBinder>();
        SetRefs(binder, ("view", view), ("stats", stats), ("vehicleInteraction", interaction), ("gameManager", manager));

        // ----- Mobile controls -----
        RectTransform joyRoot = NewRect("Joystick", root, Vector2.zero, new Vector2(0.5f, 0.5f), new Vector2(280f, 280f), new Vector2(340f, 340f));
        Image joyHit = joyRoot.gameObject.AddComponent<Image>();
        joyHit.color = new Color(1f, 1f, 1f, 0f);
        RectTransform joyBack = NewRect("Ring", joyRoot, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(300f, 300f));
        Image ring = joyBack.gameObject.AddComponent<Image>();
        ring.sprite = knob;
        ring.color = new Color(1f, 1f, 1f, 0.16f);
        ring.raycastTarget = false;
        RectTransform joyHandle = NewRect("Handle", joyBack, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(130f, 130f));
        Image handleImage = joyHandle.gameObject.AddComponent<Image>();
        handleImage.sprite = knob;
        handleImage.color = new Color(1f, 1f, 1f, 0.45f);
        handleImage.raycastTarget = false;
        VirtualJoystick joystick = joyRoot.gameObject.AddComponent<VirtualJoystick>();
        SetRefs(joystick, ("background", joyBack), ("handle", joyHandle));

        Vector2 br = new Vector2(1f, 0f);
        RectTransform onFoot = NewRect("On Foot Buttons", root, Vector2.zero, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        Stretch(onFoot);
        TouchButton jump = MakeButton(onFoot, "Jump", "JUMP", br, new Vector2(-190f, 190f), 170f, new Color(0.2f, 0.9f, 0.5f));
        TouchButton sprint = MakeButton(onFoot, "Sprint", "RUN", br, new Vector2(-410f, 150f), 120f, new Color(1f, 0.7f, 0.2f));

        RectTransform driving = NewRect("Driving Buttons", root, Vector2.zero, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        Stretch(driving);
        TouchButton gas = MakeButton(driving, "Gas", "GAS", br, new Vector2(-190f, 260f), 200f, new Color(0.2f, 0.9f, 0.5f));
        TouchButton brake = MakeButton(driving, "Brake", "BRAKE", br, new Vector2(-430f, 190f), 150f, new Color(1f, 0.3f, 0.3f));
        TouchButton handbrake = MakeButton(driving, "Handbrake", "HAND", br, new Vector2(-430f, 340f), 110f, new Color(1f, 0.7f, 0.2f));

        TouchButton interact = MakeButton(root, "Interact", "ENTER", br, new Vector2(-190f, 480f), 140f, new Color(0.2f, 0.8f, 1f));
        Text interactLabel = interact.GetComponentInChildren<Text>();
        TouchButton pause = MakeButton(root, "Pause", "II", new Vector2(1f, 1f), new Vector2(-70f, -70f), 90f, new Color(1f, 1f, 1f));

        MobileControls controls = canvasGo.AddComponent<MobileControls>();
        SetRefs(controls, ("playerController", controller), ("vehicleInteraction", interaction), ("gameManager", manager),
            ("joystick", joystick), ("jumpButton", jump), ("sprintButton", sprint), ("interactButton", interact), ("pauseButton", pause),
            ("gasButton", gas), ("brakeButton", brake), ("handbrakeButton", handbrake),
            ("onFootGroup", onFoot.gameObject), ("drivingGroup", driving.gameObject), ("interactLabel", interactLabel));

        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
        Debug.Log("Prototype: controls and HUD added. Press Play: WASD/Space/Shift/F/Esc on keyboard, on-screen buttons with the mouse.");
    }

    // ---------- UI helpers ----------

    private static Image MakeBar(Transform parent, string name, Vector2 position, Color color)
    {
        RectTransform back = NewRect(name + " Bar", parent, new Vector2(0f, 1f), new Vector2(0f, 1f), position, new Vector2(420f, 30f));
        Image backImage = back.gameObject.AddComponent<Image>();
        backImage.sprite = panel;
        backImage.color = new Color(0f, 0f, 0f, 0.55f);
        RectTransform fill = NewRect("Fill", back, new Vector2(0f, 0f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        fill.anchorMin = Vector2.zero;
        fill.anchorMax = Vector2.one;
        fill.offsetMin = new Vector2(3f, 3f);
        fill.offsetMax = new Vector2(-3f, -3f);
        Image fillImage = fill.gameObject.AddComponent<Image>();
        fillImage.sprite = panel;
        fillImage.type = Image.Type.Filled;
        fillImage.fillMethod = Image.FillMethod.Horizontal;
        fillImage.fillOrigin = 0;
        fillImage.fillAmount = 1f;
        fillImage.color = color;
        return fillImage;
    }

    private static TouchButton MakeButton(Transform parent, string name, string label, Vector2 anchor, Vector2 position, float size, Color color)
    {
        RectTransform rect = NewRect(name, parent, anchor, new Vector2(0.5f, 0.5f), position, new Vector2(size, size));
        Image image = rect.gameObject.AddComponent<Image>();
        image.sprite = knob;
        image.color = new Color(color.r, color.g, color.b, 0.5f);
        TouchButton button = rect.gameObject.AddComponent<TouchButton>();
        Text text = MakeText("Label", rect, label, Mathf.RoundToInt(size * 0.22f), TextAnchor.MiddleCenter);
        Stretch(text.rectTransform);
        return button;
    }

    private static Text MakeText(string name, Transform parent, string content, int fontSize, TextAnchor anchor)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        Text text = go.AddComponent<Text>();
        text.font = font;
        text.text = content;
        text.fontSize = fontSize;
        text.fontStyle = FontStyle.Bold;
        text.alignment = anchor;
        text.color = Color.white;
        text.raycastTarget = false;
        return text;
    }

    private static RectTransform NewRect(string name, Transform parent, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        RectTransform rect = (RectTransform)go.transform;
        SetRect(rect, anchor, pivot, position, size);
        return rect;
    }

    private static void SetRect(RectTransform rect, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
    {
        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.pivot = pivot;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }

    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    private static void SetRefs(Object target, params (string field, Object value)[] refs)
    {
        SerializedObject so = new SerializedObject(target);
        for (int i = 0; i < refs.Length; i++)
        {
            SerializedProperty property = so.FindProperty(refs[i].field);
            if (property == null) Debug.LogError("Prototype: field '" + refs[i].field + "' not found on " + target.GetType().Name);
            else property.objectReferenceValue = refs[i].value;
        }
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void DestroyByName(string name)
    {
        GameObject go = GameObject.Find(name);
        while (go)
        {
            Object.DestroyImmediate(go);
            go = GameObject.Find(name);
        }
    }
}
#endif
