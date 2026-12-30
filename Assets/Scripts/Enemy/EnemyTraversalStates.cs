using AdventuresOfInertia.Core;
using UnityEngine;

namespace AdventuresOfInertia.Enemy
{
    public enum EnemyStateId
    {
        IntroStatue,
        Idle,
        Walk,
        Reposition,
        Recovery,
        Kick,
        Roar,
        WeaponSmash
    }

    public abstract class EnemyStateBase : IState
    {
        protected readonly EnemyController Enemy;
        protected readonly StateMachine Sm;

        protected EnemyStateBase(EnemyController enemy, StateMachine sm)
        {
            Enemy = enemy;
            Sm = sm;
        }

        public abstract EnemyStateId StateId { get; }
        public virtual void Enter() { }
        public virtual void Tick(float deltaTime) { }
        public virtual void FixedTick(float fixedDeltaTime) { }
        public virtual void Exit() { }
    }

    /// <summary>
    /// Starting statue/bowing pose looking toward the player's entry until Inertia enters detection range.
    /// </summary>
    public sealed class EnemyIntroStatueState : EnemyStateBase
    {
        public EnemyIntroStatueState(EnemyController enemy, StateMachine sm) : base(enemy, sm) { }
        public override EnemyStateId StateId => EnemyStateId.IntroStatue;

        public override void Enter()
        {
            Enemy.PlayIdleAnim();
            Enemy.FaceTargetImmediate();
        }

        public override void FixedTick(float fixedDeltaTime)
        {
            Enemy.DampHorizontalVelocity(Enemy.GroundDeceleration, fixedDeltaTime);
            if (Enemy.HasTarget && Enemy.DistanceToTarget <= Enemy.DetectRange)
                Sm.ChangeState(Enemy.IdleState);
        }
    }

    public sealed class EnemyIdleState : EnemyStateBase
    {
        private float _decisionTimer;

        public EnemyIdleState(EnemyController enemy, StateMachine sm) : base(enemy, sm) { }
        public override EnemyStateId StateId => EnemyStateId.Idle;

        public override void Enter()
        {
            _decisionTimer = Enemy.IdleDecisionDelay;
            Enemy.PlayIdleAnim();
        }

        public override void FixedTick(float fixedDeltaTime)
        {
            Enemy.DampHorizontalVelocity(Enemy.GroundDeceleration, fixedDeltaTime);

            if (!Enemy.HasTarget)
                return;

            if (Enemy.ShouldTriggerRoar())
            {
                Sm.ChangeState(Enemy.RoarState);
                return;
            }

            if (Enemy.ShouldTriggerKick())
            {
                Sm.ChangeState(Enemy.KickState);
                return;
            }

            if (Enemy.ShouldTriggerWeaponSmash())
            {
                Sm.ChangeState(Enemy.WeaponSmashState);
                return;
            }

            if (Enemy.ShouldTriggerWeaponSmash())
            {
                Sm.ChangeState(Enemy.WeaponSmashState);
                return;
            }

            _decisionTimer -= fixedDeltaTime;
            if (_decisionTimer > 0f)
                return;

            if (Enemy.IsTargetBehind)
            {
                Sm.ChangeState(Enemy.RepositionState);
                return;
            }

            float dist = Enemy.DistanceToTarget;
            int desiredDir = dist > Enemy.PreferredMaxRange ? Enemy.DirectionToTarget : -Enemy.DirectionToTarget;
            if ((dist > Enemy.PreferredMaxRange || dist < Enemy.PreferredMinRange) && Enemy.CanWalkInDirection(desiredDir))
            {
                Sm.ChangeState(Enemy.WalkState);
                return;
            }

            _decisionTimer = Enemy.IdleDecisionDelay;
        }
    }

    public sealed class EnemyWalkState : EnemyStateBase
    {
        private float _stepTimer;

        public EnemyWalkState(EnemyController enemy, StateMachine sm) : base(enemy, sm) { }
        public override EnemyStateId StateId => EnemyStateId.Walk;

        public override void Enter()
        {
            _stepTimer = Enemy.StepVibrationInterval * 0.5f;
            Enemy.PlayWalkAnim();
        }

        public override void FixedTick(float fixedDeltaTime)
        {
            if (!Enemy.HasTarget)
            {
                Sm.ChangeState(Enemy.IdleState);
                return;
            }

            if (Enemy.ShouldTriggerRoar())
            {
                Sm.ChangeState(Enemy.RoarState);
                return;
            }

            if (Enemy.ShouldTriggerKick())
            {
                Sm.ChangeState(Enemy.KickState);
                return;
            }

            if (Enemy.ShouldTriggerWeaponSmash())
            {
                Sm.ChangeState(Enemy.WeaponSmashState);
                return;
            }

            if (Enemy.ShouldTriggerWeaponSmash())
            {
                Sm.ChangeState(Enemy.WeaponSmashState);
                return;
            }

            if (Enemy.IsTargetBehind)
            {
                Sm.ChangeState(Enemy.RepositionState);
                return;
            }

            float dist = Enemy.DistanceToTarget;
            if (dist >= Enemy.PreferredMinRange && dist <= Enemy.PreferredMaxRange)
            {
                Sm.ChangeState(Enemy.RecoveryState);
                return;
            }

            int moveDir = dist > Enemy.PreferredMaxRange ? Enemy.DirectionToTarget : -Enemy.DirectionToTarget;
            if (!Enemy.CanWalkInDirection(moveDir))
            {
                Enemy.DampHorizontalVelocity(Enemy.GroundDeceleration, fixedDeltaTime);
                Sm.ChangeState(Enemy.IdleState);
                return;
            }
            Enemy.ApplyHorizontalMovement(moveDir, fixedDeltaTime, false);

            if (Enemy.IsGrounded)
            {
                _stepTimer -= fixedDeltaTime;
                if (_stepTimer <= 0f)
                {
                    _stepTimer = Enemy.StepVibrationInterval;
                    Enemy.TriggerFootstepVibration();
                }
            }
        }
    }

    /// <summary>
    /// Forward Kick blocking Inertia from crossing the legs when the Colossus is not roaring.
    /// </summary>
    public sealed class EnemyKickState : EnemyStateBase
    {
        private float _elapsed;
        private bool _hitboxOpened;

        public EnemyKickState(EnemyController enemy, StateMachine sm) : base(enemy, sm) { }
        public override EnemyStateId StateId => EnemyStateId.Kick;

        public override void Enter()
        {
            _elapsed = 0f;
            _hitboxOpened = false;
            Enemy.PlayKickAnim();
        }

        public override void FixedTick(float fixedDeltaTime)
        {
            _elapsed += fixedDeltaTime;
            Enemy.DampHorizontalVelocity(Enemy.GroundDeceleration, fixedDeltaTime);

            float norm = _elapsed / Mathf.Max(0.05f, Enemy.KickDuration);
            bool active = norm >= Enemy.KickActiveStart && norm <= Enemy.KickActiveEnd;

            if (active && !_hitboxOpened)
            {
                _hitboxOpened = true;
                Enemy.BeginKickHitbox();
                Enemy.TriggerFootstepVibration();
            }
            else if (!active && _hitboxOpened)
            {
                Enemy.EndKickHitbox();
            }

            if (_elapsed >= Enemy.KickDuration)
            {
                Enemy.EndKickHitbox();
                Enemy.StartKickCooldown();
                Sm.ChangeState(Enemy.RecoveryState);
            }
        }

        public override void Exit() => Enemy.EndKickHitbox();
    }

    /// <summary>
    /// Roar opens the leg-gap corridor for RoarAnimDuration + PostRoarOpenCooldown,
    /// allowing Inertia to dash through and attack from behind before the Colossus turns.
    /// </summary>
    public sealed class EnemyRoarState : EnemyStateBase
    {
        private float _elapsed;

        public EnemyRoarState(EnemyController enemy, StateMachine sm) : base(enemy, sm) { }
        public override EnemyStateId StateId => EnemyStateId.Roar;

        public override void Enter()
        {
            _elapsed = 0f;
            Enemy.SetLegGapOpen(true);
            Enemy.PlayRoarAnim();
            Enemy.TriggerFootstepVibration();
        }

        public override void FixedTick(float fixedDeltaTime)
        {
            _elapsed += fixedDeltaTime;
            Enemy.DampHorizontalVelocity(Enemy.GroundDeceleration, fixedDeltaTime);

            if (_elapsed < Enemy.RoarAnimDuration + Enemy.PostRoarOpenCooldown)
                return;

            Enemy.SetLegGapOpen(false);
            Enemy.ResetRoarCycleTimer();

            if (Enemy.IsTargetBehind)
                Sm.ChangeState(Enemy.RepositionState);
            else
                Sm.ChangeState(Enemy.RecoveryState);
        }

        public override void Exit() => Enemy.SetLegGapOpen(false);
    }

    /// <summary>
    /// Deliberate turn-around reaction when Inertia crosses through the leg gap behind the Colossus.
    /// </summary>
    public sealed class EnemyRepositionState : EnemyStateBase
    {
        private float _timer;
        private bool _turned;

        public EnemyRepositionState(EnemyController enemy, StateMachine sm) : base(enemy, sm) { }
        public override EnemyStateId StateId => EnemyStateId.Reposition;

        public override void Enter()
        {
            _timer = 0f;
            _turned = false;
            Enemy.PlayIdleAnim();
        }

        public override void FixedTick(float fixedDeltaTime)
        {
            _timer += fixedDeltaTime;
            Enemy.DampHorizontalVelocity(Enemy.GroundDeceleration, fixedDeltaTime);

            if (!_turned && _timer >= Enemy.TurnReactionDelay)
            {
                _turned = true;
                Enemy.FaceTargetImmediate();
                Enemy.TriggerFootstepVibration();
            }

            if (_timer >= Enemy.TurnReactionDelay + Enemy.PostTurnSettleDuration)
                Sm.ChangeState(Enemy.RecoveryState);
        }
    }

    public sealed class EnemyRecoveryState : EnemyStateBase
    {
        private float _timer;

        public EnemyRecoveryState(EnemyController enemy, StateMachine sm) : base(enemy, sm) { }
        public override EnemyStateId StateId => EnemyStateId.Recovery;

        public override void Enter()
        {
            _timer = Enemy.RecoveryDuration;
            Enemy.PlayIdleAnim();
        }

        public override void FixedTick(float fixedDeltaTime)
        {
            _timer -= fixedDeltaTime;
            Enemy.DampHorizontalVelocity(Enemy.GroundDeceleration, fixedDeltaTime);

            if (_timer <= 0f)
                Sm.ChangeState(Enemy.IdleState);
        }
    }

    /// <summary>
    /// Attack 01 (Wooden Weapon Smash) -> triggers Attack 02 (Travelling Ground Wave) at impact.
    /// </summary>
    public sealed class EnemyWeaponSmashState : EnemyStateBase
    {
        private float _elapsed;
        private bool _hitboxOpened;
        private bool _waveTriggered;

        public EnemyWeaponSmashState(EnemyController enemy, StateMachine sm) : base(enemy, sm) { }
        public override EnemyStateId StateId => EnemyStateId.WeaponSmash;

        public override void Enter()
        {
            _elapsed = 0f;
            _hitboxOpened = false;
            _waveTriggered = false;
            Enemy.PlayWeaponSmashAnim();
        }

        public override void FixedTick(float fixedDeltaTime)
        {
            _elapsed += fixedDeltaTime;
            Enemy.DampHorizontalVelocity(Enemy.GroundDeceleration, fixedDeltaTime);

            float norm = _elapsed / Mathf.Max(0.05f, Enemy.WeaponSmashDuration);
            bool active = norm >= Enemy.WeaponSmashActiveStart && norm <= Enemy.WeaponSmashActiveEnd;

            if (active && !_hitboxOpened)
            {
                _hitboxOpened = true;
                Enemy.BeginWeaponHitbox();
                if (!_waveTriggered)
                {
                    _waveTriggered = true;
                    Enemy.TriggerWeaponGroundWave();
                }
            }
            else if (!active && _hitboxOpened)
            {
                Enemy.EndWeaponHitbox();
            }

            if (_elapsed >= Enemy.WeaponSmashDuration)
            {
                Enemy.EndWeaponHitbox();
                Enemy.StartWeaponSmashCooldown();
                Sm.ChangeState(Enemy.RecoveryState);
            }
        }

        public override void Exit() => Enemy.EndWeaponHitbox();
    }
}
