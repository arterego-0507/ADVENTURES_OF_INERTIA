namespace AdventuresOfInertia.Core
{
    public enum HitZoneType
    {
        Vulnerable,
        Armoured
    }

    public enum HitResolutionResult
    {
        Ignored,
        RejectedArmoured,
        Accepted
    }

    /// <summary>
    /// Centralizes hit validation so armoured zones reject damage and vulnerable zones apply damage cleanly.
    /// </summary>
    public static class CombatResolver
    {
        public static HitResolutionResult ResolveHit(HealthComponent targetHealth, HitZoneType zoneType, HitInfo hit)
        {
            if (targetHealth == null || targetHealth.IsDead)
                return HitResolutionResult.Ignored;

            if (zoneType == HitZoneType.Armoured)
                return HitResolutionResult.RejectedArmoured;

            return targetHealth.TakeDamage(hit.Damage, hit)
                ? HitResolutionResult.Accepted
                : HitResolutionResult.Ignored;
        }
    }
}
