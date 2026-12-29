using AdventuresOfInertia.Core;

namespace AdventuresOfInertia.Player
{
    public enum PlayerMovementStateId
    {
        Idle,
        Run,
        Jump,
        Fall,
        Land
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

        public override void FixedTick(float fixedDeltaTime)
        {
            Player.ApplyHorizontalMovement(0f, fixedDeltaTime);

            if (Player.TryConsumeBufferedJump())
            {
                Sm.ChangeState(Player.JumpState);
                return;
            }

            if (!Player.IsGrounded)
            {
                Sm.ChangeState(Player.FallState);
                return;
            }

            if (UnityEngine.Mathf.Abs(Player.MoveInputX) > 0.01f)
                Sm.ChangeState(Player.RunState);
        }
    }

    public sealed class PlayerRunState : PlayerStateBase
    {
        public PlayerRunState(PlayerController player, StateMachine sm) : base(player, sm) { }
        public override PlayerMovementStateId StateId => PlayerMovementStateId.Run;

        public override void FixedTick(float fixedDeltaTime)
        {
            Player.ApplyHorizontalMovement(Player.MoveInputX, fixedDeltaTime);

            if (Player.TryConsumeBufferedJump())
            {
                Sm.ChangeState(Player.JumpState);
                return;
            }

            if (!Player.IsGrounded)
            {
                Sm.ChangeState(Player.FallState);
                return;
            }

            if (UnityEngine.Mathf.Abs(Player.MoveInputX) <= 0.01f)
                Sm.ChangeState(Player.IdleState);
        }
    }

    public sealed class PlayerJumpState : PlayerStateBase
    {
        public PlayerJumpState(PlayerController player, StateMachine sm) : base(player, sm) { }
        public override PlayerMovementStateId StateId => PlayerMovementStateId.Jump;

        public override void Enter() => Player.ExecuteJumpLaunch();

        public override void FixedTick(float fixedDeltaTime)
        {
            Player.ApplyHorizontalMovement(Player.MoveInputX, fixedDeltaTime);
            Player.ApplyVerticalGravity(fixedDeltaTime);

            if (Player.VerticalVelocity <= 0f)
                Sm.ChangeState(Player.FallState);
        }
    }

    public sealed class PlayerFallState : PlayerStateBase
    {
        public PlayerFallState(PlayerController player, StateMachine sm) : base(player, sm) { }
        public override PlayerMovementStateId StateId => PlayerMovementStateId.Fall;

        public override void FixedTick(float fixedDeltaTime)
        {
            Player.ApplyHorizontalMovement(Player.MoveInputX, fixedDeltaTime);
            Player.ApplyVerticalGravity(fixedDeltaTime);

            if (Player.TryConsumeBufferedJump())
            {
                Sm.ChangeState(Player.JumpState);
                return;
            }

            if (Player.IsGrounded && Player.VerticalVelocity <= 0.05f)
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
            Player.SetVelocityY(0f);
        }

        public override void FixedTick(float fixedDeltaTime)
        {
            Player.ApplyHorizontalMovement(Player.MoveInputX, fixedDeltaTime);
            _landTimer -= fixedDeltaTime;

            if (Player.TryConsumeBufferedJump())
            {
                Sm.ChangeState(Player.JumpState);
                return;
            }

            if (!Player.IsGrounded)
            {
                Sm.ChangeState(Player.FallState);
                return;
            }

            if (_landTimer <= 0f)
                Sm.ChangeState(UnityEngine.Mathf.Abs(Player.MoveInputX) > 0.01f ? Player.RunState : Player.IdleState);
        }
    }
}
