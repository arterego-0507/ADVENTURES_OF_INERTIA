using System;
using System.Collections.Generic;
using AdventuresOfInertia.Core;
using UnityEngine;

namespace AdventuresOfInertia.Player
{
    /// <summary>
    /// 2D trigger hitbox active only during strike frames; guarantees at most one hit per target per swing.
    /// </summary>
    [RequireComponent(typeof(BoxCollider2D))]
    public class PlayerHitbox : MonoBehaviour
    {
        public event Action<HitInfo> OnHitLanded;
        [SerializeField] private Vector2 localOffset = new Vector2(0.75f, 0.65f);
        [SerializeField] private Vector2 hitboxSize = new Vector2(1.1f, 0.9f);

        private BoxCollider2D _trigger;
        private readonly HashSet<IHitboxReceiver> _hitTargets = new HashSet<IHitboxReceiver>();
        private HitInfo _currentHit;
        private bool _isActive;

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

        public void BeginSwing(int facingDir, HitInfo hitInfo)
        {
            _hitTargets.Clear();
            _currentHit = hitInfo;
            _isActive = true;

            if (_trigger != null)
            {
                _trigger.offset = new Vector2(Mathf.Abs(localOffset.x) * (facingDir >= 0 ? 1f : -1f), localOffset.y);
                _trigger.size = hitboxSize;
                _trigger.enabled = true;
            }
        }

        public void EndSwing()
        {
            _isActive = false;
            if (_trigger != null)
                _trigger.enabled = false;
        }

        private void OnTriggerEnter2D(Collider2D other) => TryHit(other);
        private void OnTriggerStay2D(Collider2D other) => TryHit(other);

        private void TryHit(Collider2D other)
        {
            if (!_isActive || other == null)
                return;

            var receiver = other.GetComponentInParent<IHitboxReceiver>();
            if (receiver == null || !_hitTargets.Add(receiver))
                return;

            var hit = _currentHit;
            hit.HitPoint = other.ClosestPoint(transform.position);
            receiver.OnHitReceived(hit);
            OnHitLanded?.Invoke(hit);
        }
    }
}
