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
    public class PlayerController : CharacterMotorBase, IKnockbackReceiver
    {
        [Header("Movement Tuning")]
        [SerializeField] private float walkSpeed = 3.8f;
        [SerializeField] private float moveSpeed = 7f;
        [SerializeField] private float groundAcceleration = 75f;
        [SerializeField] private float airAcceleration = 45f;
        [SerializeField] private float stickDeadzone = 0.2f;
        [SerializeField] private float colliderEdgeRadius = 0.12f;

        [Header("Jump Feel (Apex-Derived Physics)")]
        [SerializeField] private float jumpHeight = 3.2f;
        [SerializeField] private float timeToApex = 0.36f;
        [SerializeField] private float bounceScale = 1f;
        [SerializeField] private float fallGravityMultiplier = 1.5f;
        [SerializeField] private float earlyReleaseCutMultiplier = 0.45f;
        [SerializeField] private float coyoteTime = 0.1f;
        [SerializeField] private float jumpBufferTime = 0.13f;
        [SerializeField] private float landRecoveryDuration = 0.06f;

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
            new ComboStepConfig { duration = 0.26f, activeStartNormalized = 0.25f, activeEndNormalized = 0.65f, forwardStepImpulse = 3.2f, damage = 1, knockback = new Vector2(2.5f, 0f), animFps = 18f },
            new ComboStepConfig { duration = 0.28f, activeStartNormalized = 0.25f, activeEndNormalized = 0.65f, forwardStepImpulse = 3.8f, damage = 1, knockback = new Vector2(3.0f, 0.5f), animFps = 18f },
            new ComboStepConfig { duration = 0.36f, activeStartNormalized = 0.30f, activeEndNormalized = 0.72f, forwardStepImpulse = 5.0f, damage = 2, knockback = new Vector2(5.5f, 1.5f), animFps = 16f }
        };

        [Header("Input")]
        [SerializeField] private InputActionAsset inputActions;

        private readonly StateMachine _stateMachine = new StateMachine();
        private readonly Collider2D[] _groundHits = new Collider2D[4];
        private InputAction _moveAction;
        private InputAction _jumpAction;
        private InputAction _sprintAction;
        private InputAction _attackAction;

        private float _coyoteTimer;
        private float _jumpBufferTimer;
        private float _attackBufferTimer;
        private float _horizontalLockTimer;
        private bool _hasManualInputOverride;
        private bool _manualSprint;
        private bool _gravityEnabled = true;

        public PlayerIdleState IdleState { get; private set; }
        public PlayerWalkState WalkState { get; private set; }
        public PlayerRunState RunState { get; private set; }
        public PlayerJumpState JumpState { get; private set; }
        public PlayerFallState FallState { get; private set; }
        public PlayerLandState LandState { get; private set; }
        public PlayerWallBounceState WallBounceState { get; private set; }
        public PlayerGroundComboState AttackState { get; private set; }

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
        public PlayerMovementStateId CurrentStateId => (_stateMachine.CurrentState as PlayerStateBase)?.StateId ?? PlayerMovementStateId.Idle;

        public static float ComputeGravity(float height, float apexTime) =>
            2f * height / (apexTime * apexTime);

        public static float ComputeLaunchSpeed(float height, float apexTime) =>
            ComputeGravity(height, apexTime) * apexTime;

        protected override void Awake()
        {
            base.Awake();
            Rb.freezeRotation = true;
            Rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            SyncGravityScale(false);

            var box = GetComponent<BoxCollider2D>();
            if (box != null)
            {
                if (box.edgeRadius < 0.001f && colliderEdgeRadius > 0f && box.size.x > colliderEdgeRadius * 2.5f && box.size.y > colliderEdgeRadius * 2.5f)
                {
                    box.size -= new Vector2(colliderEdgeRadius * 2f, colliderEdgeRadius * 2f);
                    box.edgeRadius = colliderEdgeRadius;
                }
                if (box.sharedMaterial == null)
                    box.sharedMaterial = new PhysicsMaterial2D("PlayerZeroFriction") { friction = 0f, bounciness = 0f };
            }

            if (spriteAnimator == null)
                spriteAnimator = GetComponent<SpriteFrameAnimator>();
            if (playerHitbox == null)
                playerHitbox = GetComponentInChildren<PlayerHitbox>();

            IdleState = new PlayerIdleState(this, _stateMachine);
            WalkState = new PlayerWalkState(this, _stateMachine);
            RunState = new PlayerRunState(this, _stateMachine);
            JumpState = new PlayerJumpState(this, _stateMachine);
            FallState = new PlayerFallState(this, _stateMachine);
            LandState = new PlayerLandState(this, _stateMachine);
            WallBounceState = new PlayerWallBounceState(this, _stateMachine);
            AttackState = new PlayerGroundComboState(this, _stateMachine);

            _stateMachine.Initialize(IdleState);
            BindInputs();
        }

        private void OnEnable()
        {
            _moveAction?.Enable();
            _jumpAction?.Enable();
            _sprintAction?.Enable();
            _attackAction?.Enable();
        }

        private void OnDisable()
        {
            _moveAction?.Disable();
            _jumpAction?.Disable();
            _sprintAction?.Disable();
            _attackAction?.Disable();
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus)
            {
                MoveInputX = 0f;
                IsRunning = false;
                _jumpBufferTimer = 0f;
                _attackBufferTimer = 0f;
            }
        }

        private void Update()
        {
            if (!_hasManualInputOverride)
                ReadInputActions();

            _stateMachine.Tick(Time.deltaTime);
        }

        private void FixedUpdate()
        {
            UpdateGroundAndTimers(Time.fixedDeltaTime);
            _stateMachine.FixedTick(Time.fixedDeltaTime);
        }

        public void SetArenaController(ArenaController arena) => arenaController = arena;
        public void SetHitbox(PlayerHitbox hitbox) => playerHitbox = hitbox;

        public void SetManualInput(float moveX, bool sprint = true)
        {
            _hasManualInputOverride = true;
            _manualSprint = sprint;
            MoveInputX = Mathf.Abs(moveX) < stickDeadzone ? 0f : Mathf.Clamp(moveX, -1f, 1f);
            IsRunning = _manualSprint;
        }

        public void RequestJump() => _jumpBufferTimer = jumpBufferTime;
        public void RequestAttack() => _attackBufferTimer = attackBufferTime;

        public void ReleaseJump()
        {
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

        public void ExecuteJumpLaunch()
        {
            float launchSpeed = ComputeLaunchSpeed(jumpHeight, timeToApex) * bounceScale;
            SetVelocityY(0f);
            SyncGravityScale(false);
            Rb.AddForce(Vector2.up * (Rb.mass * launchSpeed), ForceMode2D.Impulse);
            IsGrounded = false;

            if (arenaController != null)
                arenaController.NotifyJumpAt(transform.position.x, footHalfWidth, FacingDirection, jumpHeight * tileLaunchHeightFactor);
        }

        public void ApplyHorizontalLock(float duration) =>
            _horizontalLockTimer = Mathf.Max(_horizontalLockTimer, duration);

        public void OnWallBounce(int awayFacingDir, float lockDuration)
        {
            ApplyHorizontalLock(lockDuration);
            SetFacing(awayFacingDir);
            _stateMachine.ChangeState(WallBounceState);
        }

        public void ApplyForwardStepImpulse(float impulse)
        {
            if (Rb == null || Mathf.Abs(impulse) < 0.001f) return;
            Rb.AddForce(Vector2.right * (FacingDirection * Rb.mass * impulse), ForceMode2D.Impulse);
        }

        public void SetGravityEnabled(bool enabled)
        {
            _gravityEnabled = enabled;
            SyncGravityScale(Rb != null && Rb.linearVelocity.y < 0f);
        }

        public void SyncGravityScale(bool falling)
        {
            if (Rb == null) return;
            if (!_gravityEnabled)
            {
                Rb.gravityScale = 0f;
                return;
            }

            float baseG = Mathf.Max(0.01f, Mathf.Abs(Physics2D.gravity.y));
            float targetScale = ComputeGravity(jumpHeight, timeToApex) / baseG;
            if (falling)
                targetScale *= fallGravityMultiplier;
            Rb.gravityScale = targetScale;
        }

        public void ApplyHorizontalMovement(float inputX, float dt, float? speedOverride = null)
        {
            if (_horizontalLockTimer > 0f)
                return;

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

        public void PlayIdleAnim() => spriteAnimator?.Play(idleWeaponSprites, idleFps, true);
        public void PlayWalkAnim() => spriteAnimator?.Play(runWeaponSprites, walkFps, true);
        public void PlayRunAnim() => spriteAnimator?.Play(runWeaponSprites, runFps, true);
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

            if (_jumpAction != null)
            {
                _jumpAction.started += _ => RequestJump();
                _jumpAction.canceled += _ => ReleaseJump();
            }

            if (_attackAction != null)
                _attackAction.started += _ => RequestAttack();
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
