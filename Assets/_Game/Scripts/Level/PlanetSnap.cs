using UnityEngine;

namespace OpenEye
{
    /// <summary>
    /// Keeps an object on the planet surface of its parent LevelLayout, facing outward. Editor only:
    /// - drag it in the Scene view and it snaps to the nearest angle (height is kept);
    /// - type an angle/height in the Inspector and it moves there.
    /// Does nothing at runtime: the planet's rotation moves everything.
    /// </summary>
    [ExecuteAlways]
    [DisallowMultipleComponent]
    public class PlanetSnap : MonoBehaviour
    {
        [Tooltip("Degrees clockwise from the top of the planet. 90 = right edge.")]
        [SerializeField] float angle;
        [Tooltip("Distance of this object's pivot above the surface. 0 = on the ground, negative = buried (reachable only by drilling).")]
        [SerializeField] float heightAboveSurface;

        public float Angle => angle;
        public float HeightAboveSurface => heightAboveSurface;

        /// <summary>Set both values and move there (for editor tools).</summary>
        public void Set(float angleDeg, float height)
        {
            angle = Mathf.Repeat(angleDeg, 360f);
            heightAboveSurface = height;
            Snap();
        }

        /// <summary>Moves the object to its angle/height. Safe to call from editor tools.</summary>
        public void Snap()
        {
            var layout = GetComponentInParent<LevelLayout>(true);
            if (layout != null) Place(layout);
        }

#if UNITY_EDITOR
        bool fieldsEdited;

        void Reset()
        {
            // Just added: adopt the current position instead of jumping to angle 0.
            var layout = GetComponentInParent<LevelLayout>(true);
            if (layout == null) return;
            Vector3 local = layout.transform.InverseTransformPoint(transform.position);
            angle = Mathf.Repeat(Mathf.Atan2(local.x, local.y) * Mathf.Rad2Deg, 360f);
            heightAboveSurface = local.magnitude - layout.PlanetRadius;   // negative = buried
        }

        void OnValidate()
        {
            angle = Mathf.Repeat(angle, 360f);
            fieldsEdited = true;   // applied in Update: moving transforms inside OnValidate isn't allowed
        }

        void Update()
        {
            if (Application.isPlaying) return;
            var layout = GetComponentInParent<LevelLayout>(true);
            if (layout == null) return;

            if (fieldsEdited)
            {
                // Inspector -> position. Fields win this frame, so the two never fight.
                fieldsEdited = false;
                Place(layout);
            }
            else if (transform.hasChanged)
            {
                // Position -> angle (dragged in the Scene view, or undo of a drag).
                Vector3 local = layout.transform.InverseTransformPoint(transform.position);
                float newAngle = Mathf.Repeat(Mathf.Atan2(local.x, local.y) * Mathf.Rad2Deg, 360f);
                angle = newAngle;
                Place(layout);
                MarkDirty(this);
            }
        }

        static void MarkDirty(Object o)
        {
            UnityEditor.EditorUtility.SetDirty(o);
            if (UnityEditor.PrefabUtility.IsPartOfPrefabInstance(o))
                UnityEditor.PrefabUtility.RecordPrefabInstancePropertyModifications(o);
        }
#endif

        void Place(LevelLayout layout)
        {
            float r = angle * Mathf.Deg2Rad;
            Vector3 local = new Vector3(Mathf.Sin(r), Mathf.Cos(r), 0f) * (layout.PlanetRadius + heightAboveSurface);
            Vector3 pos = layout.transform.TransformPoint(local);
            Quaternion rot = layout.transform.rotation * Quaternion.Euler(0f, 0f, -angle);

            if ((transform.position - pos).sqrMagnitude > 1e-8f || Quaternion.Angle(transform.rotation, rot) > 0.001f)
            {
                transform.SetPositionAndRotation(pos, rot);
#if UNITY_EDITOR
                MarkDirty(transform);
#endif
            }
            transform.hasChanged = false;   // our own move must not be read back as a drag
        }
    }
}
