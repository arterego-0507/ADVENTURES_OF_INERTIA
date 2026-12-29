namespace AdventuresOfInertia.Core
{
    /// <summary>
    /// Contract for actors that temporarily pause horizontal steering during physics knockback/rebound.
    /// </summary>
    public interface IKnockbackReceiver
    {
        void ApplyHorizontalLock(float duration);
        void OnWallBounce(int awayFacingDir, float lockDuration);
    }
}
