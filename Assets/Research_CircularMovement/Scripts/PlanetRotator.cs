using UnityEngine;

public class PlanetRotator : MonoBehaviour
{
    [SerializeField] float degreesPerSecond = 30f;  // positive = counter-clockwise
    Rigidbody2D rb;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
    }

    void FixedUpdate()
    {
        
        rb.MoveRotation(rb.rotation + degreesPerSecond * Time.fixedDeltaTime);
    }
}
