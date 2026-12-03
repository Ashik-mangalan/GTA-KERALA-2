using System.Collections.Generic;
using UnityEngine;

namespace Prototype
{
    /// <summary>
    /// Maps colliders to the <see cref="IDriveable"/> that owns them so gameplay code can resolve an
    /// overlap result without calling GetComponent at runtime. Vehicles register in OnEnable.
    /// </summary>
    public static class DriveableRegistry
    {
        private static readonly Dictionary<Collider, IDriveable> Owners = new Dictionary<Collider, IDriveable>(64);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Owners.Clear();

        /// <summary>Registers every collider of a vehicle.</summary>
        public static void Register(IDriveable owner, Collider[] colliders)
        {
            if (owner == null || colliders == null) return;
            for (int i = 0; i < colliders.Length; i++)
                if (colliders[i]) Owners[colliders[i]] = owner;
        }

        /// <summary>Removes every collider of a vehicle.</summary>
        public static void Unregister(Collider[] colliders)
        {
            if (colliders == null) return;
            for (int i = 0; i < colliders.Length; i++)
                if (colliders[i]) Owners.Remove(colliders[i]);
        }

        /// <summary>Finds the vehicle that owns a collider.</summary>
        public static bool TryGetOwner(Collider collider, out IDriveable owner)
        {
            owner = null;
            return collider && Owners.TryGetValue(collider, out owner);
        }
    }
}
