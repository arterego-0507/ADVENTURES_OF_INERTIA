using AdventuresOfInertia.Core;
using NUnit.Framework;
using UnityEngine;

namespace AdventuresOfInertia.Tests.EditMode
{
    public class CombatResolverTests
    {
        [Test]
        public void HealthComponent_ClampsDamageAndFiresDefeatedEvent()
        {
            var go = new GameObject("TestHealth");
            var health = go.AddComponent<HealthComponent>();
            health.Configure(4);

            bool defeated = false;
            health.OnDefeated += () => defeated = true;

            Assert.IsTrue(health.TakeDamage(2));
            Assert.AreEqual(2, health.CurrentHealth);
            Assert.IsFalse(defeated);

            Assert.IsTrue(health.TakeDamage(5));
            Assert.AreEqual(0, health.CurrentHealth);
            Assert.IsTrue(health.IsDead);
            Assert.IsTrue(defeated);

            Assert.IsFalse(health.TakeDamage(1), "Dead health should ignore further damage.");
            Object.DestroyImmediate(go);
        }

        [Test]
        public void CombatResolver_RejectsArmouredHit_AndAcceptsVulnerableHit()
        {
            var go = new GameObject("BossHealth");
            var health = go.AddComponent<HealthComponent>();
            health.Configure(10);

            var hit = new HitInfo { Damage = 2, ComboStep = 1 };

            Assert.AreEqual(HitResolutionResult.RejectedArmoured,
                CombatResolver.ResolveHit(health, HitZoneType.Armoured, hit));
            Assert.AreEqual(10, health.CurrentHealth, "Armoured leg hit must deal 0 damage.");

            Assert.AreEqual(HitResolutionResult.Accepted,
                CombatResolver.ResolveHit(health, HitZoneType.Vulnerable, hit));
            Assert.AreEqual(8, health.CurrentHealth, "Vulnerable upper-body hit must deal damage.");

            Object.DestroyImmediate(go);
        }
    }
}
