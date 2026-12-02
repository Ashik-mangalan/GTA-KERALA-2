using UnityEngine;

[RequireComponent(typeof(Collider))]
public class GtaKeralaMissionTrigger : MonoBehaviour
{
    [SerializeField] string missionId = "veyrapuram_first_visit";
    [SerializeField] GtaKeralaMissionManager missionManager;
    [SerializeField] bool completeOnArrival = true;

    public bool IsCurrentObjective => missionManager && !missionManager.IsMissionCompleted &&
        missionManager.ActiveMissionId == missionId;

    public void Configure(string id, GtaKeralaMissionManager manager, bool completeWhenPlayerArrives = true)
    {
        missionId = id;
        missionManager = manager;
        completeOnArrival = completeWhenPlayerArrives;
    }

    void Awake()
    {
        if (!missionManager) missionManager = FindFirstObjectByType<GtaKeralaMissionManager>();
        Collider trigger = GetComponent<Collider>();
        trigger.isTrigger = true;
    }

    void Start()
    {
        RefreshState();
    }

    public void RefreshState()
    {
        if (!missionManager) missionManager = FindFirstObjectByType<GtaKeralaMissionManager>();
        if (!missionManager) return;

        bool isCurrentObjective = !missionManager.IsMissionCompleted &&
            missionManager.ActiveMissionId == missionId;
        if (gameObject.activeSelf != isCurrentObjective)
            gameObject.SetActive(isCurrentObjective);
    }

    void OnTriggerEnter(Collider other)
    {
        if (!completeOnArrival) return;
        GtaKeralaPlayerController player = other.GetComponentInParent<GtaKeralaPlayerController>();
        if (!player || !missionManager) return;

        missionManager.CompleteActiveMission(missionId);
    }
}
