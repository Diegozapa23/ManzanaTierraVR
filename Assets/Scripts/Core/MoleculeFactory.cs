using System.Collections.Generic;
using UnityEngine;

namespace ManzanaTierra
{
    /// <summary>
    /// Construye moleculas y atomos como UNA sola malla con color por vertice.
    /// Cada prop cuesta 1 draw call y se puede agarrar.
    /// </summary>
    public static class MoleculeFactory
    {
        public static readonly Color Carbon = new Color(0.18f, 0.18f, 0.21f);
        public static readonly Color Hydrogen = new Color(0.95f, 0.95f, 0.98f);
        public static readonly Color Oxygen = new Color(0.86f, 0.17f, 0.11f);

        public static GameObject CreateWater(Material material)
        {
            var b = new Builder();
            Vector3 o = Vector3.zero;
            float a = 104.5f * Mathf.Deg2Rad;
            Vector3 h1 = new Vector3(Mathf.Sin(a) * 0.030f, Mathf.Cos(a) * 0.030f, 0f);
            Vector3 h2 = new Vector3(-Mathf.Sin(a) * 0.030f, Mathf.Cos(a) * 0.030f, 0f);
            b.Sphere(o, 0.019f, Oxygen);
            b.Sphere(h1, 0.011f, Hydrogen);
            b.Sphere(h2, 0.011f, Hydrogen);
            b.Bond(o, h1, 0.0045f, Oxygen);
            b.Bond(o, h2, 0.0045f, Oxygen);
            return Build("Agua", b, material);
        }

        public static GameObject CreateFructose(Material material)
        {
            var b = new Builder();
            const int n = 6;
            const float ring = 0.032f;
            var pts = new Vector3[n];
            for (int i = 0; i < n; i++)
            {
                float ang = Mathf.PI * 2f * i / n;
                pts[i] = new Vector3(Mathf.Cos(ang) * ring, Mathf.Sin(ang) * ring, 0f);
            }
            for (int i = 0; i < n; i++)
            {
                Color c = i == 0 ? Oxygen : Carbon;
                b.Sphere(pts[i], i == 0 ? 0.012f : 0.011f, c);
                b.Bond(pts[i], pts[(i + 1) % n], 0.004f, c);
            }
            // Dos hidroxilos para dar silueta de azucar.
            b.Sphere(pts[2] + new Vector3(0.018f, 0.012f, 0f), 0.007f, Hydrogen);
            b.Bond(pts[2], pts[2] + new Vector3(0.018f, 0.012f, 0f), 0.003f, Carbon);
            b.Sphere(pts[4] + new Vector3(-0.018f, -0.012f, 0f), 0.007f, Hydrogen);
            b.Bond(pts[4], pts[4] + new Vector3(-0.018f, -0.012f, 0f), 0.003f, Carbon);
            return Build("Fructosa", b, material);
        }

        public static GameObject CreateCellulose(Material material)
        {
            var b = new Builder();
            const int rings = 3;
            const int n = 6;
            const float ring = 0.022f;
            var centers = new Vector3[rings];
            for (int r = 0; r < rings; r++) centers[r] = new Vector3((r - 1) * 0.052f, 0f, 0f);

            for (int r = 0; r < rings; r++)
            {
                var pts = new Vector3[n];
                for (int i = 0; i < n; i++)
                {
                    float ang = Mathf.PI * 2f * i / n;
                    pts[i] = centers[r] + new Vector3(Mathf.Cos(ang) * ring, Mathf.Sin(ang) * ring, 0f);
                }
                for (int i = 0; i < n; i++)
                {
                    b.Sphere(pts[i], 0.008f, Carbon);
                    b.Bond(pts[i], pts[(i + 1) % n], 0.003f, Carbon);
                }
                if (r < rings - 1)
                {
                    Vector3 bridge = (centers[r] + centers[r + 1]) * 0.5f;
                    b.Sphere(bridge, 0.008f, Oxygen);
                    b.Bond(pts[0], bridge, 0.003f, Carbon);
                    b.Bond(bridge, centers[r + 1] + new Vector3(ring, 0f, 0f), 0.003f, Oxygen);
                }
            }
            return Build("Celulosa", b, material);
        }

        public static GameObject CreateAtom(string name, Color color, float radius, Material material)
        {
            var b = new Builder();
            b.Sphere(Vector3.zero, radius, color);
            return Build(name, b, material);
        }

        private static GameObject Build(string name, Builder b, Material material)
        {
            var go = new GameObject(name);
            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = b.Build(name);
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = material;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            mr.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            return go;
        }

        private sealed class Builder
        {
            private readonly List<Vector3> _v = new List<Vector3>(256);
            private readonly List<Vector3> _n = new List<Vector3>(256);
            private readonly List<Color> _c = new List<Color>(256);
            private readonly List<int> _t = new List<int>(512);

            public void Sphere(Vector3 center, float radius, Color color)
            {
                Mesh s = SphereMesh;
                int baseIdx = _v.Count;
                Vector3[] sv = s.vertices;
                Vector3[] sn = s.normals;
                int[] st = s.triangles;
                for (int i = 0; i < sv.Length; i++)
                {
                    _v.Add(center + sv[i] * (radius * 2f));
                    _n.Add(sn[i]);
                    _c.Add(color);
                }
                for (int i = 0; i < st.Length; i++) _t.Add(baseIdx + st[i]);
            }

            private static Mesh SphereMesh
            {
                get
                {
                    if (_shared == null) _shared = MeshUtil.CreateIcosphere(1);
                    return _shared;
                }
            }
            private static Mesh _shared;

            public void Bond(Vector3 a, Vector3 b, float radius, Color color)
            {
                Vector3 dir = b - a;
                float len = dir.magnitude;
                if (len < 0.0001f) return;
                dir /= len;
                Vector3 up = Mathf.Abs(Vector3.Dot(dir, Vector3.up)) > 0.95f ? Vector3.right : Vector3.up;
                Vector3 right = Vector3.Cross(dir, up).normalized;
                up = Vector3.Cross(right, dir).normalized;

                const int sides = 6;
                int baseIdx = _v.Count;
                for (int end = 0; end < 2; end++)
                {
                    Vector3 p = end == 0 ? a : b;
                    for (int j = 0; j < sides; j++)
                    {
                        float ang = Mathf.PI * 2f * j / sides;
                        Vector3 nrm = right * Mathf.Cos(ang) + up * Mathf.Sin(ang);
                        _v.Add(p + nrm * radius);
                        _n.Add(nrm);
                        _c.Add(color);
                    }
                }
                for (int j = 0; j < sides; j++)
                {
                    int j2 = (j + 1) % sides;
                    int p0 = baseIdx + j;
                    int p1 = baseIdx + j2;
                    int p2 = baseIdx + sides + j;
                    int p3 = baseIdx + sides + j2;
                    _t.Add(p0); _t.Add(p2); _t.Add(p1);
                    _t.Add(p1); _t.Add(p2); _t.Add(p3);
                }
            }

            public Mesh Build(string name)
            {
                var mesh = new Mesh { name = name };
                mesh.SetVertices(_v);
                mesh.SetNormals(_n);
                mesh.SetColors(_c);
                mesh.SetTriangles(_t, 0, false);
                mesh.RecalculateBounds();
                return mesh;
            }
        }
    }
}
