using UnityEngine;

namespace Prototype
{
    /// <summary>
    /// AI car that follows the city road grid on the left-hand lane, slows for turns, brakes for anything
    /// in front (player, cars, pedestrians) and picks a random direction at each intersection.
    /// Kinematic: it moves by transform, so it never needs per-frame physics lookups.
    /// A <see cref="TrafficManager"/> places and recycles it.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Rigidbody))]
    public sealed class TrafficVehicle : MonoBehaviour
    {
        [Header("Speed")]
        [SerializeField, Min(1f)] private float minCruiseSpeed = 8f;
        [SerializeField, Min(1f)] private float maxCruiseSpeed = 13f;
        [SerializeField, Min(0.5f)] private float acceleration = 5f;
        [SerializeField, Min(0.5f)] private float brakeDeceleration = 16f;

        [Header("Steering")]
        [SerializeField, Min(10f)] private float turnRate = 110f;
        [Tooltip("Distance to the target lane point at which the next direction is chosen.")]
        [SerializeField, Min(0.5f)] private float arriveDistance = 3.5f;

        [Header("Obstacle probe")]
        [SerializeField, Min(2f)] private float probeLength = 11f;
        [SerializeField, Min(0.05f)] private float probeInterval = 0.15f;
        [SerializeField, Min(0.5f)] private float stopDistance = 4.5f;
        [SerializeField] private float probeHeight = 0.7f;
        [Tooltip("How far in front of the pivot the probe starts (must clear this car's own collider).")]
        [SerializeField, Min(0.5f)] private float probeStartOffset = 2.6f;
        [SerializeField] private LayerMask probeMask = ~0;
        [Tooltip("Blocked this long (s): ignore obstacles briefly so gridlocks dissolve.")]
        [SerializeField, Min(1f)] private float ghostAfterSeconds = 5f;
        [SerializeField, Min(0.5f)] private float ghostDuration = 3f;

        private readonly RaycastHit[] hits = new RaycastHit[6];
        private Rigidbody body;
        private int targetI;
        private int targetJ;
        private int heading;
        private Vector3 targetPoint;
        private float cruiseSpeed;
        private float speed;
        private float probeLimit = float.MaxValue;
        private float nextProbeTime;
        private float blockedTime;
        private float ghostUntil;

        private void Awake()
        {
            body = GetComponent<Rigidbody>();
            body.isKinematic = true;
            cruiseSpeed = Random.Range(minCruiseSpeed, maxCruiseSpeed);
        }

        /// <summary>
        /// Puts the car in the lane between intersection (prevI, prevJ) and the next one in direction
        /// <paramref name="headingIndex"/> (0 +x, 1 +z, 2 -x, 3 -z), <paramref name="along"/> metres past the first.
        /// </summary>
        public void Place(int prevI, int prevJ, int headingIndex, float along)
        {
            heading = headingIndex & 3;
            targetI = prevI + CityGrid.HeadingX(heading);
            targetJ = prevJ + CityGrid.HeadingZ(heading);
            Vector3 forward = new Vector3(CityGrid.HeadingX(heading), 0f, CityGrid.HeadingZ(heading));
            Vector3 start = CityGrid.LanePoint(prevI, prevJ, heading) + forward * along;
            targetPoint = CityGrid.LanePoint(targetI, targetJ, heading);
            transform.SetPositionAndRotation(start, Quaternion.LookRotation(forward));
            speed = cruiseSpeed * 0.7f;
            probeLimit = float.MaxValue;
            blockedTime = 0f;
            ghostUntil = 0f;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (Time.time >= nextProbeTime)
            {
                nextProbeTime = Time.time + probeInterval;
                Probe();
            }

            Vector3 position = transform.position;
            Vector3 toTarget = targetPoint - position;
            toTarget.y = 0f;
            float distance = toTarget.magnitude;
            if (distance < arriveDistance)
            {
                ChooseNext();
                toTarget = targetPoint - position;
                toTarget.y = 0f;
                distance = toTarget.magnitude;
            }

            Quaternion current = transform.rotation;
            Quaternion desired = distance > 0.01f ? Quaternion.LookRotation(toTarget) : current;
            float angle = Quaternion.Angle(current, desired);
            transform.rotation = Quaternion.RotateTowards(current, desired, turnRate * dt);

            float turnFactor = 1f - Mathf.Clamp01(angle / 90f) * 0.6f;
            float targetSpeed = Mathf.Min(cruiseSpeed * turnFactor, probeLimit);
            float rate = targetSpeed < speed ? brakeDeceleration : acceleration;
            speed = Mathf.MoveTowards(speed, targetSpeed, rate * dt);

            position += transform.forward * (speed * dt);
            position.y = CityGrid.RoadHeight;
            transform.position = position;
        }

        private void ChooseNext()
        {
            float roll = Random.value;
            int first = roll < 0.6f ? 0 : (roll < 0.8f ? 1 : 2);
            for (int k = 0; k < 3; k++)
            {
                int option = (first + k) % 3;
                int candidate = option == 0 ? heading : (option == 1 ? (heading + 1) & 3 : (heading + 3) & 3);
                int ni = targetI + CityGrid.HeadingX(candidate);
                int nj = targetJ + CityGrid.HeadingZ(candidate);
                if (!CityGrid.InBounds(ni, nj)) continue;
                heading = candidate;
                targetI = ni;
                targetJ = nj;
                targetPoint = CityGrid.LanePoint(ni, nj, heading);
                return;
            }
            // Dead end (edge of the city): turn around.
            heading = (heading + 2) & 3;
            targetI += CityGrid.HeadingX(heading);
            targetJ += CityGrid.HeadingZ(heading);
            targetPoint = CityGrid.LanePoint(targetI, targetJ, heading);
        }

        private void Probe()
        {
            if (Time.time < ghostUntil)
            {
                probeLimit = float.MaxValue;
                return;
            }
            Transform t = transform;
            Vector3 origin = t.position + Vector3.up * probeHeight + t.forward * probeStartOffset;
            int count = Physics.RaycastNonAlloc(origin, t.forward, hits, probeLength, probeMask, QueryTriggerInteraction.Ignore);
            float nearest = float.MaxValue;
            for (int i = 0; i < count; i++)
            {
                if (hits[i].rigidbody == body) continue;
                if (hits[i].distance < nearest) nearest = hits[i].distance;
            }
            if (nearest == float.MaxValue)
            {
                probeLimit = float.MaxValue;
                blockedTime = 0f;
                return;
            }
            float t01 = Mathf.Clamp01((nearest - stopDistance) / Mathf.Max(0.1f, probeLength - stopDistance));
            probeLimit = Mathf.Lerp(0f, maxCruiseSpeed, t01);
            if (probeLimit < 0.5f)
            {
                blockedTime += probeInterval;
                if (blockedTime > ghostAfterSeconds)
                {
                    ghostUntil = Time.time + ghostDuration;
                    blockedTime = 0f;
                }
            }
            else
            {
                blockedTime = 0f;
            }
        }
    }
}
