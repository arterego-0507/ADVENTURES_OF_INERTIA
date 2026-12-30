using AdventuresOfInertia.Core;
using AdventuresOfInertia.Player;
using UnityEngine;

namespace AdventuresOfInertia.Enemy
{
    /// <summary>
    /// 2D trigger hitbox active during the Colossus's forward Kick strike frames to knock Inertia back.
    /// </summary>
    [RequireComponent(typeof(BoxCollider2D))]
    public class EnemyKickHitbox : MonoBehaviour
    {
        [SerializeField] private Vector2 localOffset = new Vector2(0.38f, 0.16f);
        [SerializeField] private Vector2 hitboxSize = new Vector2(0.36f, 0.24f);

        private BoxCollider2D _trigger;
        private Vector2 _knockback;
        private bool _isActive;
        private bool _hitThisSwing;

        public bool IsActive => _isActive;

        private void Awake() => EnsureConfigured();
        private void Reset() => EnsureConfigured();

        private void EnsureConfigured()
        {
            _trigger = GetComponent<BoxCollider2D>();
            _trigger.isTrigger = true;
            _trigger.size = hitboxSize;
            _trigger.offset = localOffset;
            _trigger.enabled = false;
        }

        public void BeginKick(int facingDir, Vector2 worldKnockback)
        {
            _hitThisSwing = false;
            _knockback = worldKnockback;
            _isActive = true;

            if (_trigger != null)
            {
                _trigger.offset = new Vector2(Mathf.Abs(localOffset.x) * (facingDir >= 0 ? 1f : -1f), localOffset.y);
                _trigger.size = hitboxSize;
                _trigger.enabled = true;
            }
        }

        public void EndKick()
        {
            _isActive = false;
            if (_trigger != null)
                _trigger.enabled = false;
        }

        private void OnTriggerEnter2D(Collider2D other) => TryHit(other);
        private void OnTriggerStay2D(Collider2D other) => TryHit(other);

        private void TryHit(Collider2D other)
        {
            if (!_isActive || _hitThisSwing || other == null)
                return;

            var player = other.GetComponentInParent<PlayerController>();
            if (player == null)
                return;

            _hitThisSwing = true;
            var receiver = other.GetComponentInParent<IHitboxReceiver>();
            if (receiver != null)
            {
                receiver.OnHitReceived(new HitInfo
                {
                    Damage = 1,
                    Knockback = _knockback,
                    HitPoint = other.ClosestPoint(transform.position),
                    ComboStep = 1
                });
            }
            else
            {
                player.ApplyEnemyKnockback(_knockback, 0.32f);
            }
        }
    }
}
