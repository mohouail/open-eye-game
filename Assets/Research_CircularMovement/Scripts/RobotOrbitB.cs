using UnityEngine;
using UnityEngine.InputSystem;

public class RobotOrbitB : MonoBehaviour
{
    [SerializeField] Transform planet;
    [SerializeField] Collider2D planetCollider;

    [Header("Running")]
    [SerializeField] float runSpeed = 3f;

    [Header("Jumping")]
    [SerializeField] float baseGravity = 30f;
    [SerializeField] float jumpSpeed = 12f;
    [SerializeField] float fallMultiplier = 2f;
    [SerializeField] float lowJumpMultiplier = 3f;
    [SerializeField] float slamSpeed = 25f;

    Rigidbody2D rb;
    SpriteRenderer sr;

    bool jumpRequested;
    bool slamRequested;
    bool jumpHeld;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        sr = GetComponent<SpriteRenderer>();
    }

    void Update()
    {
        bool grounded = rb.IsTouching(planetCollider);

        if (grounded && Keyboard.current.wKey.wasPressedThisFrame)
            jumpRequested = true;

        if (!grounded && Keyboard.current.sKey.wasPressedThisFrame)
            slamRequested = true;

        jumpHeld = Keyboard.current.wKey.isPressed;
    }

    void FixedUpdate()
    {
        Vector2 up = (rb.position - (Vector2)planet.position).normalized;
        Vector2 tangent = new Vector2(-up.y, up.x);

        // + = moving away from the center, - = falling toward it
        float radialSpeed = Vector2.Dot(rb.linearVelocity, up);

        if (jumpRequested)
        {
            radialSpeed = jumpSpeed;
            jumpRequested = false;
        }
        if (slamRequested)
        {
            radialSpeed = -slamSpeed;
            slamRequested = false;
        }

        float gravity = baseGravity;
        if (radialSpeed < 0f) //falling
            gravity *= fallMultiplier;
        else if (radialSpeed > 0f && !jumpHeld) //going up but jump button released
            gravity *= lowJumpMultiplier;

        radialSpeed -= gravity * Time.fixedDeltaTime;

        rb.linearVelocity = tangent * runSpeed + up * radialSpeed;

        float angle = Mathf.Atan2(up.y, up.x) * Mathf.Rad2Deg - 90f;
        rb.MoveRotation(angle);
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Obstacle"))
        {
            sr.color = Color.red;
            Invoke(nameof(ResetColor), 0.3f);
        }
    }

    void ResetColor()
    {
        sr.color = Color.white;
    }
}