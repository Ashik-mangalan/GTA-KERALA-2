using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public class GtaKeralaWantedSystem : MonoBehaviour
{
    [SerializeField, Range(1, 5)] int maximumWantedLevel = 5;
    [SerializeField, Min(5f)] float clearDelay = 28f;
    [SerializeField, Min(5f)] float levelDecayInterval = 16f;
    [SerializeField] GtaKeralaPlayerController player;

    readonly List<GtaKeralaPoliceAgent> policeUnits = new List<GtaKeralaPoliceAgent>();
    int wantedLevel;
    float lastIncidentTime = -1000f;
    float nextDecayTime;
    Text wantedText;

    public int WantedLevel => wantedLevel;

    void Awake()
    {
        player = player ? player : FindFirstObjectByType<GtaKeralaPlayerController>();
        BuildWantedHud();
    }

    void Update()
    {
        if (!player) player = FindFirstObjectByType<GtaKeralaPlayerController>();
        UpdateWantedHud();
        UpdatePoliceTargets();

        if (wantedLevel <= 0 || Time.time - lastIncidentTime < clearDelay) return;
        if (Time.time >= nextDecayTime)
        {
            wantedLevel = Mathf.Max(0, wantedLevel - 1);
            nextDecayTime = Time.time + levelDecayInterval;
            RefreshPoliceCount();
        }
    }

    public void ReportIncident(string reason)
    {
        if (Time.time - lastIncidentTime < 2.5f) return;
        lastIncidentTime = Time.time;
        wantedLevel = Mathf.Clamp(wantedLevel + 1, 0, maximumWantedLevel);
        nextDecayTime = Time.time + clearDelay + levelDecayInterval;
        RefreshPoliceCount();
        Debug.Log("GTA KERALA wanted level " + wantedLevel + ": " + reason);
    }

    void RefreshPoliceCount()
    {
        int desired = wantedLevel <= 0 ? 0 : (wantedLevel >= 3 ? 2 : 1);
        for (int i = policeUnits.Count - 1; i >= 0; i--)
        {
            if (!policeUnits[i]) policeUnits.RemoveAt(i);
        }

        while (policeUnits.Count > desired)
        {
            int last = policeUnits.Count - 1;
            if (policeUnits[last]) Destroy(policeUnits[last].gameObject);
            policeUnits.RemoveAt(last);
        }

        while (policeUnits.Count < desired && player)
            policeUnits.Add(CreatePoliceUnit(policeUnits.Count));
    }

    GtaKeralaPoliceAgent CreatePoliceUnit(int index)
    {
        Vector3 forward = player.transform.forward;
        Vector3 right = player.transform.right;
        Vector3 spawn = player.transform.position - forward * (30f + index * 8f) + right * (12f * (index == 0 ? 1f : -1f));
        spawn.y = 0.15f;

        GameObject police = new GameObject("Malavara Police Patrol " + (index + 1));
        police.transform.position = spawn;
        Rigidbody body = police.AddComponent<Rigidbody>();
        body.mass = 1250f;
        body.interpolation = RigidbodyInterpolation.Interpolate;
        body.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
        BoxCollider collider = police.AddComponent<BoxCollider>();
        collider.center = new Vector3(0f, 0.72f, 0f);
        collider.size = new Vector3(1.95f, 1.25f, 4.25f);

        CreatePart(police.transform, "Patrol Body", new Vector3(0f, 0.65f, 0f),
            new Vector3(1.9f, 0.65f, 4.1f), new Color(0.88f, 0.9f, 0.94f));
        CreatePart(police.transform, "Blue Side Stripe", new Vector3(0f, 0.85f, 0f),
            new Vector3(1.93f, 0.16f, 3.7f), new Color(0.05f, 0.18f, 0.48f));
        CreatePart(police.transform, "Cabin", new Vector3(0f, 1.25f, -0.35f),
            new Vector3(1.5f, 0.72f, 1.85f), new Color(0.08f, 0.16f, 0.27f));
        CreatePart(police.transform, "Lightbar", new Vector3(0f, 1.68f, -0.25f),
            new Vector3(0.95f, 0.12f, 0.3f), new Color(0.12f, 0.35f, 1f));
        CreatePart(police.transform, "Blue Emergency Light", new Vector3(-0.32f, 1.76f, -0.25f),
            new Vector3(0.28f, 0.1f, 0.22f), new Color(0.05f, 0.2f, 1f));
        CreatePart(police.transform, "Red Emergency Light", new Vector3(0.32f, 1.76f, -0.25f),
            new Vector3(0.28f, 0.1f, 0.22f), new Color(1f, 0.08f, 0.06f));
        for (int side = -1; side <= 1; side += 2)
        {
            for (int axle = -1; axle <= 1; axle += 2)
                CreatePart(police.transform, "Wheel", new Vector3(side * 0.98f, 0.35f, axle * 1.28f),
                    new Vector3(0.28f, 0.55f, 0.55f), new Color(0.07f, 0.07f, 0.08f));
        }

        GtaKeralaPoliceAgent agent = police.AddComponent<GtaKeralaPoliceAgent>();
        agent.Initialize(player.transform);
        return agent;
    }

    void CreatePart(Transform parent, string partName, Vector3 localPosition, Vector3 scale, Color color)
    {
        GameObject part = GameObject.CreatePrimitive(PrimitiveType.Cube);
        part.name = partName;
        part.transform.SetParent(parent, false);
        part.transform.localPosition = localPosition;
        part.transform.localScale = scale;
        Collider partCollider = part.GetComponent<Collider>();
        if (partCollider) Destroy(partCollider);
        Renderer renderer = part.GetComponent<Renderer>();
        if (renderer) renderer.material.color = color;
    }

    void UpdatePoliceTargets()
    {
        Transform target = player ? (player.CurrentVehicle ? player.CurrentVehicle.transform : player.transform) : null;
        for (int i = 0; i < policeUnits.Count; i++)
            if (policeUnits[i]) policeUnits[i].SetTarget(target);
    }

    void BuildWantedHud()
    {
        GameObject canvasObject = new GameObject("GTA KERALA Wanted HUD");
        Canvas canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 22;
        CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        canvasObject.AddComponent<GraphicRaycaster>();

        GameObject labelObject = new GameObject("Wanted Level");
        labelObject.transform.SetParent(canvasObject.transform, false);
        RectTransform rect = labelObject.AddComponent<RectTransform>();
        rect.anchorMin = new Vector2(1f, 1f);
        rect.anchorMax = new Vector2(1f, 1f);
        rect.pivot = new Vector2(1f, 1f);
        rect.anchoredPosition = new Vector2(-36f, -32f);
        rect.sizeDelta = new Vector2(360f, 60f);
        wantedText = labelObject.AddComponent<Text>();
        wantedText.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        wantedText.fontSize = 34;
        wantedText.fontStyle = FontStyle.Bold;
        wantedText.alignment = TextAnchor.MiddleRight;
        wantedText.color = new Color(1f, 0.82f, 0.22f);
        wantedText.raycastTarget = false;
    }

    void UpdateWantedHud()
    {
        if (!wantedText) return;
        wantedText.text = wantedLevel <= 0 ? string.Empty : "WANTED  " + new string('★', wantedLevel);
    }

    void OnDisable()
    {
        for (int i = 0; i < policeUnits.Count; i++)
            if (policeUnits[i]) Destroy(policeUnits[i].gameObject);
        policeUnits.Clear();
    }
}