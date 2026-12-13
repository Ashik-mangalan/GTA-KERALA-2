using UnityEngine;

namespace Prototype
{
    /// <summary>
    /// Shared layout of the generated city (must match <c>PrototypeCityBuilder</c>): a square road grid with
    /// intersections at multiples of <see cref="Pitch"/>, plus helpers for traffic nodes and pedestrian corners.
    /// Pure maths, no allocations.
    /// </summary>
    public static class CityGrid
    {
        /// <summary>Distance between road centre lines (m).</summary>
        public const float Pitch = 80f;
        /// <summary>Side of a city block (m).</summary>
        public const float BlockSize = 64f;
        /// <summary>Width of a road between blocks (m).</summary>
        public const float RoadWidth = 16f;
        /// <summary>Roads exist at indices -Half..Half; blocks at -Half..Half-1.</summary>
        public const int Half = 3;
        /// <summary>Lateral offset of a driving lane from the road centre line (m).</summary>
        public const float LaneOffset = 2f;
        /// <summary>Walkway offset from the block centre, along each block edge (m).</summary>
        public const float WalkOffset = 31.2f;
        /// <summary>Height of the sidewalk surface (m).</summary>
        public const float SidewalkHeight = 0.18f;
        /// <summary>Height of the road surface (m).</summary>
        public const float RoadHeight = 0.02f;

        private static readonly int[] DirX = { 1, 0, -1, 0 };
        private static readonly int[] DirZ = { 0, 1, 0, -1 };

        /// <summary>X component of heading index 0..3 (+x, +z, -x, -z).</summary>
        public static int HeadingX(int heading) => DirX[heading & 3];
        /// <summary>Z component of heading index 0..3 (+x, +z, -x, -z).</summary>
        public static int HeadingZ(int heading) => DirZ[heading & 3];

        /// <summary>True when the intersection index is inside the grid.</summary>
        public static bool InBounds(int i, int j) => i >= -Half && i <= Half && j >= -Half && j <= Half;

        /// <summary>World position of an intersection centre.</summary>
        public static Vector3 NodePosition(int i, int j) => new Vector3(i * Pitch, 0f, j * Pitch);

        /// <summary>
        /// Point in the left-hand driving lane of a road, at an intersection, for a given heading
        /// (India drives on the left).
        /// </summary>
        public static Vector3 LanePoint(int i, int j, int heading)
        {
            float fx = DirX[heading & 3];
            float fz = DirZ[heading & 3];
            return new Vector3(i * Pitch - fz * LaneOffset, RoadHeight, j * Pitch + fx * LaneOffset);
        }

        /// <summary>World position of a block centre.</summary>
        public static Vector3 BlockCentre(int bx, int bz) => new Vector3((bx + 0.5f) * Pitch, 0f, (bz + 0.5f) * Pitch);

        /// <summary>Walkway corner of a block; sx/sz are 0 (negative side) or 1 (positive side).</summary>
        public static Vector3 CornerPosition(int bx, int bz, int sx, int sz)
        {
            Vector3 c = BlockCentre(bx, bz);
            return new Vector3(c.x + (sx == 1 ? WalkOffset : -WalkOffset), SidewalkHeight, c.z + (sz == 1 ? WalkOffset : -WalkOffset));
        }

        /// <summary>
        /// Pedestrian graph edge. direction 0 = along the block (flip x side), 1 = along the block (flip z side),
        /// 2 = cross the road in x, 3 = cross the road in z. Returns false when the edge leaves the city.
        /// </summary>
        public static bool TryPedNeighbour(int bx, int bz, int sx, int sz, int direction,
            out int nbx, out int nbz, out int nsx, out int nsz)
        {
            nbx = bx; nbz = bz; nsx = sx; nsz = sz;
            switch (direction)
            {
                case 0: nsx = 1 - sx; return true;
                case 1: nsz = 1 - sz; return true;
                case 2:
                    nbx = sx == 1 ? bx + 1 : bx - 1;
                    nsx = 1 - sx;
                    return nbx >= -Half && nbx <= Half - 1;
                case 3:
                    nbz = sz == 1 ? bz + 1 : bz - 1;
                    nsz = 1 - sz;
                    return nbz >= -Half && nbz <= Half - 1;
                default:
                    return false;
            }
        }
    }
}
