using UnityEngine;

namespace OpenEye
{
    /// <summary>
    /// Kinematic planet that spins counter-clockwise (positive speed), so obstacles travel right to left
    /// across the top. Only spins while the game is Playing (or always, if there is no GameManager).
    /// Keep this object's scale at 1 so children (obstacles) keep their real size.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(CircleCollider2D))]
    public class Planet : MonoBehaviour
    {
        [SerializeField] float degreesPerSecond = 50f;
        [Tooltip("The planet's visual. Empty = the child named 'Body'.")]
        [SerializeField] SpriteRenderer body;

        [Tooltip("Seconds a speed change takes, so the planet never jolts.")]
        [Min(0f)]
        [SerializeField] float speedEaseTime = 0.5f;

        /// <summary>Current speed. Setting it changes the speed instantly; use EaseToSpeed during play.</summary>
        public float DegreesPerSecond
        {
            get => degreesPerSecond;
            set { degreesPerSecond = value; easeTo = value; }
        }

        // Lazy so other scripts can use it in their Awake, before ours has run.
        public CircleCollider2D Collider => col != null ? col : (col = GetComponent<CircleCollider2D>());
        public float Radius => Collider.radius * Mathf.Max(transform.lossyScale.x, transform.lossyScale.y);

        Rigidbody2D rb;
        CircleCollider2D col;
        float easeFrom, easeTimer;
        float? easeTo;   // null = no speed was set from code, keep the Inspector value

        void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
        }

        /// <summary>Smoothly changes the speed over speedEaseTime.</summary>
        public void EaseToSpeed(float target)
        {
            if (easeTo == target) return;
            easeFrom = degreesPerSecond;
            easeTo = target;
            easeTimer = 0f;
        }

        public void SetColor(Color color)
        {
            if (body == null)
            {
                Transform t = transform.Find("Body");
                if (t != null) body = t.GetComponent<SpriteRenderer>();
            }
            if (body != null) body.color = color;
        }

        void FixedUpdate()
        {
            var gm = GameManager.Instance;
            if (gm != null && !gm.IsPlaying) return;
            if (easeTo.HasValue && degreesPerSecond != easeTo.Value)
            {
                easeTimer += Time.fixedDeltaTime;
                degreesPerSecond = easeTimer >= speedEaseTime
                    ? easeTo.Value
                    : Mathf.SmoothStep(easeFrom, easeTo.Value, easeTimer / speedEaseTime);
            }
            rb.MoveRotation(rb.rotation + degreesPerSecond * Time.fixedDeltaTime);
        }
    }
}
