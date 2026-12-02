using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(SphereCollider))]
public class GtaKeralaNpcInteraction : MonoBehaviour
{
    [SerializeField] string npcName = "Ravi";
    [SerializeField] string[] dialogue =
    {
        "Welcome to Veyrapuram. First time here?",
        "Old Town is just ahead. The tea shop near the junction is a local favourite.",
        "The harbour road gets busy in the evening. Keep an eye on the signs."
    };

    public void Configure(string name, string[] lines, string missionToComplete = "")
    {
        npcName = name;
        if (lines != null && lines.Length > 0) dialogue = (string[])lines.Clone();
        missionIdToComplete = missionToComplete;
    }

    [SerializeField] string missionIdToComplete = "";
    GtaKeralaPlayerController nearbyPlayer;
    Canvas dialogueCanvas;
    Text dialogueText;
    int dialogueIndex;
    bool isTalking;

    void Awake()
    {
        SphereCollider range = GetComponent<SphereCollider>();
        range.isTrigger = true;
        if (range.radius < 2.5f) range.radius = 2.5f;
    }

    void OnTriggerEnter(Collider other)
    {
        GtaKeralaPlayerController player = other.GetComponentInParent<GtaKeralaPlayerController>();
        if (!player) return;
        nearbyPlayer = player;
        player.SetNearbyNpc(this);
    }

    void OnTriggerExit(Collider other)
    {
        GtaKeralaPlayerController player = other.GetComponentInParent<GtaKeralaPlayerController>();
        if (!player || nearbyPlayer != player) return;
        player.SetNearbyNpc(null);
        nearbyPlayer = null;
        CloseDialogue();
    }

    public void Interact()
    {
        if (!nearbyPlayer || dialogue == null || dialogue.Length == 0) return;
        if (!isTalking)
        {
            isTalking = true;
            dialogueIndex = 0;
            BuildDialoguePanel();
        }
        else
        {
            dialogueIndex++;
            if (dialogueIndex >= dialogue.Length)
            {
                if (!string.IsNullOrEmpty(missionIdToComplete))
                {
                    GtaKeralaMissionManager missions = FindFirstObjectByType<GtaKeralaMissionManager>();
                    if (missions && missions.CompleteActiveMission(missionIdToComplete) &&
                        GtaKeralaGameManager.Instance)
                        GtaKeralaGameManager.Instance.ShowLocationMessage("MISSION COMPLETE  •  " + npcName);
                }
                CloseDialogue();
                return;
            }
        }

        if (dialogueText)
            dialogueText.text = npcName.ToUpperInvariant() + "\n" + dialogue[dialogueIndex] + "\n\nTAP TALK TO CONTINUE";
    }

    void BuildDialoguePanel()
    {
        if (dialogueCanvas) return;
        GameObject root = new GameObject("GTA KERALA Dialogue");
        dialogueCanvas = root.AddComponent<Canvas>();
        dialogueCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        dialogueCanvas.sortingOrder = 35;
        CanvasScaler scaler = root.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        root.AddComponent<GraphicRaycaster>();

        GameObject panel = new GameObject("Dialogue Panel");
        panel.transform.SetParent(root.transform, false);
        RectTransform panelRect = panel.AddComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(0.2f, 0.04f);
        panelRect.anchorMax = new Vector2(0.8f, 0.24f);
        panelRect.offsetMin = Vector2.zero;
        panelRect.offsetMax = Vector2.zero;
        Image background = panel.AddComponent<Image>();
        background.color = new Color(0.015f, 0.045f, 0.065f, 0.92f);

        GameObject label = new GameObject("Dialogue Text");
        label.transform.SetParent(panel.transform, false);
        RectTransform textRect = label.AddComponent<RectTransform>();
        textRect.anchorMin = new Vector2(0.04f, 0.08f);
        textRect.anchorMax = new Vector2(0.96f, 0.92f);
        textRect.offsetMin = Vector2.zero;
        textRect.offsetMax = Vector2.zero;
        dialogueText = label.AddComponent<Text>();
        dialogueText.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        dialogueText.fontSize = 25;
        dialogueText.fontStyle = FontStyle.Bold;
        dialogueText.color = Color.white;
        dialogueText.alignment = TextAnchor.MiddleLeft;
        dialogueText.horizontalOverflow = HorizontalWrapMode.Wrap;
        dialogueText.verticalOverflow = VerticalWrapMode.Overflow;
        dialogueText.raycastTarget = false;
    }

    void CloseDialogue()
    {
        isTalking = false;
        if (dialogueCanvas) Destroy(dialogueCanvas.gameObject);
        dialogueCanvas = null;
        dialogueText = null;
    }

    void OnDisable()
    {
        if (nearbyPlayer) nearbyPlayer.SetNearbyNpc(null);
        nearbyPlayer = null;
        CloseDialogue();
    }
}
