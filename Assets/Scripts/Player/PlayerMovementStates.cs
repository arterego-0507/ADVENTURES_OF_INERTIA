using AdventuresOfInertia.Core;
using UnityEngine;

namespace AdventuresOfInertia.Player
{
    public enum PlayerMovementStateId
    {
        Idle,
        Walk,
        Run,
        Jump,
        Fall,
        Land,
        WallBounce,
        Attack,
        DashDodge,
        AirAttack
    }

    public abstract class PlayerStateBase : IState
    {
        protected readonly PlayerController Player;
        protected readonly StateMachine Sm;

        protected PlayerStateBase(PlayerController player, StateMachine sm)
        {
            Player = player;
            Sm = sm;
        }

        public abstract PlayerMovementStateId StateId { get; }
        public virtual void Enter() { }
        public virtual void Tick(float deltaTime) { }
        public virtual void FixedTick(float fixedDeltaTime) { }
        public virtual void Exit() { }
    }

    public sealed class PlayerIdleState : PlayerStateBase
    {
        public PlayerIdleState(PlayerController player, StateMachine sm) : base(player, sm) { }
        public override PlayerMovementStateId StateId => PlayerMovementStateId.Idle;

        public override void Enter() => Player.PlayIdleAnim();

        public override void FixedTick(float fixedDeltaTime)
        {
            Player.ApplyHorizontalMovement(0f, fixedDeltaTime);

            if (Player.TryConsumeBufferedDash()) { Sm.ChangeState(Player.DashDodgeState); return; }
            if (Player.TryConsumeBufferedAttack()) { Player.AttackState.ResetCombo(); Sm.ChangeState(Player.AttackState); return; }
            if (Player.TryConsumeBufferedJump()) { Sm.ChangeState(Player.JumpState); return; }
            if (!Player.IsGrounded && !Player.HasCoyoteTime) { Sm.ChangeState(Player.FallState); return; }

            if (Mathf.Abs(Player.MoveInputX) > 0.01f)
                Sm.ChangeState(Player.IsRunning ? Player.RunState : Player.WalkState);
        }
    }

    public abstract class PlayerGroundedMoveState : PlayerStateBase
    {
        protected PlayerGroundedMoveState(PlayerController player, StateMachine sm) : base(player, sm) { }

        protected abstract float TargetSpeed { get; }

        public override void FixedTick(float fixedDeltaTime)
        {
            if (Player.TryConsumeBufferedDash()) { Sm.ChangeState(Player.DashDodgeState); return; }
            if (Player.TryConsumeBufferedAttack()) { Player.AttackState.ResetCombo(); Sm.ChangeState(Player.AttackState); return; }
            if (Player.TryConsumeBufferedJump()) { Sm.ChangeState(Player.JumpState); return; }

            Player.ApplyHorizontalMovement(Player.MoveInputX, fixedDeltaTime, TargetSpeed);
            if (!Player.IsGrounded && !Player.HasCoyoteTime) { Sm.ChangeState(Player.FallState); return; }

            if (Mathf.Abs(Player.MoveInputX) <= 0.01f)
            {
                Sm.ChangeState(Player.IdleState);
                return;
            }

            IState desired = Player.IsRunning ? Player.RunState : Player.WalkState;
            if (!ReferenceEquals(Sm.CurrentState, desired))
                Sm.ChangeState(desired);
        }
    }

    public sealed class PlayerWalkState : PlayerGroundedMoveState
    {
        public PlayerWalkState(PlayerController player, StateMachine sm) : base(player, sm) { }
        public override PlayerMovementStateId StateId => PlayerMovementStateId.Walk;
        protected override float TargetSpeed => Player.WalkSpeed;
        public override void Enter() => Player.PlayWalkAnim();
    }

    public sealed class PlayerRunState : PlayerGroundedMoveState
    {
        public PlayerRunState(PlayerController player, StateMachine sm) : base(player, sm) { }
        public override PlayerMovementStateId StateId => PlayerMovementStateId.Run;
        protected override float TargetSpeed => Player.RunSpeed;
        public override void Enter() => Player.PlayRunAnim();
    }

    public sealed class PlayerJumpState : PlayerStateBase
    {
        public PlayerJumpState(PlayerController player, StateMachine sm) : base(player, sm) { }
        public override PlayerMovementStateId StateId => PlayerMovementStateId.Jump;

        public override void Enter()
        {
            Player.ExecuteJumpLaunch();
            Player.PlayJumpLaunchAnim();
        }

        public override void FixedTick(float fixedDeltaTime)
        {
            if (Player.TryConsumeBufferedDash()) { Sm.ChangeState(Player.DashDodgeState); return; }
            if (Player.TryConsumeBufferedAttack()) { Player.AirAttackState.ResetCombo(); Sm.ChangeState(Player.AirAttackState); return; }

            Player.ApplyHorizontalMovement(Player.MoveInputX, fixedDeltaTime);
            Player.SyncGravityScale(false, fixedDeltaTime);

            if (Player.VerticalVelocity <= 0f && !Player.IsInApexZone)
                Sm.ChangeState(Player.FallState);
        }
    }

    public sealed class PlayerFallState : PlayerStateBase
    {
        public PlayerFallState(PlayerController player, StateMachine sm) : base(player, sm) { }
        public override PlayerMovementStateId StateId => PlayerMovementStateId.Fall;

        public override void Enter() => Player.PlayFallAnim();

        public override void FixedTick(float fixedDeltaTime)
        {
            if (Player.TryConsumeBufferedDash()) { Sm.ChangeState(Player.DashDodgeState); return; }
            if (Player.TryConsumeBufferedAttack()) { Player.AirAttackState.ResetCombo(); Sm.ChangeState(Player.AirAttackState); return; }

            Player.ApplyHorizontalMovement(Player.MoveInputX, fixedDeltaTime);
            Player.SyncGravityScale(true, fixedDeltaTime);

            if (Player.TryConsumeBufferedJump()) { Sm.ChangeState(Player.JumpState); return; }

            if (Player.IsGrounded && Player.VerticalVelocity <= 0.5f)
                Sm.ChangeState(Player.LandState);
        }
    }

    public sealed class PlayerLandState : PlayerStateBase
    {
        private float _landTimer;

        public PlayerLandState(PlayerController player, StateMachine sm) : base(player, sm) { }
        public override PlayerMovementStateId StateId => PlayerMovementStateId.Land;

        public override void Enter()
        {
            _landTimer = Player.LandRecoveryDuration;
            Player.SyncGravityScale(false);
            Player.PlayLandAnim();
            Player.TriggerSquashStretch(new Vector2(1.14f, 0.86f));
        }

        public override void FixedTick(float fixedDeltaTime)
        {
            Player.ApplyHorizontalMovement(Player.MoveInputX, fixedDeltaTime);
            _landTimer -= fixedDeltaTime;

            if (Player.TryConsumeBufferedDash()) { Sm.ChangeState(Player.DashDodgeState); return; }
            if (Player.TryConsumeBufferedAttack()) { Player.AttackState.ResetCombo(); Sm.ChangeState(Player.AttackState); return; }
            if (Player.TryConsumeBufferedJump()) { Sm.ChangeState(Player.JumpState); return; }
            if (!Player.IsGrounded && !Player.HasCoyoteTime) { Sm.ChangeState(Player.FallState); return; }

            if (_landTimer <= 0f)
            {
                if (Mathf.Abs(Player.MoveInputX) <= 0.01f) Sm.ChangeState(Player.IdleState);
                else Sm.ChangeState(Player.IsRunning ? Player.RunState : Player.WalkState);
            }
        }
    }

    public sealed class PlayerWallBounceState : PlayerStateBase
    {
        public PlayerWallBounceState(PlayerController player, StateMachine sm) : base(player, sm) { }
        public override PlayerMovementStateId StateId => PlayerMovementStateId.WallBounce;

        public override void Enter() => Player.PlayWallBounceFrame();

        public override void FixedTick(float fixedDeltaTime)
        {
            Player.SyncGravityScale(Player.VerticalVelocity < 0f);

            if (!Player.IsGrounded)
                Player.PlayWallBounceFrame();

            if (!Player.IsHorizontalLocked)
            {
                if (!Player.IsGrounded && !Player.HasCoyoteTime)
                    Sm.ChangeState(Player.FallState);
                else if (Mathf.Abs(Player.MoveInputX) > 0.01f)
                    Sm.ChangeState(Player.IsRunning ? Player.RunState : Player.WalkState);
                else
                    Sm.ChangeState(Player.IdleState);
            }
        }
    }
}
