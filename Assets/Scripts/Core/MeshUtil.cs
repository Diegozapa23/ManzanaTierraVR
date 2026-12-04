using System.Collections.Generic;
using UnityEngine;

namespace ManzanaTierra
{
    /// <summary>
    /// Utilidades de generación de mallas low-poly. Todo se construye una sola vez
    /// (Awake/Start o editor), nunca por frame.
    /// </summary>
    public static class MeshUtil
    {
        // ---------------------------------------------------------------- quad
        public static Mesh CreateQuad()
        {
            var m = new Mesh { name = "Quad" };
            m.vertices = new[]
            {
                new Vector3(-0.5f, -0.5f, 0f),
                new Vector3( 0.5f, -0.5f, 0f),
                new Vector3( 0.5f,  0.5f, 0f),
                new Vector3(-0.5f,  0.5f, 0f)
            };
            m.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) };
            m.normals = new[] { Vector3.back, Vector3.back, Vector3.back, Vector3.back };
            m.triangles = new[] { 0, 2, 1, 0, 3, 2 };
            m.RecalculateBounds();
            return m;
        }

        // ------------------------------------------------------------ icosphere
        public static Mesh CreateIcosphere(int subdivisions)
        {
            float t = (1f + Mathf.Sqrt(5f)) * 0.5f;
            var verts = new List<Vector3>
            {
                new Vector3(-1, t, 0), new Vector3(1, t, 0), new Vector3(-1, -t, 0), new Vector3(1, -t, 0),
                new Vector3(0, -1, t), new Vector3(0, 1, t), new Vector3(0, -1, -t), new Vector3(0, 1, -t),
                new Vector3(t, 0, -1), new Vector3(t, 0, 1), new Vector3(-t, 0, -1), new Vector3(-t, 0, 1)
            };
            for (int i = 0; i < verts.Count; i++) verts[i] = verts[i].normalized * 0.5f;

            var tris = new List<int>
            {
                0,11,5, 0,5,1, 0,1,7, 0,7,10, 0,10,11,
                1,5,9, 5,11,4, 11,10,2, 10,7,6, 7,1,8,
                3,9,4, 3,4,2, 3,2,6, 3,6,8, 3,8,9,
                4,9,5, 2,4,11, 6,2,10, 8,6,7, 9,8,1
            };

            var cache = new Dictionary<long, int>();
            for (int s = 0; s < subdivisions; s++)
            {
                var next = new List<int>(tris.Count * 4);
                for (int i = 0; i < tris.Count; i += 3)
                {
                    int a = tris[i], b = tris[i + 1], c = tris[i + 2];
                    int ab = Midpoint(a, b, verts, cache);
                    int bc = Midpoint(b, c, verts, cache);
                    int ca = Midpoint(c, a, verts, cache);
                    next.AddRange(new[] { a, ab, ca, b, bc, ab, c, ca, bc, ab, bc, ca });
                }
                tris = next;
            }

            var mesh = new Mesh { name = "Icosphere" };
            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            var uvs = new Vector2[verts.Count];
            for (int i = 0; i < verts.Count; i++)
            {
                Vector3 d = verts[i].normalized;
                uvs[i] = new Vector2(
                    Mathf.Atan2(d.z, d.x) / (Mathf.PI * 2f) + 0.5f,
                    1f - Mathf.Acos(Mathf.Clamp(d.y, -1f, 1f)) / Mathf.PI);
            }
            mesh.SetUVs(0, uvs);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static int Midpoint(int a, int b, List<Vector3> verts, Dictionary<long, int> cache)
        {
            long key = a < b ? ((long)a << 32) + (uint)b : ((long)b << 32) + (uint)a;
            if (cache.TryGetValue(key, out int idx)) return idx;
            Vector3 p = ((verts[a] + verts[b]) * 0.5f).normalized * 0.5f;
            idx = verts.Count;
            verts.Add(p);
            cache[key] = idx;
            return idx;
        }

        // --------------------------------------------------------------- lathe
        /// <summary>Torno alrededor de Y. profile = (radio, altura) de abajo a arriba.</summary>
        public static Mesh CreateLathe(IList<Vector2> profile, int segments, bool capBottom = true, bool capTop = true)
        {
            int rings = profile.Count;
            var verts = new List<Vector3>(rings * segments + 2);
            var uvs = new List<Vector2>(rings * segments + 2);
            var tris = new List<int>((rings - 1) * segments * 6);

            for (int i = 0; i < rings; i++)
            {
                float r = profile[i].x, y = profile[i].y;
                for (int j = 0; j < segments; j++)
                {
                    float a = Mathf.PI * 2f * j / segments;
                    verts.Add(new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r));
                    uvs.Add(new Vector2((float)j / segments, (float)i / (rings - 1)));
                }
            }

            for (int i = 0; i < rings - 1; i++)
            {
                for (int j = 0; j < segments; j++)
                {
                    int j2 = (j + 1) % segments;
                    int a = i * segments + j;
                    int b = i * segments + j2;
                    int c = (i + 1) * segments + j;
                    int d = (i + 1) * segments + j2;
                    tris.Add(a); tris.Add(c); tris.Add(b);
                    tris.Add(b); tris.Add(c); tris.Add(d);
                }
            }

            if (capBottom)
            {
                int center = verts.Count;
                verts.Add(new Vector3(0f, profile[0].y, 0f));
                uvs.Add(new Vector2(0.5f, 0.5f));
                for (int j = 0; j < segments; j++)
                {
                    int j2 = (j + 1) % segments;
                    tris.Add(center); tris.Add(j); tris.Add(j2);
                }
            }
            if (capTop)
            {
                int center = verts.Count;
                int baseIdx = (rings - 1) * segments;
                verts.Add(new Vector3(0f, profile[rings - 1].y, 0f));
                uvs.Add(new Vector2(0.5f, 0.5f));
                for (int j = 0; j < segments; j++)
                {
                    int j2 = (j + 1) % segments;
                    tris.Add(center); tris.Add(baseIdx + j2); tris.Add(baseIdx + j);
                }
            }

            var mesh = new Mesh { name = "Lathe" };
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        // ---------------------------------------------------------------- tube
        public static Mesh CreateTube(IList<Vector3> points, float radius, int sides = 8, bool caps = true)
        {
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            int rings = points.Count;

            for (int i = 0; i < rings; i++)
            {
                Vector3 tangent;
                if (i == 0) tangent = points[1] - points[0];
                else if (i == rings - 1) tangent = points[i] - points[i - 1];
                else tangent = points[i + 1] - points[i - 1];
                tangent.Normalize();

                Vector3 up = Mathf.Abs(Vector3.Dot(tangent, Vector3.up)) > 0.95f ? Vector3.forward : Vector3.up;
                Quaternion rot = Quaternion.LookRotation(tangent, up);

                for (int j = 0; j < sides; j++)
                {
                    float a = Mathf.PI * 2f * j / sides;
                    Vector3 offset = rot * new Vector3(Mathf.Cos(a) * radius, Mathf.Sin(a) * radius, 0f);
                    verts.Add(points[i] + offset);
                    uvs.Add(new Vector2((float)j / sides, (float)i / (rings - 1)));
                }
            }

            for (int i = 0; i < rings - 1; i++)
            {
                for (int j = 0; j < sides; j++)
                {
                    int j2 = (j + 1) % sides;
                    int a = i * sides + j, b = i * sides + j2;
                    int c = (i + 1) * sides + j, d = (i + 1) * sides + j2;
                    tris.Add(a); tris.Add(c); tris.Add(b);
                    tris.Add(b); tris.Add(c); tris.Add(d);
                }
            }

            if (caps)
            {
                int c0 = verts.Count;
                verts.Add(points[0]); uvs.Add(new Vector2(0.5f, 0.5f));
                for (int j = 0; j < sides; j++) { int j2 = (j + 1) % sides; tris.Add(c0); tris.Add(j2); tris.Add(j); }
                int c1 = verts.Count;
                int b1 = (rings - 1) * sides;
                verts.Add(points[rings - 1]); uvs.Add(new Vector2(0.5f, 0.5f));
                for (int j = 0; j < sides; j++) { int j2 = (j + 1) % sides; tris.Add(c1); tris.Add(b1 + j); tris.Add(b1 + j2); }
            }

            var mesh = new Mesh { name = "Tube" };
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        // --------------------------------------------------------------- torus
        public static Mesh CreateTorus(float majorRadius, float minorRadius, int majorSegments = 48, int minorSegments = 6)
        {
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            for (int i = 0; i <= majorSegments; i++)
            {
                float u = Mathf.PI * 2f * i / majorSegments;
                for (int j = 0; j <= minorSegments; j++)
                {
                    float v = Mathf.PI * 2f * j / minorSegments;
                    float r = majorRadius + minorRadius * Mathf.Cos(v);
                    verts.Add(new Vector3(r * Mathf.Cos(u), minorRadius * Mathf.Sin(v), r * Mathf.Sin(u)));
                    uvs.Add(new Vector2((float)i / majorSegments, (float)j / minorSegments));
                }
            }
            for (int i = 0; i < majorSegments; i++)
            {
                for (int j = 0; j < minorSegments; j++)
                {
                    int a = i * (minorSegments + 1) + j;
                    int b = a + minorSegments + 1;
                    int c = a + 1;
                    int d = b + 1;
                    tris.Add(a); tris.Add(b); tris.Add(c);
                    tris.Add(c); tris.Add(b); tris.Add(d);
                }
            }

            var mesh = new Mesh { name = "Torus" };
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        // ---------------------------------------------------------------- box
        public static Mesh CreateBox(Vector3 size)
        {
            Vector3 h = size * 0.5f;
            var verts = new List<Vector3>(24);
            var normals = new List<Vector3>(24);
            var uvs = new List<Vector2>(24);
            var tris = new List<int>(36);

            void Face(Vector3 n, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
            {
                int i = verts.Count;
                verts.Add(a); verts.Add(b); verts.Add(c); verts.Add(d);
                for (int k = 0; k < 4; k++) normals.Add(n);
                uvs.Add(new Vector2(0, 0)); uvs.Add(new Vector2(1, 0)); uvs.Add(new Vector2(1, 1)); uvs.Add(new Vector2(0, 1));
                tris.Add(i); tris.Add(i + 2); tris.Add(i + 1);
                tris.Add(i); tris.Add(i + 3); tris.Add(i + 2);
            }

            Face(Vector3.back,  new Vector3(-h.x, -h.y, -h.z), new Vector3(h.x, -h.y, -h.z), new Vector3(h.x, h.y, -h.z), new Vector3(-h.x, h.y, -h.z));
            Face(Vector3.forward, new Vector3(h.x, -h.y, h.z), new Vector3(-h.x, -h.y, h.z), new Vector3(-h.x, h.y, h.z), new Vector3(h.x, h.y, h.z));
            Face(Vector3.left,  new Vector3(-h.x, -h.y, h.z), new Vector3(-h.x, -h.y, -h.z), new Vector3(-h.x, h.y, -h.z), new Vector3(-h.x, h.y, h.z));
            Face(Vector3.right, new Vector3(h.x, -h.y, -h.z), new Vector3(h.x, -h.y, h.z), new Vector3(h.x, h.y, h.z), new Vector3(h.x, h.y, -h.z));
            Face(Vector3.down,  new Vector3(-h.x, -h.y, -h.z), new Vector3(-h.x, -h.y, h.z), new Vector3(h.x, -h.y, h.z), new Vector3(h.x, -h.y, -h.z));
            Face(Vector3.up,    new Vector3(-h.x, h.y, h.z), new Vector3(-h.x, h.y, -h.z), new Vector3(h.x, h.y, -h.z), new Vector3(h.x, h.y, h.z));

            var mesh = new Mesh { name = "Box" };
            mesh.SetVertices(verts);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        // --------------------------------------------------------------- misc
        public static Vector2 CatmullRom(Vector2 p0, Vector2 p1, Vector2 p2, Vector2 p3, float t)
        {
            float t2 = t * t, t3 = t2 * t;
            return 0.5f * ((2f * p1) + (-p0 + p2) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 + (-p0 + 3f * p1 - 3f * p2 + p3) * t3);
        }

        public static Mesh CreateDoubleSidedLeaf(float length, float width, int rows)
        {
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            const float thickness = 0.0015f;

            for (int side = 0; side < 2; side++)
            {
                float yOff = side == 0 ? thickness : -thickness;
                int baseIdx = verts.Count;
                for (int i = 0; i <= rows; i++)
                {
                    float t = (float)i / rows;
                    float w = width * Mathf.Pow(Mathf.Max(0f, Mathf.Sin(Mathf.PI * t)), 0.7f);
                    float z = t * length;
                    float y = Mathf.Sin(Mathf.PI * t) * 0.012f + yOff;
                    verts.Add(new Vector3(-w, y, z));
                    verts.Add(new Vector3(w, y, z));
                    uvs.Add(new Vector2(0, t));
                    uvs.Add(new Vector2(1, t));
                }
                for (int i = 0; i < rows; i++)
                {
                    int a = baseIdx + i * 2;
                    int b = a + 1;
                    int c = a + 2;
                    int d = a + 3;
                    if (side == 0) { tris.Add(a); tris.Add(c); tris.Add(b); tris.Add(b); tris.Add(c); tris.Add(d); }
                    else { tris.Add(a); tris.Add(b); tris.Add(c); tris.Add(b); tris.Add(d); tris.Add(c); }
                }
            }

            var mesh = new Mesh { name = "Leaf" };
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
