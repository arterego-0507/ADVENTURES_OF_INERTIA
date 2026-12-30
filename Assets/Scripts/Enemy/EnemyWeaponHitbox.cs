using AdventuresOfInertia.Core;
using AdventuresOfInertia.Player;
using UnityEngine;

namespace AdventuresOfInertia.Enemy
{
    /// <summary>
    /// Trigger hitbox active during the Colossus's Wooden Weapon Smash strike frames.
    /// </summary>
    [RequireComponent(typeof(BoxCollider2D))]
    public class EnemyWeaponHitbox : MonoBehaviour
    {
        [SerializeField] private Vector2 localOffset = new Vector2(0.55f, 0.22f);
        [SerializeField] private Vector2 hitboxSize = new Vector2(0.48f, 0.42f);

        private BoxCollider2D _trigger;
        private Vector2 _knockback;
        private int _damage;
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

        public Vector3 GetImpactWorldPosition(int facingDir) =>
            transform.parent != null
                ? transform.parent.TransformPoint(new Vector3(Mathf.Abs(localOffset.x) * (facingDir >= 0 ? 1f : -1f), 0f, 0f))
                : transform.position;

        public void BeginSmash(int facingDir, int damage, Vector2 worldKnockback)
        {
            _hitThisSwing = false;
            _damage = Mathf.Max(1, damage);
            _knockback = worldKnockback;
            _isActive = true;

            if (_trigger != null)
            {
                _trigger.offset = new Vector2(Mathf.Abs(localOffset.x) * (facingDir >= 0 ? 1f : -1f), localOffset.y);
                _trigger.size = hitboxSize;
                _trigger.enabled = true;
            }
        }

        public void EndSmash()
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
            receiver?.OnHitReceived(new HitInfo
            {
                Damage = _damage,
                Knockback = _knockback,
                HitPoint = other.ClosestPoint(transform.position),
                ComboStep = 1
            });
        }
    }
}
