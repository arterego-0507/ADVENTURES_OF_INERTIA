using AdventuresOfInertia.Core;
using AdventuresOfInertia.Player;
using NUnit.Framework;
using UnityEngine;

namespace AdventuresOfInertia.Tests.EditMode
{
    public class PlayerComboTests
    {
        private sealed class MockHitboxReceiver : MonoBehaviour, IHitboxReceiver
        {
            public int HitCount;
            public HitInfo LastHit;

            public bool OnHitReceived(HitInfo hit)
            {
                HitCount++;
                LastHit = hit;
                return true;
            }
        }

        [Test]
        public void Hitbox_BeginsDisabled_AndFlipsOffsetWithFacing()
        {
            var go = new GameObject("Hitbox");
            var hitbox = go.AddComponent<PlayerHitbox>();
            var col = go.GetComponent<BoxCollider2D>();

            Assert.IsFalse(col.enabled);
            Assert.IsTrue(col.isTrigger);

            hitbox.BeginSwing(-1, new HitInfo { Damage = 1, ComboStep = 1 });
            Assert.IsTrue(col.enabled);
            Assert.Less(col.offset.x, 0f);

            hitbox.EndSwing();
            Assert.IsFalse(col.enabled);
            Object.DestroyImmediate(go);
        }
    }
}
