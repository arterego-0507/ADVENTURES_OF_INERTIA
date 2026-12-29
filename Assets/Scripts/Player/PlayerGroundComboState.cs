using System;
using AdventuresOfInertia.Core;
using UnityEngine;

namespace AdventuresOfInertia.Player
{
    [Serializable]
    public struct ComboStepConfig
    {
        public float duration;
        [Range(0f, 1f)] public float activeStartNormalized;
        [Range(0f, 1f)] public float activeEndNormalized;
        public float forwardStepImpulse;
        public int damage;
        public Vector2 knockback;
        public float animFps;
    }

    /// <summary>
    /// Ground 3-slash combo state with buffered chaining, active-frame hitbox window, and forward step impulse.
    /// </summary>
    public sealed class PlayerGroundComboState : PlayerStateBase
    {
        private int _comboIndex;
        private float _elapsed;
        private bool _hitboxOpened;
        private bool _chainQueued;

        public int CurrentComboIndex => _comboIndex;

        public PlayerGroundComboState(PlayerController player, StateMachine sm) : base(player, sm) { }
        public override PlayerMovementStateId StateId => PlayerMovementStateId.Attack;

        public void ResetCombo() => _comboIndex = 0;

        public override void Enter()
        {
            StartStep(_comboIndex);
        }

        public override void FixedTick(float fixedDeltaTime)
        {
            ComboStepConfig cfg = Player.GetComboConfig(_comboIndex);
            _elapsed += fixedDeltaTime;

            // Preserve full run/walk horizontal control while attacking
            Player.ApplyHorizontalMovement(Player.MoveInputX, fixedDeltaTime);

            float norm = _elapsed / Mathf.Max(0.05f, cfg.duration);
            bool shouldBeActive = norm >= cfg.activeStartNormalized && norm <= cfg.activeEndNormalized;

            if (shouldBeActive && !_hitboxOpened)
            {
                _hitboxOpened = true;
                var kb = new Vector2(cfg.knockback.x * Player.FacingDirection, cfg.knockback.y);
                Player.Hitbox?.BeginSwing(Player.FacingDirection, new HitInfo
                {
                    Damage = cfg.damage,
                    Knockback = kb,
                    ComboStep = _comboIndex + 1
                });
            }
            else if (!shouldBeActive && _hitboxOpened)
            {
                Player.Hitbox?.EndSwing();
            }

            if (Player.TryConsumeBufferedAttack())
                _chainQueued = true;

            if (norm < 1f)
                return;

            Player.Hitbox?.EndSwing();

            if (_chainQueued && _comboIndex + 1 < Player.ComboStepCount)
            {
                _comboIndex++;
                StartStep(_comboIndex);
                return;
            }

            _comboIndex = 0;
            if (!Player.IsGrounded && !Player.HasCoyoteTime)
                Sm.ChangeState(Player.FallState);
            else if (Mathf.Abs(Player.MoveInputX) > 0.01f)
                Sm.ChangeState(Player.IsRunning ? Player.RunState : Player.WalkState);
            else
                Sm.ChangeState(Player.IdleState);
        }

        public override void Exit()
        {
            Player.Hitbox?.EndSwing();
            _chainQueued = false;
        }

        private void StartStep(int index)
        {
            _elapsed = 0f;
            _hitboxOpened = false;
            _chainQueued = false;

            ComboStepConfig cfg = Player.GetComboConfig(index);
            Player.PlayComboAnim(index, cfg.animFps);
            Player.ApplyForwardStepImpulse(cfg.forwardStepImpulse);
        }
    }
}
