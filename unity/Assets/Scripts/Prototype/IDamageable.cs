namespace Prototype
{
    /// <summary>Anything that can take damage (player, NPC, vehicle).</summary>
    public interface IDamageable
    {
        /// <summary>Current health, 0 = dead.</summary>
        float Health { get; }
        /// <summary>Applies damage; implementations raise their own events.</summary>
        void TakeDamage(float amount);
    }
}
