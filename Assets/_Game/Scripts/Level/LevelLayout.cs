using UnityEngine;

namespace OpenEye
{
    /// <summary>
    /// Root of a level layout prefab. Its origin is the planet's centre. Children (obstacles, collectible
    /// waves) are placed with PlanetSnap. The gizmos let you edit the layout by eye in prefab mode.
    /// </summary>
    public class LevelLayout : MonoBehaviour
    {
        [Tooltip("Must match the Planet's radius in the game scene (18.96 = 1896 px in the design doc).")]
        [SerializeField] float planetRadius = 18.96f;
        [Tooltip("Preview only: how deep the robot's trench goes (2 x robot collider height).")]
        [SerializeField] float trenchDepthPreview = 3.1f;

        public float PlanetRadius => planetRadius;

        void OnDrawGizmos()
        {
            Gizmos.matrix = transform.localToWorldMatrix;

            // Planet outline
            Gizmos.color = new Color(0.4f, 1f, 0.6f, 0.9f);
            DrawCircle(planetRadius);

            // Trench depth: anything fully below this line is never reached by the robot
            Gizmos.color = new Color(0.8f, 0.5f, 0.2f, 0.6f);
            DrawCircle(planetRadius - trenchDepthPreview);

            // Angle ticks, clockwise from the top (same convention as PlanetSnap)
            for (int a = 0; a < 360; a += 10)
            {
                bool major = a % 90 == 0;
                float len = major ? 1.2f : (a % 30 == 0 ? 0.7f : 0.35f);
                Vector3 dir = Dir(a);
                Gizmos.color = major ? Color.white : new Color(1f, 1f, 1f, 0.5f);
                Gizmos.DrawLine(dir * planetRadius, dir * (planetRadius + len));
#if UNITY_EDITOR
                if (a % 30 == 0)
                    UnityEditor.Handles.Label(transform.TransformPoint(dir * (planetRadius + len + 0.4f)), a + "°");
#endif
            }

            // Where the robot stands when the level starts (its collider: 0.7 x 1.55, feet on the surface)
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireCube(new Vector3(0f, planetRadius + 0.775f, 0f), new Vector3(0.7f, 1.55f, 0f));
        }

        static Vector3 Dir(float angleDeg)
        {
            float r = angleDeg * Mathf.Deg2Rad;
            return new Vector3(Mathf.Sin(r), Mathf.Cos(r), 0f);
        }

        static void DrawCircle(float radius)
        {
            const int segments = 120;
            Vector3 prev = Dir(0) * radius;
            for (int i = 1; i <= segments; i++)
            {
                Vector3 next = Dir(i * 360f / segments) * radius;
                Gizmos.DrawLine(prev, next);
                prev = next;
            }
        }
    }
}
