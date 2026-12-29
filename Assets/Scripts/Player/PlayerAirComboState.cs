using AdventuresOfInertia.Core;
using UnityEngine;

namespace AdventuresOfInertia.Player
{
    /// <summary>
    /// Zero-gravity Air Attack combo state (AirSlash1 -> AirSlash2) with Dash/Dodge cancel support.
    /// </summary>
    public sealed class PlayerAirComboState : PlayerStateBase
    {
        private int _comboIndex;
        private float _elapsed;
        private bool _hitboxOpened;
        private bool _chainQueued;

        public int CurrentAirComboIndex => _comboIndex;

        public PlayerAirComboState(PlayerController player, StateMachine sm) : base(player, sm) { }
        public override PlayerMovementStateId StateId => PlayerMovementStateId.AirAttack;

        public void ResetCombo() => _comboIndex = 0;

        public override void Enter()
        {
            Player.SetGravityEnabled(false);
            Player.SetVelocityY(0f);
            StartStep(_comboIndex);
        }

        public override void FixedTick(float fixedDeltaTime)
        {
            if (Player.TryConsumeBufferedDash())
            {
                Sm.ChangeState(Player.DashDodgeState);
                return;
            }

            ComboStepConfig cfg = Player.GetAirComboConfig(_comboIndex);
            _elapsed += fixedDeltaTime;
            Player.SetVelocityY(0f);

            float swingDur = Mathf.Max(0.05f, cfg.duration);
            float norm = _elapsed / swingDur;
            bool inHoldPhase = norm >= 1f;
            bool shouldBeActive = !inHoldPhase && norm >= cfg.activeStartNormalized && norm <= cfg.activeEndNormalized;

            if (inHoldPhase)
                Player.DampHorizontalVelocity(40f, fixedDeltaTime);
            else
                Player.ApplyHorizontalMovement(Player.MoveInputX, fixedDeltaTime);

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

            if (inHoldPhase && _chainQueued && _comboIndex + 1 < Player.AirComboStepCount)
            {
                Player.Hitbox?.EndSwing();
                _comboIndex++;
                StartStep(_comboIndex);
                return;
            }

            float totalDur = swingDur + Mathf.Max(0f, cfg.endFrameHoldDuration);
            if (_elapsed < totalDur)
                return;

            Player.Hitbox?.EndSwing();

            _comboIndex = 0;
            Sm.ChangeState(Player.IsGrounded ? Player.LandState : Player.FallState);
        }

        public override void Exit()
        {
            Player.Hitbox?.EndSwing();
            Player.SetGravityEnabled(true);
            _chainQueued = false;
        }

        private void StartStep(int index)
        {
            _elapsed = 0f;
            _hitboxOpened = false;
            _chainQueued = false;

            ComboStepConfig cfg = Player.GetAirComboConfig(index);
            Player.PlayAirComboAnim(index, cfg.animFps);
            Player.ApplyForwardStepImpulse(cfg.forwardStepImpulse);
        }
    }
}
