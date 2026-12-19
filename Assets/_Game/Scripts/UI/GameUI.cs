using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace OpenEye
{
    /// <summary>
    /// The whole in-game UI (root of Prefabs/UI/GameUI.prefab): HUD, pickup popup and panels.
    /// Only listens to GameManager / ProgressionTracker events and calls GameManager from buttons.
    /// </summary>
    public class GameUI : MonoBehaviour
    {
        [Header("HUD")]
        [SerializeField] Image battery;
        [Tooltip("By lives left: element 0 = 1 life, 1 = 2 lives, 2 = 3 lives.")]
        [SerializeField] Sprite[] batterySprites;
        [SerializeField] TMP_Text partsText;
        [SerializeField] TMP_Text timerText;
        [SerializeField] Color timerColor = Color.white;
        [SerializeField] Color timerLowColor = Color.red;
        [Tooltip("The timer turns red below this many seconds.")]
        [SerializeField] float timerLowSeconds = 30f;
        [SerializeField] Button pauseButton;

        [Header("Fan collected popup")]
        [SerializeField] CanvasGroup popup;
        [SerializeField] float popupScaleInTime = 0.15f;
        [SerializeField] float popupHoldTime = 1f;
        [SerializeField] float popupFadeTime = 0.3f;

        [Header("Panels")]
        [SerializeField] GameObject readyPanel;
        [SerializeField] GameObject pausePanel;
        [SerializeField] GameObject gameOverPanel;
        [SerializeField] TMP_Text gameOverReason;
        [SerializeField] GameObject layerCompletePanel;
        [SerializeField] Button startButton;
        [SerializeField] Button resumeButton;
        [Tooltip("Every Restart button (pause, game over, layer complete).")]
        [SerializeField] Button[] restartButtons;
        [Tooltip("Every Main menu button (pause, game over, layer complete).")]
        [SerializeField] Button[] mainMenuButtons = new Button[0];

        GameManager gm;
        ProgressionTracker tracker;
        Coroutine popupRoutine;
        int lastCollected;
        int shownSeconds = -1;

        void OnEnable()
        {
            popup.gameObject.SetActive(false);

            gm = GameManager.Instance != null ? GameManager.Instance : FindAnyObjectByType<GameManager>();
            if (gm != null)
            {
                gm.OnStateChanged += HandleState;
                gm.OnLivesChanged += HandleLives;
                startButton.onClick.AddListener(gm.StartGame);
                pauseButton.onClick.AddListener(gm.Pause);
                resumeButton.onClick.AddListener(gm.Resume);
                foreach (var b in restartButtons) b.onClick.AddListener(gm.Restart);
                foreach (var b in mainMenuButtons) b.onClick.AddListener(gm.GoToTitle);
            }

            tracker = FindAnyObjectByType<ProgressionTracker>();
            if (tracker != null) tracker.OnPartsChanged += HandleParts;
        }

        void OnDisable()
        {
            if (gm != null)
            {
                gm.OnStateChanged -= HandleState;
                gm.OnLivesChanged -= HandleLives;
                startButton.onClick.RemoveListener(gm.StartGame);
                pauseButton.onClick.RemoveListener(gm.Pause);
                resumeButton.onClick.RemoveListener(gm.Resume);
                foreach (var b in restartButtons) b.onClick.RemoveListener(gm.Restart);
                foreach (var b in mainMenuButtons) b.onClick.RemoveListener(gm.GoToTitle);
            }
            if (tracker != null) tracker.OnPartsChanged -= HandleParts;
        }

        void HandleState(GameState state)
        {
            readyPanel.SetActive(state == GameState.Ready);
            pausePanel.SetActive(state == GameState.Paused);
            gameOverPanel.SetActive(state == GameState.GameOver);
            layerCompletePanel.SetActive(state == GameState.LayerComplete);
            popup.transform.parent.gameObject.SetActive(state == GameState.Playing);   // never behind a panel
            pauseButton.interactable = state == GameState.Playing;

            if (state == GameState.GameOver)
                gameOverReason.text = gm.OverReason == GameOverReason.TimeUp ? "Time's up!" : "Out of lives";

            // A clicked button stays selected, and gamepad A / Enter would press it again during play.
            // In the pause menu, start on Resume so it works without a mouse.
            if (EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(state == GameState.Paused ? resumeButton.gameObject : null);
        }

        void HandleLives(int lives)
        {
            battery.sprite = batterySprites[Mathf.Clamp(lives - 1, 0, batterySprites.Length - 1)];
            battery.enabled = lives > 0;
        }

        void HandleParts(int collected, int required)
        {
            partsText.SetText("{0}/{1}", collected, required);
            if (collected > lastCollected)
            {
                if (popupRoutine != null) StopCoroutine(popupRoutine);
                popupRoutine = StartCoroutine(ShowPopup());
            }
            lastCollected = collected;
        }

        void Update()
        {
            if (gm == null) return;
            int seconds = Mathf.CeilToInt(gm.TimeLeft);
            if (seconds == shownSeconds) return;
            shownSeconds = seconds;
            // Firjar's digits differ in width; fixed spacing keeps the timer from wobbling as it counts.
            timerText.SetText("<mspace=0.45em>{0:00}</mspace>:<mspace=0.45em>{1:00}", seconds / 60, seconds % 60);
            timerText.color = seconds < timerLowSeconds ? timerLowColor : timerColor;
        }

        IEnumerator ShowPopup()
        {
            popup.gameObject.SetActive(true);
            popup.alpha = 1f;
            for (float t = 0f; t < popupScaleInTime; t += Time.deltaTime)
            {
                popup.transform.localScale = Vector3.one * Mathf.SmoothStep(0.5f, 1f, t / popupScaleInTime);
                yield return null;
            }
            popup.transform.localScale = Vector3.one;
            yield return new WaitForSeconds(popupHoldTime);
            for (float t = 0f; t < popupFadeTime; t += Time.deltaTime)
            {
                popup.alpha = 1f - t / popupFadeTime;
                yield return null;
            }
            popup.gameObject.SetActive(false);
            popupRoutine = null;
        }
    }
}
