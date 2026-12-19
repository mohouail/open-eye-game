using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace OpenEye
{
    /// <summary>Matches the robot state diagram in Assets/_Game/README.md. New values go at the end.</summary>
    public enum JumpState { Grounded, RisingHeld, RisingReleased, Falling, Slamming, Drilling, Surfacing, Stumbling }

    /// <summary>
    /// Option 1 robot: it never moves sideways (the planet spins under it), so "up" is always world-up
    /// and we can work with linearVelocity.y directly. Gravity is applied by hand so each state can
    /// use its own strength (heavier fall, short hop, slam). Drilling ignores the planet collider and
    /// drives the height directly, digging a Tunnel as the planet turns. Stumbling into a tunnel opening drives
    /// the height the same way, with the planet held still.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(DrillEnergy))]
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

        [Header("Drilling")]
        [Tooltip("Tunnel depth (of the robot's feet) = this x the robot's collider height.")]
        [SerializeField] float tunnelDepthMultiplier = 2f;
        [SerializeField] float descendSpeed = 20f;
        [SerializeField] float ascendSpeed = 25f;

        [Header("Tunnel look")]
        [Tooltip("Repeats every 2.56 units: tunnel_tile_dark or tunnel_tile_earth. Empty = only the colour below.")]
        [SerializeField] Texture2D tunnelTexture;
        [Tooltip("Multiplied with the texture. White = the texture as it is.")]
        [SerializeField] Color tunnelFillColor = Color.white;
        [SerializeField] Color tunnelOutlineColor = new Color32(0xC9, 0xA2, 0x4A, 0xFF);
        [SerializeField] float tunnelOutlineWidth = 0.05f;
        [Tooltip("Space between the robot's collider and the tunnel walls.")]
        [SerializeField] float tunnelMargin = 0.15f;
        [Tooltip("Between the bedrock (1) and the robot (5). The outline is drawn one below.")]
        [SerializeField] int tunnelSortingOrder = 3;

        [Header("Opening look")]
        [SerializeField] Sprite moundLeft;
        [SerializeField] Sprite moundRight;
        [Tooltip("Stays where an opening has filled in.")]
        [SerializeField] Sprite filledPatch;

        [Header("Stumbling")]
        [Tooltip("How far the robot sinks into an opening = this x its collider height.")]
        [SerializeField] float stumbleSink = 0.5f;

        [Header("Debug")]
        [SerializeField] bool logStateChanges;
        [SerializeField] JumpState state = JumpState.Falling;   // shown in the Inspector while playing

        public JumpState State => state;
        /// <summary>False while Drilling/Surfacing, so openings and holes can't hit the robot underground.</summary>
        public bool IsGrounded => state == JumpState.Grounded;
        public bool IsUnderground => state == JumpState.Drilling || state == JumpState.Surfacing;
        public float TunnelDepth => tunnelDepthMultiplier * colliderHeight;
        /// <summary>How far the feet are below the surface right now, as drawn (negative in the air).</summary>
        public float Depth => SurfacePoint.y - (transform.position.y - bottomOffset);
        /// <summary>The spot on the surface under the robot, in world space.</summary>
        public Vector3 SurfacePoint => new Vector3(transform.position.x,
            planet == null ? transform.position.y - bottomOffset : planet.transform.position.y + planet.Radius);
        public float VerticalSpeed => rb.linearVelocity.y;
        public Planet Planet => planet;
        public DrillEnergy Energy { get; private set; }
        /// <summary>The player tried to drill while standing on bedrock.</summary>
        public event Action OnDrillBlocked;
        public event Action<JumpState, JumpState> OnStateChanged;   // (from, to)

        /// <summary>True for a state change that is a touchdown after a jump or slam.</summary>
        public static bool IsLanding(JumpState from, JumpState to) =>
            to == JumpState.Grounded && (from == JumpState.Falling || from == JumpState.Slamming);

        Rigidbody2D rb;
        Collider2D robotCollider;
        Rigidbody2D planetBody;
        Planet planet;
        InputAction jumpAction;
        InputAction slamAction;
        InputAction drillAction;

        float jumpBufferTimer;
        bool slamRequested;
        bool jumpHeld;
        bool drillRequested;
        bool drillHeld;

        Tunnel currentTunnel;
        Bedrock[] bedrocks = Array.Empty<Bedrock>();

        float stumbleTimer;
        Collider2D stumbledOn;   // ignored until we've left it, so one opening never trips us twice in a row

        float bottomOffset;    // robot pivot y minus collider bottom y
        float colliderHeight;
        float colliderWidth;

        void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            rb.gravityScale = 0f;                           // we apply gravity ourselves
            rb.sleepMode = RigidbodySleepMode2D.NeverSleep; // keeps trigger Stay callbacks (holes) reliable
            rb.constraints = RigidbodyConstraints2D.FreezePositionX | RigidbodyConstraints2D.FreezeRotation;

            Energy = GetComponent<DrillEnergy>();
            robotCollider = GetComponent<Collider2D>();
            Bounds b = robotCollider.bounds;
            bottomOffset = transform.position.y - b.min.y;
            colliderHeight = b.size.y;
            colliderWidth = b.size.x;

            jumpAction = InputSystem.actions.FindAction("Player/Jump", throwIfNotFound: true);
            slamAction = InputSystem.actions.FindAction("Player/Slam", throwIfNotFound: true);
            drillAction = InputSystem.actions.FindAction("Player/Drill", throwIfNotFound: true);

            CachePlanet();
        }

        void Start()
        {
            var layout = LevelSpawner.ActiveLayout;   // spawned in Awake
            if (layout != null) bedrocks = layout.GetComponentsInChildren<Bedrock>();
        }

        void CachePlanet()
        {
            if (planetCollider == null) return;
            planetBody = planetCollider.attachedRigidbody;
            planet = planetCollider.GetComponent<Planet>();
        }

        // ---------------- Input ----------------

        void Update()
        {
            jumpBufferTimer -= Time.deltaTime;

            if (!CanReadInput())
            {
                jumpHeld = false;
                drillHeld = false;
                return;
            }

            if (jumpAction.WasPressedThisFrame()) jumpBufferTimer = jumpBufferTime;
            if (slamAction.WasPressedThisFrame()) slamRequested = true;
            bool canDrill = HasAbility(Abilities.Drill);
            if (canDrill && drillAction.WasPressedThisFrame()) drillRequested = true;
            jumpHeld = jumpAction.IsPressed();
            drillHeld = canDrill && drillAction.IsPressed();
        }

        /// <summary>True if the current level allows it (or there is no level, e.g. a test scene).</summary>
        static bool HasAbility(Abilities ability)
        {
            var level = LevelSpawner.ActiveLevel;
            return level == null || level.Has(ability);
        }

        bool CanReadInput()
        {
            var gm = GameManager.Instance;
            if (gm == null) return true;   // lets you test the robot in a scene without a GameManager
            return gm.IsPlaying && Time.frameCount != gm.PlayingStartedFrame;
        }

        // ---------------- Physics ----------------

        void FixedUpdate()
        {
            if (IsUnderground)
            {
                DrillStep();
                return;
            }
            if (state == JumpState.Stumbling)
            {
                StumbleStep();
                return;
            }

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
                    else if (drillRequested && CanStartDrilling())
                    {
                        drillRequested = false;
                        StartDrilling();
                        DrillStep();
                        return;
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
            drillRequested = false;   // drill only starts from Grounded; don't keep it buffered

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

        // ---------------- Drilling ----------------

        bool CanStartDrilling()
        {
            if (planet == null) return false;
            if (OverBedrock(PlanetAngle, HalfWidthDeg))
            {
                OnDrillBlocked?.Invoke();
                return false;
            }
            if (!Energy.CanStart)
            {
                Energy.NotifyTooLow();
                return false;
            }
            return true;
        }

        void StartDrilling()
        {
            slamRequested = false;
            jumpBufferTimer = 0f;
            Physics2D.IgnoreCollision(robotCollider, planetCollider, true);

            currentTunnel = Tunnel.Create(planet, robotCollider, PlanetAngle, new Tunnel.Settings
            {
                depth = TunnelDepth,
                robotHeight = colliderHeight,
                robotWidth = colliderWidth,
                margin = tunnelMargin,
                outlineWidth = tunnelOutlineWidth,
                texture = tunnelTexture,
                fill = tunnelFillColor,
                outline = tunnelOutlineColor,
                sortingOrder = tunnelSortingOrder,
                moundLeft = moundLeft,
                moundRight = moundRight,
                filledPatch = filledPatch,
                spriteMaterial = GetComponentInChildren<SpriteRenderer>().sharedMaterial,
            });
            SetState(JumpState.Drilling);
        }

        /// <summary>Drilling/Surfacing: no gravity, height is driven directly. DrillEnergy drains by itself.</summary>
        void DrillStep()
        {
            float dt = Time.fixedDeltaTime;
            float y = rb.position.y;
            float bottomY = RestY - TunnelDepth;   // pivot height at the bottom of the tunnel

            if (state == JumpState.Drilling)
            {
                if (!drillHeld || Energy.CurrentEnergy <= 0f || ReachedBedrock(RestY - y)) SetState(JumpState.Surfacing);
            }
            else if (y >= RestY - 0.001f)   // Surfacing and back at the surface
            {
                FinishDrilling();
                return;
            }

            currentTunnel.Dig(PlanetAngle, RestY - y, state == JumpState.Surfacing);

            float vy = state == JumpState.Drilling
                ? Mathf.Max(-descendSpeed, (bottomY - y) / dt)   // go down, stop exactly at the tunnel bottom
                : Mathf.Min(ascendSpeed, (RestY - y) / dt);      // go up, stop exactly at the surface
            rb.linearVelocity = new Vector2(0f, vy);
        }

        void FinishDrilling()
        {
            StandOnSurface();
            currentTunnel.Finish(PlanetAngle);   // the openings arm themselves once we've left them
            currentTunnel = null;
        }

        /// <summary>True when it's time to surface to come out just before the next bedrock: the planet keeps turning on the way up.</summary>
        bool ReachedBedrock(float depth)
        {
            float turnWhileSurfacing = planet.CurrentSpeed * (depth / ascendSpeed + 2f * Time.fixedDeltaTime);
            return OverBedrock(PlanetAngle - turnWhileSurfacing, HalfWidthDeg);
        }

        bool OverBedrock(float angle, float margin)
        {
            foreach (var b in bedrocks)
                if (b != null && b.Covers(planet.transform, angle, margin)) return true;
            return false;
        }

        /// <summary>
        /// Where the robot is on the planet (see PlanetMesh). Uses the physics pose, which is safe with
        /// interpolation inside FixedUpdate. Goes down as the planet turns counter-clockwise.
        /// </summary>
        float PlanetAngle
        {
            get
            {
                Vector2 d = rb.position - planetBody.position;
                return Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg - planetBody.rotation;
            }
        }

        /// <summary>Half the width of a tunnel shaft, as an angle at the surface.</summary>
        float HalfWidthDeg => (colliderWidth * 0.5f + tunnelMargin) / planet.Radius * Mathf.Rad2Deg;

        /// <summary>Pivot height when standing on the surface.</summary>
        float RestY => planetBody.position.y + planet.Radius + bottomOffset;

        void StandOnSurface()
        {
            rb.position = new Vector2(rb.position.x, RestY);
            rb.linearVelocity = Vector2.zero;
            Physics2D.IgnoreCollision(robotCollider, planetCollider, false);
            SetState(JumpState.Grounded);
        }

        // ---------------- Stumbling ----------------

        void OnTriggerEnter2D(Collider2D other) => TryStumble(other);
        void OnTriggerStay2D(Collider2D other) => TryStumble(other);

        void OnTriggerExit2D(Collider2D other)
        {
            if (other == stumbledOn) stumbledOn = null;
        }

        void TryStumble(Collider2D other)
        {
            if (state != JumpState.Grounded || other == stumbledOn || planet == null) return;
            if (GameManager.Instance != null && !GameManager.Instance.IsPlaying) return;
            var hazard = other.GetComponentInParent<Hazard>();
            if (hazard == null || hazard.Effect != HazardEffect.Stumble || !hazard.Hits(this)) return;
            // Wait until it's under the robot's middle: the planet stops, and the robot has to fit in the hole.
            if (Mathf.Abs(other.bounds.center.x - rb.position.x) > colliderWidth * 0.4f) return;

            stumbledOn = other;
            stumbleTimer = 0f;
            planet.Stop(LevelSpawner.Settings.stumbleTime);
            Physics2D.IgnoreCollision(robotCollider, planetCollider, true);
            rb.linearVelocity = Vector2.zero;
            SetState(JumpState.Stumbling);
        }

        /// <summary>Drop in quickly, climb out slowly, over stumbleTime.</summary>
        void StumbleStep()
        {
            jumpBufferTimer = 0f;
            slamRequested = false;
            drillRequested = false;

            const float dropPart = 0.25f;
            stumbleTimer += Time.fixedDeltaTime;
            float t = stumbleTimer / LevelSpawner.Settings.stumbleTime;
            if (t >= 1f)
            {
                StandOnSurface();
                return;
            }
            float sunk = t < dropPart ? Mathf.SmoothStep(0f, 1f, t / dropPart) : Mathf.SmoothStep(1f, 0f, (t - dropPart) / (1f - dropPart));
            float targetY = RestY - sunk * stumbleSink * colliderHeight;
            rb.linearVelocity = new Vector2(0f, (targetY - rb.position.y) / Time.fixedDeltaTime);
        }

        void SetState(JumpState next)
        {
            if (next == state) return;
            var previous = state;
            state = next;
            if (logStateChanges) Debug.Log($"[Robot] {previous} -> {next}", this);
            OnStateChanged?.Invoke(previous, next);
        }

        void OnDisable()
        {
            if ((IsUnderground || state == JumpState.Stumbling) && robotCollider != null && planetCollider != null)
                Physics2D.IgnoreCollision(robotCollider, planetCollider, false);
        }
    }
}
