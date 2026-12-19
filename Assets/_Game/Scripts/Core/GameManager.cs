using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace OpenEye
{
    // New values go at the END.
    public enum GameState { Ready, Playing, GameOver, LayerComplete, Paused }

    public enum GameOverReason { OutOfLives, TimeUp }

    /// <summary>
    /// Owns the game loop (Ready -> Playing -> GameOver / LayerComplete, plus Paused), the player's lives
    /// and the countdown.
    /// Other scripts listen to its events instead of talking to each other directly.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [Tooltip("Also the maximum.")]
        [SerializeField] int startingLives = 3;
        [Tooltip("Ignore input for this long after the game ends, so a mashed jump doesn't instantly restart.")]
        [SerializeField] float restartInputDelay = 0.6f;

        public GameState State { get; private set; } = GameState.Ready;
        public int Lives { get; private set; }

        /// <summary>Seconds left in the level (LevelData.timeLimit). Only runs while Playing.</summary>
        public float TimeLeft { get; private set; }
        /// <summary>Why the game ended. Only meaningful in GameOver.</summary>
        public GameOverReason OverReason { get; private set; }

        /// <summary>Frame the game switched to Playing (start or resume). The robot ignores that frame's jump press.</summary>
        public int PlayingStartedFrame { get; private set; } = -1;

        public event Action<GameState> OnStateChanged;
        public event Action<int> OnLivesChanged;   // new lives count
        public event Action OnLifeLost;
        public event Action OnGameOver;
        public event Action OnLayerComplete;

        InputAction jumpAction;
        InputAction pauseAction;
        GameState stateBeforePause;
        float endTime;

        void Awake()
        {
            Instance = this;
            Time.timeScale = 1f;   // in case the last scene was left while paused
            Lives = startingLives;
            jumpAction = InputSystem.actions.FindAction("Player/Jump", throwIfNotFound: true);
            pauseAction = InputSystem.actions.FindAction("Player/Pause", throwIfNotFound: true);
        }

        void OnDestroy()
        {
            if (Instance != this) return;
            Instance = null;
            Time.timeScale = 1f;
        }

        void Start()
        {
            var level = LevelSpawner.ActiveLevel;
            TimeLeft = level != null ? level.timeLimit : 480f;
            OnLivesChanged?.Invoke(Lives);
            OnStateChanged?.Invoke(State);
        }

        void Update()
        {
            if (SceneLoader.IsLoading) return;   // fading out: this scene is on its way out

            if (pauseAction.WasPressedThisFrame())
            {
                if (State == GameState.Paused) Resume();
                else Pause();
                return;
            }

            if (State == GameState.Playing)
            {
                TimeLeft = Mathf.Max(0f, TimeLeft - Time.deltaTime);
                if (TimeLeft <= 0f) EndGame(GameOverReason.TimeUp);
                return;
            }

            // "Press jump to start / restart" so keyboard, gamepad and touch all work without clicking a button.
            if (!jumpAction.WasPressedThisFrame() || IsTouchOnButton()) return;

            if (State == GameState.Ready)
                StartGame();
            else if (IsEnded && Time.unscaledTime - endTime >= restartInputDelay)
                Restart();
        }

        public bool IsPlaying => State == GameState.Playing;
        public bool IsEnded => State == GameState.GameOver || State == GameState.LayerComplete;

        public void StartGame()
        {
            if (State != GameState.Ready) return;
            PlayingStartedFrame = Time.frameCount;
            SetState(GameState.Playing);
        }

        /// <summary>Freezes the game. Only while Playing: there is nothing to pause on the other screens.</summary>
        public void Pause()
        {
            if (State != GameState.Playing) return;
            stateBeforePause = State;
            Time.timeScale = 0f;
            SetState(GameState.Paused);
        }

        public void Resume()
        {
            if (State != GameState.Paused) return;
            Time.timeScale = 1f;
            PlayingStartedFrame = Time.frameCount;   // the press that closed the menu must not make the robot jump
            SetState(stateBeforePause);
        }

        public void LoseLife()
        {
            if (State != GameState.Playing) return;

            Lives = Mathf.Max(0, Lives - 1);
            OnLifeLost?.Invoke();
            OnLivesChanged?.Invoke(Lives);

            if (Lives == 0) EndGame(GameOverReason.OutOfLives);
        }

        /// <summary>Gives lives back (repair kit), up to the number the level starts with.</summary>
        public void AddLife(int amount)
        {
            if (State != GameState.Playing) return;
            int next = Mathf.Min(Lives + amount, startingLives);
            if (next == Lives) return;
            Lives = next;
            OnLivesChanged?.Invoke(Lives);
        }

        void EndGame(GameOverReason reason)
        {
            OverReason = reason;
            endTime = Time.unscaledTime;
            SetState(GameState.GameOver);
            OnGameOver?.Invoke();
        }

        /// <summary>All required parts collected. Stops the planet and input, like GameOver.</summary>
        public void CompleteLayer()
        {
            if (State != GameState.Playing) return;
            endTime = Time.unscaledTime;
            SetState(GameState.LayerComplete);
            OnLayerComplete?.Invoke();
        }

        public void Restart() => SceneLoader.Load(SceneManager.GetActiveScene().name);

        /// <summary>Back to the title screen. SceneLoader resets timeScale, so it also works from the pause menu.</summary>
        public void GoToTitle() => SceneLoader.Load(SceneLoader.Title);

        /// <summary>A tap counts as a jump, but a tap on a button (e.g. Main menu) must only press that button.</summary>
        bool IsTouchOnButton()
        {
            if (EventSystem.current == null || jumpAction.activeControl?.device is not Pointer pointer) return false;
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = pointer.position.ReadValue() }, hits);
            return hits.Count > 0 && hits[0].gameObject.GetComponentInParent<Selectable>() != null;
        }

        void SetState(GameState next)
        {
            State = next;
            OnStateChanged?.Invoke(State);
        }
    }
}
