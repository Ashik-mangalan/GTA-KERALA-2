using System;
using UnityEngine;

namespace Prototype
{
    /// <summary>
    /// Arcade car on a Rigidbody and four WheelColliders: low centre of mass, speed-sensitive steering,
    /// anti-roll bars, brake and a handbrake that releases rear grip for drifting.
    /// Touch/UI hooks: <see cref="SetThrottle"/>, <see cref="SetBrake"/>, <see cref="SetSteer"/>, <see cref="SetHandbrake"/>.
    /// Editor/desktop: W/S gas-reverse, A/D steer, Space handbrake, R reset upright.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Rigidbody))]
    public sealed class ArcadeVehicleController : MonoBehaviour, IDriveable
    {
        [Header("Wheel Colliders")]
        [SerializeField] private WheelCollider frontLeft;
        [SerializeField] private WheelCollider frontRight;
        [SerializeField] private WheelCollider rearLeft;
        [SerializeField] private WheelCollider rearRight;

        [Header("Wheel Visuals (optional pivots driven by the colliders)")]
        [SerializeField] private Transform frontLeftMesh;
        [SerializeField] private Transform frontRightMesh;
        [SerializeField] private Transform rearLeftMesh;
        [SerializeField] private Transform rearRightMesh;

        [Header("Seat, Exits & Camera")]
        [SerializeField] private Transform seat;
        [SerializeField] private Transform leftDoorExit;
        [SerializeField] private Transform rightDoorExit;
        [SerializeField] private Transform roofExit;
        [SerializeField] private Transform cameraTarget;
        [SerializeField, Min(1f)] private float cameraDistance = 7f;
        [SerializeField] private float cameraHeight = 1.3f;

        [Header("Engine & Brakes")]
        [Tooltip("Torque per driven (rear) wheel in Nm.")]
        [SerializeField, Min(0f)] private float motorTorque = 1700f;
        [SerializeField, Min(1f)] private float maxSpeedKmh = 130f;
        [SerializeField, Min(1f)] private float maxReverseSpeedKmh = 35f;
        [SerializeField, Min(0f)] private float brakeTorque = 3500f;
        [SerializeField, Min(0f)] private float handbrakeTorque = 5500f;
        [Tooltip("Brake torque applied while nobody is driving so the car does not roll away.")]
        [SerializeField, Min(0f)] private float parkedBrakeTorque = 1500f;

        [Header("Steering")]
        [Tooltip("Max wheel angle at standstill.")]
        [SerializeField, Range(5f, 50f)] private float steerAngleLowSpeed = 32f;
        [Tooltip("Max wheel angle at/above Steer Full Speed.")]
        [SerializeField, Range(1f, 30f)] private float steerAngleHighSpeed = 7f;
        [SerializeField, Min(1f)] private float steerFullSpeedKmh = 110f;
        [Tooltip("Higher = steering wheel reacts faster.")]
        [SerializeField, Min(0.1f)] private float steerResponse = 7f;

        [Header("Stability")]
        [Tooltip("Centre of mass relative to the Rigidbody origin. Lower Y = harder to flip.")]
        [SerializeField] private Vector3 centerOfMass = new Vector3(0f, -0.55f, 0.05f);
        [SerializeField, Min(0f)] private float antiRollForce = 6000f;
        [SerializeField, Min(0f)] private float downforce = 25f;

        [Header("Drift")]
        [Tooltip("Rear sideways stiffness while the handbrake is held (lower = slides).")]
        [SerializeField, Range(0.1f, 1.5f)] private float handbrakeRearStiffness = 0.5f;
        [SerializeField, Min(0.1f)] private float gripChangeSpeed = 6f;

        [Header("Editor / Desktop Input")]
        [SerializeField] private bool enableKeyboard = true;

        /// <summary>Raised when the rounded speed in km/h changes.</summary>
        public event Action<float> OnSpeedChanged;
        /// <summary>Raised when a driver gets in (true) or out (false).</summary>
        public event Action<bool> OnOccupiedChanged;

        private Rigidbody body;
        private Collider[] ownColliders;
        private bool occupied;
        private float touchThrottle;
        private float touchBrake;
        private float touchSteer;
        private bool touchHandbrake;
        private float keyboardThrottle;
        private float keyboardSteer;
        private bool keyboardHandbrake;
        private float steerAngle;
        private float baseRearStiffness = 1f;
        private float currentRearStiffness = 1f;
        private int lastReportedKmh = -1;
        private bool valid;

        public Transform VehicleTransform => transform;
        public Transform SeatTransform => seat ? seat : transform;
        public Transform LeftDoorExit => leftDoorExit;
        public Transform RightDoorExit => rightDoorExit;
        public Transform RoofExit => roofExit;
        public Transform CameraTarget => cameraTarget ? cameraTarget : transform;
        public float CameraDistance => cameraDistance;
        public float CameraHeight => cameraHeight;
        public bool IsOccupied => occupied;
        /// <summary>Current speed in km/h (always positive).</summary>
        public float SpeedKmh => body ? body.linearVelocity.magnitude * 3.6f : 0f;

        private void Awake()
        {
            body = GetComponent<Rigidbody>();
            ownColliders = GetComponentsInChildren<Collider>(true);
            valid = frontLeft && frontRight && rearLeft && rearRight;
            if (!valid)
            {
                Debug.LogError("ArcadeVehicleController: assign all four WheelColliders. Disabling.", this);
                enabled = false;
                return;
            }
            body.mass = Mathf.Max(body.mass, 800f);
            body.centerOfMass = centerOfMass;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode.Continuous;
            baseRearStiffness = currentRearStiffness = rearLeft.sidewaysFriction.stiffness;
            ApplyParkedBrakes();
        }

        private void OnEnable() => DriveableRegistry.Register(this, ownColliders);

        private void OnDisable()
        {
            DriveableRegistry.Unregister(ownColliders);
            if (occupied) SetOccupied(false);
        }

        // ---------- IDriveable ----------

        public void SetOccupied(bool value)
        {
            if (occupied == value) return;
            occupied = value;
            if (!value)
            {
                touchThrottle = touchBrake = touchSteer = 0f;
                touchHandbrake = false;
                keyboardThrottle = keyboardSteer = 0f;
                keyboardHandbrake = false;
            }
            OnOccupiedChanged?.Invoke(value);
        }

        public void SetThrottle(float value) => touchThrottle = Mathf.Clamp(value, -1f, 1f);
        public void SetBrake(float value) => touchBrake = Mathf.Clamp01(value);
        public void SetSteer(float value) => touchSteer = Mathf.Clamp(value, -1f, 1f);
        public void SetHandbrake(bool held) => touchHandbrake = held;

        /// <summary>Flips the car upright at its current position (stuck/rolled-over recovery).</summary>
        public void ResetUpright()
        {
            Vector3 euler = transform.eulerAngles;
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
            transform.SetPositionAndRotation(transform.position + Vector3.up * 1.2f, Quaternion.Euler(0f, euler.y, 0f));
        }

        // ---------- Update loops ----------

        private void Update()
        {
            if (!valid) return;
#if UNITY_EDITOR || UNITY_STANDALONE
            if (occupied && enableKeyboard)
            {
                keyboardThrottle = Input.GetAxisRaw("Vertical");
                keyboardSteer = Input.GetAxisRaw("Horizontal");
                keyboardHandbrake = Input.GetKey(KeyCode.Space);
                if (Input.GetKeyDown(KeyCode.R)) ResetUpright();
            }
#endif
        }

        private void FixedUpdate()
        {
            if (!valid) return;
            float dt = Time.fixedDeltaTime;
            Vector3 velocity = body.linearVelocity;
            float forwardSpeed = Vector3.Dot(velocity, transform.forward);
            float speedKmh = Mathf.Abs(forwardSpeed) * 3.6f;
            ReportSpeed(velocity.magnitude * 3.6f);

            if (!occupied)
            {
                ApplyMotor(0f, 0f, 0f, false);
                SteerTowards(0f, speedKmh, dt);
                UpdateRearGrip(false, dt);
                return;
            }

            float throttle = Mathf.Abs(keyboardThrottle) > 0.01f ? keyboardThrottle : touchThrottle;
            float steer = Mathf.Abs(keyboardSteer) > 0.01f ? keyboardSteer : touchSteer;
            float brakeInput = touchBrake;
            bool handbrake = keyboardHandbrake || touchHandbrake;

            // Pressing reverse while still rolling forward = brake first, then reverse.
            float motor = throttle;
            if (throttle < -0.05f && forwardSpeed > 1.5f)
            {
                brakeInput = Mathf.Max(brakeInput, -throttle);
                motor = 0f;
            }
            else if (throttle > 0.05f && forwardSpeed < -1.5f)
            {
                brakeInput = Mathf.Max(brakeInput, throttle);
                motor = 0f;
            }

            float limit = motor >= 0f ? maxSpeedKmh : maxReverseSpeedKmh;
            if (speedKmh > limit) motor = 0f;

            SteerTowards(steer, speedKmh, dt);
            ApplyMotor(motor, brakeInput, handbrake ? 1f : 0f, true);
            UpdateRearGrip(handbrake, dt);
            ApplyAntiRoll(frontLeft, frontRight);
            ApplyAntiRoll(rearLeft, rearRight);
            body.AddForce(-transform.up * (downforce * speedKmh), ForceMode.Force);
        }

        private void LateUpdate()
        {
            if (!valid) return;
            SyncWheelMesh(frontLeft, frontLeftMesh);
            SyncWheelMesh(frontRight, frontRightMesh);
            SyncWheelMesh(rearLeft, rearLeftMesh);
            SyncWheelMesh(rearRight, rearRightMesh);
        }

        // ---------- Helpers ----------

        private void SteerTowards(float input, float speedKmh, float dt)
        {
            float maxAngle = Mathf.Lerp(steerAngleLowSpeed, steerAngleHighSpeed, Mathf.Clamp01(speedKmh / steerFullSpeedKmh));
            steerAngle = Mathf.Lerp(steerAngle, input * maxAngle, 1f - Mathf.Exp(-steerResponse * dt));
            frontLeft.steerAngle = steerAngle;
            frontRight.steerAngle = steerAngle;
        }

        private void ApplyMotor(float motor, float brakeInput, float handbrake, bool driven)
        {
            float drive = motor * motorTorque;
            rearLeft.motorTorque = drive;
            rearRight.motorTorque = drive;
            frontLeft.motorTorque = 0f;
            frontRight.motorTorque = 0f;

            float baseBrake = driven ? brakeInput * brakeTorque : parkedBrakeTorque;
            float rearBrake = Mathf.Max(baseBrake, handbrake * handbrakeTorque);
            frontLeft.brakeTorque = baseBrake;
            frontRight.brakeTorque = baseBrake;
            rearLeft.brakeTorque = rearBrake;
            rearRight.brakeTorque = rearBrake;
        }

        private void ApplyParkedBrakes()
        {
            frontLeft.brakeTorque = parkedBrakeTorque;
            frontRight.brakeTorque = parkedBrakeTorque;
            rearLeft.brakeTorque = parkedBrakeTorque;
            rearRight.brakeTorque = parkedBrakeTorque;
        }

        private void UpdateRearGrip(bool handbrake, float dt)
        {
            float goal = handbrake ? handbrakeRearStiffness : baseRearStiffness;
            float next = Mathf.MoveTowards(currentRearStiffness, goal, gripChangeSpeed * dt);
            if (Mathf.Approximately(next, currentRearStiffness)) return;
            currentRearStiffness = next;
            SetSidewaysStiffness(rearLeft, next);
            SetSidewaysStiffness(rearRight, next);
        }

        private static void SetSidewaysStiffness(WheelCollider wheel, float stiffness)
        {
            WheelFrictionCurve curve = wheel.sidewaysFriction;
            curve.stiffness = stiffness;
            wheel.sidewaysFriction = curve;
        }

        private void ApplyAntiRoll(WheelCollider left, WheelCollider right)
        {
            bool groundedLeft = left.GetGroundHit(out WheelHit hitLeft);
            bool groundedRight = right.GetGroundHit(out WheelHit hitRight);
            float travelLeft = groundedLeft
                ? (-left.transform.InverseTransformPoint(hitLeft.point).y - left.radius) / left.suspensionDistance : 1f;
            float travelRight = groundedRight
                ? (-right.transform.InverseTransformPoint(hitRight.point).y - right.radius) / right.suspensionDistance : 1f;
            float force = (travelLeft - travelRight) * antiRollForce;
            if (groundedLeft) body.AddForceAtPosition(left.transform.up * -force, left.transform.position);
            if (groundedRight) body.AddForceAtPosition(right.transform.up * force, right.transform.position);
        }

        private static void SyncWheelMesh(WheelCollider wheel, Transform mesh)
        {
            if (!mesh) return;
            wheel.GetWorldPose(out Vector3 position, out Quaternion rotation);
            mesh.SetPositionAndRotation(position, rotation);
        }

        private void ReportSpeed(float kmh)
        {
            int rounded = Mathf.RoundToInt(kmh);
            if (rounded == lastReportedKmh) return;
            lastReportedKmh = rounded;
            OnSpeedChanged?.Invoke(rounded);
        }
    }
}
