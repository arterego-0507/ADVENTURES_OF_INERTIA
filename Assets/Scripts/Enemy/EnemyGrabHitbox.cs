using System;
using AdventuresOfInertia.Player;
using UnityEngine;

namespace AdventuresOfInertia.Enemy
{
    /// <summary>
    /// Mid-air/forward grab trigger active during the Colossus's Grab window.
    /// </summary>
    [RequireComponent(typeof(BoxCollider2D))]
    public class EnemyGrabHitbox : MonoBehaviour
    {
        [SerializeField] private Vector2 localOffset = new Vector2(0.45f, 0.34f);
        [SerializeField] private Vector2 hitboxSize = new Vector2(0.48f, 0.44f);

        private BoxCollider2D _trigger;
        private Action<PlayerController> _onGrabbed;
        private bool _isActive;
        private bool _caught;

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

        public void BeginGrab(int facingDir, Action<PlayerController> onGrabbed)
        {
            _caught = false;
            _onGrabbed = onGrabbed;
            _isActive = true;

            if (_trigger != null)
            {
                _trigger.offset = new Vector2(Mathf.Abs(localOffset.x) * (facingDir >= 0 ? 1f : -1f), localOffset.y);
                _trigger.size = hitboxSize;
                _trigger.enabled = true;
            }
        }

        public void EndGrab()
        {
            _isActive = false;
            _onGrabbed = null;
            if (_trigger != null)
                _trigger.enabled = false;
        }

        private void OnTriggerEnter2D(Collider2D other) => TryCatch(other);
        private void OnTriggerStay2D(Collider2D other) => TryCatch(other);

        private void TryCatch(Collider2D other)
        {
            if (!_isActive || _caught || other == null)
                return;

            var player = other.GetComponentInParent<PlayerController>();
            if (player == null || player.IsDefeated)
                return;

            // Only catch airborne players who are not actively Air-Dashing / Backflipping
            if (player.IsGrounded || player.CurrentStateId == PlayerMovementStateId.DashDodge)
                return;

            _caught = true;
            var cb = _onGrabbed;
            EndGrab();
            cb?.Invoke(player);
        }
    }
}
