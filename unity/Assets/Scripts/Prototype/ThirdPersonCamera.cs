using UnityEngine;
using UnityEngine.EventSystems;

namespace Prototype
{
    /// <summary>
    /// Smooth follow + orbit camera. Orbit with mouse drag (Editor/desktop) or touch drag (mobile),
    /// and never clips into geometry thanks to a SphereCast from the pivot.
    /// Call <see cref="SetTarget"/> to retarget (e.g. to a vehicle).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ThirdPersonCamera : MonoBehaviour
    {
        [Header("Target")]
        [SerializeField] private Transform target;
        [SerializeField, Min(0.5f)] private float distance = 5f;
        [Tooltip("Height of the orbit pivot above the target position.")]
        [SerializeField] private float height = 1.6f;
        [Tooltip("Rotate to look along the new target's forward when SetTarget is called.")]
        [SerializeField] private bool alignYawOnSetTarget = true;

        [Header("Orbit")]
        [SerializeField, Min(0f)] private float mouseSensitivity = 3f;
        [Tooltip("Degrees per pixel of touch drag.")]
        [SerializeField, Min(0f)] private float touchSensitivity = 0.18f;
        [SerializeField] private float minPitch = -5f;
        [SerializeField] private float maxPitch = 70f;
        [SerializeField] private bool invertY;
        [Tooltip("Touches that start left of this fraction of the screen width are ignored (reserved for the move joystick).")]
        [SerializeField, Range(0f, 0.9f)] private float touchLookMinScreenX = 0.35f;

        [Header("Smoothing")]
        [SerializeField, Min(0.001f)] private float pivotSmoothTime = 0.06f;
        [SerializeField, Min(0.01f)] private float distanceSmoothTime = 0.25f;
        [Tooltip("Metres/second the camera moves back out after a collision pushed it in.")]
        [SerializeField, Min(0.1f)] private float collisionReturnSpeed = 8f;

        [Header("Collision")]
        [SerializeField] private LayerMask collisionMask = ~0;
        [SerializeField, Min(0.05f)] private float sphereRadius = 0.3f;
        [SerializeField, Min(0.1f)] private float minDistance = 0.8f;
        [SerializeField, Min(0f)] private float skin = 0.1f;

        private const int HitBufferSize = 8;
        private readonly RaycastHit[] hitBuffer = new RaycastHit[HitBufferSize];

        private Transform targetRoot;
        private float yaw;
        private float pitch = 15f;
        private Vector3 smoothedPivot;
        private Vector3 pivotVelocity;
        private float smoothedDistance;
        private float distanceVelocity;
        private float smoothedHeight;
        private float heightVelocity;
        private float currentDistance;
        private Vector2 pendingLook;
        private int lookFingerId = -1;
        private bool mouseLookActive;

        /// <summary>Current target.</summary>
        public Transform Target => target;

        private void Awake()
        {
            Vector3 euler = transform.eulerAngles;
            yaw = euler.y;
            pitch = Mathf.Clamp(NormalizeAngle(euler.x), minPitch, maxPitch);
            smoothedDistance = currentDistance = distance;
            smoothedHeight = height;
            targetRoot = target ? target.root : null;
            if (target) smoothedPivot = target.position + Vector3.up * height;
            if (!target)
                Debug.LogWarning("ThirdPersonCamera: no target assigned yet; call SetTarget or assign it in the Inspector.", this);
        }

        /// <summary>Switches the camera to follow another transform with a new distance and pivot height.</summary>
        public void SetTarget(Transform newTarget, float newDistance, float newHeight)
        {
            if (!newTarget)
            {
                Debug.LogWarning("ThirdPersonCamera.SetTarget called with a null target; ignored.", this);
                return;
            }
            target = newTarget;
            targetRoot = newTarget.root;
            distance = Mathf.Max(0.5f, newDistance);
            height = newHeight;
            if (alignYawOnSetTarget) yaw = newTarget.eulerAngles.y;
            pivotVelocity = Vector3.zero;
        }

        /// <summary>Adds look input in degrees (for an on-screen look pad). x = yaw, y = pitch.</summary>
        public void AddLookInput(Vector2 degrees) => pendingLook += degrees;

        private void LateUpdate()
        {
            if (!target) return;
            float dt = Time.deltaTime;

            ReadLookInput();
            yaw += pendingLook.x;
            pitch = Mathf.Clamp(pitch + pendingLook.y * (invertY ? 1f : -1f), minPitch, maxPitch);
            pendingLook = Vector2.zero;

            smoothedDistance = Mathf.SmoothDamp(smoothedDistance, distance, ref distanceVelocity, distanceSmoothTime);
            smoothedHeight = Mathf.SmoothDamp(smoothedHeight, height, ref heightVelocity, distanceSmoothTime);
            Vector3 pivotGoal = target.position + Vector3.up * smoothedHeight;
            smoothedPivot = Vector3.SmoothDamp(smoothedPivot, pivotGoal, ref pivotVelocity, pivotSmoothTime);

            Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
            Vector3 backward = rotation * Vector3.back;
            float allowed = ResolveCollisionDistance(smoothedPivot, backward, smoothedDistance);
            currentDistance = allowed < currentDistance
                ? allowed
                : Mathf.MoveTowards(currentDistance, allowed, collisionReturnSpeed * dt);

            Vector3 camPos = smoothedPivot + backward * currentDistance;
            float minY = target.position.y + 0.5f;   // never let the camera dip under the feet/ground
            if (camPos.y < minY) camPos.y = minY;
            transform.SetPositionAndRotation(camPos, rotation);
        }

        private float ResolveCollisionDistance(Vector3 origin, Vector3 direction, float desired)
        {
            int count = Physics.SphereCastNonAlloc(origin, sphereRadius, direction, hitBuffer,
                desired + skin, collisionMask, QueryTriggerInteraction.Ignore);
            float best = desired;
            for (int i = 0; i < count; i++)
            {
                RaycastHit hit = hitBuffer[i];
                if (!hit.collider) continue;
                if (hit.distance <= 0f) continue;                                  // started inside; ignore
                if (targetRoot && hit.collider.transform.root == targetRoot) continue; // never collide with what we follow
                float available = hit.distance - skin;
                if (available < best) best = available;
            }
            return Mathf.Max(minDistance, best);
        }

        private void ReadLookInput()
        {
#if UNITY_EDITOR || UNITY_STANDALONE
            if (Input.GetMouseButtonDown(0) || Input.GetMouseButtonDown(1))
                mouseLookActive = EventSystem.current == null || !EventSystem.current.IsPointerOverGameObject();
            if (!Input.GetMouseButton(0) && !Input.GetMouseButton(1)) mouseLookActive = false;
            if (mouseLookActive)
            {
                pendingLook.x += Input.GetAxis("Mouse X") * mouseSensitivity;
                pendingLook.y += Input.GetAxis("Mouse Y") * mouseSensitivity;
            }
#endif
            int touches = Input.touchCount;
            for (int i = 0; i < touches; i++)
            {
                Touch touch = Input.GetTouch(i);
                if (touch.phase == TouchPhase.Began)
                {
                    bool overUi = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject(touch.fingerId);
                    if (lookFingerId < 0 && !overUi && touch.position.x > Screen.width * touchLookMinScreenX)
                        lookFingerId = touch.fingerId;
                }
                else if (touch.fingerId == lookFingerId)
                {
                    if (touch.phase == TouchPhase.Moved)
                    {
                        pendingLook.x += touch.deltaPosition.x * touchSensitivity;
                        pendingLook.y += touch.deltaPosition.y * touchSensitivity;
                    }
                    else if (touch.phase == TouchPhase.Ended || touch.phase == TouchPhase.Canceled)
                    {
                        lookFingerId = -1;
                    }
                }
            }
            if (touches == 0) lookFingerId = -1;
        }

        private static float NormalizeAngle(float angle) => angle > 180f ? angle - 360f : angle;

        private void OnValidate()
        {
            if (maxPitch < minPitch) maxPitch = minPitch;
            if (minDistance > distance) minDistance = distance;
        }
    }
}
