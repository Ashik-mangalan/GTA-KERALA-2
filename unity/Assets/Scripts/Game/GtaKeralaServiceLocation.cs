using UnityEngine;

public enum GtaKeralaServiceType
{
    Information,
    Market,
    Fuel,
    Workshop
}

[RequireComponent(typeof(SphereCollider), typeof(Rigidbody))]
public class GtaKeralaServiceLocation : MonoBehaviour
{
    [SerializeField] string serviceName = "Local Service";
    [TextArea, SerializeField] string interactionMessage = "Welcome.";
    [SerializeField] GtaKeralaServiceType serviceType;
    GtaKeralaPlayerController nearbyPlayer;

    public void Configure(string title, string message, GtaKeralaServiceType type)
    {
        serviceName = title;
        interactionMessage = message;
        serviceType = type;
    }

    void Awake()
    {
        SphereCollider range = GetComponent<SphereCollider>();
        range.isTrigger = true;
        range.radius = Mathf.Max(range.radius, 3.5f);
        Rigidbody body = GetComponent<Rigidbody>();
        body.isKinematic = true;
        body.useGravity = false;
    }

    void OnTriggerEnter(Collider other)
    {
        GtaKeralaPlayerController player = other.GetComponentInParent<GtaKeralaPlayerController>();
        if (!player)
        {
            GtaKeralaPlayerController candidate = FindFirstObjectByType<GtaKeralaPlayerController>();
            if (candidate && candidate.IsInVehicle && candidate.transform.root == other.transform.root)
                player = candidate;
        }
        if (!player) return;
        nearbyPlayer = player;
        player.SetNearbyService(this);
    }

    void OnTriggerExit(Collider other)
    {
        GtaKeralaPlayerController player = other.GetComponentInParent<GtaKeralaPlayerController>();
        if (!player)
        {
            GtaKeralaPlayerController candidate = FindFirstObjectByType<GtaKeralaPlayerController>();
            if (candidate && candidate.IsInVehicle && candidate.transform.root == other.transform.root)
                player = candidate;
        }
        if (!player || nearbyPlayer != player) return;
        player.SetNearbyService(null);
        nearbyPlayer = null;
    }

    public void Interact()
    {
        if (!nearbyPlayer) return;
        GtaKeralaGameManager manager = GtaKeralaGameManager.Instance;
        switch (serviceType)
        {
            case GtaKeralaServiceType.Information:
                if (manager) manager.HealPlayer(100);
                ShowMessage("Clinic services available. Health restored.");
                break;

            case GtaKeralaServiceType.Market:
                if (manager) manager.TryBuySnack(25);
                break;

            case GtaKeralaServiceType.Fuel:
            {
                GtaKeralaVehicle vehicle = nearbyPlayer.FindNearbyServiceVehicle();
                if (!vehicle)
                {
                    ShowMessage("Park a vehicle beside the fuel pump to refuel.");
                    return;
                }
                int fuelNeeded = Mathf.CeilToInt(100f - vehicle.FuelPercent);
                if (fuelNeeded <= 0)
                {
                    ShowMessage("Fuel tank is already full.");
                    return;
                }
                int fuelCost = Mathf.Max(1, Mathf.CeilToInt(fuelNeeded * 0.4f));
                if (manager && !manager.TrySpendCash(fuelCost, "FUEL PURCHASED")) return;
                vehicle.Refuel();
                ShowMessage("Vehicle refuelled. Fuel: 100%.");
                break;
            }

            case GtaKeralaServiceType.Workshop:
            {
                GtaKeralaVehicle vehicle = nearbyPlayer.FindNearbyServiceVehicle();
                if (!vehicle)
                {
                    ShowMessage("Bring a vehicle to the workshop service bay.");
                    return;
                }
                int damage = Mathf.CeilToInt(100f - vehicle.ConditionPercent);
                if (damage <= 0)
                {
                    ShowMessage("Vehicle condition is already perfect.");
                    return;
                }
                int repairCost = Mathf.Max(1, Mathf.CeilToInt(damage * 0.5f));
                if (manager && !manager.TrySpendCash(repairCost, "REPAIR PAID")) return;
                vehicle.Repair();
                ShowMessage("Vehicle serviced. Condition: 100%.");
                break;
            }

            default:
                ShowMessage(interactionMessage);
                break;
        }
    }

    void ShowMessage(string message)
    {
        string fullMessage = serviceName.ToUpperInvariant() + " — " + message;
        if (GtaKeralaGameManager.Instance)
            GtaKeralaGameManager.Instance.ShowLocationMessage(fullMessage);
        else
            Debug.Log(fullMessage);
    }

    void OnDisable()
    {
        if (nearbyPlayer) nearbyPlayer.SetNearbyService(null);
        nearbyPlayer = null;
    }
}
