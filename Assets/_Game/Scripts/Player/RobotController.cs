using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

namespace OpenEye
{
    /// <summary>Matches the robot state diagram in Assets/_Game/README.md. New values go at the end.</summary>
    public enum JumpState { Grounded, RisingHeld, RisingReleased, Falling, Slamming, Drilling, Surfacing }

    /// <summary>
    /// Option 1 robot: it never moves sideways (the planet spins under it), so "up" is always world-up
    /// and we can work with linearVelocity.y directly. Gravity is applied by hand so each state can
    /// use its own strength (heavier fall, short hop, slam). Drilling ignores the planet collider and
    /// drives the height directly, digging a Trench as the planet turns.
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

        [Header("Drilling")]
        [Tooltip("Trench depth = this x the robot's collider height.")]
        [SerializeField] float trenchDepthMultiplier = 2f;
        [SerializeField] float descendSpeed = 20f;
        [SerializeField] float ascendSpeed = 25f;

        [Header("Trench look")]
        [SerializeField] Color trenchColor = new Color(0.22f, 0.14f, 0.09f);
        [Tooltip("Between the planet (0) and the robot (5).")]
        [SerializeField] int trenchSortingOrder = 3;
        [Tooltip("Optional. Empty = built-in OpenEye/TrenchUnlit. Don't use a Sprite material here: it flickers on meshes.")]
        [SerializeField] Material trenchMaterial;

        [Header("Debug")]
        [SerializeField] bool logStateChanges;
        [SerializeField] JumpState state = JumpState.Falling;   // shown in the Inspector while playing

        public JumpState State => state;
        /// <summary>False while Drilling/Surfacing, so trenches and holes can't hit the robot underground.</summary>
        public bool IsGrounded => state == JumpState.Grounded;
        public bool IsUnderground => state == JumpState.Drilling || state == JumpState.Surfacing;
        public float TrenchDepth => trenchDepthMultiplier * colliderHeight;
        /// <summary>Set per level in LevelData. 0.4 is only used in a scene without a LevelSpawner.</summary>
        float MaxDrillTime => LevelSpawner.ActiveLevel != null ? LevelSpawner.ActiveLevel.maxDrillTime : 0.4f;
        public event Action<JumpState, JumpState> OnStateChanged;   // (from, to)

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

        float drillTimer;
        Trench currentTrench;

        float bottomOffset;    // robot pivot y minus collider bottom y
        float colliderHeight;
        float colliderWidth;

        void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            rb.gravityScale = 0f;                           // we apply gravity ourselves
            rb.sleepMode = RigidbodySleepMode2D.NeverSleep; // keeps trigger Stay callbacks (holes) reliable
            rb.constraints = RigidbodyConstraints2D.FreezePositionX | RigidbodyConstraints2D.FreezeRotation;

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

        IEnumerator Start()
        {
            yield return null;   // let LevelSpawner set the planet speed first
            ValidateDrillIsJumpable();
        }

        public void SetPlanet(Collider2D planetCol)
        {
            planetCollider = planetCol;
            CachePlanet();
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
                    else if (drillRequested && planetCollider != null)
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

        void StartDrilling()
        {
            drillTimer = 0f;
            slamRequested = false;
            jumpBufferTimer = 0f;
            Physics2D.IgnoreCollision(robotCollider, planetCollider, true);

            currentTrench = Trench.Create(planetCollider.transform, SurfaceRadius, colliderWidth, robotCollider,
                                          ResolveTrenchMaterial(), trenchColor, trenchSortingOrder);
            SetState(JumpState.Drilling);
            RecordTrenchSample(force: true);
        }

        /// <summary>Drilling/Surfacing: no gravity, height is driven directly.</summary>
        void DrillStep()
        {
            float dt = Time.fixedDeltaTime;
            float y = rb.position.y;
            float surfaceY = SurfaceY;
            float restY = surfaceY + bottomOffset;               // pivot height when standing on the surface
            float bottomY = surfaceY - TrenchDepth + bottomOffset; // pivot height at the bottom of the trench

            if (state == JumpState.Drilling)
            {
                drillTimer += dt;
                if (!drillHeld || drillTimer >= MaxDrillTime) SetState(JumpState.Surfacing);
            }
            else if (y >= restY - 0.001f)   // Surfacing and back at the surface
            {
                RecordTrenchSample(force: true);
                FinishDrilling(restY);
                return;
            }

            RecordTrenchSample(force: false);

            float vy = state == JumpState.Drilling
                ? Mathf.Max(-descendSpeed, (bottomY - y) / dt)   // go down, stop exactly at the trench bottom
                : Mathf.Min(ascendSpeed, (restY - y) / dt);      // go up, stop exactly at the surface
            rb.linearVelocity = new Vector2(0f, vy);
        }

        void FinishDrilling(float restY)
        {
            rb.position = new Vector2(rb.position.x, restY);
            rb.linearVelocity = Vector2.zero;
            Physics2D.IgnoreCollision(robotCollider, planetCollider, false);
            if (currentTrench != null) currentTrench.FinishDigging();   // arms itself once we've left it
            currentTrench = null;
            SetState(JumpState.Grounded);
        }

        void RecordTrenchSample(bool force)
        {
            if (currentTrench == null || planetBody == null) return;

            // Planet-local angle of the robot, using the planet's physics pose (same as
            // planet.transform.InverseTransformPoint, but safe with interpolation inside FixedUpdate).
            Vector2 center = planetBody.position;
            Vector2 bottom = new Vector2(rb.position.x, rb.position.y - bottomOffset);
            Vector2 d = bottom - center;
            float worldAngle = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
            float localAngle = worldAngle - planetBody.rotation;
            float depth = SurfaceRadius - d.magnitude;

            currentTrench.AddSample(localAngle, depth, force);
        }

        float SurfaceRadius
        {
            get
            {
                if (planet != null) return planet.Radius;
                if (planetCollider is CircleCollider2D c)
                    return c.radius * Mathf.Max(c.transform.lossyScale.x, c.transform.lossyScale.y);
                return planetCollider.bounds.extents.y;
            }
        }

        float SurfaceY => (planetBody != null ? planetBody.position.y : planetCollider.transform.position.y) + SurfaceRadius;

        static Material defaultTrenchMaterial;

        Material ResolveTrenchMaterial()
        {
            if (trenchMaterial != null) return trenchMaterial;
            if (defaultTrenchMaterial == null)
            {
                // Not a sprite material: sprite shaders flicker on a MeshRenderer (see TrenchUnlit.shader).
                var shader = Resources.Load<Shader>("Shaders/TrenchUnlit");
                if (shader == null)
                {
                    Debug.LogError("[Robot] Missing Resources/Shaders/TrenchUnlit.shader; trench will be invisible.", this);
                    return null;
                }
                defaultTrenchMaterial = new Material(shader) { name = "Trench (runtime)" };
            }
            return defaultTrenchMaterial;
        }

        /// <summary>
        /// Warns if a max-length trench can't be jumped: the robot must be in the air from before its
        /// front edge reaches the trench until its back edge has passed it.
        /// </summary>
        void ValidateDrillIsJumpable()
        {
            if (planetCollider == null || !HasAbility(Abilities.Drill)) return;

            float apex = jumpSpeed * jumpSpeed / (2f * baseGravity);
            float airtime = jumpSpeed / baseGravity + Mathf.Sqrt(2f * apex / (baseGravity * fallMultiplier));

            // Checked at the level's top speed (the planet speeds up as parts are collected).
            var level = LevelSpawner.ActiveLevel;
            float degPerSec = level != null ? level.maxSpeed : planet != null ? Mathf.Abs(planet.DegreesPerSecond) : 0f;
            float maxDrillTime = MaxDrillTime;
            if (degPerSec <= 0f) return;
            float surfaceSpeed = degPerSec * Mathf.Deg2Rad * SurfaceRadius;   // units per second under the robot
            float crossTime = colliderWidth / surfaceSpeed;

            // The trench keeps growing while the robot climbs back up, so surfacing time counts too.
            float surfaceTime = TrenchDepth / ascendSpeed;
            float trenchTime = maxDrillTime + surfaceTime;

            if (trenchTime + crossTime > airtime - 0.1f)
            {
                Debug.LogWarning(
                    $"[Robot] A max-length trench can't be jumped. Digging lasts up to {trenchTime:0.00}s " +
                    $"(maxDrillTime {maxDrillTime:0.00}s + surfacing {surfaceTime:0.00}s), and the robot's width takes " +
                    $"{crossTime:0.00}s to pass at {degPerSec:0}°/s, so jumping it needs {trenchTime + crossTime:0.00}s of air. " +
                    $"A full jump only gives {airtime:0.00}s (0.1s safety margin = {airtime - 0.1f:0.00}s). " +
                    "Lower maxDrillTime, raise ascendSpeed, or make the jump longer.", this);
            }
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
            if (IsUnderground && robotCollider != null && planetCollider != null)
                Physics2D.IgnoreCollision(robotCollider, planetCollider, false);
        }
    }
}
