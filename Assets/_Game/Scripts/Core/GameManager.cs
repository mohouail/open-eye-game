using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace OpenEye
{
    // New values go at the END.
    public enum GameState { Ready, Playing, GameOver, LayerComplete }

    /// <summary>
    /// Owns the game loop (Ready -> Playing -> GameOver / LayerComplete) and the player's lives.
    /// Other scripts listen to its events instead of talking to each other directly.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [SerializeField] int startingLives = 3;
        [Tooltip("Ignore input for this long after the game ends, so a mashed jump doesn't instantly restart.")]
        [SerializeField] float restartInputDelay = 0.6f;

        public GameState State { get; private set; } = GameState.Ready;
        public int Lives { get; private set; }

        /// <summary>Frame the game switched to Playing. The robot ignores that frame's jump press.</summary>
        public int PlayingStartedFrame { get; private set; } = -1;

        public event Action<GameState> OnStateChanged;
        public event Action<int> OnLivesChanged;   // new lives count
        public event Action OnLifeLost;
        public event Action OnGameOver;
        public event Action OnLayerComplete;

        InputAction jumpAction;
        float endTime;

        void Awake()
        {
            Instance = this;
            Lives = startingLives;
            jumpAction = InputSystem.actions.FindAction("Player/Jump", throwIfNotFound: true);
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        void Start()
        {
            OnLivesChanged?.Invoke(Lives);
            OnStateChanged?.Invoke(State);
        }

        void Update()
        {
            // "Press jump to start / restart" so keyboard, gamepad and touch all work without clicking a button.
            if (!jumpAction.WasPressedThisFrame()) return;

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

        public void LoseLife()
        {
            if (State != GameState.Playing) return;

            Lives = Mathf.Max(0, Lives - 1);
            OnLifeLost?.Invoke();
            OnLivesChanged?.Invoke(Lives);

            if (Lives == 0)
            {
                endTime = Time.unscaledTime;
                SetState(GameState.GameOver);
                OnGameOver?.Invoke();
            }
        }

        /// <summary>All required parts collected. Stops the planet and input, like GameOver.</summary>
        public void CompleteLayer()
        {
            if (State != GameState.Playing) return;
            endTime = Time.unscaledTime;
            SetState(GameState.LayerComplete);
            OnLayerComplete?.Invoke();
        }

        public void Restart()
        {
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        void SetState(GameState next)
        {
            State = next;
            OnStateChanged?.Invoke(State);
        }
    }
}
