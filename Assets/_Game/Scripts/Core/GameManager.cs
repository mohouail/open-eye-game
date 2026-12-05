using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace OpenEye
{
    public enum GameState { Ready, Playing, GameOver }

    /// <summary>
    /// Owns the game loop (Ready -> Playing -> GameOver) and the player's lives.
    /// Other scripts listen to its events instead of talking to each other directly.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [SerializeField] int startingLives = 3;
        [Tooltip("Ignore input for this long after game over, so a mashed jump doesn't instantly restart.")]
        [SerializeField] float restartInputDelay = 0.6f;

        public GameState State { get; private set; } = GameState.Ready;
        public int Lives { get; private set; }

        /// <summary>Frame the game switched to Playing. The robot ignores that frame's jump press.</summary>
        public int PlayingStartedFrame { get; private set; } = -1;

        public event Action<GameState> OnStateChanged;
        public event Action<int> OnLivesChanged;   // new lives count
        public event Action OnLifeLost;
        public event Action OnGameOver;

        InputAction jumpAction;
        float gameOverTime;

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
            else if (State == GameState.GameOver && Time.unscaledTime - gameOverTime >= restartInputDelay)
                Restart();
        }

        public bool IsPlaying => State == GameState.Playing;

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
                gameOverTime = Time.unscaledTime;
                SetState(GameState.GameOver);
                OnGameOver?.Invoke();
            }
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
