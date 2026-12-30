using AdventuresOfInertia.Core;
using UnityEngine;

namespace AdventuresOfInertia.Enemy
{
    /// <summary>
    /// Enemy hit-zone collider routing sword impacts through CombatResolver (Armoured vs. Vulnerable).
    /// </summary>
    [RequireComponent(typeof(BoxCollider2D))]
    public class EnemyHitZone : MonoBehaviour, IHitboxReceiver
    {
        [SerializeField] private HitZoneType zoneType = HitZoneType.Vulnerable;
        [SerializeField] private HealthComponent targetHealth;
        [SerializeField] private EnemyController enemyController;

        public HitZoneType ZoneType => zoneType;

        private void Awake()
        {
            var box = GetComponent<BoxCollider2D>();
            if (box != null)
                box.isTrigger = true;
            if (targetHealth == null)
                targetHealth = GetComponentInParent<HealthComponent>();
            if (enemyController == null)
                enemyController = GetComponentInParent<EnemyController>();
        }

        public void Configure(HitZoneType type, HealthComponent health, EnemyController enemy = null)
        {
            zoneType = type;
            targetHealth = health;
            enemyController = enemy != null ? enemy : GetComponentInParent<EnemyController>();
        }

        public bool OnHitReceived(HitInfo hit)
        {
            var result = CombatResolver.ResolveHit(targetHealth, zoneType, hit);
            if (result == HitResolutionResult.Ignored)
                return false;

            enemyController?.TriggerHitZoneFeedback(zoneType, result == HitResolutionResult.Accepted);
            return result == HitResolutionResult.Accepted;
        }
    }
}
