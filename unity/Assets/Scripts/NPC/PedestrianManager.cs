using UnityEngine;

namespace Prototype
{
    /// <summary>
    /// Creates a fixed pool of <see cref="PedestrianAgent"/> at start and keeps them around the player
    /// by re-placing far-away ones on sidewalk corners inside a ring (no instantiate/destroy during play).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PedestrianManager : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private PedestrianAgent[] prefabs;
        [Tooltip("Usually the Player. Pedestrians are kept around this transform.")]
        [SerializeField] private Transform player;

        [Header("Density")]
        [SerializeField, Min(0)] private int pedestrianCount = 40;
        [SerializeField, Min(5f)] private float minSpawnDistance = 40f;
        [SerializeField, Min(20f)] private float maxSpawnDistance = 120f;
        [SerializeField, Min(40f)] private float recycleDistance = 160f;
        [SerializeField, Min(0.1f)] private float checkInterval = 0.7f;

        private PedestrianAgent[] pool;
        private float nextCheckTime;
        private bool valid;

        private void Awake()
        {
            valid = prefabs != null && prefabs.Length > 0 && player;
            if (!valid)
            {
                Debug.LogError("PedestrianManager needs at least one prefab and a player transform. Disabling.", this);
                enabled = false;
            }
        }

        private void Start()
        {
            if (!valid) return;
            pool = new PedestrianAgent[pedestrianCount];
            for (int i = 0; i < pedestrianCount; i++)
            {
                PedestrianAgent prefab = prefabs[i % prefabs.Length];
                if (!prefab) continue;
                pool[i] = Instantiate(prefab, transform);
                if (!TryPlaceNearPlayer(pool[i], 15f, maxSpawnDistance * 1.3f, 40))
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
                PedestrianAgent agent = pool[i];
                if (!agent) continue;
                bool active = agent.gameObject.activeSelf;
                float sqr = (agent.transform.position - center).sqrMagnitude;
                if (active && sqr < limit) continue;
                if (TryPlaceNearPlayer(agent, minSpawnDistance, maxSpawnDistance, 8)) agent.gameObject.SetActive(true);
            }
        }

        private bool TryPlaceNearPlayer(PedestrianAgent agent, float minDistance, float maxDistance, int attempts)
        {
            Vector3 center = player.position;
            float minSqr = minDistance * minDistance;
            float maxSqr = maxDistance * maxDistance;
            int blocks = CityGrid.Half;
            for (int a = 0; a < attempts; a++)
            {
                int bx = Random.Range(-blocks, blocks);
                int bz = Random.Range(-blocks, blocks);
                int sx = Random.Range(0, 2);
                int sz = Random.Range(0, 2);
                Vector3 point = CityGrid.CornerPosition(bx, bz, sx, sz);
                float sqr = (point - center).sqrMagnitude;
                if (sqr < minSqr || sqr > maxSqr) continue;
                agent.Place(bx, bz, sx, sz);
                return true;
            }
            return false;
        }
    }
}
