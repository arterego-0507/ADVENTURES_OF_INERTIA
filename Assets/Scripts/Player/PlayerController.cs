using AdventuresOfInertia.Arena;
using AdventuresOfInertia.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace AdventuresOfInertia.Player
{
    /// <summary>
    /// Controls Inertia's weaponized locomotion (Idle, Walk, Run), jump feel, input buffering, and floor recoil.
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

        [Header("Weaponized Animation")]
        [SerializeField] private SpriteFrameAnimator spriteAnimator;
        [SerializeField] private Sprite[] idleWeaponSprites;
        [SerializeField] private Sprite[] runWeaponSprites;
        [SerializeField] private float idleFps = 8f;
        [SerializeField] private float walkFps = 9f;
        [SerializeField] private float runFps = 14f;

        [Header("Input")]
        [SerializeField] private InputActionAsset inputActions;

        private readonly StateMachine _stateMachine = new StateMachine();
        private readonly Collider2D[] _groundHits = new Collider2D[4];
        private InputAction _moveAction;
        private InputAction _jumpAction;
        private InputAction _sprintAction;

        private float _coyoteTimer;
        private float _jumpBufferTimer;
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

        public float MoveInputX { get; private set; }
        public bool IsRunning { get; private set; }
        public bool IsGrounded { get; private set; }
        public bool HasCoyoteTime => _coyoteTimer > 0f;
        public float WalkSpeed => walkSpeed;
        public float RunSpeed => moveSpeed;
        public float VerticalVelocity => Rb != null ? Rb.linearVelocity.y : 0f;
        public float LandRecoveryDuration => landRecoveryDuration;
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

            IdleState = new PlayerIdleState(this, _stateMachine);
            WalkState = new PlayerWalkState(this, _stateMachine);
            RunState = new PlayerRunState(this, _stateMachine);
            JumpState = new PlayerJumpState(this, _stateMachine);
            FallState = new PlayerFallState(this, _stateMachine);
            LandState = new PlayerLandState(this, _stateMachine);

            _stateMachine.Initialize(IdleState);
            BindInputs();
        }

        private void OnEnable()
        {
            _moveAction?.Enable();
            _jumpAction?.Enable();
            _sprintAction?.Enable();
        }

        private void OnDisable()
        {
            _moveAction?.Disable();
            _jumpAction?.Disable();
            _sprintAction?.Disable();
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus)
            {
                MoveInputX = 0f;
                IsRunning = false;
                _jumpBufferTimer = 0f;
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

        public void SetManualInput(float moveX, bool sprint = true)
        {
            _hasManualInputOverride = true;
            _manualSprint = sprint;
            MoveInputX = Mathf.Abs(moveX) < stickDeadzone ? 0f : Mathf.Clamp(moveX, -1f, 1f);
            IsRunning = _manualSprint;
        }

        public void RequestJump() => _jumpBufferTimer = jumpBufferTime;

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

        public void ApplyHorizontalLock(float duration)
        {
            _horizontalLockTimer = Mathf.Max(_horizontalLockTimer, duration);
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

        public void PlayIdleAnim() => spriteAnimator?.Play(idleWeaponSprites, idleFps, true);
        public void PlayWalkAnim() => spriteAnimator?.Play(runWeaponSprites, walkFps, true);
        public void PlayRunAnim() => spriteAnimator?.Play(runWeaponSprites, runFps, true);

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

            if (_jumpAction != null)
            {
                _jumpAction.started += _ => RequestJump();
                _jumpAction.canceled += _ => ReleaseJump();
            }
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
