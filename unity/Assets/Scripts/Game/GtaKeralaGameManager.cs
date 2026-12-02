using System;
using System.IO;
using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public class GtaKeralaGameManager : MonoBehaviour
{
    public static GtaKeralaGameManager Instance { get; private set; }

    [SerializeField] GtaKeralaPlayerController player;
    [SerializeField] GtaKeralaMissionManager missions;
    [SerializeField] GtaKeralaEnvironmentController environment;
    [SerializeField] GtaKeralaWorldStreamer worldStreamer;
    [SerializeField] int startingCash = 250;

    int cash;
    int snacks;
    int health = 100;
    Text statusText;
    Text missionText;
    string feedback;
    float feedbackUntil;

    [Serializable]
    class SaveData
    {
        public int version = 6;
        public string regionScene;
        public float px, py, pz;
        public float yaw;
        public int cash;
        public int snacks;
        public int health;
        public bool vehicleStateSaved;
        public float vehicleFuel;
        public float vehicleCondition;
        public float timeOfDay;
        public int weather;
        public bool missionCompleted;
        public int missionProgress;
        public bool cashPickupCollected;
    }

    public int Cash => cash;
    public int Snacks => snacks;
    public int Health => health;
    public string SavePath => Path.Combine(Application.persistentDataPath, "gta_kerala_save.json");

    void Awake()
    {
        if (Instance && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        player = player ? player : FindFirstObjectByType<GtaKeralaPlayerController>();
        missions = missions ? missions : FindFirstObjectByType<GtaKeralaMissionManager>();
        environment = environment ? environment : FindFirstObjectByType<GtaKeralaEnvironmentController>();
        worldStreamer = worldStreamer ? worldStreamer : FindFirstObjectByType<GtaKeralaWorldStreamer>();
        cash = Mathf.Max(0, startingCash);
        BuildHud();
    }

    void Update()
    {
        if (statusText)
        {
            string status = "MALAVARA   ₹" + cash.ToString("N0") + "   SNACKS " + snacks + "   HP " + health + "%"+
                "   " + (environment ? environment.WeatherName : "CLEAR");
            if (player && player.CurrentVehicle)
                status += "   FUEL " + Mathf.RoundToInt(player.CurrentVehicle.FuelPercent) + "%" +
                    "   VEH " + Mathf.RoundToInt(player.CurrentVehicle.ConditionPercent) + "%";
            if (Time.unscaledTime < feedbackUntil && !string.IsNullOrEmpty(feedback))
                status += "   •   " + feedback;
            statusText.text = status;
        }

        if (missionText)
            missionText.text = missions ? missions.HudText : "MISSION SYSTEM READY";
    }

    void BuildHud()
    {
        if (GameObject.Find("GTA KERALA Status HUD")) return;

        GameObject canvasObject = new GameObject("GTA KERALA Status HUD");
        Canvas canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 18;
        CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        canvasObject.AddComponent<GraphicRaycaster>();

        statusText = CreateHudText(canvasObject.transform, "Status", new Vector2(26f, -24f),
            new Vector2(1260f, 48f), 25, TextAnchor.MiddleLeft);
        missionText = CreateHudText(canvasObject.transform, "Mission", new Vector2(26f, -76f),
            new Vector2(1000f, 72f), 21, TextAnchor.UpperLeft);
    }

    Text CreateHudText(Transform parent, string objectName, Vector2 position, Vector2 size,
        int fontSize, TextAnchor alignment)
    {
        GameObject go = new GameObject(objectName);
        go.transform.SetParent(parent, false);
        RectTransform rect = go.AddComponent<RectTransform>();
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        Text text = go.AddComponent<Text>();
        text.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        text.fontSize = fontSize;
        text.fontStyle = FontStyle.Bold;
        text.alignment = alignment;
        text.color = Color.white;
        text.raycastTarget = false;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        return text;
    }

    public void AddCash(int amount)
    {
        cash = Mathf.Clamp(cash + amount, 0, 99999999);
        ShowFeedback(amount >= 0 ? "₹" + amount + " COLLECTED" : "CASH UPDATED");
    }

    public bool TrySpendCash(int amount, string purpose)
    {
        amount = Mathf.Max(0, amount);
        if (cash < amount)
        {
            ShowFeedback("NOT ENOUGH CASH");
            return false;
        }
        cash -= amount;
        ShowFeedback(purpose + "  •  ₹" + amount);
        return true;
    }

    public void HealPlayer(int amount)
    {
        int before = health;
        health = Mathf.Clamp(health + Mathf.Max(0, amount), 0, 100);
        ShowFeedback(health > before ? "HEALTH RESTORED  •  " + health + "%" : "HEALTH ALREADY FULL");
    }

    public bool UseSnack()
    {
        if (snacks <= 0) { ShowFeedback("NO SNACKS IN INVENTORY"); return false; }
        if (health >= 100) { ShowFeedback("HEALTH ALREADY FULL"); return false; }
        snacks--;
        HealPlayer(25);
        ShowFeedback("SNACK USED  •  HEALTH " + health + "%");
        return true;
    }

    public void TakeDamage(int amount)
    {
        health = Mathf.Clamp(health - Mathf.Max(0, amount), 0, 100);
        ShowFeedback("HEALTH " + health + "%");
        if (health == 0)
        {
            health = 100;
            if (player) player.TeleportTo(new Vector3(0f, 1f, -3f), Quaternion.identity);
            ShowFeedback("YOU RECOVERED  •  HEALTH RESTORED", 4f);
        }
    }

    public bool TryBuySnack(int price)
    {
        if (snacks >= 999)
        {
            ShowFeedback("SNACK INVENTORY FULL");
            return false;
        }
        if (!TrySpendCash(price, "SNACK PURCHASED")) return false;
        snacks = Mathf.Min(snacks + 1, 999);
        ShowFeedback("SNACK PURCHASED  •  SNACKS " + snacks);
        return true;
    }

    public void SaveGame()
    {
        if (!player) player = FindFirstObjectByType<GtaKeralaPlayerController>();
        if (!player)
        {
            ShowFeedback("SAVE FAILED: PLAYER NOT FOUND");
            return;
        }

        Vector3 position = player.SavePosition;
        Quaternion rotation = player.SaveRotation;
        SaveData data = new SaveData
        {
            px = position.x,
            py = position.y,
            pz = position.z,
            yaw = rotation.eulerAngles.y,
            cash = cash,
            snacks = snacks,
            health = health,
            vehicleStateSaved = player.CurrentVehicle != null,
            vehicleFuel = player.CurrentVehicle ? player.CurrentVehicle.FuelPercent : 100f,
            vehicleCondition = player.CurrentVehicle ? player.CurrentVehicle.ConditionPercent : 100f,
            timeOfDay = environment ? environment.TimeOfDay : 0.35f,
            weather = environment ? (int)environment.Weather : 0,
            missionCompleted = missions && missions.IsMissionCompleted,
            missionProgress = missions ? missions.CompletedMissionCount : 0,
            cashPickupCollected = FindFirstObjectByType<GtaKeralaCashPickup>() &&
                FindFirstObjectByType<GtaKeralaCashPickup>().IsCollected,
            regionScene = worldStreamer ? worldStreamer.CurrentRegionScene : "GTAKerala_Prototype"
        };

        try
        {
            File.WriteAllText(SavePath, JsonUtility.ToJson(data, true));
            ShowFeedback("GAME SAVED");
            Debug.Log("GTA KERALA save written to: " + SavePath);
        }
        catch (Exception exception)
        {
            Debug.LogError("GTA KERALA save failed: " + exception);
            ShowFeedback("SAVE FAILED");
        }
    }

    public void LoadGame()
    {
        if (!File.Exists(SavePath))
        {
            ShowFeedback("NO SAVE FILE");
            return;
        }

        try
        {
            SaveData data = JsonUtility.FromJson<SaveData>(File.ReadAllText(SavePath));
            if (data == null || (data.version < 1 || data.version > 6))
            {
                ShowFeedback("SAVE FILE NOT SUPPORTED");
                return;
            }

            if (!player) player = FindFirstObjectByType<GtaKeralaPlayerController>();
            if (player)
            {
                Vector3 savedPosition = new Vector3(data.px, data.py, data.pz);
                Quaternion savedRotation = Quaternion.Euler(0f, data.yaw, 0f);
                if (data.version >= 6 && !string.IsNullOrEmpty(data.regionScene))
                {
                    if (!worldStreamer) worldStreamer = FindFirstObjectByType<GtaKeralaWorldStreamer>();
                    if (worldStreamer) worldStreamer.TravelTo(data.regionScene, savedPosition, savedRotation);
                    else player.TeleportTo(savedPosition, savedRotation);
                }
                else
                {
                    if (worldStreamer && worldStreamer.CurrentRegionScene != "GTAKerala_Prototype")
                        worldStreamer.TravelTo("GTAKerala_Prototype", savedPosition, savedRotation);
                    else
                        player.TeleportTo(savedPosition, savedRotation);
                }
                if (data.version >= 4 && data.vehicleStateSaved)
                    player.RestoreNearbyVehicleState(data.vehicleFuel, data.vehicleCondition);
            }

            cash = Mathf.Max(0, data.cash);
            snacks = data.version >= 3 ? Mathf.Clamp(data.snacks, 0, 999) : 0;
            health = data.version >= 5 ? Mathf.Clamp(data.health, 1, 100) : 100;
            if (environment)
            {
                environment.SetTimeOfDay(data.timeOfDay);
                environment.SetWeather(data.weather);
            }
            if (missions) missions.RestoreProgress(data.version >= 2 ? data.missionProgress : (data.missionCompleted ? 1 : 0));
            GtaKeralaCashPickup pickup = FindFirstObjectByType<GtaKeralaCashPickup>();
            if (pickup) pickup.RestoreCollected(data.cashPickupCollected);

            ShowFeedback("GAME LOADED");
        }
        catch (Exception exception)
        {
            Debug.LogError("GTA KERALA load failed: " + exception);
            ShowFeedback("LOAD FAILED");
        }
    }

    public void ShowLocationMessage(string message)
    {
        ShowFeedback(message, 4f);
    }

    void ShowFeedback(string message, float duration = 2.5f)
    {
        feedback = message;
        feedbackUntil = Time.unscaledTime + duration;
    }

    void OnApplicationPause(bool paused)
    {
        if (paused && player) SaveGame();
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }
}
