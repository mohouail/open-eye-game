using System.Collections.Generic;
using UnityEngine;

namespace OpenEye
{
    /// <summary>
    /// A tunnel dug by the robot's drill. Lives as a child of the planet so it spins with it.
    /// Visual: a band at tunnel depth along the angles the robot travelled underground, plus a vertical shaft
    /// at the entry and at the exit. The surface in between stays intact, and the band stays visible forever.
    /// The entry and exit openings are separate hazards (TunnelOpening); when one fills in, its shaft closes.
    /// Angles are planet-local degrees (see PlanetMesh), depths are units below the surface.
    /// </summary>
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public class Tunnel : MonoBehaviour
    {
        const float SurfaceOverlap = 0.02f;   // a shaft pokes slightly above the surface to hide the planet's edge

        /// <summary>Size and look of a tunnel, set by the robot that digs it.</summary>
        public struct Settings
        {
            public float depth;          // of the robot's feet
            public float robotHeight;
            public float robotWidth;
            public float margin;         // space around the robot's collider
            public float outlineWidth;
            public Texture2D texture;    // of the fill, tiled in planet space
            public Color fill;           // multiplied with the texture
            public Color outline;
            public int sortingOrder;     // the outline is drawn one below, so crossing tunnels merge

            // Openings:
            public Sprite moundLeft, moundRight, filledPatch;
            public Material spriteMaterial;
        }

        Settings settings;
        Planet planet;
        Collider2D robotCollider;

        Mesh fillMesh, outlineMesh;
        float entryAngle, currentAngle;   // unwrapped, so they never jump by 360
        float revealed;                   // how deep the dig has got so far
        float exitTop;                    // depth of the top of the exit shaft (0 = open to the surface)
        bool surfacing;
        TunnelOpening entry, exit;

        readonly List<Vector3> verts = new List<Vector3>();
        readonly List<int> tris = new List<int>();
        readonly List<Color> colors = new List<Color>();

        float BandTop => settings.depth - settings.robotHeight - settings.margin;
        float BandBottom => settings.depth + settings.margin;
        float HalfWidthDeg => (settings.robotWidth * 0.5f + settings.margin) / planet.Radius * Mathf.Rad2Deg;

        public static Tunnel Create(Planet planet, Collider2D robotCollider, float entryAngle, Settings settings)
        {
            var go = new GameObject("Tunnel");
            go.transform.SetParent(planet.transform, false);   // identity local transform: mesh points are planet-local
            go.layer = planet.gameObject.layer;

            var t = go.AddComponent<Tunnel>();
            t.planet = planet;
            t.robotCollider = robotCollider;
            t.settings = settings;
            t.entryAngle = t.currentAngle = entryAngle;

            var outline = new GameObject("Outline", typeof(MeshFilter), typeof(MeshRenderer));
            outline.transform.SetParent(go.transform, false);
            outline.layer = go.layer;
            t.fillMesh = SetUpMesh(go, settings.texture, settings.sortingOrder);
            t.outlineMesh = SetUpMesh(outline, null, settings.sortingOrder - 1);

            t.entry = t.CreateOpening("Entry", entryAngle);
            return t;
        }

        static Mesh SetUpMesh(GameObject go, Texture2D texture, int sortingOrder)
        {
            var mesh = new Mesh { name = go.name };
            mesh.MarkDynamic();
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.GetComponent<MeshRenderer>();
            mr.sharedMaterial = PlanetMesh.MaterialFor(texture);
            mr.sortingOrder = sortingOrder;
            return mesh;
        }

        TunnelOpening CreateOpening(string openingName, float angle) =>
            TunnelOpening.Create(openingName, this, planet, angle, settings, robotCollider);

        /// <summary>The robot moved underground. feetDepth is how far its feet are below the surface.</summary>
        public void Dig(float angle, float feetDepth, bool isSurfacing)
        {
            currentAngle += Mathf.DeltaAngle(currentAngle, angle);
            surfacing = isSurfacing;
            if (surfacing)
            {
                revealed = BandBottom;
                exitTop = Mathf.Clamp(feetDepth - settings.robotHeight, 0f, BandTop);
            }
            else revealed = Mathf.Clamp(feetDepth + settings.margin, revealed, BandBottom);
            Rebuild();
        }

        /// <summary>The robot is back at the surface: this is where the exit opening is. Both openings can arm now.</summary>
        public void Finish(float angle)
        {
            Dig(angle, 0f, true);
            exit = CreateOpening("Exit", currentAngle);
            entry.AllowArming();
            exit.AllowArming();
        }

        /// <summary>Called by an opening while it fills in.</summary>
        public void Rebuild()
        {
            Draw(outlineMesh, settings.outline, settings.outlineWidth);
            Draw(fillMesh, settings.fill, 0f);
        }

        /// <summary>The same shape for both meshes; the outline is grown a little, so only its edge shows.</summary>
        void Draw(Mesh mesh, Color color, float grow)
        {
            verts.Clear();
            tris.Clear();
            colors.Clear();

            float radius = planet.Radius;
            float growDeg = grow / radius * Mathf.Rad2Deg;
            float half = HalfWidthDeg + growDeg;
            float bottom = radius - revealed - grow;

            if (revealed > BandTop)
                PlanetMesh.AddArc(verts, tris, Mathf.Min(entryAngle, currentAngle) - half,
                    Mathf.Max(entryAngle, currentAngle) + half, bottom, radius - BandTop + grow);

            // Shafts are open at the surface: the outline stops there instead of crossing the mouth.
            float mouth = grow > 0f ? radius : radius + SurfaceOverlap;
            float shaftBottom = Mathf.Max(bottom, radius - BandTop - settings.margin);
            AddShaft(entryAngle, entry != null ? entry.OpenAmount : 1f, growDeg, shaftBottom, mouth);
            if (surfacing)
                AddShaft(currentAngle, exit != null ? exit.OpenAmount : 1f, growDeg, shaftBottom,
                    exitTop > 0f ? radius - exitTop + grow : mouth);

            Color stored = PlanetMesh.VertexColor(color);
            for (int i = 0; i < verts.Count; i++) colors.Add(stored);
            mesh.Clear();
            mesh.SetVertices(verts);
            mesh.SetColors(colors);
            PlanetMesh.SetTileUVs(mesh, verts);
            mesh.SetTriangles(tris, 0);
        }

        void AddShaft(float angle, float open, float growDeg, float bottom, float top)
        {
            if (open <= 0f) return;
            float half = HalfWidthDeg * open + growDeg;
            PlanetMesh.AddArc(verts, tris, angle - half, angle + half, bottom, top);
        }

        void OnDestroy()
        {
            Destroy(fillMesh);
            Destroy(outlineMesh);
        }
    }
}
