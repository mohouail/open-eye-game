using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace OpenEye
{
    /// <summary>Matches the jump state diagram in Research_CircularMovement/README.md.</summary>
    public enum JumpState { Grounded, RisingHeld, RisingReleased, Falling, Slamming }

    /// <summary>
    /// Option 1 robot: it never moves sideways (the planet spins under it), so "up" is always world-up
    /// and we can work with linearVelocity.y directly. Gravity is applied by hand so each state can
    /// use its own strength (heavier fall, short hop, slam).
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class RobotController : MonoBehaviour
    {
        [SerializeField] Collider2D planetCollider;

        [Header("Jumping")]
        [SerializeField] float baseGravity = 30f;
        [SerializeField] float jumpSpeed = 12f;
        [SerializeField] float fallMultiplier = 2f;
        [SerializeField] float lowJumpMultiplier = 3f;
        [SerializeField] float slamSpeed = 25f;
        [Tooltip("A jump pressed this many seconds before landing still counts.")]
        [SerializeField] float jumpBufferTime = 0.1f;

        [Header("Debug")]
        [SerializeField] bool logStateChanges;
        [SerializeField] JumpState state = JumpState.Falling;   // shown in the Inspector while playing

        public JumpState State => state;
        public bool IsGrounded => state == JumpState.Grounded;
        public event Action<JumpState, JumpState> OnStateChanged;   // (from, to)

        Rigidbody2D rb;
        InputAction jumpAction;
        InputAction slamAction;

        float jumpBufferTimer;
        bool slamRequested;
        bool jumpHeld;

        void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            rb.gravityScale = 0f;                       // we apply gravity ourselves
            rb.sleepMode = RigidbodySleepMode2D.NeverSleep; // keeps trigger Stay callbacks (holes) reliable
            rb.constraints = RigidbodyConstraints2D.FreezePositionX | RigidbodyConstraints2D.FreezeRotation;

            jumpAction = InputSystem.actions.FindAction("Player/Jump", throwIfNotFound: true);
            slamAction = InputSystem.actions.FindAction("Player/Slam", throwIfNotFound: true);
        }

        public void SetPlanet(Collider2D planet) => planetCollider = planet;

        void Update()
        {
            jumpBufferTimer -= Time.deltaTime;

            if (!CanReadInput())
            {
                jumpHeld = false;
                return;
            }

            if (jumpAction.WasPressedThisFrame()) jumpBufferTimer = jumpBufferTime;
            if (slamAction.WasPressedThisFrame()) slamRequested = true;
            jumpHeld = jumpAction.IsPressed();
        }

        bool CanReadInput()
        {
            var gm = GameManager.Instance;
            if (gm == null) return true;   // lets you test the robot in a scene without a GameManager
            return gm.IsPlaying && Time.frameCount != gm.PlayingStartedFrame;
        }

        void FixedUpdate()
        {
            bool touchingPlanet = planetCollider != null && rb.IsTouching(planetCollider);
            float vy = rb.linearVelocity.y;

            // --- Transitions (see README state diagram) ---
            switch (state)
            {
                case JumpState.Grounded:
                    if (jumpBufferTimer > 0f)
                    {
                        jumpBufferTimer = 0f;
                        vy = jumpSpeed;
                        SetState(JumpState.RisingHeld);
                    }
                    else if (!touchingPlanet && vy < 0f)
                    {
                        SetState(JumpState.Falling);
                    }
                    break;

                case JumpState.RisingHeld:
                case JumpState.RisingReleased:
                    if (state == JumpState.RisingHeld && !jumpHeld) SetState(JumpState.RisingReleased);
                    if (vy <= 0f) SetState(JumpState.Falling);
                    break;

                case JumpState.Falling:
                case JumpState.Slamming:
                    if (touchingPlanet && vy <= 0.01f) SetState(JumpState.Grounded);
                    break;
            }

            if (slamRequested)
            {
                slamRequested = false;
                if (state != JumpState.Grounded && state != JumpState.Slamming)
                {
                    vy = -slamSpeed;
                    SetState(JumpState.Slamming);
                }
            }

            // --- Gravity per state ---
            float gravity = baseGravity;
            switch (state)
            {
                case JumpState.RisingReleased: gravity *= lowJumpMultiplier; break;
                case JumpState.Falling:
                case JumpState.Slamming: gravity *= fallMultiplier; break;
            }

            vy -= gravity * Time.fixedDeltaTime;
            rb.linearVelocity = new Vector2(0f, vy);
        }

        void SetState(JumpState next)
        {
            if (next == state) return;
            var previous = state;
            state = next;
            if (logStateChanges) Debug.Log($"[Robot] {previous} -> {next}", this);
            OnStateChanged?.Invoke(previous, next);
        }
    }
}
