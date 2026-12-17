using System.Collections.Generic;
using UnityEngine;

namespace OpenEye
{
    /// <summary>
    /// An open gap dug by the robot's drill. Lives as a child of the planet so it spins with it.
    /// Visual: a generated mesh from the surface down to the recorded depth (reads as a gap, not a tunnel).
    /// Hazard: an EdgeCollider2D trigger along the surface arc, hits only a GROUNDED robot, and only
    /// after it is armed (digging finished AND the robot has left the trigger).
    /// All angles/depths are in planet-local space: angle in degrees, depth below the surface in units.
    /// </summary>
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer), typeof(EdgeCollider2D))]
    public class Trench : MonoBehaviour
    {
        const float MinSampleStepDeg = 1f;
        const float TriggerLift = 0.1f;        // edge sits this far above the surface...
        const float TriggerEdgeRadius = 0.05f; // ...and is this thick, so it stays fully above the surface line
        const float VisualOverlap = 0.02f;     // mesh pokes slightly above the surface to hide the planet's edge

        public bool IsDigging { get; private set; } = true;
        public bool IsArmed => hazard.Armed;

        float surfaceRadius;
        float halfWidthDeg;    // half the robot's width, as an angle at the surface
        Collider2D robotCollider;

        readonly List<Vector2> samples = new List<Vector2>();   // x = unwrapped angle (deg), y = depth
        Mesh mesh;
        EdgeCollider2D edge;
        Hazard hazard;
        int stepsSinceDug;
        Color color;

        public static Trench Create(Transform planet, float surfaceRadius, float robotWidth, Collider2D robotCollider,
                                    Material material, Color color, int sortingOrder)
        {
            var go = new GameObject("Trench");
            go.transform.SetParent(planet, false);   // identity local transform: mesh/collider points are planet-local
            go.layer = planet.gameObject.layer;

            var t = go.AddComponent<Trench>();
            t.surfaceRadius = surfaceRadius;
            t.halfWidthDeg = robotWidth * 0.5f / surfaceRadius * Mathf.Rad2Deg;
            t.robotCollider = robotCollider;
            t.color = color;

            t.mesh = new Mesh { name = "TrenchMesh" };
            t.mesh.MarkDynamic();
            go.GetComponent<MeshFilter>().sharedMesh = t.mesh;
            var mr = go.GetComponent<MeshRenderer>();
            mr.sharedMaterial = material;
            mr.sortingOrder = sortingOrder;

            t.edge = go.GetComponent<EdgeCollider2D>();
            t.edge.isTrigger = true;
            t.edge.edgeRadius = TriggerEdgeRadius;

            t.hazard = go.AddComponent<Hazard>();
            t.hazard.Init(HazardType.Trench, armed: false);
            return t;
        }

        /// <summary>Record the robot's position. Ignored if the angle moved less than ~1 degree, unless forced.</summary>
        public void AddSample(float angleDeg, float depth, bool force = false)
        {
            if (!IsDigging) return;
            depth = Mathf.Max(0f, depth);

            if (samples.Count > 0)
            {
                // Unwrap so the angle never jumps by 360 between samples.
                Vector2 last = samples[samples.Count - 1];
                angleDeg = last.x + Mathf.DeltaAngle(last.x, angleDeg);
                if (!force && Mathf.Abs(angleDeg - last.x) < MinSampleStepDeg) return;
            }

            samples.Add(new Vector2(angleDeg, depth));
            Rebuild();
        }

        public void FinishDigging()
        {
            IsDigging = false;
        }

        void FixedUpdate()
        {
            if (IsDigging || hazard.Armed) return;
            // The last sample rebuilt the edge, which drops its contacts until the next physics step: IsTouching
            // would wrongly say "left" with the robot still on it. Give physics a step before trusting it.
            if (++stepsSinceDug <= 2) return;
            // Arm only once the robot has fully left the trigger, so surfacing in your own trench is safe.
            if (robotCollider == null || !edge.IsTouching(robotCollider))
            {
                hazard.Armed = true;
                enabled = false;   // nothing left to do each step
            }
        }

        void Rebuild()
        {
            if (samples.Count == 0) return;

            // --- Trigger: surface arc from the first to the last sample (robot-centre path) ---
            var edgePoints = new List<Vector2>();
            if (samples.Count == 1)
            {
                // EdgeCollider2D needs 2 points; give it a tiny arc.
                edgePoints.Add(Polar(samples[0].x - 0.1f, surfaceRadius + TriggerLift));
                edgePoints.Add(Polar(samples[0].x + 0.1f, surfaceRadius + TriggerLift));
            }
            else
            {
                foreach (var s in samples) edgePoints.Add(Polar(s.x, surfaceRadius + TriggerLift));
            }
            edge.SetPoints(edgePoints);

            // --- Visual: union of robot-width boxes, as a depth profile along the arc ---
            var profileAngles = new List<float>();
            float min = float.MaxValue, max = float.MinValue;
            foreach (var s in samples) { min = Mathf.Min(min, s.x); max = Mathf.Max(max, s.x); }
            profileAngles.Add(min - halfWidthDeg);
            foreach (var s in samples) profileAngles.Add(s.x);
            profileAngles.Add(max + halfWidthDeg);
            profileAngles.Sort();

            int n = profileAngles.Count;
            var verts = new Vector3[n * 2];
            var colors = new Color[n * 2];
            var tris = new int[(n - 1) * 6];

            for (int i = 0; i < n; i++)
            {
                float a = profileAngles[i];
                float depth = 0f;
                foreach (var s in samples)
                    if (Mathf.Abs(s.x - a) <= halfWidthDeg + 0.001f) depth = Mathf.Max(depth, s.y);

                verts[i * 2] = Polar(a, surfaceRadius + VisualOverlap);
                verts[i * 2 + 1] = Polar(a, surfaceRadius - depth);
                colors[i * 2] = colors[i * 2 + 1] = color;
            }
            for (int i = 0; i < n - 1; i++)
            {
                int o = i * 2, t = i * 6;
                // Both windings would be fine in 2D (sprite shaders don't cull), but keep them consistent.
                tris[t] = o; tris[t + 1] = o + 2; tris[t + 2] = o + 1;
                tris[t + 3] = o + 1; tris[t + 4] = o + 2; tris[t + 5] = o + 3;
            }

            mesh.Clear();
            mesh.vertices = verts;
            mesh.colors = colors;
            mesh.triangles = tris;
            mesh.RecalculateBounds();
        }

        static Vector2 Polar(float angleDeg, float radius)
        {
            float r = angleDeg * Mathf.Deg2Rad;
            return new Vector2(Mathf.Cos(r), Mathf.Sin(r)) * radius;
        }

        void OnDestroy()
        {
            if (mesh != null) Destroy(mesh);
        }
    }
}
