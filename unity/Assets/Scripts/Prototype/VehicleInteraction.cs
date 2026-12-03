using System;
using UnityEngine;

namespace Prototype
{
    /// <summary>
    /// Lives on the player. Detects nearby <see cref="IDriveable"/> vehicles with a throttled overlap scan,
    /// raises <see cref="OnNearVehicleChanged"/> for UI prompts, and handles entering/exiting.
    /// This is an orchestrator: the only place that knows about player controller, camera and vehicle together.
    /// Mobile hook: call <see cref="RequestInteract"/> from an on-screen button. Editor: F key.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CharacterController))]
    public sealed class VehicleInteraction : MonoBehaviour
    {
        [Header("Player")]
        [SerializeField] private ThirdPersonController playerController;
        [SerializeField] private CharacterController characterController;
        [Tooltip("Renderers hidden while driving. Auto-collected from children when empty.")]
        [SerializeField] private Renderer[] playerRenderers;

        [Header("Camera")]
        [SerializeField] private ThirdPersonCamera followCamera;
        [Tooltip("Camera target while on foot. Defaults to this transform.")]
        [SerializeField] private Transform playerCameraTarget;
        [SerializeField, Min(0.5f)] private float onFootDistance = 5f;
        [SerializeField] private float onFootHeight = 1.6f;

        [Header("Detection")]
        [SerializeField, Min(0.5f)] private float enterRadius = 3.5f;
        [SerializeField, Min(0.02f)] private float scanInterval = 0.15f;
        [Tooltip("Layers scanned for vehicles.")]
        [SerializeField] private LayerMask vehicleMask = ~0;

        [Header("Exit Safety")]
        [Tooltip("Layers that block the player when exiting (walls, props, other cars).")]
        [SerializeField] private LayerMask blockingMask = ~0;
        [SerializeField, Min(0.1f)] private float groundProbeHeight = 1.2f;
        [SerializeField, Min(0.5f)] private float groundProbeDistance = 3f;
        [SerializeField, Min(0f)] private float exitClearance = 0.05f;

        [Header("Editor / Desktop Input")]
        [SerializeField] private bool enableKeyboard = true;
        [SerializeField] private KeyCode interactKey = KeyCode.F;

        /// <summary>Raised when a vehicle comes into / goes out of enter range (true = can enter).</summary>
        public event Action<bool> OnNearVehicleChanged;
        /// <summary>Raised after the player got into a vehicle.</summary>
        public event Action<IDriveable> OnVehicleEntered;
        /// <summary>Raised after the player got out of a vehicle.</summary>
        public event Action<IDriveable> OnVehicleExited;

        private const int BufferSize = 16;
        private readonly Collider[] overlapBuffer = new Collider[BufferSize];
        private Transform originalParent;
        private IDriveable nearVehicle;
        private IDriveable currentVehicle;
        private bool canEnter;
        private float nextScanTime;
        private bool valid;

        /// <summary>True while driving.</summary>
        public bool IsInVehicle => currentVehicle != null;
        /// <summary>Vehicle in range, or null.</summary>
        public IDriveable NearVehicle => nearVehicle;
        /// <summary>Vehicle being driven, or null.</summary>
        public IDriveable CurrentVehicle => currentVehicle;

        private void Awake()
        {
            if (!characterController) characterController = GetComponent<CharacterController>();
            if (!playerController) playerController = GetComponent<ThirdPersonController>();
            if (!followCamera && Camera.main) followCamera = Camera.main.GetComponent<ThirdPersonCamera>();
            if (!playerCameraTarget) playerCameraTarget = transform;
            if (playerRenderers == null || playerRenderers.Length == 0)
                playerRenderers = GetComponentsInChildren<Renderer>(true);
            originalParent = transform.parent;

            valid = characterController && playerController;
            if (!valid)
            {
                Debug.LogError("VehicleInteraction needs a CharacterController and ThirdPersonController. Disabling.", this);
                enabled = false;
                return;
            }
            if (!followCamera)
                Debug.LogWarning("VehicleInteraction: no ThirdPersonCamera found; the camera will not follow vehicles.", this);
        }

        // ---------- Public API (mobile button hook) ----------

        /// <summary>Enter the nearest vehicle, or exit the current one.</summary>
        public void RequestInteract()
        {
            if (!valid) return;
            if (currentVehicle != null) Exit();
            else if (nearVehicle != null) Enter(nearVehicle);
        }

        // ---------- Update ----------

        private void Update()
        {
            if (!valid) return;
#if UNITY_EDITOR || UNITY_STANDALONE
            if (enableKeyboard && Input.GetKeyDown(interactKey)) RequestInteract();
#endif
            if (currentVehicle != null) return;
            if (Time.time < nextScanTime) return;
            nextScanTime = Time.time + scanInterval;
            ScanForVehicles();
        }

        private void ScanForVehicles()
        {
            Vector3 origin = transform.position;
            int count = Physics.OverlapSphereNonAlloc(origin, enterRadius, overlapBuffer, vehicleMask, QueryTriggerInteraction.Ignore);
            IDriveable best = null;
            float bestSqr = float.MaxValue;
            for (int i = 0; i < count; i++)
            {
                if (!DriveableRegistry.TryGetOwner(overlapBuffer[i], out IDriveable vehicle)) continue;
                if (vehicle.IsOccupied) continue;
                float sqr = (vehicle.VehicleTransform.position - origin).sqrMagnitude;
                if (sqr < bestSqr)
                {
                    bestSqr = sqr;
                    best = vehicle;
                }
            }
            SetNearVehicle(best);
        }

        private void SetNearVehicle(IDriveable vehicle)
        {
            nearVehicle = vehicle;
            bool can = vehicle != null;
            if (can == canEnter) return;
            canEnter = can;
            OnNearVehicleChanged?.Invoke(canEnter);
        }

        // ---------- Enter / Exit ----------

        private void Enter(IDriveable vehicle)
        {
            if (vehicle == null || vehicle.IsOccupied || currentVehicle != null) return;
            currentVehicle = vehicle;

            playerController.enabled = false;
            characterController.enabled = false;
            SetRenderersVisible(false);

            Transform seat = vehicle.SeatTransform;
            transform.SetParent(seat, false);
            transform.localPosition = Vector3.zero;
            transform.localRotation = Quaternion.identity;

            vehicle.SetOccupied(true);
            if (followCamera) followCamera.SetTarget(vehicle.CameraTarget, vehicle.CameraDistance, vehicle.CameraHeight);

            SetNearVehicle(null);
            OnVehicleEntered?.Invoke(vehicle);
        }

        private void Exit()
        {
            IDriveable vehicle = currentVehicle;
            if (vehicle == null) return;

            ResolveExitPose(vehicle, out Vector3 position, out Quaternion rotation);

            transform.SetParent(originalParent, true);
            transform.SetPositionAndRotation(position, rotation);
            characterController.enabled = true;
            playerController.enabled = true;
            playerController.ResetMotion();
            SetRenderersVisible(true);

            currentVehicle = null;
            vehicle.SetOccupied(false);
            if (followCamera) followCamera.SetTarget(playerCameraTarget, onFootDistance, onFootHeight);

            OnVehicleExited?.Invoke(vehicle);
            nextScanTime = 0f;
        }

        private void ResolveExitPose(IDriveable vehicle, out Vector3 position, out Quaternion rotation)
        {
            Vector3 forward = vehicle.VehicleTransform.forward;
            forward.y = 0f;
            rotation = forward.sqrMagnitude > 0.0001f ? Quaternion.LookRotation(forward.normalized) : Quaternion.identity;

            if (TryExitPoint(vehicle, vehicle.LeftDoorExit, true, out position)) return;
            if (TryExitPoint(vehicle, vehicle.RightDoorExit, true, out position)) return;
            if (TryExitPoint(vehicle, vehicle.RoofExit, false, out position)) return;

            // Everything blocked: use the roof point (or vehicle centre) anyway, lifted above any geometry.
            Transform fallback = vehicle.RoofExit ? vehicle.RoofExit : vehicle.VehicleTransform;
            position = fallback.position + Vector3.up * 0.5f;
        }

        private bool TryExitPoint(IDriveable vehicle, Transform point, bool snapToGround, out Vector3 result)
        {
            result = default;
            if (!point) return false;
            Vector3 feet = point.position;

            if (snapToGround)
            {
                Vector3 origin = feet + Vector3.up * groundProbeHeight;
                if (!Physics.Raycast(origin, Vector3.down, out RaycastHit hit, groundProbeHeight + groundProbeDistance,
                        blockingMask, QueryTriggerInteraction.Ignore)) return false;
                if (DriveableRegistry.TryGetOwner(hit.collider, out IDriveable owner) && owner == vehicle) return false;
                feet = hit.point;
            }

            float radius = characterController.radius;
            float bottom = characterController.center.y - characterController.height * 0.5f;
            Vector3 baseFeet = feet - Vector3.up * bottom;               // transform position when feet are at 'feet'
            Vector3 p1 = baseFeet + Vector3.up * (characterController.center.y - characterController.height * 0.5f + radius + exitClearance);
            Vector3 p2 = baseFeet + Vector3.up * (characterController.center.y + characterController.height * 0.5f - radius);
            int count = Physics.OverlapCapsuleNonAlloc(p1, p2, radius, overlapBuffer, blockingMask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                Collider other = overlapBuffer[i];
                if (!other || other == characterController) continue;
                if (DriveableRegistry.TryGetOwner(other, out IDriveable owner) && owner == vehicle) continue;
                return false;   // blocked by world geometry or another vehicle
            }
            result = baseFeet + Vector3.up * exitClearance;
            return true;
        }

        private void SetRenderersVisible(bool visible)
        {
            for (int i = 0; i < playerRenderers.Length; i++)
                if (playerRenderers[i]) playerRenderers[i].enabled = visible;
        }
    }
}
