using UnityEngine;

namespace Prototype
{
    /// <summary>
    /// Creates a fixed pool of <see cref="TrafficVehicle"/> cars at start and keeps them around the player:
    /// cars that fall too far behind are re-placed on a road inside a ring around the player (nothing is
    /// instantiated or destroyed during play).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class TrafficManager : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private TrafficVehicle[] prefabs;
        [Tooltip("Usually the Player. Traffic is kept around this transform.")]
        [SerializeField] private Transform player;

        [Header("Density")]
        [SerializeField, Min(0)] private int vehicleCount = 28;
        [SerializeField, Min(10f)] private float minSpawnDistance = 70f;
        [SerializeField, Min(20f)] private float maxSpawnDistance = 170f;
        [Tooltip("Cars farther than this from the player are moved back near it.")]
        [SerializeField, Min(50f)] private float recycleDistance = 230f;
        [SerializeField, Min(0.1f)] private float checkInterval = 0.5f;
        [SerializeField] private LayerMask blockMask = ~0;

        private TrafficVehicle[] pool;
        private float nextCheckTime;
        private bool valid;

        private void Awake()
        {
            valid = prefabs != null && prefabs.Length > 0 && player;
            if (!valid)
            {
                Debug.LogError("TrafficManager needs at least one prefab and a player transform. Disabling.", this);
                enabled = false;
            }
        }

        private void Start()
        {
            if (!valid) return;
            pool = new TrafficVehicle[vehicleCount];
            for (int i = 0; i < vehicleCount; i++)
            {
                TrafficVehicle prefab = prefabs[i % prefabs.Length];
                if (!prefab) continue;
                pool[i] = Instantiate(prefab, transform);
                if (!TryPlaceNearPlayer(pool[i], 25f, maxSpawnDistance * 1.3f, 40))
                    pool[i].gameObject.SetActive(false);
            }
        }

        private void Update()
        {
            if (!valid || Time.time < nextCheckTime) return;
            nextCheckTime = Time.time + checkInterval;
            float limit = recycleDistance * recycleDistance;
            Vector3 center = player.position;
            for (int i = 0; i < pool.Length; i++)
            {
                TrafficVehicle car = pool[i];
                if (!car) continue;
                bool active = car.gameObject.activeSelf;
                float sqr = (car.transform.position - center).sqrMagnitude;
                if (active && sqr < limit) continue;
                if (TryPlaceNearPlayer(car, minSpawnDistance, maxSpawnDistance, 8)) car.gameObject.SetActive(true);
            }
        }

        private bool TryPlaceNearPlayer(TrafficVehicle car, float minDistance, float maxDistance, int attempts)
        {
            Vector3 center = player.position;
            float minSqr = minDistance * minDistance;
            float maxSqr = maxDistance * maxDistance;
            int span = CityGrid.Half;
            for (int a = 0; a < attempts; a++)
            {
                int i = Random.Range(-span, span + 1);
                int j = Random.Range(-span, span + 1);
                int heading = Random.Range(0, 4);
                if (!CityGrid.InBounds(i + CityGrid.HeadingX(heading), j + CityGrid.HeadingZ(heading))) continue;
                float along = Random.Range(12f, CityGrid.Pitch - 12f);
                Vector3 forward = new Vector3(CityGrid.HeadingX(heading), 0f, CityGrid.HeadingZ(heading));
                Vector3 point = CityGrid.LanePoint(i, j, heading) + forward * along;
                float sqr = (point - center).sqrMagnitude;
                if (sqr < minSqr || sqr > maxSqr) continue;
                if (Physics.CheckSphere(point + Vector3.up, 2.6f, blockMask, QueryTriggerInteraction.Ignore)) continue;
                car.Place(i, j, heading, along);
                return true;
            }
            return false;
        }
    }
}
