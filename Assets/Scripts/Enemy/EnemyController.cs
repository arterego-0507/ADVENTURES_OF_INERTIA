using AdventuresOfInertia.Arena;
using AdventuresOfInertia.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace AdventuresOfInertia.Enemy
{
    /// <summary>
    /// Controls The Colossus's 4.5x-scale traversal, ground-only CircleCollider2D stability,
    /// leg-gate blocking + Kick hitbox, Roar leg-gap opening, and heavy footstep tile vibration.
    /// </summary>
    [RequireComponent(typeof(BoxCollider2D))]
    public class EnemyController : CharacterMotorBase
    {
        [Header("Traversal Tuning")]
        [SerializeField] private float enemyMass = 80f;
        [SerializeField] private float walkSpeed = 2.1f;
        [SerializeField] private float groundAcceleration = 32f;
        [SerializeField] private float groundDeceleration = 40f;
        [SerializeField] private float minArenaX = -5.5f;
        [SerializeField] private float maxArenaX = 5.5f;
        [SerializeField] private float detectRange = 14f;
        [SerializeField] private float preferredMinRange = 2.2f;
        [SerializeField] private float preferredMaxRange = 4.0f;
        [SerializeField] private float idleDecisionDelay = 0.25f;
        [SerializeField] private float turnReactionDelay = 0.45f;
        [SerializeField] private float postTurnSettleDuration = 0.15f;
        [SerializeField] private float recoveryDuration = 0.20f;
        [SerializeField] private bool startInStatuePose = true;

        [Header("Leg-Gate, Kick & Roar")]
        [SerializeField] private BoxCollider2D legGateCollider;
        [SerializeField] private float legGateOffsetX = 0.10f;
        [SerializeField] private float legDetectRange = 1.95f;
        [SerializeField] private EnemyKickHitbox kickHitbox;
        [SerializeField] private float kickDuration = 0.45f;
        [SerializeField] private float kickActiveStart = 0.35f;
        [SerializeField] private float kickActiveEnd = 0.72f;
        [SerializeField] private Vector2 kickKnockback = new Vector2(11.5f, 4.5f);
        [SerializeField] private float kickCooldown = 0.65f;
        [SerializeField] private float roarCycleInterval = 4.5f;
        [SerializeField] private float roarAnimDuration = 1.1f;
        [SerializeField] private float postRoarOpenCooldown = 2.0f;

        [Header("Wooden Weapon Smash & Ground Wave")]
        [SerializeField] private EnemyWeaponHitbox weaponHitbox;
        [SerializeField] private GroundWaveController groundWaveController;
        [SerializeField] private float weaponAttackRange = 4.6f;
        [SerializeField] private float weaponSmashDuration = 0.85f;
        [SerializeField] private float weaponSmashActiveStart = 0.45f;
        [SerializeField] private float weaponSmashActiveEnd = 0.72f;
        [SerializeField] private int weaponSmashDamage = 1;
        [SerializeField] private Vector2 weaponSmashKnockback = new Vector2(10f, 3.5f);
        [SerializeField] private float weaponSmashCooldown = 2.6f;

        [Header("Grab & Rebound Trap")]
        [SerializeField] private EnemyGrabHitbox grabHitbox;
        [SerializeField] private EnemyReboundWall reboundWall;
        [SerializeField] private float grabRange = 5.0f;
        [SerializeField] private float grabJumpHeight = 0.25f;
        [SerializeField] private float grabPrepDuration = 1.6f;
        [SerializeField] private float grabActiveDuration = 0.48f;
        [SerializeField] private float grabCooldown = 1.5f;
        [SerializeField] private float dashCatchSpeed = 14f;
        [SerializeField] private float reboundSpeed = 24f;
        [SerializeField] private float reboundHeightY = 1.4f;
        [SerializeField] private float leftWallX = -8.5f;
        [SerializeField] private float rightWallX = 8.5f;
        [SerializeField] private TextMesh stateBannerText;

        [Header("Ground Check & Foot Vibration")]
        [SerializeField] private ArenaController arenaController;
        [SerializeField] private Vector2 groundCheckOffset = new Vector2(0f, -0.10f);
        [SerializeField] private Vector2 groundCheckSize = new Vector2(1.8f, 0.25f);
        [SerializeField] private float footHalfWidth = 1.1f;
        [SerializeField] private float stepVibrationInterval = 0.42f;
        [SerializeField] private float stepVibrationImpulse = 4.5f;
        [SerializeField] private LayerMask groundLayer = ~0;
        [SerializeField] private float footCircleRadius = 0.14f;
        [SerializeField] private float footCircleSpacingX = 0.16f;
        [SerializeField] private float colliderEdgeRadius = 0.06f;

        [Header("Target & Visuals")]
        [SerializeField] private Transform playerTarget;
        [SerializeField] private SpriteFrameAnimator spriteAnimator;
        [SerializeField] private Sprite[] idleWeaponSprites;
        [SerializeField] private Sprite[] walkWeaponSprites;
        [SerializeField] private Sprite[] kickWeaponSprites;
        [SerializeField] private Sprite[] roarWeaponSprites;
        [SerializeField] private Sprite[] weaponSmashSprites;
        [SerializeField] private float idleFps = 6f;
        [SerializeField] private float walkFps = 7f;
        [SerializeField] private float kickFps = 11f;
        [SerializeField] private float roarFps = 5f;
        [SerializeField] private float weaponSmashFps = 10f;

        private readonly StateMachine _stateMachine = new StateMachine();
        private readonly Collider2D[] _groundHits = new Collider2D[6];
        private BoxCollider2D _boxCollider;
        private CircleCollider2D[] _footCircles;
        private Vector2 _groundedColliderSize;
        private Vector2 _groundedColliderOffset;
        private Vector2 _airColliderSize;
        private Vector2 _airColliderOffset;
        private float _kickCooldownTimer;
        private float _weaponSmashCooldownTimer;
        private float _grabCooldownTimer;
        private float _roarCycleTimer;
        private float _hitFlashTimer;
        private bool _roarRequested;
        private bool _defeatLogged;
        private int _footStepParity = 1;
        private Color _baseTint;
        private HealthComponent _healthComponent;
        private string _currentStateBanner = "STATUE";
        public Player.PlayerController CapturedPlayer { get; private set; }

        public EnemyIntroStatueState IntroStatueState { get; private set; }
        public EnemyIdleState IdleState { get; private set; }
        public EnemyWalkState WalkState { get; private set; }
        public EnemyRepositionState RepositionState { get; private set; }
        public EnemyRecoveryState RecoveryState { get; private set; }
        public EnemyKickState KickState { get; private set; }
        public EnemyRoarState RoarState { get; private set; }
        public EnemyWeaponSmashState WeaponSmashState { get; private set; }
        public EnemyGrabState GrabState { get; private set; }
        public EnemyReboundTrapState ReboundTrapState { get; private set; }

        public bool IsDefeated => _healthComponent != null && _healthComponent.IsDead;
        public float GrabPrepDuration => grabPrepDuration;
        public float GrabActiveDuration => grabActiveDuration;
        public float ReboundSpeed => reboundSpeed;
        public float ReboundHeightY => reboundHeightY;
        public bool IsGrounded { get; private set; }
        public bool IsLegGapOpen { get; private set; }
        public bool HasTarget => playerTarget != null;
        public float DetectRange => detectRange;
        public float PreferredMinRange => preferredMinRange;
        public float PreferredMaxRange => preferredMaxRange;
        public float IdleDecisionDelay => idleDecisionDelay;
        public float TurnReactionDelay => turnReactionDelay;
        public float PostTurnSettleDuration => postTurnSettleDuration;
        public float RecoveryDuration => recoveryDuration;
        public float GroundDeceleration => groundDeceleration;
        public float StepVibrationInterval => stepVibrationInterval;
        public float KickDuration => kickDuration;
        public float KickActiveStart => kickActiveStart;
        public float KickActiveEnd => kickActiveEnd;
        public float RoarAnimDuration => roarAnimDuration;
        public float PostRoarOpenCooldown => postRoarOpenCooldown;
        public float WeaponSmashDuration => weaponSmashDuration;
        public float WeaponSmashActiveStart => weaponSmashActiveStart;
        public float WeaponSmashActiveEnd => weaponSmashActiveEnd;
        public float DistanceToTarget => playerTarget != null ? Mathf.Abs(playerTarget.position.x - transform.position.x) : float.MaxValue;
        public int DirectionToTarget => playerTarget != null && playerTarget.position.x < transform.position.x ? -1 : 1;
        public bool IsTargetBehind => playerTarget != null && Mathf.Abs(playerTarget.position.x - transform.position.x) > 0.25f && DirectionToTarget != FacingDirection;
        public EnemyStateId CurrentStateId => (_stateMachine.CurrentState as EnemyStateBase)?.StateId ?? EnemyStateId.Idle;

        protected override void Awake()
        {
            base.Awake();
            var sr = GetComponentInChildren<SpriteRenderer>();
            _baseTint = sr != null ? sr.color : Color.white;
            Rb.mass = Mathf.Max(1f, enemyMass);
            Rb.freezeRotation = true;
            Rb.interpolation = RigidbodyInterpolation2D.Interpolate;

            _boxCollider = GetComponent<BoxCollider2D>();
            if (_boxCollider != null)
            {
                if (_boxCollider.sharedMaterial == null)
                    _boxCollider.sharedMaterial = new PhysicsMaterial2D("EnemyZeroFriction") { friction = 0f, bounciness = 0f };

                _footCircles = GetComponents<CircleCollider2D>();
                if (_footCircles == null || _footCircles.Length == 0)
                {
                    if (_boxCollider.edgeRadius < 0.001f && colliderEdgeRadius > 0f && _boxCollider.size.x > colliderEdgeRadius * 2.5f && _boxCollider.size.y > colliderEdgeRadius * 2.5f)
                    {
                        _boxCollider.size -= new Vector2(colliderEdgeRadius * 2f, colliderEdgeRadius * 2f);
                        _boxCollider.edgeRadius = colliderEdgeRadius;
                    }

                    float totalHeight = _boxCollider.size.y + _boxCollider.edgeRadius * 2f;
                    float circleR = Mathf.Clamp(footCircleRadius, 0.08f, totalHeight * 0.35f);

                    var left = gameObject.AddComponent<CircleCollider2D>();
                    left.radius = circleR;
                    left.offset = new Vector2(-footCircleSpacingX, circleR);

                    var right = gameObject.AddComponent<CircleCollider2D>();
                    right.radius = circleR;
                    right.offset = new Vector2(footCircleSpacingX, circleR);

                    _footCircles = new[] { left, right };
                }

                for (int i = 0; i < _footCircles.Length; i++)
                {
                    if (_footCircles[i].sharedMaterial == null)
                        _footCircles[i].sharedMaterial = _boxCollider.sharedMaterial;
                    _footCircles[i].enabled = false;
                }

                _groundedColliderSize = _boxCollider.size;
                _groundedColliderOffset = _boxCollider.offset;

                float bBot = _groundedColliderOffset.y - _groundedColliderSize.y * 0.5f - _boxCollider.edgeRadius;
                float cBot = _footCircles[0].offset.y - _footCircles[0].radius;
                float gap = Mathf.Max(0f, bBot - cBot);
                _airColliderSize = _groundedColliderSize + new Vector2(0f, gap);
                _airColliderOffset = _groundedColliderOffset - new Vector2(0f, gap * 0.5f);
                _boxCollider.size = _airColliderSize;
                _boxCollider.offset = _airColliderOffset;
            }

            if (spriteAnimator == null)
                spriteAnimator = GetComponent<SpriteFrameAnimator>();
            if (kickHitbox == null)
                kickHitbox = GetComponentInChildren<EnemyKickHitbox>();
            if (weaponHitbox == null)
                weaponHitbox = GetComponentInChildren<EnemyWeaponHitbox>();
            if (grabHitbox == null)
                grabHitbox = GetComponentInChildren<EnemyGrabHitbox>();
            if (reboundWall == null)
                reboundWall = GetComponentInChildren<EnemyReboundWall>();
            if (stateBannerText == null)
                stateBannerText = GetComponentInChildren<TextMesh>();
            _healthComponent = GetComponent<HealthComponent>();

            IntroStatueState = new EnemyIntroStatueState(this, _stateMachine);
            IdleState = new EnemyIdleState(this, _stateMachine);
            WalkState = new EnemyWalkState(this, _stateMachine);
            RepositionState = new EnemyRepositionState(this, _stateMachine);
            RecoveryState = new EnemyRecoveryState(this, _stateMachine);
            KickState = new EnemyKickState(this, _stateMachine);
            RoarState = new EnemyRoarState(this, _stateMachine);
            WeaponSmashState = new EnemyWeaponSmashState(this, _stateMachine);
            GrabState = new EnemyGrabState(this, _stateMachine);
            ReboundTrapState = new EnemyReboundTrapState(this, _stateMachine);

            IgnorePlayerCollision();
            SetLegGapOpen(false);
            ResetRoarCycleTimer();
            _stateMachine.Initialize(startInStatuePose ? (IState)IntroStatueState : IdleState);
        }

        private void Update()
        {
            if (_hitFlashTimer > 0f)
            {
                _hitFlashTimer -= Time.deltaTime;
                if (_hitFlashTimer <= 0f)
                    SetTint(_baseTint);
            }

            if (IsDefeated)
            {
                if (!_defeatLogged)
                {
                    _defeatLogged = true;
                    EndKickHitbox();
                    EndWeaponHitbox();
                    SetLegGapOpen(true);
                    Debug.Log("Level Completed");
                }
                return;
            }

            if (Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame)
                TriggerRoar();

            RefreshStateBanner();
            _stateMachine.Tick(Time.deltaTime);
        }

        private void FixedUpdate()
        {
            if (IsDefeated)
            {
                DampHorizontalVelocity(groundDeceleration, Time.fixedDeltaTime);
                return;
            }

            _kickCooldownTimer = Mathf.Max(0f, _kickCooldownTimer - Time.fixedDeltaTime);
            _weaponSmashCooldownTimer = Mathf.Max(0f, _weaponSmashCooldownTimer - Time.fixedDeltaTime);
            _grabCooldownTimer = Mathf.Max(0f, _grabCooldownTimer - Time.fixedDeltaTime);
            if (!IsLegGapOpen && CurrentStateId != EnemyStateId.IntroStatue && CurrentStateId != EnemyStateId.Roar)
                _roarCycleTimer -= Time.fixedDeltaTime;

            UpdateGroundCheck();
            SyncLegGateAlignment();
            _stateMachine.FixedTick(Time.fixedDeltaTime);
        }

        public void SetPlayerTarget(Transform target)
        {
            playerTarget = target;
            IgnorePlayerCollision();
            if (CurrentStateId == EnemyStateId.IntroStatue)
                FaceTargetImmediate();
        }

        public void SetArenaController(ArenaController arena) => arenaController = arena;
        public void SetGroundWaveController(GroundWaveController wave) => groundWaveController = wave;
        public void SetLegGateCollider(BoxCollider2D gate) { legGateCollider = gate; SyncLegGateAlignment(); }
        public void SetKickHitbox(EnemyKickHitbox hitbox) => kickHitbox = hitbox;
        public void SetWeaponHitbox(EnemyWeaponHitbox hitbox) => weaponHitbox = hitbox;
        public void SetGrabHitbox(EnemyGrabHitbox hitbox) => grabHitbox = hitbox;
        public void SetReboundWall(EnemyReboundWall wall) => reboundWall = wall;
        public void SetStateBannerText(TextMesh tm) => stateBannerText = tm;
        public void SetStateBanner(string label)
        {
            _currentStateBanner = label;
            RefreshStateBanner();
        }

        private void RefreshStateBanner()
        {
            if (stateBannerText == null) return;
            bool inRange = playerTarget != null && playerTarget.position.x >= minArenaX - 1.5f && playerTarget.position.x <= maxArenaX + 1.5f && DistanceToTarget <= grabRange;
            stateBannerText.text = $"{_currentStateBanner}\n{(inRange ? "[IN RANGE]" : "[OUT OF RANGE]")}";
        }
        public void SetCapturedPlayer(Player.PlayerController player) => CapturedPlayer = player;
        public void WakeFromStatue() => _stateMachine.ChangeState(IdleState);
        public void TriggerRoar() => _roarRequested = true;
        public void TriggerWeaponSmash() => _stateMachine.ChangeState(WeaponSmashState);
        public void TriggerGrab() => _stateMachine.ChangeState(GrabState);
        public void ResetRoarCycleTimer() => _roarCycleTimer = roarCycleInterval;
        public void StartKickCooldown() => _kickCooldownTimer = kickCooldown;
        public void StartWeaponSmashCooldown() => _weaponSmashCooldownTimer = weaponSmashCooldown;
        public void StartGrabCooldown() => _grabCooldownTimer = grabCooldown;
        public void RestoreBaseTint() => SetTint(_baseTint);

        public void SetLegGapOpen(bool open)
        {
            IsLegGapOpen = open;
            if (legGateCollider != null)
                legGateCollider.enabled = !open;
        }

        public bool ShouldTriggerRoar()
        {
            if (!_roarRequested && _roarCycleTimer > 0f)
                return false;
            _roarRequested = false;
            return true;
        }

        public bool ShouldTriggerKick()
        {
            if (IsLegGapOpen || _kickCooldownTimer > 0f || playerTarget == null)
                return false;
            if (IsTargetBehind)
                return false;
            float dx = DistanceToTarget;
            float dy = playerTarget.position.y - transform.position.y;
            return dx <= legDetectRange && dy <= 1.4f;
        }

        public bool ShouldTriggerWeaponSmash()
        {
            if (IsLegGapOpen || _weaponSmashCooldownTimer > 0f || playerTarget == null || IsTargetBehind)
                return false;
            return DistanceToTarget <= weaponAttackRange && DistanceToTarget > legDetectRange;
        }

        public bool ShouldTriggerGrab()
        {
            if (IsLegGapOpen || _grabCooldownTimer > 0f || playerTarget == null || IsTargetBehind)
                return false;
            float dy = playerTarget.position.y - transform.position.y;
            return DistanceToTarget <= grabRange && dy >= grabJumpHeight;
        }

        public void BeginGrabHitbox(System.Action<Player.PlayerController> onGrabbed) =>
            grabHitbox?.BeginGrab(FacingDirection, onGrabbed);

        public void EndGrabHitbox() => grabHitbox?.EndGrab();

        public bool IsPlayerAirborneInTraversalBounds()
        {
            if (playerTarget == null) return false;
            float px = playerTarget.position.x;
            if (px < minArenaX - 1.5f || px > maxArenaX + 1.5f)
                return false;
            return (playerTarget.position.y - transform.position.y) >= grabJumpHeight;
        }

        public void ApplyDashCatchMovement(int direction, float dt)
        {
            SetFacing(direction);
            float targetVx = Mathf.Clamp(direction, -1, 1) * dashCatchSpeed;
            float maxDv = groundAcceleration * 4f * dt;
            float dv = Mathf.Clamp(targetVx - Rb.linearVelocity.x, -maxDv, maxDv);
            Rb.AddForce(Vector2.right * (dv / Mathf.Max(0.0001f, dt) * Rb.mass), ForceMode2D.Force);
        }

        public int GetClosestWallDirection()
        {
            float distLeft = Mathf.Abs(transform.position.x - leftWallX);
            float distRight = Mathf.Abs(rightWallX - transform.position.x);
            return distLeft <= distRight ? -1 : 1;
        }

        public Vector3 GetReboundStartPosition(int wallDir) =>
            new Vector3(transform.position.x + wallDir * 2.4f, transform.position.y + reboundHeightY, transform.position.z);

        public void ActivateReboundWall(int wallDir, System.Action<Player.PlayerController> onHit) =>
            reboundWall?.Activate(wallDir, onHit);

        public void DeactivateReboundWall() => reboundWall?.Deactivate();

        public void TriggerRoarBothSidesBounce()
        {
            if (arenaController != null)
                arenaController.NotifyBothSidesRoarBounce(transform.position.x, 3.2f, 0.7f);
        }

        public void BeginKickHitbox() =>
            kickHitbox?.BeginKick(FacingDirection, new Vector2(FacingDirection * Mathf.Abs(kickKnockback.x), kickKnockback.y));

        public void EndKickHitbox() => kickHitbox?.EndKick();

        public void BeginWeaponHitbox() =>
            weaponHitbox?.BeginSmash(FacingDirection, weaponSmashDamage, new Vector2(FacingDirection * Mathf.Abs(weaponSmashKnockback.x), weaponSmashKnockback.y));

        public void EndWeaponHitbox() => weaponHitbox?.EndSmash();

        public void TriggerWeaponGroundWave()
        {
            TriggerFootstepVibration();
            if (groundWaveController == null) return;
            float impactX = weaponHitbox != null
                ? weaponHitbox.GetImpactWorldPosition(FacingDirection).x
                : transform.position.x + FacingDirection * 2.2f;
            groundWaveController.TriggerWave(impactX, FacingDirection);
        }

        public void TriggerHitZoneFeedback(HitZoneType zone, bool damaged)
        {
            _hitFlashTimer = 0.10f;
            if (damaged)
                SetTint(Color.white);
            else if (zone == HitZoneType.Armoured)
                SetTint(new Color(0.65f, 0.7f, 0.85f, 1f));
        }

        public void FaceTargetImmediate()
        {
            if (playerTarget == null) return;
            SetFacing(playerTarget.position.x - transform.position.x);
        }

        public void ApplyHorizontalMovement(int direction, float dt, bool allowFlip = true)
        {
            if (allowFlip)
                SetFacing(direction);

            float targetVx = Mathf.Clamp(direction, -1, 1) * walkSpeed;
            float maxDv = groundAcceleration * dt;
            float dv = Mathf.Clamp(targetVx - Rb.linearVelocity.x, -maxDv, maxDv);
            Rb.AddForce(Vector2.right * (dv / Mathf.Max(0.0001f, dt) * Rb.mass), ForceMode2D.Force);
        }

        public void DampHorizontalVelocity(float decel, float dt)
        {
            if (Rb == null) return;
            SetVelocityX(Mathf.MoveTowards(Rb.linearVelocity.x, 0f, decel * dt));
        }

        public bool CanWalkInDirection(int dir)
        {
            if (dir < 0) return transform.position.x > minArenaX;
            if (dir > 0) return transform.position.x < maxArenaX;
            return false;
        }

        public void TriggerFootstepVibration()
        {
            if (arenaController == null || !IsGrounded)
                return;
            _footStepParity = -_footStepParity;
            float footX = transform.position.x + _footStepParity * (footCircleSpacingX * transform.localScale.x);
            arenaController.NotifyEnemyStepVibrationAt(footX, footHalfWidth, stepVibrationImpulse);
        }

        public void PlayIdleAnim() => spriteAnimator?.Play(idleWeaponSprites, idleFps, true);
        public void PlayWalkAnim() => spriteAnimator?.Play(walkWeaponSprites, walkFps, true);
        public void PlayKickAnim() => spriteAnimator?.Play(kickWeaponSprites, kickFps, false);
        public void PlayRoarAnim() => spriteAnimator?.Play(roarWeaponSprites, roarFps, false);
        public void PlayWeaponSmashAnim() => spriteAnimator?.Play(weaponSmashSprites, weaponSmashFps, false);

        private void SyncLegGateAlignment()
        {
            if (legGateCollider == null) return;
            legGateCollider.offset = new Vector2(Mathf.Abs(legGateOffsetX) * FacingDirection, legGateCollider.offset.y);
            legGateCollider.enabled = !IsLegGapOpen;
        }

        private void IgnorePlayerCollision()
        {
            if (_footCircles == null || playerTarget == null) return;
            var cols = playerTarget.GetComponentsInChildren<Collider2D>(true);
            for (int f = 0; f < _footCircles.Length; f++)
            {
                if (_footCircles[f] == null) continue;
                for (int i = 0; i < cols.Length; i++)
                {
                    if (cols[i] != null)
                        Physics2D.IgnoreCollision(_footCircles[f], cols[i], true);
                }
            }
        }

        private void UpdateGroundCheck()
        {
            Vector2 checkPos = (Vector2)transform.position + groundCheckOffset;
            var filter = new ContactFilter2D
            {
                useLayerMask = true,
                layerMask = groundLayer,
                useTriggers = false
            };
            int count = Physics2D.OverlapBox(checkPos, groundCheckSize, 0f, filter, _groundHits);
            bool foundGround = false;
            float maxFloorTopY = transform.position.y + 0.20f;

            for (int i = 0; i < count; i++)
            {
                var hit = _groundHits[i];
                if (hit == null || hit.transform.IsChildOf(transform))
                    continue;
                if (hit.TryGetComponent<ArenaTile>(out var tile) && !tile.IsFloorTile)
                    continue;
                if (hit.bounds.max.y <= maxFloorTopY)
                {
                    foundGround = true;
                    break;
                }
            }

            IsGrounded = foundGround && Rb.linearVelocity.y <= 0.5f;
            if (_footCircles != null)
            {
                for (int i = 0; i < _footCircles.Length; i++)
                {
                    if (_footCircles[i] != null)
                        _footCircles[i].enabled = IsGrounded;
                }
            }
            if (_boxCollider != null)
            {
                _boxCollider.size = IsGrounded ? _groundedColliderSize : _airColliderSize;
                _boxCollider.offset = IsGrounded ? _groundedColliderOffset : _airColliderOffset;
            }
        }
    }
}
