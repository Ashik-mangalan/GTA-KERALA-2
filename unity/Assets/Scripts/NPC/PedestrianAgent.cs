using UnityEngine;

namespace Prototype
{
    /// <summary>
    /// Pedestrian that strolls along the sidewalks of the city grid, sometimes crosses roads and sometimes
    /// stops for a moment. Kinematic; drives an Animator with a "Speed" float. Placed and recycled by
    /// <see cref="PedestrianManager"/>.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PedestrianAgent : MonoBehaviour
    {
        [Header("References")]
        [Tooltip("Optional. Needs a float parameter named Speed.")]
        [SerializeField] private Animator animator;

        [Header("Walking")]
        [SerializeField, Min(0.2f)] private float minSpeed = 1.2f;
        [SerializeField, Min(0.2f)] private float maxSpeed = 1.7f;
        [SerializeField, Min(30f)] private float turnSpeed = 420f;
        [SerializeField, Min(0.1f)] private float arriveDistance = 0.4f;
        [Tooltip("Animator speed multiplier while walking (the run clip is reused for walking).")]
        [SerializeField, Range(0.2f, 1.5f)] private float walkAnimationSpeed = 0.6f;

        [Header("Behaviour")]
        [SerializeField, Range(0f, 1f)] private float stopChance = 0.25f;
        [SerializeField, Min(0f)] private float minWait = 1f;
        [SerializeField, Min(0f)] private float maxWait = 4f;
        [Range(0f, 1f)]
        [SerializeField] private float crossChance = 0.35f;

        private static readonly int SpeedHash = Animator.StringToHash("Speed");

        private readonly int[] options = new int[4];
        private int blockX, blockZ, sideX, sideZ;
        private int lastDirection = -1;
        private Vector3 targetPoint;
        private float speed;
        private float waitUntil;
        private bool moving;
        private bool crossing;
        private float lastAnimatorValue = -1f;

        /// <summary>Puts the pedestrian on a block corner and sends it towards the next one.</summary>
        public void Place(int bx, int bz, int sx, int sz)
        {
            blockX = bx; blockZ = bz; sideX = sx; sideZ = sz;
            lastDirection = -1;
            speed = Random.Range(minSpeed, maxSpeed);
            Vector3 corner = CityGrid.CornerPosition(bx, bz, sx, sz);
            transform.position = corner;
            waitUntil = 0f;
            ChooseNext();
        }

        private void Update()
        {
            if (Time.time < waitUntil)
            {
                SetAnimation(false);
                return;
            }
            SetAnimation(true);

            Vector3 position = transform.position;
            Vector3 toTarget = targetPoint - position;
            toTarget.y = 0f;
            float distance = toTarget.magnitude;
            if (distance < arriveDistance)
            {
                transform.position = new Vector3(targetPoint.x, CityGrid.SidewalkHeight, targetPoint.z);
                blockX = nextBlockX; blockZ = nextBlockZ; sideX = nextSideX; sideZ = nextSideZ;
                if (Random.value < stopChance) waitUntil = Time.time + Random.Range(minWait, maxWait);
                ChooseNext();
                return;
            }

            Vector3 direction = toTarget / distance;
            Quaternion desired = Quaternion.LookRotation(direction);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, desired, turnSpeed * Time.deltaTime);
            position += direction * (speed * Time.deltaTime);

            // Step down onto the road only while actually crossing between the two kerbs.
            float fromStart = (position - startPoint).magnitude;
            bool onKerb = !crossing || fromStart < 0.8f || distance < 0.8f;
            position.y = onKerb ? CityGrid.SidewalkHeight : CityGrid.RoadHeight;
            transform.position = position;
        }

        private int nextBlockX, nextBlockZ, nextSideX, nextSideZ;
        private Vector3 startPoint;

        private void ChooseNext()
        {
            int count = 0;
            bool crossAvailable = false;
            for (int d = 0; d < 4; d++)
            {
                if (!CityGrid.TryPedNeighbour(blockX, blockZ, sideX, sideZ, d, out _, out _, out _, out _)) continue;
                if (d == lastDirection) continue;
                options[count++] = d;
                if (d >= 2) crossAvailable = true;
            }
            if (count == 0)
            {
                // Only the way back is possible.
                options[count++] = lastDirection >= 0 ? lastDirection : 0;
            }

            int chosen = options[Random.Range(0, count)];
            if (crossAvailable && Random.value < crossChance)
            {
                for (int k = 0; k < count; k++)
                {
                    if (options[k] >= 2) { chosen = options[k]; break; }
                }
            }

            CityGrid.TryPedNeighbour(blockX, blockZ, sideX, sideZ, chosen, out nextBlockX, out nextBlockZ, out nextSideX, out nextSideZ);
            lastDirection = chosen;
            crossing = chosen >= 2;
            startPoint = CityGrid.CornerPosition(blockX, blockZ, sideX, sideZ);
            targetPoint = CityGrid.CornerPosition(nextBlockX, nextBlockZ, nextSideX, nextSideZ);
        }

        private void SetAnimation(bool walking)
        {
            if (moving == walking && lastAnimatorValue >= 0f) return;
            moving = walking;
            lastAnimatorValue = walking ? 1f : 0f;
            if (!animator) return;
            animator.SetFloat(SpeedHash, walking ? speed : 0f);
            animator.speed = walking ? walkAnimationSpeed : 1f;
        }
    }
}
