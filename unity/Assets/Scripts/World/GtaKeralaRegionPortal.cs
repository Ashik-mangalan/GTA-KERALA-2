using UnityEngine;

/// <summary>Trigger gate that requests a region transition from the world streamer.</summary>
[RequireComponent(typeof(BoxCollider))]
public class GtaKeralaRegionPortal : MonoBehaviour
{
    [SerializeField] private string destinationScene;
    [SerializeField] private Vector3 destinationSpawn = new Vector3(0f, 1f, 0f);
    private bool used;

    public void Configure(string sceneName, Vector3 spawn)
    {
        destinationScene = sceneName;
        destinationSpawn = spawn;
        BoxCollider trigger = GetComponent<BoxCollider>();
        trigger.isTrigger = true;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (used) return;
        GtaKeralaPlayerController player = other.GetComponentInParent<GtaKeralaPlayerController>();
        if (!player)
        {
            GtaKeralaVehicle enteringVehicle = other.GetComponentInParent<GtaKeralaVehicle>();
            if (!enteringVehicle) return;
            player = FindFirstObjectByType<GtaKeralaPlayerController>();
            if (!player || player.CurrentVehicle != enteringVehicle) return;
        }

        GtaKeralaWorldStreamer streamer = FindFirstObjectByType<GtaKeralaWorldStreamer>();
        if (!streamer || streamer.IsLoading) return;
        used = true;
        streamer.TravelTo(destinationScene, destinationSpawn);
    }
}