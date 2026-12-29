using UnityEngine;

namespace AdventuresOfInertia.Arena
{
    /// <summary>
    /// Responsive top-surface arena tile supporting step-on weight dip, jump reaction bounce, and wave offsets.
    /// </summary>
    public class ArenaTile : MonoBehaviour
    {
        [Header("Tile Reaction Tuning")]
        [SerializeField] private float baseY;
        [SerializeField] private float stepDipOffset = -0.05f;
        [SerializeField] private float springStiffness = 180f;
        [SerializeField] private float springDamping = 14f;
        [SerializeField] private float maxDipDepth = 0.35f;

        private float _velocityY;
        private bool _isSteppedOn;

        public float CurrentOffsetY { get; private set; }
        public float WaveOffsetY { get; private set; }

        public void Initialize(float initialBaseY)
        {
            baseY = initialBaseY;
            CurrentOffsetY = 0f;
            WaveOffsetY = 0f;
            _velocityY = 0f;
            _isSteppedOn = false;
            ApplyPosition();
        }

        public void SetSteppedOn(bool steppedOn)
        {
            _isSteppedOn = steppedOn;
        }

        /// <summary>
        /// Applies a downward reaction bounce impulse when the player jumps off this tile.
        /// </summary>
        public void TriggerJumpRecoil(float impulse)
        {
            _isSteppedOn = false;
            _velocityY -= Mathf.Abs(impulse);
        }

        /// <summary>
        /// Sets external wave offset (Phase 6+) which combines with step/jump reactions.
        /// </summary>
        public void SetWaveOffset(float offsetY)
        {
            WaveOffsetY = offsetY;
        }

        private void FixedUpdate()
        {
            float targetOffset = _isSteppedOn ? stepDipOffset : 0f;
            float springForce = -springStiffness * (CurrentOffsetY - targetOffset) - springDamping * _velocityY;
            _velocityY += springForce * Time.fixedDeltaTime;
            CurrentOffsetY += _velocityY * Time.fixedDeltaTime;
            CurrentOffsetY = Mathf.Clamp(CurrentOffsetY, -maxDipDepth, maxDipDepth);

            if (Mathf.Abs(CurrentOffsetY - targetOffset) < 0.0005f && Mathf.Abs(_velocityY) < 0.001f)
            {
                CurrentOffsetY = targetOffset;
                _velocityY = 0f;
            }

            ApplyPosition();
        }

        private void ApplyPosition()
        {
            var pos = transform.localPosition;
            pos.y = baseY + CurrentOffsetY + WaveOffsetY;
            transform.localPosition = pos;
        }
    }
}
