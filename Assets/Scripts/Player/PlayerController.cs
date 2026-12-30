using AdventuresOfInertia.Arena;
using AdventuresOfInertia.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace AdventuresOfInertia.Player
{
    /// <summary>
    /// Controls Inertia's locomotion, jump physics, wall bounce, and ground 3-slash combo.
    /// </summary>
    [RequireComponent(typeof(BoxCollider2D))]
    public class PlayerController : CharacterMotorBase, IKnockbackReceiver, IHitboxReceiver
    {
        [Header("Movement Tuning")]
        [SerializeField] private float walkSpeed = 3.8f;
        [SerializeField] private float moveSpeed = 7f;
        [SerializeField] private float groundAcceleration = 75f;
        [SerializeField] private float airAcceleration = 45f;
        [SerializeField] private float stickDeadzone = 0.2f;
        [SerializeField] private float colliderEdgeRadius = 0.12f;
        [SerializeField] private float footCircleRadius = 0.24f;

        [Header("Jump Feel (Apex-Derived Physics)")]
        [SerializeField] private float jumpHeight = 3.2f;
        [SerializeField] private float timeToApex = 0.36f;
        [SerializeField] private float bounceScale = 1f;
        [SerializeField] private float fallGravityMultiplier = 1.5f;
        [SerializeField] private float earlyReleaseCutMultiplier = 0.45f;
        [SerializeField] private float apexVelocityThreshold = 2.0f;
        [SerializeField] private float apexGravityMultiplier = 0.15f;
        [SerializeField] private float apexHangDuration = 0.12f;
        [SerializeField] private float coyoteTime = 0.1f;
        [SerializeField] private float jumpBufferTime = 0.13f;
        [SerializeField] private float landRecoveryDuration = 0.06f;

        [Header("Squash & Stretch / Hit-Stop")]
        [SerializeField] private Transform visualTransform;
        [SerializeField] private float squashReturnSpeed = 14f;
        [SerializeField] private float hitStopDuration = 0.045f;

        [Header("Floor Recoil Coupling")]
        [SerializeField] private ArenaController arenaController;
        [SerializeField] private float tileLaunchHeightFactor = 0.5f;

        [Header("Ground Check")]
        [SerializeField] private Vector2 groundCheckOffset = new Vector2(0f, -0.08f);
        [SerializeField] private Vector2 groundCheckSize = new Vector2(0.5f, 0.10f);
        [SerializeField] private float footHalfWidth = 0.28f;
        [SerializeField] private LayerMask groundLayer = ~0;

        [Header("Weaponized Locomotion Sprites")]
        [SerializeField] private SpriteFrameAnimator spriteAnimator;
        [SerializeField] private Sprite[] idleWeaponSprites;
        [SerializeField] private Sprite[] runWeaponSprites;
        [SerializeField] private Sprite[] jumpWeaponSprites;
        [SerializeField] private Sprite[] landWeaponSprites;
        [SerializeField] private Sprite[] wallBounceWeaponSprites;
        [SerializeField] private float idleFps = 8f;
        [SerializeField] private float walkFps = 9f;
        [SerializeField] private float runFps = 14f;
        [SerializeField] private float jumpFps = 12f;
        [SerializeField] private float landFps = 16f;

        [Header("Ground 3-Slash Combo")]
        [SerializeField] private PlayerHitbox playerHitbox;
        [SerializeField] private float attackBufferTime = 0.16f;
        [SerializeField] private Sprite[] combo1Sprites;
        [SerializeField] private Sprite[] combo2Sprites;
        [SerializeField] private Sprite[] combo3Sprites;
        [SerializeField] private ComboStepConfig[] comboSteps = new ComboStepConfig[]
        {
            new ComboStepConfig { duration = 0.22f, endFrameHoldDuration = 0.12f, activeStartNormalized = 0.25f, activeEndNormalized = 0.65f, forwardStepImpulse = 3.4f, damage = 1, knockback = new Vector2(2.5f, 0f), animFps = 20f },
            new ComboStepConfig { duration = 0.24f, endFrameHoldDuration = 0.12f, activeStartNormalized = 0.25f, activeEndNormalized = 0.65f, forwardStepImpulse = 4.0f, damage = 1, knockback = new Vector2(3.0f, 0.5f), animFps = 20f },
            new ComboStepConfig { duration = 0.30f, endFrameHoldDuration = 0.16f, activeStartNormalized = 0.30f, activeEndNormalized = 0.72f, forwardStepImpulse = 5.2f, damage = 2, knockback = new Vector2(5.5f, 1.5f), animFps = 18f }
        };

        [Header("Dash Slide, Air Dash & Backflip Dodge")]
        [SerializeField] private float dashBufferTime = 0.15f;
        [SerializeField] private float groundSlideDuration = 0.24f;
        [SerializeField] private float groundSlideSettleDuration = 0.08f;
        [SerializeField] private float groundSlideImpulse = 21f;
        [SerializeField] private float slideColliderHeightRatio = 0.55f;
        [SerializeField] private float airDashDuration = 0.16f;
        [SerializeField] private float airDashSettleDuration = 0.06f;
        [SerializeField] private float airDashImpulse = 23f;
        [SerializeField] private float backflipDuration = 0.24f;
        [SerializeField] private float backflipSettleDuration = 0.06f;
        [SerializeField] private float backflipHorizontalImpulse = 9.5f;
        [SerializeField] private float backflipVerticalImpulse = 5.5f;
        [SerializeField] private AnimationCurve dashSpeedCurve = new AnimationCurve(new Keyframe(0f, 1.25f), new Keyframe(0.35f, 1.0f), new Keyframe(1f, 0.25f));
        [SerializeField] private AnimationCurve backflipSpeedCurve = new AnimationCurve(new Keyframe(0f, 1.15f), new Keyframe(0.55f, 0.85f), new Keyframe(1f, 0.2f));
        [SerializeField] private Sprite[] dashSlideWeaponSprites;
        [SerializeField] private Sprite[] dodgeBackflipWeaponSprites;
        [SerializeField] private float dashSlideFps = 18f;
        [SerializeField] private float backflipFps = 18f;

        [Header("Target Lock-On")]
        [SerializeField] private Transform focusTarget;
        [SerializeField] private bool isLockedOn;

        [Header("Zero-Gravity Air Combo")]
        [SerializeField] private Sprite[] airSlash1Sprites;
        [SerializeField] private Sprite[] airSlash2Sprites;
        [SerializeField] private ComboStepConfig[] airComboSteps = new ComboStepConfig[]
        {
            new ComboStepConfig { duration = 0.22f, endFrameHoldDuration = 0.14f, activeStartNormalized = 0.25f, activeEndNormalized = 0.68f, forwardStepImpulse = 2.0f, damage = 1, knockback = new Vector2(2.5f, 0.5f), animFps = 18f },
            new ComboStepConfig { duration = 0.26f, endFrameHoldDuration = 0.16f, activeStartNormalized = 0.28f, activeEndNormalized = 0.72f, forwardStepImpulse = 2.5f, damage = 2, knockback = new Vector2(4.0f, -2.0f), animFps = 18f }
        };

        [Header("Health & Hurt Feedback")]
        [SerializeField] private HealthComponent healthComponent;
        [SerializeField] private float hitFlashDuration = 0.14f;
        [SerializeField] private float playerHitTimePause = 0.25f;

        [Header("Input")]
        [SerializeField] private InputActionAsset inputActions;

        private readonly StateMachine _stateMachine = new StateMachine();
        private readonly Collider2D[] _groundHits = new Collider2D[4];
        private BoxCollider2D _boxCollider;
        private CircleCollider2D _footCircle;
        private Vector2 _defaultColliderSize;
        private Vector2 _defaultColliderOffset;
        private Vector2 _airColliderSize;
        private Vector2 _airColliderOffset;
        private bool _isSlideColliderActive;
        private InputAction _moveAction;
        private InputAction _jumpAction;
        private InputAction _sprintAction;
        private InputAction _attackAction;
        private InputAction _dashAction;
        private InputAction _lockOnAction;

        private float _coyoteTimer;
        private float _jumpBufferTimer;
        private float _attackBufferTimer;
        private float _dashBufferTimer;
        private float _horizontalLockTimer;
        private float _apexHangTimer;
        private float _hitStopTimer;
        private float _hitFlashTimer;
        private float _globalHitPauseTimer;
        private Vector2 _savedHitStopVelocity;
        private Color _baseTint = Color.white;
        private bool _jumpCutEarly;
        private bool _hasManualInputOverride;
        private bool _manualSprint;
        private bool _gravityEnabled = true;

        public bool IsDefeated => healthComponent != null && healthComponent.IsDead;
        public bool IsGrabbed { get; private set; }
        public bool IsInReboundTrap { get; private set; }
        private float _reboundSpeed = 24f;
        private float _reboundLockedY;

        public PlayerIdleState IdleState { get; private set; }
        public PlayerWalkState WalkState { get; private set; }
        public PlayerRunState RunState { get; private set; }
        public PlayerJumpState JumpState { get; private set; }
        public PlayerFallState FallState { get; private set; }
        public PlayerLandState LandState { get; private set; }
        public PlayerWallBounceState WallBounceState { get; private set; }
        public PlayerGroundComboState AttackState { get; private set; }
        public PlayerDashDodgeState DashDodgeState { get; private set; }
        public PlayerAirComboState AirAttackState { get; private set; }

        public float MoveInputX { get; private set; }
        public bool IsRunning { get; private set; }
        public bool IsGrounded { get; private set; }
        public bool HasCoyoteTime => _coyoteTimer > 0f;
        public bool IsHorizontalLocked => _horizontalLockTimer > 0f;
        public float WalkSpeed => walkSpeed;
        public float RunSpeed => moveSpeed;
        public float VerticalVelocity => Rb != null ? Rb.linearVelocity.y : 0f;
        public float LandRecoveryDuration => landRecoveryDuration;
        public PlayerHitbox Hitbox => playerHitbox;
        public int ComboStepCount => comboSteps != null ? comboSteps.Length : 0;
        public int AirComboStepCount => airComboSteps != null ? airComboSteps.Length : 0;
        public float GroundSlideDuration => groundSlideDuration;
        public float GroundSlideSettleDuration => groundSlideSettleDuration;
        public float GroundSlideImpulse => groundSlideImpulse;
        public float AirDashDuration => airDashDuration;
        public float AirDashSettleDuration => airDashSettleDuration;
        public float AirDashImpulse => airDashImpulse;
        public float BackflipDuration => backflipDuration;
        public float BackflipSettleDuration => backflipSettleDuration;
        public float BackflipHorizontalImpulse => backflipHorizontalImpulse;
        public int DashSlideFrameCount => dashSlideWeaponSprites != null ? dashSlideWeaponSprites.Length : 0;
        public int BackflipFrameCount => dodgeBackflipWeaponSprites != null ? dodgeBackflipWeaponSprites.Length : 0;
        public bool IsGravityEnabled => _gravityEnabled;
        public bool IsLockedOn => isLockedOn && focusTarget != null;
        public bool IsInApexZone => _gravityEnabled && !_jumpCutEarly && _apexHangTimer > 0f && Rb != null && Mathf.Abs(Rb.linearVelocity.y) <= apexVelocityThreshold;
        public PlayerMovementStateId CurrentStateId => (_stateMachine.CurrentState as PlayerStateBase)?.StateId ?? PlayerMovementStateId.Idle;

        public static float ComputeGravity(float height, float apexTime) =>
            2f * height / (apexTime * apexTime);

        public static float ComputeLaunchSpeed(float height, float apexTime) =>
            ComputeGravity(height, apexTime) * apexTime;

        protected override void Awake()
        {
            base.Awake();
            var sr = GetComponentInChildren<SpriteRenderer>();
            _baseTint = sr != null ? sr.color : Color.white;
            if (healthComponent == null)
                healthComponent = GetComponent<HealthComponent>();
            Rb.freezeRotation = true;
            Rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            SyncGravityScale(false);

            _boxCollider = GetComponent<BoxCollider2D>();
            if (_boxCollider != null)
            {
                if (_boxCollider.edgeRadius < 0.001f && colliderEdgeRadius > 0f && _boxCollider.size.x > colliderEdgeRadius * 2.5f && _boxCollider.size.y > colliderEdgeRadius * 2.5f)
                {
                    _boxCollider.size -= new Vector2(colliderEdgeRadius * 2f, colliderEdgeRadius * 2f);
                    _boxCollider.edgeRadius = colliderEdgeRadius;
                }
                if (_boxCollider.sharedMaterial == null)
                    _boxCollider.sharedMaterial = new PhysicsMaterial2D("PlayerZeroFriction") { friction = 0f, bounciness = 0f };

                _footCircle = GetComponent<CircleCollider2D>();
                if (_footCircle == null)
                {
                    // Fallback for isolated runtime unit tests without scene-authored CircleCollider2D.
                    float boxBottomY = _boxCollider.offset.y - _boxCollider.size.y * 0.5f - _boxCollider.edgeRadius;
                    float totalHeight = _boxCollider.size.y + _boxCollider.edgeRadius * 2f;
                    float circleR = Mathf.Clamp(footCircleRadius, 0.10f, totalHeight * 0.4f);

                    _footCircle = gameObject.AddComponent<CircleCollider2D>();
                    _footCircle.radius = circleR;
                    _footCircle.offset = new Vector2(_boxCollider.offset.x, boxBottomY + circleR);

                    float trim = Mathf.Min(circleR * 0.45f, _boxCollider.size.y * 0.25f);
                    if (trim > 0.01f)
                    {
                        _boxCollider.size -= new Vector2(0f, trim);
                        _boxCollider.offset += new Vector2(0f, trim * 0.5f);
                    }
                }
                if (_footCircle.sharedMaterial == null)
                    _footCircle.sharedMaterial = _boxCollider.sharedMaterial;

                _defaultColliderSize = _boxCollider.size;
                _defaultColliderOffset = _boxCollider.offset;

                // Compute airborne BoxCollider2D bounds so bottom matches foot baseline (0.0) when CircleCollider2D is disabled in air.
                float boxBottom = _defaultColliderOffset.y - _defaultColliderSize.y * 0.5f - _boxCollider.edgeRadius;
                float circleBottom = _footCircle.offset.y - _footCircle.radius;
                float gap = Mathf.Max(0f, boxBottom - circleBottom);
                _airColliderSize = _defaultColliderSize + new Vector2(0f, gap);
                _airColliderOffset = _defaultColliderOffset - new Vector2(0f, gap * 0.5f);
                _footCircle.enabled = false;
                _boxCollider.size = _airColliderSize;
                _boxCollider.offset = _airColliderOffset;
            }

            if (spriteAnimator == null)
                spriteAnimator = GetComponent<SpriteFrameAnimator>();
            if (playerHitbox == null)
                playerHitbox = GetComponentInChildren<PlayerHitbox>();
            if (visualTransform == null && sr != null && sr.transform != transform)
                visualTransform = sr.transform;

            IdleState = new PlayerIdleState(this, _stateMachine);
            WalkState = new PlayerWalkState(this, _stateMachine);
            RunState = new PlayerRunState(this, _stateMachine);
            JumpState = new PlayerJumpState(this, _stateMachine);
            FallState = new PlayerFallState(this, _stateMachine);
            LandState = new PlayerLandState(this, _stateMachine);
            WallBounceState = new PlayerWallBounceState(this, _stateMachine);
            AttackState = new PlayerGroundComboState(this, _stateMachine);
            DashDodgeState = new PlayerDashDodgeState(this, _stateMachine);
            AirAttackState = new PlayerAirComboState(this, _stateMachine);

            _stateMachine.Initialize(IdleState);
            BindInputs();
        }

        private void OnEnable()
        {
            _moveAction?.Enable();
            _jumpAction?.Enable();
            _sprintAction?.Enable();
            _attackAction?.Enable();
            _dashAction?.Enable();
            _lockOnAction?.Enable();
            if (playerHitbox != null)
                playerHitbox.OnHitLanded += HandleHitLanded;
        }

        private void OnDisable()
        {
            if (_globalHitPauseTimer > 0f)
            {
                _globalHitPauseTimer = 0f;
                Time.timeScale = 1f;
            }
            _moveAction?.Disable();
            _jumpAction?.Disable();
            _sprintAction?.Disable();
            _attackAction?.Disable();
            _dashAction?.Disable();
            _lockOnAction?.Disable();
            if (playerHitbox != null)
                playerHitbox.OnHitLanded -= HandleHitLanded;
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus)
            {
                MoveInputX = 0f;
                IsRunning = false;
                _jumpBufferTimer = 0f;
                _attackBufferTimer = 0f;
                _dashBufferTimer = 0f;
            }
        }

        private void Update()
        {
            if (_globalHitPauseTimer > 0f)
            {
                _globalHitPauseTimer -= Time.unscaledDeltaTime;
                if (_globalHitPauseTimer <= 0f)
                    Time.timeScale = 1f;
                else
                    return;
            }

            if (_hitFlashTimer > 0f)
            {
                _hitFlashTimer -= Time.deltaTime;
                if (_hitFlashTimer <= 0f)
                    SetTint(_baseTint);
            }

            if (IsDefeated)
            {
                MoveInputX = 0f;
                IsRunning = false;
                return;
            }

            if (IsInReboundTrap)
            {
                MoveInputX = 0f;
                IsRunning = false;
                return;
            }

            if (IsInReboundTrap)
            {
                if (Rb != null)
                {
                    Rb.gravityScale = 0f;
                    var pos = Rb.position;
                    pos.y = _reboundLockedY;
                    Rb.position = pos;
                    Rb.linearVelocity = new Vector2(Rb.linearVelocity.x, 0f);
                }
                return;
            }

            if (IsGrabbed)
            {
                MoveInputX = 0f;
                IsRunning = false;
                return;
            }

            if (!_hasManualInputOverride)
                ReadInputActions();

            if (visualTransform != null && visualTransform != transform)
                visualTransform.localScale = Vector3.Lerp(visualTransform.localScale, Vector3.one, squashReturnSpeed * Time.deltaTime);

            _stateMachine.Tick(Time.deltaTime);
        }

        private void FixedUpdate()
        {
            if (IsDefeated)
            {
                DampHorizontalVelocity(45f, Time.fixedDeltaTime);
                return;
            }

            if (IsInReboundTrap)
            {
                MoveInputX = 0f;
                IsRunning = false;
                return;
            }

            if (IsInReboundTrap)
            {
                if (Rb != null)
                {
                    Rb.gravityScale = 0f;
                    var pos = Rb.position;
                    pos.y = _reboundLockedY;
                    Rb.position = pos;
                    Rb.linearVelocity = new Vector2(Rb.linearVelocity.x, 0f);
                }
                return;
            }

            if (IsGrabbed)
            {
                if (Rb != null)
                {
                    Rb.gravityScale = 0f;
                    Rb.linearVelocity = Vector2.zero;
                }
                return;
            }

            if (_hitStopTimer > 0f)
            {
                _hitStopTimer -= Time.fixedDeltaTime;
                if (Rb != null)
                {
                    Rb.gravityScale = 0f;
                    Rb.linearVelocity = Vector2.zero;
                    if (_hitStopTimer <= 0f)
                    {
                        Rb.linearVelocity = _savedHitStopVelocity;
                        SyncGravityScale(Rb.linearVelocity.y < 0f);
                    }
                }
                return;
            }

            UpdateGroundAndTimers(Time.fixedDeltaTime);
            _stateMachine.FixedTick(Time.fixedDeltaTime);
        }

        public void SetArenaController(ArenaController arena) => arenaController = arena;
        public void SetHitbox(PlayerHitbox hitbox)
        {
            if (playerHitbox != null)
                playerHitbox.OnHitLanded -= HandleHitLanded;
            playerHitbox = hitbox;
            if (playerHitbox != null && isActiveAndEnabled)
                playerHitbox.OnHitLanded += HandleHitLanded;
        }
        public void SetFocusTarget(Transform target) => focusTarget = target;
        public void ToggleLockOn() => isLockedOn = !isLockedOn && focusTarget != null;

        public void SetManualInput(float moveX, bool sprint = true)
        {
            _hasManualInputOverride = true;
            _manualSprint = sprint;
            MoveInputX = Mathf.Abs(moveX) < stickDeadzone ? 0f : Mathf.Clamp(moveX, -1f, 1f);
            IsRunning = _manualSprint;
        }

        public void RequestJump() => _jumpBufferTimer = jumpBufferTime;
        public void RequestAttack() => _attackBufferTimer = attackBufferTime;
        public void RequestDash() => _dashBufferTimer = dashBufferTime;

        public void ReleaseJump()
        {
            _jumpCutEarly = true;
            _apexHangTimer = 0f;
            if (Rb != null && Rb.linearVelocity.y > 0f)
                SetVelocityY(Rb.linearVelocity.y * earlyReleaseCutMultiplier);
        }

        public bool TryConsumeBufferedJump()
        {
            if (_jumpBufferTimer <= 0f || _coyoteTimer <= 0f)
                return false;

            _jumpBufferTimer = 0f;
            _coyoteTimer = 0f;
            return true;
        }

        public bool TryConsumeBufferedAttack()
        {
            if (_attackBufferTimer <= 0f)
                return false;

            _attackBufferTimer = 0f;
            return true;
        }

        public bool TryConsumeBufferedDash()
        {
            if (_dashBufferTimer <= 0f)
                return false;

            _dashBufferTimer = 0f;
            return true;
        }

        public void ExecuteJumpLaunch()
        {
            float launchSpeed = ComputeLaunchSpeed(jumpHeight, timeToApex) * bounceScale;
            _jumpCutEarly = false;
            _apexHangTimer = apexHangDuration;
            SetVelocityY(0f);
            SyncGravityScale(false);
            Rb.AddForce(Vector2.up * (Rb.mass * launchSpeed), ForceMode2D.Impulse);
            IsGrounded = false;
            TriggerSquashStretch(new Vector2(0.90f, 1.12f));

            if (arenaController != null)
                arenaController.NotifyJumpAt(transform.position.x, footHalfWidth, FacingDirection, jumpHeight * tileLaunchHeightFactor);
        }

        public void ApplyHorizontalLock(float duration) =>
            _horizontalLockTimer = Mathf.Max(_horizontalLockTimer, duration);

        public void ApplyEnemyKnockback(Vector2 impulseVelocity, float lockDuration)
        {
            ApplyHorizontalLock(lockDuration);
            if (_stateMachine.CurrentState == DashDodgeState)
                _stateMachine.ChangeState(IsGrounded ? (IState)IdleState : FallState);

            if (Rb != null)
            {
                Rb.linearVelocity = Vector2.zero;
                Rb.AddForce(impulseVelocity * Rb.mass, ForceMode2D.Impulse);
            }
        }

        public bool OnHitReceived(HitInfo hit)
        {
            if (IsDefeated)
                return false;

            if (healthComponent != null)
            {
                var res = CombatResolver.ResolveHit(healthComponent, HitZoneType.Vulnerable, hit);
                if (res != HitResolutionResult.Accepted)
                    return false;
            }

            SetTint(new Color(1f, 0.25f, 0.25f, 1f));
            _hitFlashTimer = hitFlashDuration;

            if (playerHitTimePause > 0f)
            {
                _globalHitPauseTimer = playerHitTimePause;
                Time.timeScale = 0f;
            }

            if (hit.Knockback.sqrMagnitude > 0.01f)
                ApplyEnemyKnockback(hit.Knockback, 0.28f);

            if (IsDefeated)
                Debug.Log("Player Defeated");

            return true;
        }

        public void BeginGrabbed()
        {
            IsGrabbed = true;
            _globalHitPauseTimer = 0f;
            Time.timeScale = 1f;
            if (Rb != null)
            {
                Rb.gravityScale = 0f;
                Rb.linearVelocity = Vector2.zero;
            }
            _stateMachine.ChangeState(FallState);
        }

        public void SetGrabbedPosition(Vector3 worldPos)
        {
            transform.position = worldPos;
            if (Rb != null)
                Rb.position = worldPos;
        }

        public void ApplyReboundDamage(int damage = 1)
        {
            SetTint(new Color(1f, 0.25f, 0.25f, 1f));
            _hitFlashTimer = hitFlashDuration;
            TriggerSquashStretch(new Vector2(1.20f, 0.80f));
            if (healthComponent != null && !healthComponent.IsDead)
                healthComponent.TakeDamage(damage, new HitInfo { Damage = damage });
            if (IsDefeated)
                Debug.Log("Player Defeated");
        }

        public void ReleaseFromGrab(Vector2 throwVelocity)
        {
            IsGrabbed = false;
            IsInReboundTrap = false;
            SyncGravityScale(true);
            ApplyHorizontalLock(0.35f);
            if (Rb != null)
            {
                Rb.linearVelocity = Vector2.zero;
                Rb.AddForce(throwVelocity * Rb.mass, ForceMode2D.Impulse);
            }
        }

        public void BeginZeroGravityRebound(float lockedY, int throwDir, float speed)
        {
            IsGrabbed = false;
            IsInReboundTrap = true;
            _reboundLockedY = lockedY;
            _reboundSpeed = Mathf.Max(8f, speed);
            SetGravityEnabled(false);
            transform.position = new Vector3(transform.position.x, lockedY, transform.position.z);
            if (Rb != null)
            {
                Rb.position = new Vector2(transform.position.x, lockedY);
                Rb.gravityScale = 0f;
                Rb.linearVelocity = new Vector2((throwDir >= 0 ? 1f : -1f) * _reboundSpeed, 0f);
            }
        }

        public void ReflectReboundVelocity(int dir)
        {
            if (!IsInReboundTrap || Rb == null) return;
            int d = dir >= 0 ? 1 : -1;
            SetFacing(d);
            Rb.linearVelocity = new Vector2(d * _reboundSpeed, 0f);
        }

        public void EndZeroGravityRebound()
        {
            IsInReboundTrap = false;
            SetGravityEnabled(true);
        }

        public void OnWallBounce(int awayFacingDir, float lockDuration)
        {
            if (IsInReboundTrap)
            {
                ReflectReboundVelocity(awayFacingDir);
                return;
            }
            ApplyHorizontalLock(lockDuration);
            SetFacing(awayFacingDir);
            _stateMachine.ChangeState(WallBounceState);
        }

        public void ApplyForwardStepImpulse(float impulse)
        {
            if (Rb == null || Mathf.Abs(impulse) < 0.001f) return;
            Rb.AddForce(Vector2.right * (FacingDirection * Rb.mass * impulse), ForceMode2D.Impulse);
        }

        public void ExecuteForwardDashImpulse(float impulse)
        {
            if (Rb == null) return;
            SetVelocityX(0f);
            Rb.AddForce(Vector2.right * (FacingDirection * Rb.mass * impulse), ForceMode2D.Impulse);
        }

        public void ExecuteBackflipImpulse()
        {
            if (Rb == null) return;
            SetVelocityX(0f);
            SetVelocityY(0f);
            Rb.AddForce(new Vector2(-FacingDirection * backflipHorizontalImpulse, backflipVerticalImpulse) * Rb.mass, ForceMode2D.Impulse);
        }

        public void SetSlideColliderActive(bool sliding)
        {
            if (_boxCollider == null) return;
            _isSlideColliderActive = sliding;
            if (sliding)
            {
                float newH = _defaultColliderSize.y * slideColliderHeightRatio;
                float bottomY = _defaultColliderOffset.y - _defaultColliderSize.y * 0.5f;
                _boxCollider.size = new Vector2(_defaultColliderSize.x, newH);
                _boxCollider.offset = new Vector2(_defaultColliderOffset.x, bottomY + newH * 0.5f);
            }
            else
            {
                SyncGroundColliderMode();
            }
        }

        private void SyncGroundColliderMode()
        {
            if (_footCircle != null)
                _footCircle.enabled = IsGrounded;

            if (_boxCollider != null && !_isSlideColliderActive)
            {
                _boxCollider.size = IsGrounded ? _defaultColliderSize : _airColliderSize;
                _boxCollider.offset = IsGrounded ? _defaultColliderOffset : _airColliderOffset;
            }
        }

        public void SetGravityEnabled(bool enabled)
        {
            _gravityEnabled = enabled;
            SyncGravityScale(Rb != null && Rb.linearVelocity.y < 0f);
        }

        public void SyncGravityScale(bool falling, float dt = 0f)
        {
            if (Rb == null) return;
            if (!_gravityEnabled)
            {
                Rb.gravityScale = 0f;
                return;
            }

            float baseG = Mathf.Max(0.01f, Mathf.Abs(Physics2D.gravity.y));
            float targetScale = ComputeGravity(jumpHeight, timeToApex) / baseG;
            if (IsInApexZone)
            {
                if (dt > 0f)
                    _apexHangTimer = Mathf.Max(0f, _apexHangTimer - dt);
                targetScale *= apexGravityMultiplier;
            }
            else if (falling)
            {
                targetScale *= fallGravityMultiplier;
            }
            Rb.gravityScale = targetScale;
        }

        public float EvaluateDashSpeedMultiplier(float normalizedTime) =>
            dashSpeedCurve != null && dashSpeedCurve.length > 0 ? dashSpeedCurve.Evaluate(Mathf.Clamp01(normalizedTime)) : 1f;

        public float EvaluateBackflipSpeedMultiplier(float normalizedTime) =>
            backflipSpeedCurve != null && backflipSpeedCurve.length > 0 ? backflipSpeedCurve.Evaluate(Mathf.Clamp01(normalizedTime)) : 1f;

        public void TriggerSquashStretch(Vector2 scale)
        {
            if (visualTransform != null && visualTransform != transform)
                visualTransform.localScale = new Vector3(scale.x, scale.y, 1f);
        }

        public void DampHorizontalVelocity(float decel, float dt)
        {
            if (Rb == null) return;
            SetVelocityX(Mathf.MoveTowards(Rb.linearVelocity.x, 0f, decel * dt));
        }

        private void HandleHitLanded(HitInfo hit)
        {
            if (hitStopDuration <= 0f) return;
            _savedHitStopVelocity = Rb != null ? Rb.linearVelocity : Vector2.zero;
            _hitStopTimer = hitStopDuration;
            spriteAnimator?.PauseFor(hitStopDuration);
        }

        public void ApplyHorizontalMovement(float inputX, float dt, float? speedOverride = null)
        {
            if (_horizontalLockTimer > 0f)
                return;

            if (IsLockedOn)
                SetFacing(focusTarget.position.x - transform.position.x);
            else
                SetFacing(inputX);
            float speed = speedOverride ?? (IsRunning ? moveSpeed : walkSpeed);
            float targetVx = inputX * speed;
            float accel = IsGrounded ? groundAcceleration : airAcceleration;
            float maxDv = accel * dt;
            float dv = Mathf.Clamp(targetVx - Rb.linearVelocity.x, -maxDv, maxDv);
            Rb.AddForce(Vector2.right * (dv / Mathf.Max(0.0001f, dt) * Rb.mass), ForceMode2D.Force);
        }

        public ComboStepConfig GetComboConfig(int index) =>
            comboSteps[Mathf.Clamp(index, 0, comboSteps.Length - 1)];

        public ComboStepConfig GetAirComboConfig(int index) =>
            airComboSteps[Mathf.Clamp(index, 0, airComboSteps.Length - 1)];

        public void PlayIdleAnim() => spriteAnimator?.Play(idleWeaponSprites, idleFps, true);
        public void PlayWalkAnim() => spriteAnimator?.Play(runWeaponSprites, walkFps, true);
        public void PlayRunAnim() => spriteAnimator?.Play(runWeaponSprites, runFps, true);
        public void PlayDashSlideAnim() => spriteAnimator?.Play(dashSlideWeaponSprites, dashSlideFps, false);
        public void PlayBackflipAnim() => spriteAnimator?.Play(dodgeBackflipWeaponSprites, backflipFps, false);

        public void PlayDashSlideFrame(int frameIndex)
        {
            if (dashSlideWeaponSprites == null || dashSlideWeaponSprites.Length == 0) return;
            int idx = Mathf.Clamp(frameIndex, 0, dashSlideWeaponSprites.Length - 1);
            spriteAnimator?.PlaySingleFrame(dashSlideWeaponSprites[idx]);
        }

        public void PlayBackflipFrame(int frameIndex)
        {
            if (dodgeBackflipWeaponSprites == null || dodgeBackflipWeaponSprites.Length == 0) return;
            int idx = Mathf.Clamp(frameIndex, 0, dodgeBackflipWeaponSprites.Length - 1);
            spriteAnimator?.PlaySingleFrame(dodgeBackflipWeaponSprites[idx]);
        }
        public void PlayJumpLaunchAnim() => spriteAnimator?.Play(jumpWeaponSprites, jumpFps, false);
        public void PlayFallAnim()
        {
            if (jumpWeaponSprites != null && jumpWeaponSprites.Length > 0)
                spriteAnimator?.PlaySingleFrame(jumpWeaponSprites[jumpWeaponSprites.Length - 1]);
        }
        public void PlayLandAnim() => spriteAnimator?.Play(landWeaponSprites, landFps, false);

        public void PlayWallBounceFrame()
        {
            if (wallBounceWeaponSprites == null || wallBounceWeaponSprites.Length == 0)
                return;

            // Ground wall-hit uses Frame 1 (index 0); mid-air wall-bounce uses Frame 3 (index 2).
            int idx = (!IsGrounded && wallBounceWeaponSprites.Length >= 3) ? 2 : 0;
            spriteAnimator?.PlaySingleFrame(wallBounceWeaponSprites[idx]);
        }

        public void PlayComboAnim(int comboIndex, float fps)
        {
            Sprite[] clip = comboIndex switch
            {
                0 => combo1Sprites,
                1 => combo2Sprites,
                _ => combo3Sprites
            };
            spriteAnimator?.Play(clip, fps, false);
        }

        public void PlayAirComboAnim(int airIndex, float fps)
        {
            Sprite[] clip = airIndex == 0 ? airSlash1Sprites : airSlash2Sprites;
            spriteAnimator?.Play(clip, fps, false);
        }

        private void UpdateGroundAndTimers(float dt)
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
            float maxFloorTopY = transform.position.y + 0.08f;
            for (int i = 0; i < count; i++)
            {
                var hit = _groundHits[i];
                if (hit == null || hit.gameObject == gameObject)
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
            SyncGroundColliderMode();

            if (arenaController != null)
            {
                if (IsGrounded)
                    arenaController.NotifyStepAt(transform.position.x, footHalfWidth);
                else
                    arenaController.ClearSteppedTiles();
            }

            _coyoteTimer = IsGrounded ? coyoteTime : Mathf.Max(0f, _coyoteTimer - dt);
            _jumpBufferTimer = Mathf.Max(0f, _jumpBufferTimer - dt);
            _attackBufferTimer = Mathf.Max(0f, _attackBufferTimer - dt);
            _dashBufferTimer = Mathf.Max(0f, _dashBufferTimer - dt);
            _horizontalLockTimer = Mathf.Max(0f, _horizontalLockTimer - dt);
        }

        private void BindInputs()
        {
            if (inputActions == null) return;
            var playerMap = inputActions.FindActionMap("Player", false);
            if (playerMap == null) return;

            _moveAction = playerMap.FindAction("Move", false);
            _jumpAction = playerMap.FindAction("Jump", false);
            _sprintAction = playerMap.FindAction("Sprint", false);
            _attackAction = playerMap.FindAction("Attack", false);
            _dashAction = playerMap.FindAction("Dash", false);
            _lockOnAction = playerMap.FindAction("LockOn", false);

            if (_jumpAction != null)
            {
                _jumpAction.started += _ => RequestJump();
                _jumpAction.canceled += _ => ReleaseJump();
            }

            if (_attackAction != null)
                _attackAction.started += _ => RequestAttack();

            if (_dashAction != null)
                _dashAction.started += _ => RequestDash();

            if (_lockOnAction != null)
                _lockOnAction.started += _ => ToggleLockOn();
        }

        private void ReadInputActions()
        {
            if (_moveAction == null) return;
            float rawX = _moveAction.ReadValue<Vector2>().x;
            float absX = Mathf.Abs(rawX);
            MoveInputX = absX < stickDeadzone ? 0f : Mathf.Sign(rawX) * Mathf.Clamp01(absX);

            IsRunning = _sprintAction != null && _sprintAction.IsPressed();
        }
    }
}
