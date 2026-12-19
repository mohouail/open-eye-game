using System.Collections.Generic;
using UnityEngine;

namespace OpenEye
{
    /// <summary>
    /// Helpers for meshes generated on the planet (Tunnel, Bedrock). Points are in planet-local space:
    /// angle in degrees (counter-clockwise from the right, like Mathf.Atan2), radius from the planet's centre.
    /// </summary>
    public static class PlanetMesh
    {
        const float MaxStepDeg = 1f;
        /// <summary>Units covered by one repeat of a ground texture (512 px at 200 px per unit).</summary>
        const float TileSize = 2.56f;

        static readonly Dictionary<Texture2D, Material> materials = new Dictionary<Texture2D, Material>();
        static Material plainMaterial;

        /// <summary>
        /// Shared material for this texture, or for plain vertex colours if it's null. The texture needs Wrap Mode Repeat.
        /// Not a sprite material: those flicker on meshes (see TrenchUnlit.shader).
        /// </summary>
        public static Material MaterialFor(Texture2D texture)
        {
            Material material = plainMaterial;
            if (texture != null) materials.TryGetValue(texture, out material);
            if (material != null) return material;

            var shader = Resources.Load<Shader>("Shaders/TrenchUnlit");
            if (shader == null)
            {
                Debug.LogError("Missing Resources/Shaders/TrenchUnlit.shader; tunnels and bedrock will be invisible.");
                return null;
            }
            material = new Material(shader) { name = "Planet mesh (runtime)", hideFlags = HideFlags.HideAndDontSave };
            if (texture == null) return plainMaterial = material;
            material.mainTexture = texture;
            return materials[texture] = material;
        }

        /// <summary>
        /// Texture coordinates taken straight from the position, so the pattern runs on without a seam through everything
        /// drawn in the same space: every tunnel, and where tunnels cross.
        /// </summary>
        public static void SetTileUVs(Mesh mesh, List<Vector3> verts)
        {
            var uvs = new List<Vector2>(verts.Count);
            foreach (var v in verts) uvs.Add(v / TileSize);
            mesh.SetUVs(0, uvs);
        }

        public static Vector2 Polar(float angleDeg, float radius)
        {
            float r = angleDeg * Mathf.Deg2Rad;
            return new Vector2(Mathf.Cos(r), Mathf.Sin(r)) * radius;
        }

        /// <summary>The value to store in a mesh so it shows as this colour. Unity does this for sprites, but not for mesh colours.</summary>
        public static Color VertexColor(Color color) =>
            QualitySettings.activeColorSpace == ColorSpace.Linear ? color.linear : color;

        /// <summary>Adds the area between two angles and two radii.</summary>
        public static void AddArc(List<Vector3> verts, List<int> tris, float fromDeg, float toDeg, float inner, float outer)
        {
            if (toDeg <= fromDeg || outer <= inner) return;
            int steps = Mathf.CeilToInt((toDeg - fromDeg) / MaxStepDeg);
            int start = verts.Count;
            for (int i = 0; i <= steps; i++)
            {
                float a = Mathf.Lerp(fromDeg, toDeg, (float)i / steps);
                verts.Add(Polar(a, outer));
                verts.Add(Polar(a, inner));
            }
            for (int i = 0; i < steps; i++)
            {
                int o = start + i * 2;
                tris.Add(o); tris.Add(o + 2); tris.Add(o + 1);
                tris.Add(o + 1); tris.Add(o + 2); tris.Add(o + 3);
            }
        }
    }
}
