using AdventuresOfInertia.Core;
using UnityEngine;
using UnityEngine.UI;

namespace AdventuresOfInertia.UI
{
    /// <summary>
    /// Binds a uGUI fill RectTransform to a HealthComponent via anchorMax.x (works with or without a sprite).
    /// </summary>
    public class HealthBarUI : MonoBehaviour
    {
        [SerializeField] private HealthComponent targetHealth;
        [SerializeField] private RectTransform fillRect;
        [SerializeField] private Image fillImage;

        private void OnEnable()
        {
            if (targetHealth != null)
            {
                targetHealth.OnHealthChanged += HandleHealthChanged;
                HandleHealthChanged(targetHealth.CurrentHealth, targetHealth.MaxHealth);
            }
        }

        private void OnDisable()
        {
            if (targetHealth != null)
                targetHealth.OnHealthChanged -= HandleHealthChanged;
        }

        public void Bind(HealthComponent health, RectTransform fill, Image image = null)
        {
            if (targetHealth != null)
                targetHealth.OnHealthChanged -= HandleHealthChanged;

            targetHealth = health;
            fillRect = fill;
            fillImage = image != null ? image : (fill != null ? fill.GetComponent<Image>() : null);

            if (isActiveAndEnabled && targetHealth != null)
            {
                targetHealth.OnHealthChanged += HandleHealthChanged;
                HandleHealthChanged(targetHealth.CurrentHealth, targetHealth.MaxHealth);
            }
        }

        private void HandleHealthChanged(int current, int max)
        {
            if (fillRect == null) return;
            float ratio = max > 0 ? Mathf.Clamp01((float)current / max) : 0f;
            fillRect.anchorMax = new Vector2(ratio, fillRect.anchorMax.y);
            if (fillImage != null)
                fillImage.enabled = ratio > 0f;
        }
    }
}
