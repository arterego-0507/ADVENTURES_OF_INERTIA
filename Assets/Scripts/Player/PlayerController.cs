using AdventuresOfInertia.Arena;
using AdventuresOfInertia.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace AdventuresOfInertia.Player
{
    /// <summary>
    /// Controls Inertia's movement, jump feel, input buffering, and floor jump-recoil coupling.
    /// </summary>
    [RequireComponent(typeof(BoxCollider2D))]
    public class PlayerController : CharacterMotorBase
    {
        [Header("Movement Tuning")]
        [SerializeField] private float moveSpeed = 7f;
        [SerializeField] private float groundAcceleration = 75f;
        [SerializeField] private float airAcceleration = 45f;
        [SerializeField] private float stickDeadzone = 0.2f;

        [Header("Jump Feel (Apex-Derived)")]
        [SerializeField] private float jumpHeight = 3.2f;
        [SerializeField] private float timeToApex = 0.36f;
        [SerializeField] private float fallGravityMultiplier = 1.5f;
        [SerializeField] private float earlyReleaseCutMultiplier = 0.45f;
        [SerializeField] private float coyoteTime = 0.1f;
        [SerializeField] private float jumpBufferTime = 0.13f;
        [SerializeField] private float landRecoveryDuration = 0.06f;

        [Header("Floor Recoil Coupling")]
        [SerializeField] private ArenaController arenaController;
        [SerializeField] private float jumpFloorRecoilImpulse = 2.4f;

        [Header("Ground Check")]
        [SerializeField] private Vector2 groundCheckOffset = new Vector2(0f, -0.08f);
        [SerializeField] private Vector2 groundCheckSize = new Vector2(0.5f, 0.10f);
        [SerializeField] private LayerMask groundLayer = ~0;

        [Header("Input")]
        [SerializeField] private InputActionAsset inputActions;

        private readonly StateMachine _stateMachine = new StateMachine();
        private readonly Collider2D[] _groundHits = new Collider2D[4];
        private InputAction _moveAction;
        private InputAction _jumpAction;

        private float _coyoteTimer;
        private float _jumpBufferTimer;
        private bool _hasManualInputOverride;

        public PlayerIdleState IdleState { get; private set; }
        public PlayerRunState RunState { get; private set; }
        public PlayerJumpState JumpState { get; private set; }
        public PlayerFallState FallState { get; private set; }
        public PlayerLandState LandState { get; private set; }

        public float MoveInputX { get; private set; }
        public bool IsGrounded { get; private set; }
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
            Rb.gravityScale = 0f;
            Rb.freezeRotation = true;
            Rb.interpolation = RigidbodyInterpolation2D.Interpolate;

            IdleState = new PlayerIdleState(this, _stateMachine);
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
        }

        private void OnDisable()
        {
            _moveAction?.Disable();
            _jumpAction?.Disable();
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus)
            {
                MoveInputX = 0f;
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

        public void SetManualInput(float moveX)
        {
            _hasManualInputOverride = true;
            MoveInputX = Mathf.Abs(moveX) < stickDeadzone ? 0f : Mathf.Clamp(moveX, -1f, 1f);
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
            float launchSpeed = ComputeLaunchSpeed(jumpHeight, timeToApex);
            SetVelocityY(launchSpeed);
            IsGrounded = false;

            if (arenaController != null)
                arenaController.NotifyJumpAt(transform.position.x, jumpFloorRecoilImpulse);
        }

        public void ApplyHorizontalMovement(float inputX, float dt)
        {
            SetFacing(inputX);
            float targetVx = inputX * moveSpeed;
            float accel = IsGrounded ? groundAcceleration : airAcceleration;
            float nextVx = Mathf.MoveTowards(Rb.linearVelocity.x, targetVx, accel * dt);
            SetVelocityX(nextVx);
        }

        public void ApplyVerticalGravity(float dt)
        {
            float g = ComputeGravity(jumpHeight, timeToApex);
            if (Rb.linearVelocity.y < 0f)
                g *= fallGravityMultiplier;

            SetVelocityY(Rb.linearVelocity.y - g * dt);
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
            for (int i = 0; i < count; i++)
            {
                if (_groundHits[i] != null && _groundHits[i].gameObject != gameObject)
                {
                    foundGround = true;
                    break;
                }
            }

            IsGrounded = foundGround && Rb.linearVelocity.y <= 0.05f;

            if (arenaController != null)
            {
                if (IsGrounded)
                    arenaController.NotifyStepAt(transform.position.x);
                else
                    arenaController.ClearSteppedTiles();
            }

            _coyoteTimer = IsGrounded ? coyoteTime : Mathf.Max(0f, _coyoteTimer - dt);
            _jumpBufferTimer = Mathf.Max(0f, _jumpBufferTimer - dt);
        }

        private void BindInputs()
        {
            if (inputActions == null) return;
            var playerMap = inputActions.FindActionMap("Player", false);
            if (playerMap == null) return;

            _moveAction = playerMap.FindAction("Move", false);
            _jumpAction = playerMap.FindAction("Jump", false);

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
            MoveInputX = Mathf.Abs(rawX) < stickDeadzone ? 0f : Mathf.Sign(rawX) * Mathf.Clamp01(Mathf.Abs(rawX));
        }
    }
}
