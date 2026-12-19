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

        static Material material;

        /// <summary>Shared vertex-colour material. Not a sprite material: those flicker on meshes (see TrenchUnlit.shader).</summary>
        public static Material Material
        {
            get
            {
                if (material != null) return material;
                var shader = Resources.Load<Shader>("Shaders/TrenchUnlit");
                if (shader == null)
                {
                    Debug.LogError("Missing Resources/Shaders/TrenchUnlit.shader; tunnels and bedrock will be invisible.");
                    return null;
                }
                material = new Material(shader) { name = "Planet mesh (runtime)", hideFlags = HideFlags.HideAndDontSave };
                return material;
            }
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
