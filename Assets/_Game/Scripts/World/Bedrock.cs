using System.Collections.Generic;
using UnityEngine;

namespace OpenEye
{
    /// <summary>
    /// A stretch of rock the robot can't drill through (RobotController checks Covers). Place it with PlanetSnap
    /// at height 0, as a child of the layout. Draws a textured band from the surface to below tunnel depth.
    /// The mesh is on a hidden child that is never saved, so the prefab and the layouts only store the settings.
    /// </summary>
    [ExecuteAlways]
    [SelectionBase]
    [RequireComponent(typeof(PlanetSnap))]
    public class Bedrock : MonoBehaviour
    {
        const string MeshChildName = "Bedrock mesh (generated)";
        const float SurfaceOverlap = 0.02f;

        [Tooltip("Width along the surface, in degrees of the planet (10° = 3.3 units).")]
        [Range(2f, 180f)]
        [SerializeField] float arcDegrees = 20f;

        [Header("Look")]
        [Tooltip("How far down the rock is drawn. Keep it below the bottom of a tunnel (3.25). Only visual: no depth gets past it.")]
        [Min(0.5f)]
        [SerializeField] float depth = 4f;
        [Tooltip("Repeats every 2.56 units.")]
        [SerializeField] Texture2D texture;
        [Tooltip("Multiplied with the texture. White = the texture as it is.")]
        [SerializeField] Color color = Color.white;
        [Tooltip("Also multiplied with the texture.")]
        [SerializeField] Color outlineColor = new Color(0.2f, 0.2f, 0.2f);
        [Min(0f)]
        [SerializeField] float outlineWidth = 0.05f;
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
            mr.sharedMaterial = PlanetMesh.MaterialFor(texture);
            mr.sortingOrder = sortingOrder;

            FillMesh();
        }

        /// <summary>The outline first, then the textured rock, a little smaller, on top of it.</summary>
        void FillMesh()
        {
            float radius = Radius;
            float half = arcDegrees * 0.5f;
            float outlineDeg = outlineWidth / radius * Mathf.Rad2Deg;
            float top = radius + SurfaceOverlap, bottom = radius - depth;

            var verts = new List<Vector3>();
            var tris = new List<int>();
            PlanetMesh.AddArc(verts, tris, 90f - half, 90f + half, bottom, top);
            int outlineVerts = verts.Count;
            PlanetMesh.AddArc(verts, tris, 90f - half + outlineDeg, 90f + half - outlineDeg, bottom + outlineWidth, top - outlineWidth);

            Color outlineTint = PlanetMesh.VertexColor(outlineColor), tint = PlanetMesh.VertexColor(color);
            var colors = new List<Color>();
            for (int i = 0; i < verts.Count; i++)
            {
                colors.Add(i < outlineVerts ? outlineTint : tint);
                verts[i] += Vector3.down * radius;   // this object is on the surface, not at the planet's centre
            }

            mesh.Clear();
            mesh.SetVertices(verts);
            mesh.SetColors(colors);
            PlanetMesh.SetTileUVs(mesh, verts);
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
