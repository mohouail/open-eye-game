using System.Collections.Generic;
using UnityEngine;

namespace OpenEye
{
    /// <summary>
    /// Dirt, dust and sparkles. Lives on the Robot and plays dirt and dust when the robot changes state;
    /// CollectibleVisual asks for the sparkles. All of them are small sprites in world space from one pool.
    /// </summary>
    [RequireComponent(typeof(RobotController))]
    public class RobotEffects : MonoBehaviour
    {
        public static RobotEffects Instance { get; private set; }

        [Header("Dirt (drilling starts, surfacing)")]
        [SerializeField] Sprite[] dirtSprites;
        [SerializeField] Vector2Int dirtCount = new Vector2Int(8, 11);
        [SerializeField] float dirtTime = 0.6f;
        [SerializeField] Vector2 dirtSpeed = new Vector2(4f, 8f);
        [Tooltip("Degrees to each side of straight up.")]
        [SerializeField] float dirtSpread = 40f;
        [SerializeField] float dirtGravity = 22f;

        [Header("Dust (landing, stumbling, surfacing)")]
        [SerializeField] Sprite dustSprite;
        [SerializeField] float dustTime = 0.35f;
        [Tooltip("Size at the start and at the end.")]
        [SerializeField] Vector2 dustScale = new Vector2(0.5f, 1.3f);
        [Tooltip("From the feet. Left = behind the robot, so the puff isn't hidden by it.")]
        [SerializeField] Vector2 dustOffset = new Vector2(-0.4f, 0.15f);

        [Header("Sparkles (fan or pickup collected)")]
        [SerializeField] Sprite[] sparkleSprites;
        [SerializeField] Vector2Int sparkleCount = new Vector2Int(3, 5);
        [SerializeField] float sparkleTime = 0.4f;
        [SerializeField] Vector2 sparkleSpeed = new Vector2(2f, 3.5f);
        [Tooltip("Degrees per second.")]
        [SerializeField] float sparkleSpin = 300f;

        [Header("General")]
        [Tooltip("How much dirt and dust move along with the ground (0 = not at all, 1 = stuck to it).")]
        [Range(0f, 1f)]
        [SerializeField] float groundDrag = 0.5f;
        [Tooltip("Above the robot (5).")]
        [SerializeField] int sortingOrder = 6;
        [Tooltip("Sprites made at the start. More are only added if these are all in use.")]
        [SerializeField] int poolSize = 24;

        class Particle
        {
            public SpriteRenderer renderer;
            public Vector2 velocity;
            public float gravity, spin, time, life, scaleFrom, scaleTo;
        }

        readonly List<Particle> active = new List<Particle>();
        readonly Stack<Particle> free = new Stack<Particle>();
        Transform poolRoot;   // not under the robot: particles stay behind, and RobotHealth must not flash them
        Material material;
        RobotController controller;

        void Awake()
        {
            Instance = this;
            controller = GetComponent<RobotController>();
            material = GetComponentInChildren<SpriteRenderer>().sharedMaterial;
            poolRoot = new GameObject("Effects pool").transform;
            for (int i = 0; i < poolSize; i++) free.Push(NewParticle());
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (poolRoot != null) Destroy(poolRoot.gameObject);
        }

        void OnEnable() => controller.OnStateChanged += HandleStateChanged;
        void OnDisable() => controller.OnStateChanged -= HandleStateChanged;

        void HandleStateChanged(JumpState from, JumpState to)
        {
            if (GameManager.Instance != null && !GameManager.Instance.IsPlaying) return;
            bool surfaced = from == JumpState.Surfacing && to == JumpState.Grounded;
            if (to == JumpState.Drilling || surfaced) PlayDirt(controller.SurfacePoint);
            if (to == JumpState.Stumbling || surfaced || RobotController.IsLanding(from, to)) PlayDust(controller.SurfacePoint);
        }

        public void PlayDirt(Vector2 position)
        {
            int count = Random.Range(dirtCount.x, dirtCount.y + 1);
            for (int i = 0; i < count; i++)
            {
                Vector2 direction = PlanetMesh.Polar(90f + Random.Range(-dirtSpread, dirtSpread), 1f);
                var p = Spawn(Pick(dirtSprites), position + Vector2.right * Random.Range(-0.3f, 0.3f), dirtTime);
                p.velocity = direction * Random.Range(dirtSpeed.x, dirtSpeed.y) + GroundVelocity;
                p.gravity = dirtGravity;
                p.spin = Random.Range(-360f, 360f);
            }
        }

        public void PlayDust(Vector2 position)
        {
            var p = Spawn(dustSprite, position + dustOffset, dustTime);
            p.velocity = GroundVelocity;
            p.scaleFrom = dustScale.x;
            p.scaleTo = dustScale.y;
        }

        public void PlaySparkles(Vector2 position)
        {
            int count = Random.Range(sparkleCount.x, sparkleCount.y + 1);
            float first = Random.Range(0f, 360f);
            for (int i = 0; i < count; i++)
            {
                Vector2 direction = PlanetMesh.Polar(first + i * 360f / count + Random.Range(-20f, 20f), 1f);
                var p = Spawn(Pick(sparkleSprites), position + direction * 0.2f, sparkleTime);
                p.velocity = direction * Random.Range(sparkleSpeed.x, sparkleSpeed.y);
                p.spin = Random.value < 0.5f ? sparkleSpin : -sparkleSpin;
            }
        }

        /// <summary>The ground under the robot runs to the left.</summary>
        Vector2 GroundVelocity => controller.Planet == null ? Vector2.zero
            : Vector2.left * (controller.Planet.CurrentSpeed * Mathf.Deg2Rad * controller.Planet.Radius * groundDrag);

        static Sprite Pick(Sprite[] sprites) => sprites.Length == 0 ? null : sprites[Random.Range(0, sprites.Length)];

        Particle NewParticle()
        {
            var r = new GameObject("Particle").AddComponent<SpriteRenderer>();
            r.transform.SetParent(poolRoot, false);
            r.sharedMaterial = material;
            r.sortingOrder = sortingOrder;
            r.enabled = false;
            return new Particle { renderer = r };
        }

        Particle Spawn(Sprite sprite, Vector2 position, float life)
        {
            var p = free.Count > 0 ? free.Pop() : NewParticle();
            p.velocity = Vector2.zero;
            p.gravity = p.spin = p.time = 0f;
            p.scaleFrom = p.scaleTo = 1f;
            p.life = life;
            p.renderer.sprite = sprite;
            p.renderer.transform.SetPositionAndRotation(position, Quaternion.identity);
            active.Add(p);
            return p;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            for (int i = active.Count - 1; i >= 0; i--)
            {
                var p = active[i];
                p.time += dt;
                if (p.time >= p.life)
                {
                    p.renderer.enabled = false;
                    active.RemoveAt(i);
                    free.Push(p);
                    continue;
                }

                float t = p.time / p.life;
                p.velocity += Vector2.down * (p.gravity * dt);
                var tr = p.renderer.transform;
                tr.position += (Vector3)(p.velocity * dt);
                tr.Rotate(0f, 0f, p.spin * dt);
                tr.localScale = Vector3.one * Mathf.Lerp(p.scaleFrom, p.scaleTo, t);
                p.renderer.color = new Color(1f, 1f, 1f, Mathf.Clamp01(2f * (1f - t)));   // fades over the second half
                p.renderer.enabled = true;
            }
        }
    }
}
