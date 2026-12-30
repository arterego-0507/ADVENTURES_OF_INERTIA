using System;
using AdventuresOfInertia.Player;
using UnityEngine;

namespace AdventuresOfInertia.Enemy
{
    /// <summary>
    /// Rebound collider activated next to the Colossus during ReboundTrap to bounce Inertia
    /// back toward the side wall and deal damage on each impact.
    /// </summary>
    [RequireComponent(typeof(BoxCollider2D))]
    public class EnemyReboundWall : MonoBehaviour
    {
        [SerializeField] private Vector2 localOffset = new Vector2(0.42f, 0.36f);
        [SerializeField] private Vector2 colliderSize = new Vector2(0.24f, 0.70f);

        private BoxCollider2D _trigger;
        private int _reflectDir;
        private Action<PlayerController> _onBounceHit;
        private float _cooldown;

        public bool IsActive => _trigger != null && _trigger.enabled;

        private void Awake() => EnsureConfigured();
        private void Reset() => EnsureConfigured();

        private void EnsureConfigured()
        {
            _trigger = GetComponent<BoxCollider2D>();
            _trigger.isTrigger = true;
            _trigger.size = colliderSize;
            _trigger.offset = localOffset;
            _trigger.enabled = false;
        }

        public void Activate(int sideDir, Action<PlayerController> onBounceHit)
        {
            _reflectDir = sideDir >= 0 ? 1 : -1;
            _onBounceHit = onBounceHit;
            _cooldown = 0f;
            if (_trigger != null)
            {
                _trigger.offset = new Vector2(Mathf.Abs(localOffset.x) * _reflectDir, localOffset.y);
                _trigger.size = colliderSize;
                _trigger.enabled = true;
            }
        }

        public void Deactivate()
        {
            _onBounceHit = null;
            if (_trigger != null)
                _trigger.enabled = false;
        }

        private void FixedUpdate()
        {
            if (_cooldown > 0f)
                _cooldown = Mathf.Max(0f, _cooldown - Time.fixedDeltaTime);
        }

        private void OnTriggerEnter2D(Collider2D other) => TryBounce(other);
        private void OnTriggerStay2D(Collider2D other) => TryBounce(other);

        private void TryBounce(Collider2D other)
        {
            if (!IsActive || _cooldown > 0f || other == null)
                return;

            var player = other.GetComponentInParent<PlayerController>();
            if (player == null || !player.IsInReboundTrap || player.IsDefeated)
                return;

            _cooldown = 0.08f;
            player.ReflectReboundVelocity(_reflectDir);
            _onBounceHit?.Invoke(player);
        }
    }
}
