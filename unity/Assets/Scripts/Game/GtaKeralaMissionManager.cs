using UnityEngine;

[DisallowMultipleComponent]
public class GtaKeralaMissionManager : MonoBehaviour
{
    [SerializeField] string[] missionIds = { "veyrapuram_first_visit" };
    [SerializeField] string[] missionTitles = { "A NEW START" };
    [SerializeField] string[] missionDescriptions = { "Reach the Old Town meeting point." };
    [SerializeField] int completedMissionCount;

    public string ActiveMissionId => HasActiveMission ? missionIds[completedMissionCount] : string.Empty;
    public bool IsMissionCompleted => !HasActiveMission;
    public int CompletedMissionCount => completedMissionCount;
    public int MissionCount => missionIds == null ? 0 : missionIds.Length;
    bool HasActiveMission => missionIds != null && missionTitles != null &&
        missionDescriptions != null && missionIds.Length > 0 &&
        missionIds.Length == missionTitles.Length &&
        missionIds.Length == missionDescriptions.Length &&
        completedMissionCount < missionIds.Length;

    public string HudText
    {
        get
        {
            if (!HasActiveMission)
                return "ALL MISSIONS COMPLETE  •  Veyrapuram is yours to explore";
            return "MISSION " + (completedMissionCount + 1) + "/" + missionIds.Length +
                "  •  " + missionTitles[completedMissionCount] + "  •  " +
                missionDescriptions[completedMissionCount];
        }
    }

    public void ConfigureMission(string id, string title, string description)
    {
        ConfigureMissionSequence(new[] { id }, new[] { title }, new[] { description });
    }

    public void ConfigureMissionSequence(string[] ids, string[] titles, string[] descriptions)
    {
        if (ids == null || titles == null || descriptions == null ||
            ids.Length == 0 || ids.Length != titles.Length || ids.Length != descriptions.Length)
        {
            Debug.LogError("GTA KERALA: Mission sequence arrays must be non-empty and have matching lengths.");
            return;
        }

        missionIds = (string[])ids.Clone();
        missionTitles = (string[])titles.Clone();
        missionDescriptions = (string[])descriptions.Clone();
        completedMissionCount = 0;
        RefreshTriggers();
    }

    public bool CompleteActiveMission(string requestedId)
    {
        if (!HasActiveMission || requestedId != ActiveMissionId) return false;

        completedMissionCount++;
        Debug.Log("GTA KERALA mission completed: " + requestedId);
        if (GtaKeralaGameManager.Instance) GtaKeralaGameManager.Instance.AddCash(150);
        RefreshTriggers();
        return true;
    }

    public void RestoreProgress(int completedCount)
    {
        completedMissionCount = Mathf.Clamp(completedCount, 0, MissionCount);
        RefreshTriggers();
    }

    void RefreshTriggers()
    {
        GtaKeralaMissionTrigger[] triggers = FindObjectsByType<GtaKeralaMissionTrigger>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (GtaKeralaMissionTrigger trigger in triggers)
            if (trigger) trigger.RefreshState();
    }
}
