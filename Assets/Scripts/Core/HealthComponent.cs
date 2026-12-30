using System;
using UnityEngine;

namespace AdventuresOfInertia.Core
{
    /// <summary>
    /// Reusable health pool with optional invulnerability frames and change/defeat events.
    /// </summary>
    public class HealthComponent : MonoBehaviour
    {
        [SerializeField] private int maxHealth = 4;
        [SerializeField] private float invulnerabilityDuration = 0f;

        private float _invulnTimer;

        public int MaxHealth => maxHealth;
        public int CurrentHealth { get; private set; }
        public float NormalizedHealth => maxHealth > 0 ? (float)CurrentHealth / maxHealth : 0f;
        public bool IsDead => CurrentHealth <= 0;
        public bool IsInvulnerable => _invulnTimer > 0f;

        public event Action<int, int> OnHealthChanged;
        public event Action<int, HitInfo> OnDamaged;
        public event Action OnDefeated;

        private void Awake()
        {
            CurrentHealth = Mathf.Max(1, maxHealth);
            OnHealthChanged?.Invoke(CurrentHealth, maxHealth);
        }

        private void Update()
        {
            if (_invulnTimer > 0f)
                _invulnTimer = Mathf.Max(0f, _invulnTimer - Time.deltaTime);
        }

        public void Configure(int newMaxHealth, float invulnSeconds = 0f)
        {
            maxHealth = Mathf.Max(1, newMaxHealth);
            invulnerabilityDuration = Mathf.Max(0f, invulnSeconds);
            ResetHealth();
        }

        public void ResetHealth()
        {
            _invulnTimer = 0f;
            CurrentHealth = Mathf.Max(1, maxHealth);
            OnHealthChanged?.Invoke(CurrentHealth, maxHealth);
        }

        public bool TakeDamage(int amount, HitInfo hit = default)
        {
            if (IsDead || IsInvulnerable || amount <= 0)
                return false;

            int applied = Mathf.Min(CurrentHealth, amount);
            CurrentHealth -= applied;
            if (invulnerabilityDuration > 0f)
                _invulnTimer = invulnerabilityDuration;

            OnHealthChanged?.Invoke(CurrentHealth, maxHealth);
            OnDamaged?.Invoke(applied, hit);

            if (CurrentHealth <= 0)
                OnDefeated?.Invoke();

            return true;
        }
    }
}
