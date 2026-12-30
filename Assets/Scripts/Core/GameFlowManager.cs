using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace AdventuresOfInertia.Core
{
    /// <summary>
    /// Displays the Level Completed / Player Defeated window and handles encounter restart.
    /// </summary>
    public class GameFlowManager : MonoBehaviour
    {
        [SerializeField] private HealthComponent playerHealth;
        [SerializeField] private HealthComponent enemyHealth;
        [SerializeField] private GameObject endPanel;
        [SerializeField] private Text resultText;
        [SerializeField] private Button restartButton;
        [SerializeField] private Text timerText;
        [SerializeField] private float encounterDurationSeconds = GameConstants.TargetEncounterSeconds;

        private float _remainingTime;
        private bool _encounterEnded;

        public bool IsEndScreenVisible => endPanel != null && endPanel.activeSelf;
        public string CurrentResultText => resultText != null ? resultText.text : string.Empty;
        public float RemainingTime => _remainingTime;

        private void OnEnable()
        {
            _remainingTime = encounterDurationSeconds;
            _encounterEnded = false;
            BindEvents(true);
            if (endPanel != null)
                endPanel.SetActive(false);
            UpdateTimerDisplay();
        }

        private void Update()
        {
            if (_encounterEnded || _remainingTime <= 0f)
                return;

            _remainingTime = Mathf.Max(0f, _remainingTime - Time.deltaTime);
            UpdateTimerDisplay();
        }

        private void OnDisable() => BindEvents(false);

        public void Configure(HealthComponent player, HealthComponent enemy, GameObject panel, Text label, Button restart, Text timer = null)
        {
            BindEvents(false);
            playerHealth = player;
            enemyHealth = enemy;
            endPanel = panel;
            resultText = label;
            restartButton = restart;
            if (timer != null) timerText = timer;
            _remainingTime = encounterDurationSeconds;
            _encounterEnded = false;
            if (endPanel != null)
                endPanel.SetActive(false);
            UpdateTimerDisplay();
            if (isActiveAndEnabled)
                BindEvents(true);
        }

        public void RestartEncounter()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        private void BindEvents(bool subscribe)
        {
            if (playerHealth != null)
            {
                if (subscribe) playerHealth.OnDefeated += HandlePlayerDefeated;
                else playerHealth.OnDefeated -= HandlePlayerDefeated;
            }

            if (enemyHealth != null)
            {
                if (subscribe) enemyHealth.OnDefeated += HandleEnemyDefeated;
                else enemyHealth.OnDefeated -= HandleEnemyDefeated;
            }

            if (restartButton != null)
            {
                if (subscribe) restartButton.onClick.AddListener(RestartEncounter);
                else restartButton.onClick.RemoveListener(RestartEncounter);
            }
        }

        private void HandlePlayerDefeated() => ShowEndWindow("PLAYER DEFEATED", new Color(0.95f, 0.25f, 0.25f, 1f));
        private void HandleEnemyDefeated() => ShowEndWindow("LEVEL COMPLETED", new Color(0.35f, 0.95f, 0.45f, 1f));

        private void ShowEndWindow(string title, Color color)
        {
            _encounterEnded = true;
            if (resultText != null)
            {
                resultText.text = title;
                resultText.color = color;
            }
            if (endPanel != null)
                endPanel.SetActive(true);
        }

        private void UpdateTimerDisplay()
        {
            if (timerText == null) return;
            int totalSec = Mathf.CeilToInt(_remainingTime);
            int mins = totalSec / 60;
            int secs = totalSec % 60;
            timerText.text = $"{mins:00}:{secs:00}";
        }
    }
}
