using UnityEngine;
using UnityEngine.UI;

namespace OpenEye
{
    /// <summary>Start screen, lives counter and game-over screen. Only listens to GameManager events.</summary>
    public class GameUI : MonoBehaviour
    {
        [SerializeField] GameObject startPanel;
        [SerializeField] GameObject gameOverPanel;
        [SerializeField] Text livesText;
        [SerializeField] Button startButton;
        [SerializeField] Button restartButton;

        GameManager gm;

        void OnEnable()
        {
            gm = GameManager.Instance != null ? GameManager.Instance : FindAnyObjectByType<GameManager>();
            if (gm == null) return;
            gm.OnStateChanged += HandleState;
            gm.OnLivesChanged += HandleLives;
            if (startButton) startButton.onClick.AddListener(gm.StartGame);
            if (restartButton) restartButton.onClick.AddListener(gm.Restart);
        }

        void OnDisable()
        {
            if (gm == null) return;
            gm.OnStateChanged -= HandleState;
            gm.OnLivesChanged -= HandleLives;
            if (startButton) startButton.onClick.RemoveListener(gm.StartGame);
            if (restartButton) restartButton.onClick.RemoveListener(gm.Restart);
        }

        void HandleState(GameState state)
        {
            if (startPanel) startPanel.SetActive(state == GameState.Ready);
            if (gameOverPanel) gameOverPanel.SetActive(state == GameState.GameOver);
            if (livesText) livesText.gameObject.SetActive(state != GameState.Ready);
        }

        void HandleLives(int lives)
        {
            if (livesText) livesText.text = $"Lives: {lives}";
        }
    }
}
