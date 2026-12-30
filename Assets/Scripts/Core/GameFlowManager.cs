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

        public bool IsEndScreenVisible => endPanel != null && endPanel.activeSelf;
        public string CurrentResultText => resultText != null ? resultText.text : string.Empty;

        private void OnEnable()
        {
            BindEvents(true);
            if (endPanel != null)
                endPanel.SetActive(false);
        }

        private void OnDisable() => BindEvents(false);

        public void Configure(HealthComponent player, HealthComponent enemy, GameObject panel, Text label, Button restart)
        {
            BindEvents(false);
            playerHealth = player;
            enemyHealth = enemy;
            endPanel = panel;
            resultText = label;
            restartButton = restart;
            if (endPanel != null)
                endPanel.SetActive(false);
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
            if (resultText != null)
            {
                resultText.text = title;
                resultText.color = color;
            }
            if (endPanel != null)
                endPanel.SetActive(true);
        }
    }
}
