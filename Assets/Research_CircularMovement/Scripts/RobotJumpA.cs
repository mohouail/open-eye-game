using UnityEngine;
using UnityEngine.InputSystem;

public class RobotJumpA : MonoBehaviour
{
    [SerializeField] float jumpSpeed = 7f;
    [SerializeField] Collider2D planetCollider;   // drag the Planet here

    Rigidbody2D rb;
    SpriteRenderer sr;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        sr = GetComponent<SpriteRenderer>();
    }

    void Update()
    {
        // Only jump while standing on the planet
        bool grounded = rb.IsTouching(planetCollider);

        if (grounded && Keyboard.current.wKey.wasPressedThisFrame)
        {
            // Normal Unity gravity already points down toward the planet
            rb.linearVelocity = new Vector2(0f, jumpSpeed);
        }
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Obstacle"))
        {
            Debug.Log("Hit obstacle!");
            sr.color = Color.red;              // visible feedback for the demo
            Invoke(nameof(ResetColor), 0.3f);
        }
    }

    void ResetColor()
    {
        sr.color = Color.white;
    }
}