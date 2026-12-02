using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class GtaKeralaTrafficAgent : MonoBehaviour
{
    [Header("Route")]
    [SerializeField] Transform[] route;
    [SerializeField, Min(1f)] float cruiseSpeed = 8f;
    [SerializeField, Min(0.1f)] float acceleration = 5f;
    [SerializeField, Min(0.1f)] float braking = 10f;
    [SerializeField, Min(0.1f)] float turnSpeed = 3f;
    [SerializeField, Min(0.5f)] float waypointRadius = 3f;

    [Header("Obstacle awareness")]
    [SerializeField, Min(0.1f)] float detectionDistance = 10f;
    [SerializeField, Min(0.1f)] float detectionRadius = 0.7f;
    [SerializeField, Min(0.5f)] float safeStopDistance = 2.4f;
    [SerializeField] LayerMask obstacleMask = ~0;
    [SerializeField, Min(2f)] float signalLookAhead = 13f;

    [Header("Cornering")]
    [SerializeField, Min(1f)] float cornerLookAhead = 16f;
    [SerializeField, Range(0.2f, 1f)] float minimumCornerSpeed = 0.48f;

    Rigidbody body;
    int waypointIndex;
    readonly RaycastHit[] obstacleHits = new RaycastHit[12];

    public void SetRoute(Transform[] points)
    {
        route = points;
        waypointIndex = 0;
    }

    public void ConfigureDrivingProfile(float speed, float accelerationRate, float brakingRate)
    {
        cruiseSpeed = Mathf.Max(1f, speed);
        acceleration = Mathf.Max(0.1f, accelerationRate);
        braking = Mathf.Max(0.1f, brakingRate);
    }

    void Awake()
    {
        body = GetComponent<Rigidbody>();
        body.interpolation = RigidbodyInterpolation.Interpolate;
        body.constraints |= RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
    }

    void FixedUpdate()
    {
        if (route == null || route.Length == 0) return;
        waypointIndex %= route.Length;
        Transform target = route[waypointIndex];
        if (!target)
        {
            waypointIndex = (waypointIndex + 1) % route.Length;
            return;
        }

        Vector3 toTarget = target.position - transform.position;
        toTarget.y = 0f;
        if (toTarget.magnitude <= waypointRadius)
        {
            waypointIndex = (waypointIndex + 1) % route.Length;
            return;
        }

        Vector3 desiredDirection = toTarget.normalized;
        Quaternion desiredRotation = Quaternion.LookRotation(desiredDirection, Vector3.up);
        body.MoveRotation(Quaternion.Slerp(body.rotation, desiredRotation, turnSpeed * Time.fixedDeltaTime));

        bool signalStop = IsStoppedBySignal(desiredDirection);
        float obstacleDistance = GetObstacleDistance(desiredDirection);
        float obstacleSpeed = float.IsPositiveInfinity(obstacleDistance)
            ? cruiseSpeed
            : cruiseSpeed * Mathf.Clamp01((obstacleDistance - safeStopDistance) /
                Mathf.Max(0.1f, detectionDistance - safeStopDistance));
        float cornerSpeed = cruiseSpeed * GetCornerSpeedScale(toTarget.magnitude);
        float targetSpeed = Mathf.Min(cruiseSpeed, Mathf.Min(obstacleSpeed, cornerSpeed));
        if (signalStop) targetSpeed = 0f;

        Vector3 desiredVelocity = desiredDirection * targetSpeed;
        Vector3 currentVelocity = Vector3.ProjectOnPlane(body.linearVelocity, Vector3.up);
        Vector3 velocityChange = desiredVelocity - currentVelocity;
        float currentAlongRoute = Vector3.Dot(currentVelocity, desiredDirection);
        float response = targetSpeed + 0.05f < currentAlongRoute ? braking : acceleration;
        body.AddForce(Vector3.ClampMagnitude(velocityChange, response * Time.fixedDeltaTime),
            ForceMode.VelocityChange);
    }

    float GetCornerSpeedScale(float distanceToWaypoint)
    {
        if (route == null || route.Length < 3 || distanceToWaypoint > cornerLookAhead)
            return 1f;

        int previousIndex = (waypointIndex - 1 + route.Length) % route.Length;
        int nextIndex = (waypointIndex + 1) % route.Length;
        Transform previous = route[previousIndex];
        Transform next = route[nextIndex];
        Transform corner = route[waypointIndex];
        if (!previous || !next || !corner) return 1f;

        Vector3 incoming = Vector3.ProjectOnPlane(corner.position - previous.position, Vector3.up).normalized;
        Vector3 outgoing = Vector3.ProjectOnPlane(next.position - corner.position, Vector3.up).normalized;
        if (incoming.sqrMagnitude < 0.5f || outgoing.sqrMagnitude < 0.5f) return 1f;
        float angle = Vector3.Angle(incoming, outgoing);
        float turnSeverity = Mathf.InverseLerp(18f, 105f, angle);
        float distanceFactor = 1f - Mathf.InverseLerp(waypointRadius, cornerLookAhead, distanceToWaypoint);
        float influence = turnSeverity * distanceFactor;
        return Mathf.Lerp(1f, minimumCornerSpeed, influence);
    }

    bool IsStoppedBySignal(Vector3 travelDirection)
    {
        for (int i = 0; i < GtaKeralaTrafficSignal.ActiveSignalCount; i++)
        {
            GtaKeralaTrafficSignal signal = GtaKeralaTrafficSignal.GetActiveSignal(i);
            if (!signal) continue;
            Vector3 toSignal = signal.transform.position - transform.position;
            toSignal.y = 0f;
            float forwardDistance = Vector3.Dot(toSignal, travelDirection);
            if (forwardDistance < 0f || forwardDistance > signalLookAhead) continue;
            float lateralDistance = Vector3.ProjectOnPlane(toSignal, travelDirection).magnitude;
            if (lateralDistance > 7f) continue;
            if (!signal.IsGreenFor(travelDirection)) return true;
        }
        return false;
    }

    float GetObstacleDistance(Vector3 travelDirection)
    {
        Vector3 origin = transform.position + Vector3.up * 0.65f + travelDirection * 1.4f;
        int hitCount = Physics.SphereCastNonAlloc(origin, detectionRadius, travelDirection,
            obstacleHits, detectionDistance, obstacleMask, QueryTriggerInteraction.Ignore);
        float nearestDistance = float.PositiveInfinity;

        for (int i = 0; i < hitCount; i++)
        {
            Collider hitCollider = obstacleHits[i].collider;
            if (!hitCollider || hitCollider.transform.root == transform.root) continue;
            if (hitCollider.GetComponentInParent<GtaKeralaTrafficAgent>() == this) continue;
            nearestDistance = Mathf.Min(nearestDistance, obstacleHits[i].distance);
        }
        return nearestDistance;
    }
}
