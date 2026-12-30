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
        WeaponSmash,
        Grab,
        ReboundTrap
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
    /// Starting statue/bowing pose; activates straight into Roar when Inertia enters detection range.
    /// </summary>
    public sealed class EnemyIntroStatueState : EnemyStateBase
    {
        public EnemyIntroStatueState(EnemyController enemy, StateMachine sm) : base(enemy, sm) { }
        public override EnemyStateId StateId => EnemyStateId.IntroStatue;

        public override void Enter()
        {
            Enemy.PlayIdleAnim();
            Enemy.FaceTargetImmediate();
            Enemy.SetStateBanner("STATUE");
        }

        public override void FixedTick(float fixedDeltaTime)
        {
            Enemy.DampHorizontalVelocity(Enemy.GroundDeceleration, fixedDeltaTime);
            if (Enemy.HasTarget && Enemy.DistanceToTarget <= Enemy.DetectRange)
                Sm.ChangeState(Enemy.RoarState);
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
            Enemy.SetStateBanner("IDLE");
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

            _decisionTimer -= fixedDeltaTime;
            if (_decisionTimer > 0f)
                return;

            if (Enemy.IsTargetBehind)
            {
                Sm.ChangeState(Enemy.RepositionState);
                return;
            }

            // Blind Colossus strikes the ground to sense the player instead of chasing freely
            Sm.ChangeState(Enemy.WeaponSmashState);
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
            Enemy.SetStateBanner("WALK");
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
            Enemy.SetStateBanner("KICK!");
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
    /// Roar bounces tiles on both sides and opens the leg-gap corridor before returning to combat.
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
            Enemy.TriggerRoarBothSidesBounce();
            Enemy.SetStateBanner("ROAR!");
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
                Sm.ChangeState(Enemy.WeaponSmashState);
        }

        public override void Exit() => Enemy.SetLegGapOpen(false);
    }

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
            Enemy.SetStateBanner("TURNING");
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
            Enemy.SetStateBanner("RECOVERY");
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
    /// Attack 01 (Wooden Weapon Smash) -> triggers GroundWave (lifts player) + side wall pulse -> Grab Anticipation.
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
            Enemy.SetStateBanner("STRIKE ANTICIPATION");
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
                Enemy.SetStateBanner("GROUND STRIKE!");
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
                Sm.ChangeState(Enemy.GrabState);
            }
        }

        public override void Exit() => Enemy.EndWeaponHitbox();
    }

    /// <summary>
    /// Blind Colossus Catch & Dash Anticipation: waits for Inertia to become airborne in traversal bounds,
    /// then dashes horizontally to catch mid-air -> ReboundTrap, or strikes ground again on timeout.
    /// </summary>
    public sealed class EnemyGrabState : EnemyStateBase
    {
        private float _elapsed;
        private bool _dashing;
        private bool _caught;

        public EnemyGrabState(EnemyController enemy, StateMachine sm) : base(enemy, sm) { }
        public override EnemyStateId StateId => EnemyStateId.Grab;

        public override void Enter()
        {
            _elapsed = 0f;
            _dashing = false;
            _caught = false;
            Enemy.PlayIdleAnim();
            Enemy.SetTint(new Color(1f, 0.55f, 0.15f, 1f));
            Enemy.SetStateBanner("CATCH ANTICIPATION");
        }

        public override void FixedTick(float fixedDeltaTime)
        {
            if (_caught)
                return;

            _elapsed += fixedDeltaTime;

            if (!_dashing && Enemy.IsPlayerAirborneInTraversalBounds())
            {
                _dashing = true;
                _elapsed = 0f;
                Enemy.FaceTargetImmediate();
                Enemy.SetStateBanner("DASH CATCH!");
                Enemy.BeginGrabHitbox(OnCaught);
            }

            if (_dashing)
            {
                int dir = Enemy.DirectionToTarget;
                if (Enemy.CanWalkInDirection(dir) && Enemy.DistanceToTarget > 0.4f)
                    Enemy.ApplyDashCatchMovement(dir, fixedDeltaTime);
                else
                    Enemy.DampHorizontalVelocity(Enemy.GroundDeceleration, fixedDeltaTime);

                if (_elapsed >= Enemy.GrabActiveDuration)
                {
                    Enemy.EndGrabHitbox();
                    Enemy.StartGrabCooldown();
                    Sm.ChangeState(Enemy.RoarState);
                }
                return;
            }

            Enemy.DampHorizontalVelocity(Enemy.GroundDeceleration, fixedDeltaTime);
            if (_elapsed >= Enemy.GrabPrepDuration)
            {
                Enemy.StartGrabCooldown();
                Sm.ChangeState(Enemy.WeaponSmashState);
            }
        }

        public override void Exit()
        {
            Enemy.EndGrabHitbox();
            Enemy.RestoreBaseTint();
        }

        private void OnCaught(Player.PlayerController player)
        {
            _caught = true;
            Enemy.StartGrabCooldown();
            Enemy.SetCapturedPlayer(player);
            Sm.ChangeState(Enemy.ReboundTrapState);
        }
    }

    /// <summary>
    /// Attack 04: Zero-gravity horizontal bounce between the closest side wall and ReboundWallCollider.
    /// Each hit against Colossus's rebound collider deals damage until Inertia dies on the 4th hit.
    /// </summary>
    public sealed class EnemyReboundTrapState : EnemyStateBase
    {
        private float _elapsed;
        private int _wallDir;
        private bool _launched;

        public EnemyReboundTrapState(EnemyController enemy, StateMachine sm) : base(enemy, sm) { }
        public override EnemyStateId StateId => EnemyStateId.ReboundTrap;

        public override void Enter()
        {
            _elapsed = 0f;
            _launched = false;
            Enemy.SetStateBanner("REBOUND TRAP!");
            var p = Enemy.CapturedPlayer;
            if (p != null)
            {
                _wallDir = Enemy.GetClosestWallDirection();
                p.BeginGrabbed();
                p.SetGrabbedPosition(Enemy.GetReboundStartPosition(_wallDir));
                Enemy.ActivateReboundWall(_wallDir, OnReboundColliderHit);
            }
        }

        public override void FixedTick(float fixedDeltaTime)
        {
            var p = Enemy.CapturedPlayer;
            if (p == null)
            {
                Sm.ChangeState(Enemy.RecoveryState);
                return;
            }

            _elapsed += fixedDeltaTime;
            Enemy.DampHorizontalVelocity(Enemy.GroundDeceleration, fixedDeltaTime);

            if (!_launched && _elapsed >= 0.12f)
            {
                _launched = true;
                float lockedY = Enemy.transform.position.y + Enemy.ReboundHeightY;
                p.BeginZeroGravityRebound(lockedY, _wallDir, Enemy.ReboundSpeed);
            }

            if (p.IsDefeated || _elapsed >= 5.0f)
            {
                p.EndZeroGravityRebound();
                Enemy.DeactivateReboundWall();
                Enemy.SetCapturedPlayer(null);
                Sm.ChangeState(Enemy.RecoveryState);
            }
        }

        public override void Exit()
        {
            Enemy.DeactivateReboundWall();
            var p = Enemy.CapturedPlayer;
            if (p != null)
            {
                p.EndZeroGravityRebound();
                Enemy.SetCapturedPlayer(null);
            }
        }

        private void OnReboundColliderHit(Player.PlayerController player)
        {
            player.ApplyReboundDamage(1);
            Enemy.TriggerFootstepVibration();
        }
    }
}
