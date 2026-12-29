using AdventuresOfInertia.Core;
using UnityEngine;

namespace AdventuresOfInertia.Player
{
    public enum DashDodgeMode
    {
        GroundSlide,
        AirDash,
        Backflip
    }

    /// <summary>
    /// Handles 2-phase Ground Dash Slide, Air Dash, and Backflip Dodge (Active Burst -> Settle-Up).
    /// </summary>
    public sealed class PlayerDashDodgeState : PlayerStateBase
    {
        private float _elapsed;
        private float _duration;
        private float _settleDuration;
        private DashDodgeMode _mode;
        private bool _colliderLowered;

        public DashDodgeMode ActiveMode => _mode;

        public PlayerDashDodgeState(PlayerController player, StateMachine sm) : base(player, sm) { }
        public override PlayerMovementStateId StateId => PlayerMovementStateId.DashDodge;

        public override void Enter()
        {
            _elapsed = 0f;
            bool backHeld = Player.MoveInputX * Player.FacingDirection < -0.2f;

            if (backHeld)
            {
                _mode = DashDodgeMode.Backflip;
                _duration = Player.BackflipDuration;
                _settleDuration = Player.BackflipSettleDuration;
                Player.PlayBackflipFrame(0);
                Player.ExecuteBackflipImpulse();
                return;
            }

            if (Player.IsGrounded)
            {
                _mode = DashDodgeMode.GroundSlide;
                _duration = Player.GroundSlideDuration;
                _settleDuration = Player.GroundSlideSettleDuration;
                _colliderLowered = true;
                Player.SetSlideColliderActive(true);
                Player.PlayDashSlideFrame(0);
                Player.TriggerSquashStretch(new Vector2(1.14f, 0.86f));
                Player.ExecuteForwardDashImpulse(Player.GroundSlideImpulse * Player.EvaluateDashSpeedMultiplier(0f));
            }
            else
            {
                _mode = DashDodgeMode.AirDash;
                _duration = Player.AirDashDuration;
                _settleDuration = Player.AirDashSettleDuration;
                Player.SetGravityEnabled(false);
                Player.SetVelocityY(0f);
                Player.PlayDashSlideFrame(0);
                Player.TriggerSquashStretch(new Vector2(1.14f, 0.86f));
                Player.ExecuteForwardDashImpulse(Player.AirDashImpulse * Player.EvaluateDashSpeedMultiplier(0f));
            }
        }

        public override void FixedTick(float fixedDeltaTime)
        {
            _elapsed += fixedDeltaTime;
            bool inSettlePhase = _elapsed >= _duration;

            if (inSettlePhase)
            {
                float settleNorm = (_elapsed - _duration) / Mathf.Max(0.01f, _settleDuration);

                if (_mode == DashDodgeMode.GroundSlide)
                {
                    Player.PlayDashSlideFrame(settleNorm < 0.5f ? 2 : 3);
                    Player.DampHorizontalVelocity(65f, fixedDeltaTime);
                }
                else if (_mode == DashDodgeMode.AirDash)
                {
                    Player.PlayDashSlideFrame(settleNorm < 0.5f ? 2 : 3);
                    Player.DampHorizontalVelocity(65f, fixedDeltaTime);
                    Player.SetVelocityY(0f);
                }
                else if (_mode == DashDodgeMode.Backflip)
                {
                    // Pause on the 7th frame (index 6) during settle-up, then release through frame 8 at exit.
                    int pauseIdx = Mathf.Min(6, Mathf.Max(0, Player.BackflipFrameCount - 1));
                    Player.PlayBackflipFrame(pauseIdx);
                    Player.DampHorizontalVelocity(50f, fixedDeltaTime);
                    Player.SyncGravityScale(Player.VerticalVelocity < 0f, fixedDeltaTime);
                }

                if (_elapsed < _duration + _settleDuration)
                    return;

                if (_mode == DashDodgeMode.Backflip && Player.BackflipFrameCount >= 8)
                    Player.PlayBackflipFrame(7);
            }
            else
            {
                float norm = _elapsed / Mathf.Max(0.01f, _duration);

                if (_mode == DashDodgeMode.GroundSlide)
                {
                    Player.PlayDashSlideFrame(norm < 0.14f ? 0 : 1);
                    Player.SetVelocityX(Player.FacingDirection * Player.GroundSlideImpulse * Player.EvaluateDashSpeedMultiplier(norm));
                }
                else if (_mode == DashDodgeMode.AirDash)
                {
                    Player.PlayDashSlideFrame(norm < 0.14f ? 0 : 1);
                    Player.SetVelocityX(Player.FacingDirection * Player.AirDashImpulse * Player.EvaluateDashSpeedMultiplier(norm));
                    Player.SetVelocityY(0f);
                }
                else if (_mode == DashDodgeMode.Backflip)
                {
                    int frameCount = Player.BackflipFrameCount;
                    int travelFrames = Mathf.Max(1, frameCount - 1);
                    int idx = Mathf.Clamp(Mathf.FloorToInt(norm * travelFrames), 0, Mathf.Max(0, frameCount - 2));
                    Player.PlayBackflipFrame(idx);
                    Player.SetVelocityX(-Player.FacingDirection * Player.BackflipHorizontalImpulse * Player.EvaluateBackflipSpeedMultiplier(norm));
                    Player.SyncGravityScale(Player.VerticalVelocity < 0f, fixedDeltaTime);
                }

                return;
            }

            if (Player.TryConsumeBufferedAttack())
            {
                if (Player.IsGrounded)
                {
                    Player.AttackState.ResetCombo();
                    Sm.ChangeState(Player.AttackState);
                }
                else
                {
                    Player.AirAttackState.ResetCombo();
                    Sm.ChangeState(Player.AirAttackState);
                }
                return;
            }

            if (Player.TryConsumeBufferedJump())
            {
                Sm.ChangeState(Player.JumpState);
                return;
            }

            if (!Player.IsGrounded && !Player.HasCoyoteTime)
                Sm.ChangeState(Player.FallState);
            else if (Mathf.Abs(Player.MoveInputX) > 0.01f)
                Sm.ChangeState(Player.IsRunning ? Player.RunState : Player.WalkState);
            else
                Sm.ChangeState(Player.IdleState);
        }

        public override void Exit()
        {
            if (_colliderLowered)
            {
                _colliderLowered = false;
                Player.SetSlideColliderActive(false);
            }

            if (_mode == DashDodgeMode.AirDash)
                Player.SetGravityEnabled(true);
        }
    }
}
