using System.Collections.Generic;
using UnityEngine;

namespace ManzanaTierra
{
    /// <summary>
    /// Construye las capas del planeta como esferas con una cuña recortada y sus
    /// caras de corte. Materiales de doble cara para que las capas se vean bien
    /// desde cualquier ángulo al separarlas.
    /// </summary>
    public static class PlanetShape
    {
        public const float CrustOuter = 0.300f;
        public const float CrustInner = 0.286f;
        public const float MantleInner = 0.190f;
        public const float OuterCoreInner = 0.108f;
        public const float WedgeHalf = 35f * Mathf.Deg2Rad;
        public const float WedgeCenter = -Mathf.PI * 0.5f;
        public static float PhiStart => WedgeCenter - WedgeHalf;
        public static float PhiEnd => WedgeCenter + WedgeHalf;

        public static Vector3 Dir(float theta, float phi)
        {
            float st = Mathf.Sin(theta);
            return new Vector3(st * Mathf.Cos(phi), Mathf.Cos(theta), st * Mathf.Sin(phi));
        }

        public static Vector3 PhiDir(float phi) => new Vector3(-Mathf.Sin(phi), 0f, Mathf.Cos(phi));

        public static Mesh CreateCrust()
        {
            var b = new WedgeMeshBuilder(2);
            b.AddSurface(0, CrustOuter, PhiEnd, PhiStart + Mathf.PI * 2f, 56, 28, true, true);
            b.AddSurface(1, CrustInner, PhiEnd, PhiStart + Mathf.PI * 2f, 56, 28, false, true);
            b.AddCap(1, CrustInner, CrustOuter, PhiStart + Mathf.PI * 2f, true, 28, 3);
            b.AddCap(1, CrustInner, CrustOuter, PhiEnd, false, 28, 3);
            return b.Build("PlanetCrust");
        }

        public static Mesh CreateMantle()
        {
            var b = new WedgeMeshBuilder(1);
            b.AddSurface(0, CrustInner, PhiEnd, PhiStart + Mathf.PI * 2f, 44, 22, true, true);
            b.AddSurface(0, MantleInner, PhiEnd, PhiStart + Mathf.PI * 2f, 44, 22, false, true);
            b.AddCap(0, MantleInner, CrustInner, PhiStart + Mathf.PI * 2f, true, 22, 3);
            b.AddCap(0, MantleInner, CrustInner, PhiEnd, false, 22, 3);
            return b.Build("PlanetMantle");
        }

        public static Mesh CreateOuterCore()
        {
            var b = new WedgeMeshBuilder(1);
            b.AddSurface(0, MantleInner, PhiEnd, PhiStart + Mathf.PI * 2f, 32, 16, true, true);
            b.AddSurface(0, OuterCoreInner, PhiEnd, PhiStart + Mathf.PI * 2f, 32, 16, false, true);
            b.AddCap(0, OuterCoreInner, MantleInner, PhiStart + Mathf.PI * 2f, true, 16, 3);
            b.AddCap(0, OuterCoreInner, MantleInner, PhiEnd, false, 16, 3);
            return b.Build("PlanetOuterCore");
        }

        public static Mesh CreateInnerCore()
        {
            var b = new WedgeMeshBuilder(1);
            b.AddSurface(0, OuterCoreInner, PhiEnd, PhiStart + Mathf.PI * 2f, 28, 14, true, true);
            b.AddCap(0, 0f, OuterCoreInner, PhiStart + Mathf.PI * 2f, true, 14, 3);
            b.AddCap(0, 0f, OuterCoreInner, PhiEnd, false, 14, 3);
            return b.Build("PlanetInnerCore");
        }

        /// <summary>Trozo de naranja: superficie de corteza + caras de corte de cada capa.</summary>
        public static Mesh CreateSlice()
        {
            var b = new WedgeMeshBuilder(5);
            b.AddSurface(0, CrustOuter, PhiStart, PhiEnd, 16, 10, true, true);
            b.AddCap(1, CrustInner, CrustOuter, PhiStart, false, 10, 2);
            b.AddCap(1, CrustInner, CrustOuter, PhiEnd, true, 10, 2);
            b.AddCap(2, MantleInner, CrustInner, PhiStart, false, 10, 2);
            b.AddCap(2, MantleInner, CrustInner, PhiEnd, true, 10, 2);
            b.AddCap(3, OuterCoreInner, MantleInner, PhiStart, false, 10, 2);
            b.AddCap(3, OuterCoreInner, MantleInner, PhiEnd, true, 10, 2);
            b.AddCap(4, 0f, OuterCoreInner, PhiStart, false, 10, 2);
            b.AddCap(4, 0f, OuterCoreInner, PhiEnd, true, 10, 2);
            return b.Build("PlanetSlice");
        }

        /// <summary>Punto sobre la cara de corte visible (phi = PhiStart + 2pi, ecuador).</summary>
        public static Vector3 CapAnchor(float radius)
        {
            float phi = PhiStart + Mathf.PI * 2f;
            return new Vector3(Mathf.Cos(phi) * radius, 0f, Mathf.Sin(phi) * radius);
        }
    }

    /// <summary>Acumula vértices por submesh y devuelve una sola malla.</summary>
    public sealed class WedgeMeshBuilder
    {
        private readonly int _materialCount;
        private readonly List<Vector3>[] _v;
        private readonly List<Vector3>[] _n;
        private readonly List<Vector2>[] _uv;
        private readonly List<int>[] _t;

        public WedgeMeshBuilder(int materialCount)
        {
            _materialCount = materialCount;
            _v = new List<Vector3>[materialCount];
            _n = new List<Vector3>[materialCount];
            _uv = new List<Vector2>[materialCount];
            _t = new List<int>[materialCount];
            for (int i = 0; i < materialCount; i++)
            {
                _v[i] = new List<Vector3>();
                _n[i] = new List<Vector3>();
                _uv[i] = new List<Vector2>();
                _t[i] = new List<int>();
            }
        }

        public void AddSurface(int mat, float radius, float phiStart, float phiEnd, int lon, int lat, bool outward, bool sphericalUV)
        {
            int baseIdx = _v[mat].Count;
            for (int i = 0; i <= lat; i++)
            {
                float theta = Mathf.PI * i / lat;
                for (int j = 0; j <= lon; j++)
                {
                    float phi = Mathf.Lerp(phiStart, phiEnd, (float)j / lon);
                    Vector3 d = PlanetShape.Dir(theta, phi);
                    _v[mat].Add(d * radius);
                    _n[mat].Add(outward ? d : -d);
                    _uv[mat].Add(sphericalUV
                        ? new Vector2(phi / (Mathf.PI * 2f) + 0.5f, 1f - theta / Mathf.PI)
                        : new Vector2((float)j / lon, 1f - (float)i / lat));
                }
            }
            for (int i = 0; i < lat; i++)
            {
                for (int j = 0; j < lon; j++)
                {
                    int a = baseIdx + i * (lon + 1) + j;
                    int b = a + 1;
                    int c = a + lon + 1;
                    int d = c + 1;
                    _t[mat].Add(a); _t[mat].Add(b); _t[mat].Add(c);
                    _t[mat].Add(b); _t[mat].Add(d); _t[mat].Add(c);
                }
            }
        }

        public void AddCap(int mat, float innerR, float outerR, float phi, bool positiveNormal, int lat, int radial)
        {
            int baseIdx = _v[mat].Count;
            Vector3 nrm = PlanetShape.PhiDir(phi) * (positiveNormal ? 1f : -1f);
            for (int i = 0; i <= lat; i++)
            {
                float theta = Mathf.PI * i / lat;
                for (int k = 0; k <= radial; k++)
                {
                    float r = Mathf.Lerp(innerR, outerR, (float)k / radial);
                    _v[mat].Add(PlanetShape.Dir(theta, phi) * r);
                    _n[mat].Add(nrm);
                    _uv[mat].Add(new Vector2(r / Mathf.Max(outerR, 0.0001f), 1f - theta / Mathf.PI));
                }
            }
            for (int i = 0; i < lat; i++)
            {
                for (int k = 0; k < radial; k++)
                {
                    int a = baseIdx + i * (radial + 1) + k;
                    int b = a + 1;
                    int c = a + radial + 1;
                    int d = c + 1;
                    _t[mat].Add(a); _t[mat].Add(b); _t[mat].Add(c);
                    _t[mat].Add(b); _t[mat].Add(d); _t[mat].Add(c);
                }
            }
        }

        public Mesh Build(string name)
        {
            var allV = new List<Vector3>();
            var allN = new List<Vector3>();
            var allUV = new List<Vector2>();
            var indices = new List<int>[_materialCount];
            int offset = 0;
            for (int m = 0; m < _materialCount; m++)
            {
                allV.AddRange(_v[m]);
                allN.AddRange(_n[m]);
                allUV.AddRange(_uv[m]);
                indices[m] = new List<int>(_t[m].Count);
                for (int i = 0; i < _t[m].Count; i++) indices[m].Add(_t[m][i] + offset);
                offset += _v[m].Count;
            }

            var mesh = new Mesh { name = name };
            if (allV.Count > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(allV);
            mesh.SetNormals(allN);
            mesh.SetUVs(0, allUV);
            mesh.subMeshCount = _materialCount;
            for (int m = 0; m < _materialCount; m++)
                mesh.SetTriangles(indices[m], m, false);
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
