using UnityEngine;

namespace AdventuresOfInertia.Core
{
    public struct HitInfo
    {
        public int Damage;
        public Vector2 Knockback;
        public Vector2 HitPoint;
        public int ComboStep;
    }

    /// <summary>
    /// Contract for targets that can receive melee/hitbox impacts.
    /// </summary>
    public interface IHitboxReceiver
    {
        bool OnHitReceived(HitInfo hit);
    }
}
