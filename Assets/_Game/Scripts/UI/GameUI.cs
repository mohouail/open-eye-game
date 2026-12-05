using UnityEngine;
using UnityEngine.UI;

namespace OpenEye
{
    /// <summary>Start screen, lives/parts counters, game-over and layer-complete screens. Only listens to events.</summary>
    public class GameUI : MonoBehaviour
    {
        [SerializeField] GameObject startPanel;
        [SerializeField] GameObject gameOverPanel;
        [SerializeField] GameObject layerCompletePanel;
        [SerializeField] Text livesText;
        [SerializeField] Text partsText;
        [SerializeField] Button startButton;
        [SerializeField] Button restartButton;
        [SerializeField] Button layerRestartButton;

        GameManager gm;
        ProgressionTracker tracker;

        void OnEnable()
        {
            gm = GameManager.Instance != null ? GameManager.Instance : FindAnyObjectByType<GameManager>();
            if (gm != null)
            {
                gm.OnStateChanged += HandleState;
                gm.OnLivesChanged += HandleLives;
                if (startButton) startButton.onClick.AddListener(gm.StartGame);
                if (restartButton) restartButton.onClick.AddListener(gm.Restart);
                if (layerRestartButton) layerRestartButton.onClick.AddListener(gm.Restart);
            }

            tracker = FindAnyObjectByType<ProgressionTracker>();
            if (tracker != null) tracker.OnPartsChanged += HandleParts;
            else if (partsText) partsText.gameObject.SetActive(false);
        }

        void OnDisable()
        {
            if (gm != null)
            {
                gm.OnStateChanged -= HandleState;
                gm.OnLivesChanged -= HandleLives;
                if (startButton) startButton.onClick.RemoveListener(gm.StartGame);
                if (restartButton) restartButton.onClick.RemoveListener(gm.Restart);
                if (layerRestartButton) layerRestartButton.onClick.RemoveListener(gm.Restart);
            }
            if (tracker != null) tracker.OnPartsChanged -= HandleParts;
        }

        void HandleState(GameState state)
        {
            if (startPanel) startPanel.SetActive(state == GameState.Ready);
            if (gameOverPanel) gameOverPanel.SetActive(state == GameState.GameOver);
            if (layerCompletePanel) layerCompletePanel.SetActive(state == GameState.LayerComplete);
            if (livesText) livesText.gameObject.SetActive(state != GameState.Ready);
            if (partsText) partsText.gameObject.SetActive(state != GameState.Ready && tracker != null);
        }

        void HandleLives(int lives)
        {
            if (livesText) livesText.text = $"Lives: {lives}";
        }

        void HandleParts(int collected, int required)
        {
            if (partsText) partsText.text = $"Parts: {collected}/{required}";
        }
    }
}
