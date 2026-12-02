using UnityEngine;

[RequireComponent(typeof(SphereCollider))]
public class GtaKeralaCheckpoint : MonoBehaviour
{
    [SerializeField] string checkpointName = "Old Town Checkpoint";
    bool activated;

    void Awake()
    {
        SphereCollider trigger = GetComponent<SphereCollider>();
        trigger.isTrigger = true;
    }

    void OnTriggerEnter(Collider other)
    {
        if (activated) return;
        GtaKeralaPlayerController player = other.GetComponentInParent<GtaKeralaPlayerController>();
        if (!player) return;

        GtaKeralaGameManager manager = FindFirstObjectByType<GtaKeralaGameManager>();
        if (!manager) return;

        activated = true;
        manager.SaveGame();
        Debug.Log("GTA KERALA checkpoint reached: " + checkpointName);
    }
}
