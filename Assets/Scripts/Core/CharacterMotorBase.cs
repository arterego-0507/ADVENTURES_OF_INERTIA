using UnityEngine;

namespace AdventuresOfInertia.Core
{
    /// <summary>
    /// Abstract 2D character motor encapsulating Rigidbody2D velocity, facing, and SpriteRenderer tinting.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public abstract class CharacterMotorBase : MonoBehaviour
    {
        [Header("Visuals")]
        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private Color characterTint = Color.white;

        protected Rigidbody2D Rb { get; private set; }
        public int FacingDirection { get; private set; } = 1;

        protected virtual void Awake()
        {
            Rb = GetComponent<Rigidbody2D>();
            if (spriteRenderer == null)
                spriteRenderer = GetComponentInChildren<SpriteRenderer>();

            ApplyTint();
        }

        protected virtual void OnValidate()
        {
            ApplyTint();
        }

        public void ApplyTint()
        {
            if (spriteRenderer != null)
                spriteRenderer.color = characterTint;
        }

        public void SetTint(Color tint)
        {
            characterTint = tint;
            ApplyTint();
        }

        public void SetVelocityX(float vx)
        {
            if (Rb == null) return;
            var v = Rb.linearVelocity;
            v.x = vx;
            Rb.linearVelocity = v;
        }

        public void SetVelocityY(float vy)
        {
            if (Rb == null) return;
            var v = Rb.linearVelocity;
            v.y = vy;
            Rb.linearVelocity = v;
        }

        public void SetFacing(float horizontalInput)
        {
            if (Mathf.Abs(horizontalInput) < 0.01f) return;
            int dir = horizontalInput > 0f ? 1 : -1;
            if (dir == FacingDirection) return;

            FacingDirection = dir;
            if (spriteRenderer != null)
                spriteRenderer.flipX = dir < 0;
        }
    }
}
