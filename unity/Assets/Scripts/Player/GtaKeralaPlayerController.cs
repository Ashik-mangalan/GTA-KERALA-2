using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class GtaKeralaPlayerController : MonoBehaviour
{
    [SerializeField] float moveSpeed = 5f;
    [SerializeField] float runMultiplier = 1.6f;
    [SerializeField] float gravity = -20f;
    [SerializeField] Transform cameraTransform;
    [SerializeField] float vehicleSearchRadius = 3.2f;

    CharacterController controller;
    Vector2 moveInput;
    float verticalVelocity;
    bool runHeld;
    bool keyboardWasActive;
    GtaKeralaVehicle currentVehicle;
    GtaKeralaFollowCamera followCamera;
    GtaKeralaNpcInteraction nearbyNpc;
    GtaKeralaServiceLocation nearbyService;
    float nextCollisionDamageTime;

    public bool IsInVehicle => currentVehicle != null;
    public bool HasNearbyNpc => nearbyNpc != null;
    public bool HasNearbyService => nearbyService != null;
    public GtaKeralaVehicle CurrentVehicle => currentVehicle;
    public Vector3 SavePosition => currentVehicle ? currentVehicle.transform.position : transform.position;
    public Quaternion SaveRotation => currentVehicle ? currentVehicle.transform.rotation : transform.rotation;

    void Awake()
    {
        controller = GetComponent<CharacterController>();
        if (Camera.main)
        {
            if (!cameraTransform) cameraTransform = Camera.main.transform;
            followCamera = Camera.main.GetComponent<GtaKeralaFollowCamera>();
        }
    }

    void Update()
    {
#if UNITY_EDITOR || UNITY_STANDALONE
        if (currentVehicle)
        {
            if (Input.GetKeyDown(KeyCode.E)) InteractVehicle();
            if (Input.GetKeyDown(KeyCode.F)) InteractNearby();
            if (Input.GetKeyDown(KeyCode.H)) { GtaKeralaGameManager manager = GtaKeralaGameManager.Instance; if (manager) manager.UseSnack(); }
            return;
        }
#else
        if (currentVehicle) return;
#endif

#if UNITY_EDITOR || UNITY_STANDALONE
        Vector2 keyboard = Vector2.ClampMagnitude(new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical")), 1f);
        if (keyboard.sqrMagnitude > 0.01f)
        {
            moveInput = keyboard;
            keyboardWasActive = true;
        }
        else if (keyboardWasActive)
        {
            moveInput = Vector2.zero;
            keyboardWasActive = false;
        }
        bool keyboardRun = Input.GetKey(KeyCode.LeftShift);
        if (Input.GetKeyDown(KeyCode.E)) InteractVehicle();
        if (Input.GetKeyDown(KeyCode.F)) InteractNearby();
        if (Input.GetKeyDown(KeyCode.H)) { GtaKeralaGameManager manager = GtaKeralaGameManager.Instance; if (manager) manager.UseSnack(); }
#else
        bool keyboardRun = false;
#endif
        Vector3 forward = cameraTransform ? Vector3.ProjectOnPlane(cameraTransform.forward, Vector3.up).normalized : Vector3.forward;
        Vector3 right = cameraTransform ? Vector3.ProjectOnPlane(cameraTransform.right, Vector3.up).normalized : Vector3.right;
        Vector3 direction = Vector3.ClampMagnitude(forward * moveInput.y + right * moveInput.x, 1f);
        float speed = moveSpeed * ((runHeld || keyboardRun) ? runMultiplier : 1f);

        if (controller.isGrounded && verticalVelocity < 0f) verticalVelocity = -2f;
        verticalVelocity += gravity * Time.deltaTime;
        Vector3 velocity = direction * speed;
        velocity.y = verticalVelocity;
        controller.Move(velocity * Time.deltaTime);

        if (direction.sqrMagnitude > 0.01f)
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(direction), 12f * Time.deltaTime);
    }

    public void SetMoveInput(Vector2 value)
    {
        moveInput = Vector2.ClampMagnitude(value, 1f);
        if (currentVehicle) currentVehicle.SetDriveInput(moveInput);
    }

    public void SetRunHeld(bool value)
    {
        runHeld = value;
        if (currentVehicle) currentVehicle.SetBoostHeld(value);
    }

    public void RequestJump(float jumpHeight = 1.2f)
    {
        if (currentVehicle)
        {
            ExitVehicle();
            return;
        }
        if (controller.isGrounded) verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);
    }

    public void SetNearbyNpc(GtaKeralaNpcInteraction npc) { nearbyNpc = npc; }
    public void SetNearbyService(GtaKeralaServiceLocation service) { nearbyService = service; }

    public void InteractNearby()
    {
        if (nearbyNpc) nearbyNpc.Interact();
        else if (nearbyService) nearbyService.Interact();
        else InteractVehicle();
    }

    public GtaKeralaVehicle FindNearbyServiceVehicle(float radius = 6f)
    {
        if (currentVehicle) return currentVehicle;
        GtaKeralaVehicle nearest = null;
        float nearestDistance = radius;
        GtaKeralaVehicle[] vehicles = FindObjectsByType<GtaKeralaVehicle>(FindObjectsSortMode.None);
        for (int i = 0; i < vehicles.Length; i++)
        {
            GtaKeralaVehicle vehicle = vehicles[i];
            if (!vehicle || !vehicle.isActiveAndEnabled) continue;
            float distance = Vector3.Distance(transform.position, vehicle.transform.position);
            if (distance <= nearestDistance)
            {
                nearest = vehicle;
                nearestDistance = distance;
            }
        }
        return nearest;
    }

    public void RestoreNearbyVehicleState(float fuel, float condition)
    {
        GtaKeralaVehicle vehicle = FindNearbyServiceVehicle(10f);
        if (vehicle) vehicle.RestoreSavedState(fuel, condition);
    }

    void OnControllerColliderHit(ControllerColliderHit hit)
    {
        if (Time.time < nextCollisionDamageTime || !hit.collider) return;
        bool hitVehicle = hit.collider.GetComponentInParent<GtaKeralaTrafficAgent>() != null ||
            hit.collider.GetComponentInParent<GtaKeralaVehicle>() != null;
        if (!hitVehicle) return;
        nextCollisionDamageTime = Time.time + 1.25f;
        if (GtaKeralaGameManager.Instance) GtaKeralaGameManager.Instance.TakeDamage(8);
        GtaKeralaWantedSystem wanted = FindFirstObjectByType<GtaKeralaWantedSystem>();
        if (wanted && hit.collider.GetComponentInParent<GtaKeralaTrafficAgent>())
            wanted.ReportIncident("Traffic collision");
    }

    public void InteractVehicle()
    {
        if (currentVehicle)
        {
            ExitVehicle();
            return;
        }

        GtaKeralaVehicle nearest = null;
        float nearestDistance = vehicleSearchRadius;
        GtaKeralaVehicle[] vehicles = FindObjectsByType<GtaKeralaVehicle>(FindObjectsSortMode.None);
        foreach (GtaKeralaVehicle vehicle in vehicles)
        {
            if (!vehicle || !vehicle.isActiveAndEnabled) continue;
            float distance = Vector3.Distance(transform.position, vehicle.transform.position);
            if (distance <= nearestDistance)
            {
                nearest = vehicle;
                nearestDistance = distance;
            }
        }
        if (nearest) EnterVehicle(nearest);
    }

    void EnterVehicle(GtaKeralaVehicle vehicle)
    {
        if (!vehicle || currentVehicle) return;
        currentVehicle = vehicle;
        controller.enabled = false;
        transform.SetParent(vehicle.SeatTransform, false);
        transform.localPosition = Vector3.zero;
        transform.localRotation = Quaternion.identity;
        vehicle.SetDriver(this);
        if (followCamera) followCamera.target = vehicle.transform;
        moveInput = Vector2.zero;
    }

    void ExitVehicle()
    {
        if (!currentVehicle) return;
        GtaKeralaVehicle oldVehicle = currentVehicle;
        currentVehicle = null;
        oldVehicle.ClearDriver();
        transform.SetParent(null, true);
        transform.position = oldVehicle.ExitPosition;
        controller.enabled = true;
        verticalVelocity = -2f;
        if (followCamera) followCamera.target = transform;
        moveInput = Vector2.zero;
        oldVehicle.SetDriveInput(Vector2.zero);
    }

    public void TeleportTo(Vector3 position, Quaternion rotation)
    {
        if (currentVehicle) ExitVehicle();
        bool wasEnabled = controller && controller.enabled;
        if (controller) controller.enabled = false;
        transform.SetParent(null, true);
        transform.SetPositionAndRotation(position, rotation);
        if (controller) controller.enabled = wasEnabled;
        verticalVelocity = 0f;
        moveInput = Vector2.zero;
        if (followCamera) followCamera.target = transform;
    }
}
