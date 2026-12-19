using UnityEngine;

namespace OpenEye
{
    /// <summary>
    /// Plays the robot's animation from a RobotAnimSet, following the RobotController states exactly.
    /// Every frame it works out the sprite, tilt, squash and shake and puts them on the Visual child, whose pivot
    /// is on the feet. It never touches the root, so the collider isn't affected.
    /// </summary>
    [RequireComponent(typeof(RobotController), typeof(RobotHealth))]
    public class RobotAnimator : MonoBehaviour
    {
        const float DepthTolerance = 0.02f;

        [Tooltip("SpriteRenderer on the Visual child.")]
        [SerializeField] SpriteRenderer visual;
        [SerializeField] RobotAnimSet set;

        RobotController controller;
        RobotHealth health;
        Vector3 basePosition;

        float stateTime;       // since the last state change
        float airTime;         // since takeoff (RisingHeld -> RisingReleased doesn't restart it)
        bool pastTop;          // on the way down for good: touching down zeroes the speed, which must not show jumpTop again
        float runFrame;
        float bottomTime;      // since reaching the bottom of the tunnel
        bool reachedBottom;
        float surfacingFrom;   // depth at which the way up started
        float landing, squash, hit, blocked;   // time left

        void Awake()
        {
            controller = GetComponent<RobotController>();
            health = GetComponent<RobotHealth>();
            basePosition = visual.transform.localPosition;
        }

        void OnEnable()
        {
            controller.OnStateChanged += HandleStateChanged;
            controller.OnDrillBlocked += HandleDrillBlocked;
            health.OnHit += HandleHit;
        }

        void OnDisable()
        {
            controller.OnStateChanged -= HandleStateChanged;
            controller.OnDrillBlocked -= HandleDrillBlocked;
            health.OnHit -= HandleHit;
            ApplyPose(0f, 0f, Vector2.one);
        }

        void HandleHit() => hit = set.hitTiltTime;
        void HandleDrillBlocked() => blocked = set.blockedShakeTime;

        void HandleStateChanged(JumpState from, JumpState to)
        {
            stateTime = 0f;
            if (from == JumpState.Grounded) landing = squash = airTime = 0f;
            if (to != JumpState.Grounded) pastTop = false;
            switch (to)
            {
                case JumpState.Grounded:
                    if (RobotController.IsLanding(from, to))
                    {
                        landing = set.landTime;
                        squash = set.squashTime;
                    }
                    break;
                case JumpState.Drilling:
                    reachedBottom = false;
                    bottomTime = 0f;
                    break;
                case JumpState.Surfacing:
                    surfacingFrom = controller.Depth;
                    break;
            }
        }

        void Update()
        {
            var gm = GameManager.Instance;
            if (gm != null && gm.State == GameState.Paused) return;   // keep the pose
            bool playing = gm == null || gm.IsPlaying;

            float dt = Time.deltaTime;
            Sprite sprite;
            float angle = 0f;
            var scale = Vector2.one;
            switch (controller.State)
            {
                case JumpState.Drilling:
                    sprite = Dig(dt, ref angle);
                    break;
                case JumpState.Surfacing:
                    sprite = Spread(set.digUp, 1f - controller.Depth / Mathf.Max(surfacingFrom, DepthTolerance));
                    break;
                case JumpState.Stumbling:
                    sprite = Loop(set.stumble, stateTime * set.stumbleFps);
                    angle = Swing(stateTime, set.stumbleRocksPerSecond) * set.stumbleRockAngle;
                    break;
                case JumpState.Grounded when !playing:
                // The scene starts with the robot dropping the last bit onto the planet: that's still "ready".
                case JumpState.Falling when gm != null && gm.State == GameState.Ready:
                    sprite = set.ready;
                    float breath = Swing(Time.time, set.breathsPerSecond) * set.breathAmount;
                    scale = new Vector2(1f - breath * 0.5f, 1f + breath);   // around the feet, so they stay on the ground
                    landing = squash = 0f;
                    break;
                case JumpState.Grounded:
                    sprite = Run(dt);
                    break;
                default:
                    sprite = Jump();
                    break;
            }

            if (squash > 0f) scale = set.squashScale;
            if (hit > 0f) angle += set.hitTilt * Mathf.SmoothStep(0f, 1f, hit / set.hitTiltTime);
            float shake = 0f;
            if (blocked > 0f)
            {
                float left = blocked / set.blockedShakeTime;
                shake = Mathf.Sin((1f - left) * 6f * Mathf.PI) * left * set.blockedShakeDistance;
            }

            if (sprite != null) visual.sprite = sprite;
            ApplyPose(shake, angle, scale);

            stateTime += dt;
            airTime += dt;
            landing -= dt;
            squash -= dt;
            hit -= dt;
            blocked -= dt;
        }

        Sprite Run(float dt)
        {
            float speed = controller.Planet != null ? controller.Planet.CurrentSpeed : set.runReferenceSpeed;
            runFrame += dt * set.runFps * Mathf.Abs(speed) / set.runReferenceSpeed;
            if (set.run.Length > 0) runFrame %= set.run.Length;
            return landing > 0f ? set.jumpLand : Loop(set.run, runFrame);
        }

        Sprite Jump()
        {
            float vy = controller.VerticalSpeed;
            if (controller.State == JumpState.Slamming || vy < -set.topSpeed) pastTop = true;
            if (pastTop) return set.jumpFall;
            if (vy < set.topSpeed) return set.jumpTop;
            return airTime < set.takeoffTime ? set.jumpTakeoff : set.jumpRise;
        }

        Sprite Dig(float dt, ref float angle)
        {
            if (controller.Depth >= controller.TunnelDepth - DepthTolerance) reachedBottom = true;
            if (!reachedBottom) return Spread(set.digDown, controller.Depth / controller.TunnelDepth);

            float time = bottomTime;
            bottomTime += dt;
            if (time < set.digTurnTime) return Spread(set.digTurn, time / set.digTurnTime);
            angle = Swing(time, set.drillShakesPerSecond) * set.drillShakeAngle;
            return set.digTravel;
        }

        void ApplyPose(float shake, float angle, Vector2 scale)
        {
            if (visual == null) return;
            var t = visual.transform;
            t.localPosition = basePosition + Vector3.right * shake;
            t.localRotation = Quaternion.Euler(0f, 0f, angle);
            t.localScale = new Vector3(scale.x, scale.y, 1f);
        }

        static float Swing(float time, float perSecond) => Mathf.Sin(time * perSecond * 2f * Mathf.PI);

        static Sprite Loop(Sprite[] frames, float frame) =>
            frames.Length == 0 ? null : frames[(int)frame % frames.Length];

        /// <summary>The frame at this point (0 to 1) of something that plays once.</summary>
        static Sprite Spread(Sprite[] frames, float progress) =>
            frames.Length == 0 ? null : frames[Mathf.Clamp((int)(progress * frames.Length), 0, frames.Length - 1)];
    }
}
