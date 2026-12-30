using AdventuresOfInertia.Core;
using UnityEngine;

namespace AdventuresOfInertia.Arena
{
    /// <summary>
    /// Responsive arena tile supporting step-on dip, analytic mid-air jump launch, wall-side bounce recoil, and wave offsets.
    /// </summary>
    public class ArenaTile : MonoBehaviour
    {
        [Header("Axis & Origin")]
        [SerializeField] private Vector2 reactionAxis = Vector2.up;
        [SerializeField] private Vector2 baseLocalPos;

        [Header("Step-On & Wall Recoil Spring")]
        [SerializeField] private float stepDipOffset = -0.025f;
        [SerializeField] private float springStiffness = 180f;
        [SerializeField] private float springDamping = 14f;
        [SerializeField] private float maxRecoilDepth = 0.35f;
        [SerializeField] private float wallImpactRecoil = 2.2f;
        [SerializeField] private float bounceMinSpeed = 4.8f;
        [SerializeField] private float wallBounceBackImpulse = 6.5f;
        [SerializeField] private float wallBounceLockSeconds = 0.12f;

        [Header("Mid-Air Jump Launch (Kinematic)")]
        [SerializeField] private float defaultLaunchHeight = 1.6f;
        [SerializeField] private float launchDuration = 0.40f;
        [SerializeField] private float tileEdgeRadius = 0.04f;

        private Collider2D _tileCollider;
        private Rigidbody2D _rb;
        private float _springOffset;
        private float _springVelocity;
        private bool _isSteppedOn;

        private bool _isLaunching;
        private float _launchElapsed;
        private float _activeLaunchHeight;
        private float _launchOffset;

        public float CurrentOffsetY => (_springOffset + _launchOffset) * reactionAxis.y;
        public float CurrentOffset => _springOffset + _launchOffset;
        public float WaveOffsetY { get; private set; }
        public bool IsFloorTile => Mathf.Abs(reactionAxis.y) > 0.5f;

        private void Awake()
        {
            _tileCollider = GetComponent<Collider2D>();
            if (_tileCollider != null)
            {
                if (_tileCollider.sharedMaterial == null)
                    _tileCollider.sharedMaterial = new PhysicsMaterial2D("TileZeroFriction") { friction = 0f, bounciness = 0f };
                if (_tileCollider is BoxCollider2D box && box.edgeRadius < 0.001f && tileEdgeRadius > 0f && box.size.x > tileEdgeRadius * 2.5f && box.size.y > tileEdgeRadius * 2.5f)
                {
                    box.size -= new Vector2(tileEdgeRadius * 2f, tileEdgeRadius * 2f);
                    box.edgeRadius = tileEdgeRadius;
                }
            }

            _rb = GetComponent<Rigidbody2D>();
            if (_rb == null)
                _rb = gameObject.AddComponent<Rigidbody2D>();
            _rb.bodyType = RigidbodyType2D.Kinematic;
            _rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            _rb.useFullKinematicContacts = true;

            if (baseLocalPos == Vector2.zero)
                baseLocalPos = transform.localPosition;
        }

        public void Initialize(float initialBaseY)
        {
            baseLocalPos = new Vector2(transform.localPosition.x, initialBaseY);
            ResetState();
        }

        public void InitializeWithAxis(Vector2 initialLocalPos, Vector2 axis)
        {
            baseLocalPos = initialLocalPos;
            reactionAxis = axis.sqrMagnitude > 0.001f ? axis.normalized : Vector2.up;
            ResetState();
        }

        public void SetSteppedOn(bool steppedOn) => _isSteppedOn = steppedOn;

        /// <summary>
        /// Launches the tile along reactionAxis in a deterministic parabolic arc so it lands back at exact baseLocalPos.
        /// </summary>
        public void TriggerJumpRecoil(float heightOverride = -1f, float delaySeconds = 0f)
        {
            _isSteppedOn = false;
            _isLaunching = true;
            _launchElapsed = -Mathf.Max(0f, delaySeconds);
            _activeLaunchHeight = heightOverride > 0f ? heightOverride : defaultLaunchHeight;
        }

        /// <summary>
        /// Applies a spring recoil into the wall (-reactionAxis) when hit.
        /// </summary>
        public void TriggerWallBounce(float impulse)
        {
            _isSteppedOn = false;
            _springVelocity -= Mathf.Abs(impulse);
        }

        /// <summary>
        /// Applies a subtle downward vibration recoil under heavy enemy footsteps without launching the tile.
        /// </summary>
        public void TriggerVibration(float impulse)
        {
            if (!IsFloorTile || _isLaunching)
                return;
            _springVelocity -= Mathf.Abs(impulse);
        }

        public void SetWaveOffset(float offsetY) => WaveOffsetY = offsetY;

        private void FixedUpdate()
        {
            UpdateLaunchArc(Time.fixedDeltaTime);
            UpdateSpring(Time.fixedDeltaTime);
            UpdateColliderState();
            ApplyPosition();
        }

        private void OnCollisionEnter2D(Collision2D collision)
        {
            if (IsFloorTile || collision.collider.attachedRigidbody == null)
                return;

            var rb = collision.collider.attachedRigidbody;
            if (Mathf.Abs(collision.relativeVelocity.x) < bounceMinSpeed)
                return;

            TriggerWallBounce(wallImpactRecoil);
            rb.AddForce(reactionAxis * (rb.mass * wallBounceBackImpulse), ForceMode2D.Impulse);

            if (rb.TryGetComponent<IKnockbackReceiver>(out var receiver))
            {
                int awayDir = reactionAxis.x >= 0f ? 1 : -1;
                receiver.OnWallBounce(awayDir, wallBounceLockSeconds);
            }
        }

        private void UpdateLaunchArc(float dt)
        {
            if (!_isLaunching)
            {
                _launchOffset = 0f;
                return;
            }

            _launchElapsed += dt;
            if (_launchElapsed < 0f)
            {
                _launchOffset = 0f;
                return;
            }
            float u = Mathf.Clamp01(_launchElapsed / Mathf.Max(0.05f, launchDuration));
            _launchOffset = 4f * _activeLaunchHeight * u * (1f - u);

            if (u >= 1f)
            {
                _isLaunching = false;
                _launchOffset = 0f;
                _springVelocity = -1.2f; // Subtle landing settle
            }
        }

        private void UpdateSpring(float dt)
        {
            float targetOffset = _isSteppedOn ? stepDipOffset : 0f;
            float springForce = -springStiffness * (_springOffset - targetOffset) - springDamping * _springVelocity;
            _springVelocity += springForce * dt;
            _springOffset += _springVelocity * dt;
            _springOffset = Mathf.Clamp(_springOffset, -maxRecoilDepth, maxRecoilDepth);

            if (Mathf.Abs(_springOffset - targetOffset) < 0.0005f && Mathf.Abs(_springVelocity) < 0.001f)
            {
                _springOffset = targetOffset;
                _springVelocity = 0f;
            }
        }

        private void UpdateColliderState()
        {
            if (_tileCollider != null && reactionAxis.y > 0.5f)
                _tileCollider.enabled = _launchOffset <= 0.05f;
        }

        private void ApplyPosition(bool immediate = false)
        {
            Vector2 offset = reactionAxis * (_springOffset + _launchOffset) + new Vector2(0f, WaveOffsetY);
            Vector2 targetLocal = new Vector2(baseLocalPos.x + offset.x, baseLocalPos.y + offset.y);

            if (!immediate && _rb != null && Application.isPlaying)
            {
                Vector2 worldPos = transform.parent != null ? (Vector2)transform.parent.TransformPoint(targetLocal) : targetLocal;
                _rb.MovePosition(worldPos);
            }
            else
            {
                transform.localPosition = new Vector3(targetLocal.x, targetLocal.y, transform.localPosition.z);
                if (_rb != null)
                    _rb.position = transform.position;
            }
        }

        private void ResetState()
        {
            _springOffset = 0f;
            _launchOffset = 0f;
            WaveOffsetY = 0f;
            _springVelocity = 0f;
            _isSteppedOn = false;
            _isLaunching = false;
            ApplyPosition(true);
        }
    }
}
