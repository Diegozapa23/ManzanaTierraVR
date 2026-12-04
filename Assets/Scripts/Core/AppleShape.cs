using System.Collections.Generic;
using UnityEngine;

namespace ManzanaTierra
{
    /// <summary>Perfil y mallas estilizadas de la manzana (low-poly, generadas por código).</summary>
    public static class AppleShape
    {
        // Puntos de control del perfil (radio, altura), de abajo hacia arriba.
        private static readonly Vector2[] Control =
        {
            new Vector2(0.002f, -0.075f),
            new Vector2(0.030f, -0.070f),
            new Vector2(0.060f, -0.052f),
            new Vector2(0.078f, -0.025f),
            new Vector2(0.084f,  0.000f),
            new Vector2(0.080f,  0.028f),
            new Vector2(0.062f,  0.050f),
            new Vector2(0.038f,  0.062f),
            new Vector2(0.018f,  0.064f),
            new Vector2(0.006f,  0.056f)
        };

        public static Mesh CreateBody(int rings = 40, int segments = 48)
        {
            var profile = new List<Vector2>(rings);
            for (int i = 0; i < rings; i++)
            {
                float t = (float)i / (rings - 1);
                profile.Add(SampleProfile(t));
            }
            var mesh = MeshUtil.CreateLathe(profile, segments, true, true);
            mesh.name = "AppleBody";
            return mesh;
        }

        /// <summary>Punto del perfil de la manzana (radio, altura) para t 0..1.</summary>
        public static Vector2 SampleProfile(float t)
        {
            t = Mathf.Clamp01(t);
            float f = t * (Control.Length - 1);
            int i = Mathf.Clamp(Mathf.FloorToInt(f), 0, Control.Length - 2);
            float local = f - i;

            Vector2 p0 = Control[Mathf.Max(i - 1, 0)];
            Vector2 p1 = Control[i];
            Vector2 p2 = Control[i + 1];
            Vector2 p3 = Control[Mathf.Min(i + 2, Control.Length - 1)];
            return MeshUtil.CatmullRom(p0, p1, p2, p3, local);
        }

        /// <summary>Radio de la manzana a una altura normalizada t (0 abajo, 1 arriba).</summary>
        public static float RadiusAt(float t) => SampleProfile(t).x;

        public static Mesh CreateStem()
        {
            var pts = new[]
            {
                new Vector3(0.000f, 0.055f, 0.000f),
                new Vector3(0.004f, 0.078f, 0.004f),
                new Vector3(0.011f, 0.100f, 0.002f),
                new Vector3(0.020f, 0.118f, -0.004f)
            };
            var mesh = MeshUtil.CreateTube(pts, 0.0035f, 8, true);
            mesh.name = "AppleStem";
            return mesh;
        }

        public static Mesh CreateLeaf()
        {
            var mesh = MeshUtil.CreateDoubleSidedLeaf(0.10f, 0.032f, 12);
            mesh.name = "AppleLeaf";
            return mesh;
        }
    }
}
