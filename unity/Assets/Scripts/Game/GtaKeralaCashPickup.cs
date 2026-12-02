using UnityEngine;

[RequireComponent(typeof(Collider))]
public class GtaKeralaCashPickup : MonoBehaviour
{
    [SerializeField, Min(1)] int value = 100;
    bool collected;
    Collider pickupCollider;
    Renderer[] visualRenderers;

    public bool IsCollected => collected;

    void Awake()
    {
        pickupCollider = GetComponent<Collider>();
        pickupCollider.isTrigger = true;
        visualRenderers = GetComponentsInChildren<Renderer>();
        ApplyCollectedState();
    }

    void OnTriggerEnter(Collider other)
    {
        if (collected) return;
        if (!other.GetComponentInParent<GtaKeralaPlayerController>()) return;

        GtaKeralaGameManager manager = GtaKeralaGameManager.Instance;
        if (!manager) return;

        collected = true;
        ApplyCollectedState();
        manager.AddCash(value);
    }

    public void RestoreCollected(bool value)
    {
        collected = value;
        ApplyCollectedState();
    }

    void ApplyCollectedState()
    {
        if (pickupCollider) pickupCollider.enabled = !collected;
        if (visualRenderers == null) return;
        foreach (Renderer visual in visualRenderers)
            if (visual) visual.enabled = !collected;
    }
}
