using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[DisallowMultipleComponent]
public class GtaKeralaMobileHud : MonoBehaviour
{
    [SerializeField] GtaKeralaPlayerController player;
    [SerializeField] GtaKeralaFollowCamera followCamera;
    [SerializeField] bool showInEditor = true;
    Text interactLabel;

    void Awake()
    {
        if (!player) player = GetComponent<GtaKeralaPlayerController>();
        if (!followCamera && Camera.main) followCamera = Camera.main.GetComponent<GtaKeralaFollowCamera>();
        if (!player || !followCamera)
        {
            Debug.LogWarning("GTA KERALA Mobile HUD needs a player controller and follow camera.");
            enabled = false;
            return;
        }
#if !UNITY_EDITOR
        BuildHud();
#else
        if (showInEditor) BuildHud();
#endif
    }

    void Update()
    {
        if (interactLabel && player)
            interactLabel.text = player.HasNearbyNpc ? "TALK" :
                (player.HasNearbyService ? "USE" : (player.IsInVehicle ? "EXIT" : "ENTER"));
    }

    void BuildHud()
    {
        if (GameObject.Find("GTA KERALA Mobile HUD")) return;
        GameObject canvasObject = new GameObject("GTA KERALA Mobile HUD");
        Canvas canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 20;
        CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        canvasObject.AddComponent<GraphicRaycaster>();

        EventSystem eventSystem = FindFirstObjectByType<EventSystem>();
        if (!eventSystem)
        {
            GameObject eventObject = new GameObject("EventSystem");
            eventSystem = eventObject.AddComponent<EventSystem>();
        }
        if (!eventSystem.GetComponent<BaseInputModule>())
            eventSystem.gameObject.AddComponent<StandaloneInputModule>();

        RectTransform root = canvasObject.GetComponent<RectTransform>();
        CreateLookArea(root);
        CreateJoystick(root);
        CreateActionButton(root, "RUN", new Vector2(1f, 0f), new Vector2(-245f, 175f), new Vector2(132f, 132f), false, false);
        CreateActionButton(root, "JUMP", new Vector2(1f, 0f), new Vector2(-105f, 95f), new Vector2(112f, 112f), true, false);
        CreateActionButton(root, "ENTER", new Vector2(1f, 0f), new Vector2(-105f, 245f), new Vector2(112f, 92f), false, true);
        CreateUtilityButton(root, "SAVE", new Vector2(0f, 1f), new Vector2(170f, -185f), new Vector2(125f, 58f),
            () => { GtaKeralaGameManager manager = FindFirstObjectByType<GtaKeralaGameManager>(); if (manager) manager.SaveGame(); });
        CreateUtilityButton(root, "LOAD", new Vector2(0f, 1f), new Vector2(310f, -185f), new Vector2(125f, 58f),
            () => { GtaKeralaGameManager manager = FindFirstObjectByType<GtaKeralaGameManager>(); if (manager) manager.LoadGame(); });
        CreateUtilityButton(root, "PAUSE", new Vector2(0f, 1f), new Vector2(450f, -185f), new Vector2(125f, 58f),
            () => { GtaKeralaPauseMenu menu = FindFirstObjectByType<GtaKeralaPauseMenu>(); if (menu) menu.TogglePause(); });
        CreateUtilityButton(root, "MAP", new Vector2(0f, 1f), new Vector2(590f, -185f), new Vector2(125f, 58f),
            () => { GtaKeralaWorldMap map = FindFirstObjectByType<GtaKeralaWorldMap>(); if (map) map.ToggleMap(); });
        CreateUtilityButton(root, "SNACK", new Vector2(0f, 1f), new Vector2(730f, -185f), new Vector2(125f, 58f),
            () => { GtaKeralaGameManager manager = FindFirstObjectByType<GtaKeralaGameManager>(); if (manager) manager.UseSnack(); });
    }

    void CreateLookArea(RectTransform root)
    {
        GameObject go = new GameObject("Right Side Camera Look");
        go.transform.SetParent(root, false);
        RectTransform rt = go.AddComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.52f, 0.2f);
        rt.anchorMax = new Vector2(1f, 1f);
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        Image image = go.AddComponent<Image>();
        image.color = new Color(1f, 1f, 1f, 0.015f);
        image.raycastTarget = true;
        go.AddComponent<GtaKeralaTouchLookArea>().Initialize(followCamera);
    }

    void CreateJoystick(RectTransform root)
    {
        GameObject baseObject = CreatePanel("Movement Joystick", root, new Vector2(0f, 0f),
            new Vector2(175f, 175f), new Vector2(300f, 300f), new Color(0.03f, 0.06f, 0.09f, 0.48f));
        GameObject knob = CreatePanel("Joystick Knob", baseObject.transform as RectTransform,
            new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(126f, 126f), new Color(0.3f, 0.78f, 0.95f, 0.72f));
        baseObject.AddComponent<GtaKeralaVirtualJoystick>().Initialize(player, knob.GetComponent<RectTransform>());
    }

    void CreateActionButton(RectTransform root, string label, Vector2 anchor, Vector2 position,
        Vector2 size, bool jump, bool interact)
    {
        GameObject go = CreatePanel(label + " Button", root, anchor, position, size,
            new Color(0.04f, 0.12f, 0.17f, 0.72f));
        Text text = CreateButtonLabel(go.transform, label, jump ? 25 : 23);
        if (interact) interactLabel = text;
        go.AddComponent<GtaKeralaHoldButton>().Initialize(player, jump, interact);
    }

    void CreateUtilityButton(RectTransform root, string label, Vector2 anchor, Vector2 position, Vector2 size, Action action)
    {
        GameObject go = CreatePanel(label + " Button", root, anchor, position, size,
            new Color(0.02f, 0.10f, 0.15f, 0.86f));
        CreateButtonLabel(go.transform, label, 20);
        Button button = go.AddComponent<Button>();
        button.targetGraphic = go.GetComponent<Image>();
        button.onClick.AddListener(() =>
        {
            if (action != null) action.Invoke();
        });
    }

    Text CreateButtonLabel(Transform parent, string label, int fontSize)
    {
        Text text = new GameObject("Label").AddComponent<Text>();
        text.transform.SetParent(parent, false);
        text.rectTransform.anchorMin = Vector2.zero;
        text.rectTransform.anchorMax = Vector2.one;
        text.rectTransform.offsetMin = Vector2.zero;
        text.rectTransform.offsetMax = Vector2.zero;
        text.text = label;
        text.alignment = TextAnchor.MiddleCenter;
        text.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        text.fontSize = fontSize;
        text.fontStyle = FontStyle.Bold;
        text.color = Color.white;
        text.raycastTarget = false;
        return text;
    }

    GameObject CreatePanel(string name, RectTransform parent, Vector2 anchor, Vector2 position,
        Vector2 size, Color color)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        RectTransform rt = go.AddComponent<RectTransform>();
        rt.anchorMin = anchor;
        rt.anchorMax = anchor;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = position;
        rt.sizeDelta = size;
        Image image = go.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = true;
        return go;
    }
}
