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

        public float DegreesPerSecond { get => degreesPerSecond; set => degreesPerSecond = value; }
        // Lazy so other scripts can use it in their Awake, before ours has run.
        public CircleCollider2D Collider => col != null ? col : (col = GetComponent<CircleCollider2D>());
        public float Radius => Collider.radius * Mathf.Max(transform.lossyScale.x, transform.lossyScale.y);

        Rigidbody2D rb;
        CircleCollider2D col;

        void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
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
            rb.MoveRotation(rb.rotation + degreesPerSecond * Time.fixedDeltaTime);
        }
    }
}
