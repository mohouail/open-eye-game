using System.Collections;
using UnityEngine;

namespace OpenEye
{
    /// <summary>
    /// Flies in a straight line in world space (not a child of the planet). The Hazard on this object does
    /// the damage through RobotHealth. Pops when it hits the robot or the planet; removed once off-screen.
    /// The root is the centre of the rock; the art (with its flame tail) is on the Visual child.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(CircleCollider2D), typeof(Hazard))]
    public class Meteor : MonoBehaviour
    {
        [SerializeField] Transform visual;
        [Tooltip("The rock pops when this far from the surface (about its radius), so it doesn't sink in. 0 = pop when its centre touches.")]
        [Min(0f)]
        [SerializeField] float surfaceContactRadius = 0.3f;
        [SerializeField] float popTime = 0.12f;

        Rigidbody2D rb;
        Planet planet;
        Vector2 velocity;
        Rect bounds;      // outside this (left or below) the meteor is gone for good
        bool popping;

        void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            GetComponent<Hazard>().OnHitRobot += Pop;
        }

        public void Launch(Vector2 launchVelocity, Planet targetPlanet, Rect flightBounds)
        {
            velocity = launchVelocity;
            planet = targetPlanet;
            bounds = flightBounds;
            rb.linearVelocity = velocity;
        }

        void FixedUpdate()
        {
            if (popping) return;

            // Freeze with the rest of the game on GameOver / LayerComplete.
            var gm = GameManager.Instance;
            rb.linearVelocity = gm == null || gm.IsPlaying ? velocity : Vector2.zero;

            if (planet != null &&
                Vector2.Distance(rb.position, planet.transform.position) <= planet.Radius + surfaceContactRadius)
                Pop();
            else if (rb.position.x < bounds.xMin || rb.position.y < bounds.yMin)
                Destroy(gameObject);
        }

        void Pop()
        {
            if (popping) return;
            popping = true;
            rb.linearVelocity = Vector2.zero;
            GetComponent<Collider2D>().enabled = false;
            StartCoroutine(PopRoutine());
        }

        IEnumerator PopRoutine()
        {
            Vector3 offset = visual.localPosition;
            for (float time = 0f; time < popTime; time += Time.deltaTime)
            {
                float scale = 1f - time / popTime;
                visual.localScale = Vector3.one * scale;
                visual.localPosition = offset * scale;   // shrink toward the rock, not the sprite's centre
                yield return null;
            }
            Destroy(gameObject);
        }
    }
}
