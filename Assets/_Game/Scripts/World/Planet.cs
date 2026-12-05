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

        public float DegreesPerSecond { get => degreesPerSecond; set => degreesPerSecond = value; }
        public CircleCollider2D Collider { get; private set; }
        public float Radius => Collider.radius * Mathf.Max(transform.lossyScale.x, transform.lossyScale.y);

        Rigidbody2D rb;

        void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
            Collider = GetComponent<CircleCollider2D>();
        }

        void FixedUpdate()
        {
            var gm = GameManager.Instance;
            if (gm != null && !gm.IsPlaying) return;
            rb.MoveRotation(rb.rotation + degreesPerSecond * Time.fixedDeltaTime);
        }
    }
}
