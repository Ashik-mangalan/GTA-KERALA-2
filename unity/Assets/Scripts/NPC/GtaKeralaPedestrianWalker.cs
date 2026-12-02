using UnityEngine;

public class GtaKeralaPedestrianWalker : MonoBehaviour
{
    [SerializeField] Transform[] waypoints;
    [SerializeField] float walkSpeed = 1.25f;
    [SerializeField] float turnSpeed = 5f;
    [SerializeField] float waypointRadius = 0.7f;
    [SerializeField] float pauseAtWaypoint = 1.2f;
    [Header("Basic obstacle awareness")]
    [SerializeField] float detectionDistance = 1.15f;
    [SerializeField] float detectionRadius = 0.28f;
    [SerializeField] LayerMask obstacleMask = ~0;

    readonly RaycastHit[] obstacleHits = new RaycastHit[8];
    int waypointIndex;
    float pauseTimer;

    public void SetWaypoints(Transform[] points)
    {
        waypoints = points;
        waypointIndex = 0;
        pauseTimer = 0f;
    }

    void Update()
    {
        if (waypoints == null || waypoints.Length == 0) return;
        if (!waypoints[waypointIndex])
        {
            AdvanceWaypoint();
            return;
        }

        Vector3 target = waypoints[waypointIndex].position;
        Vector3 direction = target - transform.position;
        direction.y = 0f;

        if (direction.magnitude <= waypointRadius)
        {
            pauseTimer += Time.deltaTime;
            if (pauseTimer >= pauseAtWaypoint) AdvanceWaypoint();
            return;
        }

        pauseTimer = 0f;
        Vector3 heading = direction.normalized;
        Vector3 travelDirection = GetAvoidanceDirection(heading);
        if (travelDirection.sqrMagnitude < 0.001f)
        {
            pauseTimer += Time.deltaTime;
            return;
        }

        transform.position += travelDirection * walkSpeed * Time.deltaTime;
        transform.rotation = Quaternion.Slerp(transform.rotation,
            Quaternion.LookRotation(travelDirection), turnSpeed * Time.deltaTime);
    }

    Vector3 GetAvoidanceDirection(Vector3 desiredDirection)
    {
        if (!IsBlocked(desiredDirection, detectionDistance)) return desiredDirection;

        Vector3 left = Quaternion.AngleAxis(-38f, Vector3.up) * desiredDirection;
        Vector3 right = Quaternion.AngleAxis(38f, Vector3.up) * desiredDirection;
        bool leftBlocked = IsBlocked(left, detectionDistance * 0.8f);
        bool rightBlocked = IsBlocked(right, detectionDistance * 0.8f);

        if (!leftBlocked && !rightBlocked)
            return waypointIndex % 2 == 0 ? left : right;
        if (!leftBlocked) return left;
        if (!rightBlocked) return right;
        return Vector3.zero;
    }

    bool IsBlocked(Vector3 direction, float distance)
    {
        Vector3 origin = transform.position + Vector3.up * 0.78f;
        int hitCount = Physics.SphereCastNonAlloc(origin, detectionRadius, direction,
            obstacleHits, distance, obstacleMask, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < hitCount; i++)
        {
            Collider hit = obstacleHits[i].collider;
            if (!hit || hit.transform.root == transform.root) continue;
            if (hit.GetComponentInParent<GtaKeralaPedestrianWalker>() == this) continue;
            return true;
        }
        return false;
    }

    void AdvanceWaypoint()
    {
        waypointIndex = (waypointIndex + 1) % waypoints.Length;
        pauseTimer = 0f;
    }
}
