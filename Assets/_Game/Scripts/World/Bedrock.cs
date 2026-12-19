using System.Collections.Generic;
using UnityEngine;

namespace OpenEye
{
    /// <summary>
    /// A stretch of rock the robot can't drill through (RobotController checks Covers). Place it with PlanetSnap
    /// at height 0, as a child of the layout. Draws a placeholder rocky band from the surface to below tunnel depth.
    /// The mesh is on a hidden child that is never saved, so the prefab and the layouts only store the settings.
    /// </summary>
    [ExecuteAlways]
    [SelectionBase]
    [RequireComponent(typeof(PlanetSnap))]
    public class Bedrock : MonoBehaviour
    {
        const string MeshChildName = "Bedrock mesh (generated)";
        const float SurfaceOverlap = 0.02f;
        const float CellSize = 0.65f;   // about the size of one rock, in units

        [Tooltip("Width along the surface, in degrees of the planet (10° = 3.3 units).")]
        [Range(2f, 180f)]
        [SerializeField] float arcDegrees = 20f;

        [Header("Look (placeholder)")]
        [Tooltip("How far down the rock is drawn. Keep it below the bottom of a tunnel (3.25). Only visual: no depth gets past it.")]
        [Min(0.5f)]
        [SerializeField] float depth = 4f;
        [SerializeField] Color color = new Color(0.27f, 0.26f, 0.29f);
        [Tooltip("How much lighter or darker single rocks are.")]
        [Range(0f, 0.5f)]
        [SerializeField] float colorVariation = 0.18f;
        [Tooltip("Above the planet (0), below the barrels (2).")]
        [SerializeField] int sortingOrder = 1;

        Mesh mesh;
        bool needsRebuild;

        /// <summary>
        /// True if this planet-local angle (see PlanetMesh) is over the rock, or within marginDeg of its edge.
        /// </summary>
        public bool Covers(Transform planet, float angleDeg, float marginDeg)
        {
            Vector2 local = planet.InverseTransformPoint(transform.position);
            float centre = Mathf.Atan2(local.y, local.x) * Mathf.Rad2Deg;
            return Mathf.Abs(Mathf.DeltaAngle(centre, angleDeg)) < arcDegrees * 0.5f + marginDeg;
        }

        float Radius
        {
            get
            {
                var layout = GetComponentInParent<LevelLayout>(true);
                return layout != null ? layout.PlanetRadius : 18.96f;
            }
        }

        void OnEnable() => Rebuild();
        void OnValidate() => needsRebuild = true;   // meshes can't be changed inside OnValidate

        void Update()
        {
            if (needsRebuild) Rebuild();
        }

        void Rebuild()
        {
            needsRebuild = false;

            Transform child = transform.Find(MeshChildName);   // also found on a copy made with Ctrl+D
            if (child == null)
            {
                child = new GameObject(MeshChildName, typeof(MeshFilter), typeof(MeshRenderer)).transform;
                child.SetParent(transform, false);
            }
            child.gameObject.hideFlags = Application.isPlaying ? HideFlags.None : HideFlags.HideAndDontSave;
            child.gameObject.layer = gameObject.layer;

            if (mesh == null) mesh = new Mesh { name = "Bedrock", hideFlags = HideFlags.HideAndDontSave };
            child.GetComponent<MeshFilter>().sharedMesh = mesh;
            var mr = child.GetComponent<MeshRenderer>();
            mr.sharedMaterial = PlanetMesh.Material;
            mr.sortingOrder = sortingOrder;

            FillMesh();
        }

        /// <summary>A grid of rocks with uneven corners, two shades per rock. The same settings always give the same rock.</summary>
        void FillMesh()
        {
            float radius = Radius;
            int columns = Mathf.Max(2, Mathf.RoundToInt(arcDegrees * Mathf.Deg2Rad * radius / CellSize));
            int rows = Mathf.Max(1, Mathf.RoundToInt(depth / CellSize));
            var random = new System.Random(columns * 31 + rows);
            float Jitter() => ((float)random.NextDouble() - 0.5f) * 0.6f;   // in cells

            var grid = new Vector3[columns + 1, rows + 1];
            for (int c = 0; c <= columns; c++)
                for (int r = 0; r <= rows; r++)
                {
                    float x = c, y = r;
                    if (c > 0 && c < columns) x += Jitter();   // straight sides and top: they are where the rule applies
                    if (r > 0) y += Jitter();
                    float angle = 90f + arcDegrees * (x / columns - 0.5f);
                    float top = r == 0 ? SurfaceOverlap : 0f;
                    grid[c, r] = PlanetMesh.Polar(angle, radius + top - y * depth / rows) + Vector2.down * radius;
                }

            var verts = new List<Vector3>();
            var colors = new List<Color>();
            var tris = new List<int>();
            void Triangle(Vector3 a, Vector3 b, Vector3 c)
            {
                float shade = 1f + ((float)random.NextDouble() * 2f - 1f) * colorVariation;
                var tint = PlanetMesh.VertexColor(new Color(color.r * shade, color.g * shade, color.b * shade, 1f));
                foreach (var v in new[] { a, b, c })
                {
                    tris.Add(verts.Count);
                    verts.Add(v);
                    colors.Add(tint);
                }
            }
            for (int c = 0; c < columns; c++)
                for (int r = 0; r < rows; r++)
                {
                    Triangle(grid[c, r], grid[c + 1, r], grid[c, r + 1]);
                    Triangle(grid[c + 1, r], grid[c + 1, r + 1], grid[c, r + 1]);
                }

            mesh.Clear();
            mesh.SetVertices(verts);
            mesh.SetColors(colors);
            mesh.SetTriangles(tris, 0);
        }

        void OnDestroy()
        {
            if (mesh == null) return;
            if (Application.isPlaying) Destroy(mesh);
            else DestroyImmediate(mesh);
        }

        void OnDrawGizmos()
        {
            float radius = Radius;
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.color = new Color(1f, 0.35f, 0.25f);
            Vector3 Point(float angle, float r) => PlanetMesh.Polar(90f + angle, r) + Vector2.down * radius;

            const int segments = 24;
            float half = arcDegrees * 0.5f;
            for (int i = 0; i < segments; i++)
            {
                float a = Mathf.Lerp(-half, half, (float)i / segments), b = Mathf.Lerp(-half, half, (i + 1f) / segments);
                Gizmos.DrawLine(Point(a, radius + 0.05f), Point(b, radius + 0.05f));
            }
            Gizmos.DrawLine(Point(-half, radius + 0.4f), Point(-half, radius - depth));
            Gizmos.DrawLine(Point(half, radius + 0.4f), Point(half, radius - depth));
        }
    }
}
