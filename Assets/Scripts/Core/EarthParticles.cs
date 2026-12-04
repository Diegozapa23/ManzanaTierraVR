using System.Collections.Generic;
using UnityEngine;

namespace ManzanaTierra
{
    /// <summary>
    /// Nivel 2: la Tierra de particulas (portada de Downloads/tierra_capas.html). Siete fases con
    /// las mismas particulas: planeta, atmosfera, interior, placas (subduccion frente a Chile),
    /// roca (granito), cristales y atomos. Datos de continentes y cristales en
    /// Resources/Tierra/TierraDatos.bytes. Las formas estan en las unidades de la referencia
    /// (radio del planeta 1.6); cada fase se gira como la vista de la referencia y se pasa a
    /// metros con su escala (z invertida: el jugador mira desde -z).
    /// </summary>
    public static class EarthParticles
    {
        public const int LevelCount = 7;

        public static readonly string[] PhaseNames = { "Planeta", "Atmósfera", "Interior", "Placas", "Roca", "Cristales", "Átomos" };

        /// <summary>Metros por unidad de referencia (planeta: 0.16 de diametro, como la manzana).</summary>
        public static readonly float[] LevelScale = { 0.05f, 0.04f, 0.048f, 0.044f, 0.052f, 0.024f, 0.016f };
        // Atomos: solo se ve parte de los granos (enteros) para que queden separados y se lea mejor.
        private const float AtomGrainKeep = 0.5f;
        private const float HiddenSize = 1.5e-5f;
        // Giro de cada fase (radianes, como group.rotation de la referencia): rx, ry.
        private static readonly Vector2[] View =
        {
            new Vector2(-0.3f, -0.33f), new Vector2(0.3f, -0.785f), new Vector2(0.26f, -0.785f),
            new Vector2(0.2f, 0f), new Vector2(0.08f, 0f), new Vector2(0.15f, -0.33f), new Vector2(0.15f, -0.33f)
        };

        // Elementos de los cristales (orden de TierraDatos.bytes).
        public static readonly string[] ElementSymbol = { "O", "Si", "Mg", "Fe", "Ca", "C", "Na", "Cl" };
        public static readonly string[] ElementName = { "Oxígeno", "Silicio", "Magnesio", "Hierro", "Calcio", "Carbono", "Sodio", "Cloro" };
        public static readonly int[] ElementZ = { 8, 14, 12, 26, 20, 6, 11, 17 };
        public static readonly string[] ElementShells = { "2 · 6", "2 · 8 · 4", "2 · 8 · 2", "2 · 8 · 14 · 2", "2 · 8 · 8 · 2", "2 · 4", "2 · 8 · 1", "2 · 8 · 7" };
        public static readonly Color[] ElementColor =
        {
            Hex(0xff4a4a), Hex(0xe8c070), Hex(0x4fc3a1), Hex(0xe07a3a), Hex(0x8fa0ff), Hex(0x8a8a8a), Hex(0xb07aff), Hex(0x8fe03a)
        };
        private static readonly float[] ElementRadius = { 0.06f, 0.07f, 0.075f, 0.08f, 0.085f, 0.055f, 0.08f, 0.085f };

        public static readonly string[] MineralKey = { "cuarzo", "olivino", "calcita", "halita", "hematita" };
        private static readonly int[] MineralGrains = { 20, 12, 8, 8, 6 };

        private static System.Random _rng;
        private static float Rnd() => (float)_rng.NextDouble();
        private static byte[] _land;

        private static Color Hex(int h) => new Color(((h >> 16) & 255) / 255f, ((h >> 8) & 255) / 255f, (h & 255) / 255f);
        private static Color Mul(Color c, float k) => new Color(c.r * k, c.g * k, c.b * k);
        private static Color C(float r, float g, float b) => new Color(r, g, b);

        /// <summary>Unidades de referencia -> metros locales (con el giro de la fase y z invertida).</summary>
        public static Vector3 ToLocal(Vector3 p, int level)
        {
            float rx = View[level].x, ry = View[level].y;
            // Como three.js: primero el giro en Y y luego en X (mano derecha).
            float cy = Mathf.Cos(ry), sy = Mathf.Sin(ry);
            float x = p.x * cy + p.z * sy, z = -p.x * sy + p.z * cy, y = p.y;
            float cx = Mathf.Cos(rx), sx = Mathf.Sin(rx);
            float y2 = y * cx - z * sx, z2 = y * sx + z * cx;
            float k = LevelScale[level];
            return new Vector3(x * k, y2 * k, -z2 * k);
        }

        // ------------------------------------------------------------ ayudas de la referencia
        private static Vector3 RDir()
        {
            float x, y, z, l;
            do { x = Rnd() * 2f - 1f; y = Rnd() * 2f - 1f; z = Rnd() * 2f - 1f; l = Mathf.Sqrt(x * x + y * y + z * z); }
            while (l > 1f || l < 0.01f);
            return new Vector3(x / l, y / l, z / l);
        }

        private static float Noise3(float x, float y, float z) =>
            Mathf.Sin(x * 3.1f + Mathf.Sin(y * 2.3f)) * Mathf.Cos(y * 2.7f + z * 1.3f)
            + 0.5f * Mathf.Sin(z * 5.3f + x * 4.1f) * Mathf.Cos(x * 6.2f - y * 3.7f)
            + 0.25f * Mathf.Sin(x * 11f + y * 9f + z * 7f);

        private static bool IsLand(float lat, float lon)
        {
            int i = Mathf.FloorToInt(89.999f - lat), j = Mathf.FloorToInt(lon + 180f);
            i = Mathf.Clamp(i, 0, 179);
            j = ((j % 360) + 360) % 360;
            int k = i * 360 + j;
            return ((_land[k >> 3] >> (7 - (k & 7))) & 1) == 1;
        }

        private static void LatLon(Vector3 d, out float lat, out float lon)
        {
            lat = Mathf.Asin(Mathf.Clamp(d.y, -1f, 1f)) * Mathf.Rad2Deg;
            lon = Mathf.Atan2(-d.z, d.x) * Mathf.Rad2Deg;
        }

        private static Vector3 LLV(float lat, float lon, float r)
        {
            float a = lat * Mathf.Deg2Rad, b = lon * Mathf.Deg2Rad;
            return new Vector3(Mathf.Cos(a) * Mathf.Cos(b) * r, Mathf.Sin(a) * r, -Mathf.Cos(a) * Mathf.Sin(b) * r);
        }

        private static Vector3 LA(float a, float r) => new Vector3(0f, Mathf.Sin(a) * r, Mathf.Cos(a) * r);

        // Superficie: color y parte (0 continente, 1 desierto, 2 hielo, 3 oceano).
        private static Color SurfCol(Vector3 d, out byte part)
        {
            LatLon(d, out float lat, out float lon);
            bool land = IsLand(lat, lon);
            float a = Mathf.Abs(lat), v = 0.88f + 0.12f * Rnd();
            if (land)
            {
                if (a > 66f || lat < -60f) { part = 2; return C(0.92f * v, 0.94f * v, 0.98f * v); }
                float n = Noise3(d.x * 3f, d.y * 3f, d.z * 3f);
                if ((a > 14f && a < 34f && n > -0.6f) || (lat < -18f && lat > -32f && lon < -66f && lon > -72f))
                { part = 1; return C(0.76f * v, 0.63f * v, 0.4f * v); }
                part = 0;
                if (a > 50f) return C(0.3f * v, 0.42f * v, 0.28f * v);
                return C(0.2f * v, 0.45f * v + 0.08f * n, 0.17f * v);
            }
            if (a > 72f) { part = 2; return C(0.85f * v, 0.9f * v, 0.96f * v); }
            float m = Noise3(d.x * 4f, d.y * 4f, d.z * 4f);
            part = 3;
            return C(0.04f, 0.17f + 0.04f * m, 0.45f + 0.08f * m);
        }

        private static bool IsCloud(Vector3 d) =>
            Noise3(d.x * 2.6f + 1.3f, d.y * 3.4f, d.z * 2.6f - 0.7f) + 0.35f * Noise3(d.x * 7f, d.y * 7f, d.z * 7f) > 0.45f;

        private static bool InWedge(Vector3 p) => p.x > 0f && p.z > 0f;

        // Capas internas por fraccion del radio: corteza, manto sup., manto inf., nucleo ext., nucleo int.
        private static Color LayerCol(float f, out byte part)
        {
            float v = 0.92f + 0.08f * Rnd();
            if (f > 0.962f) { part = 0; return C(0.55f * v, 0.4f * v, 0.28f * v); }
            if (f > 0.896f) { part = 1; float t = (0.962f - f) / 0.066f; return Mul(Color.Lerp(C(0.98f, 0.55f, 0.18f), C(0.94f, 0.4f, 0.12f), t), v); }
            if (f > 0.546f) { part = 2; float t = (0.896f - f) / 0.35f; return Mul(Color.Lerp(C(0.82f, 0.25f, 0.1f), C(0.62f, 0.14f, 0.08f), t), v); }
            if (f > 0.19f) { part = 3; float t = (0.546f - f) / 0.356f; return Mul(Color.Lerp(C(1f, 0.58f, 0.08f), C(1f, 0.78f, 0.2f), t), v); }
            part = 4; return C(1f * v, 0.95f * v, 0.65f * v);
        }

        // Atmosfera (grosor exagerado): radio interior, exterior, color.
        private static readonly float[] AtmR0 = { 1.0f, 1.1f, 1.3f, 1.46f, 1.9f };
        private static readonly float[] AtmR1 = { 1.1f, 1.3f, 1.46f, 1.9f, 2.5f };
        private static readonly Color[] AtmC = { C(0.55f, 0.77f, 1f), C(0.31f, 0.5f, 0.9f), C(0.24f, 0.35f, 0.7f), C(0.42f, 0.31f, 0.69f), C(0.37f, 0.56f, 0.88f) };
        private static readonly float[] AtmW = { 0.22f, 0.24f, 0.16f, 0.24f, 0.14f };

        // Bloque de subduccion.
        private const float BX = 2.3f, BZ = 0.75f, BY0 = -1.35f;
        private const float RidgeX = -1.55f, TrenchX = 0.42f, VolX = 1.15f;
        private static float Sq(float x) => x * x;
        private static float Seafloor(float x)
        {
            float y = -0.14f + 0.2f * Mathf.Exp(-Sq((x - RidgeX) / 0.28f));
            if (x > 0.05f) y -= 0.32f * Mathf.Min(1f, (x - 0.05f) / 0.37f);
            return y;
        }
        private static float SlabTop(float x) => x <= TrenchX ? Seafloor(x) : -0.46f - (x - TrenchX) * 0.62f;
        private static float ContSurf(float x) => 0.33f + 0.08f * Mathf.Min(1f, (x - 0.5f) / 0.4f) + 0.62f * Mathf.Pow(Mathf.Max(0f, 1f - Mathf.Abs(x - VolX) / 0.38f), 1.4f);

        private static int BlockCls(float x, float y)
        {
            const float sea = 0.25f;
            float st = SlabTop(x), ocTh = 0.12f, litTh = 0.06f + 0.2f * Mathf.Min(1f, Mathf.Abs(x - RidgeX) / 1.4f);
            if (Mathf.Abs(x - RidgeX) < 0.07f * (1f + (Seafloor(x) - y) * 0.6f) && y < Seafloor(x) - 0.02f) return 5;
            if (x > VolX - 0.035f && x < VolX + 0.035f && y > -0.3f && y < ContSurf(x) - 0.02f) return 5;
            if (Sq((x - VolX) / 0.17f) + Sq((y + 0.3f) / 0.09f) < 1f) return 5;
            if (x > 0.75f && x < VolX && y < -0.32f && y > SlabTop(x) + 0.02f
                && Mathf.Abs(y - (-0.32f + (SlabTop(x) + 0.02f + 0.32f) * ((VolX - x) / (VolX - 0.75f)))) < 0.03f) return 5;
            if (x < 0.5f || x < TrenchX) { if (y > Seafloor(x) && x < TrenchX + 0.08f && y <= sea) return 0; }
            if (x >= TrenchX)
            {
                if (y <= st && y > st - ocTh) return 1;
                if (y <= st - ocTh && y > st - ocTh - 0.2f) return 3;
                if (y > st)
                {
                    if (x < 0.5f && y > Mathf.Max(st, sea) && y > 0.25f) return 6;
                    if (x < 0.5f && y > st && y <= 0.25f) { float cb = 0.25f - (x - TrenchX) * 4f; if (y > cb) return 0; }
                    if (y > ContSurf(Mathf.Max(x, 0.5f))) return 6;
                    float cbot = -0.36f - 0.28f * Mathf.Exp(-Sq((x - VolX) / 0.45f));
                    if (y > cbot) return 2;
                    if (y > cbot - 0.2f) return 3;
                    return 4;
                }
                return 4;
            }
            float sf = Seafloor(x);
            if (y > sf) return 6;
            if (y > sf - ocTh) return 1;
            if (y > sf - ocTh - litTh) return 3;
            return 4;
        }

        private static readonly Color[] BCol = { C(0.1f, 0.3f, 0.65f), C(0.25f, 0.25f, 0.28f), C(0.78f, 0.58f, 0.48f), C(0.38f, 0.33f, 0.22f), C(0.92f, 0.45f, 0.13f), C(1f, 0.25f, 0.05f), C(0f, 0f, 0f) };
        private static float TopY(float x) => x < 0.5f ? 0.25f : ContSurf(x);
        private static Color TopCol(float x, out byte part)
        {
            if (x < 0.5f) { part = 0; return C(0.12f, 0.36f, 0.72f); }
            float h = ContSurf(x);
            if (h > 0.82f) { part = 7; return C(0.95f, 0.95f, 0.98f); }
            if (Mathf.Abs(x - VolX) < 0.38f) { part = 7; return C(0.45f, 0.38f, 0.33f); }
            part = 8;
            return x > 1.6f ? C(0.3f, 0.5f, 0.22f) : C(0.68f, 0.56f, 0.36f);
        }

        // Granito: proporcion y color de cada mineral.
        private static readonly float[] GmW = { 0.3f, 0.35f, 0.2f, 0.1f, 0.05f };
        private static readonly Color[] GmC = { C(0.8f, 0.8f, 0.84f), C(0.9f, 0.58f, 0.52f), C(0.95f, 0.93f, 0.88f), C(0.1f, 0.09f, 0.09f), C(0.14f, 0.24f, 0.14f) };

        private static Vector3 RockPt()
        {
            Vector3 d = RDir();
            float e = Mathf.Pow(Mathf.Pow(Mathf.Abs(d.x / 1.8f), 4f) + Mathf.Pow(Mathf.Abs(d.y / 1.15f), 4f) + Mathf.Pow(Mathf.Abs(d.z / 1.05f), 4f), -0.25f);
            float n = 1f + 0.05f * Noise3(d.x * 3f, d.y * 3f, d.z * 3f);
            Vector3 p = d * (e * n);
            if (p.z > 0.75f) p.z = 0.75f;
            return p;
        }

        // ------------------------------------------------------------ generacion
        public static AppleParticles.Layout Build(int seed = 4321)
        {
            _rng = new System.Random(seed);
            var data = Resources.Load<TextAsset>("Tierra/TierraDatos");
            if (data == null) { Debug.LogError("[ManzanaTierra] Falta Resources/Tierra/TierraDatos.bytes"); return null; }
            byte[] bytes = data.bytes;
            _land = new byte[8100];
            System.Array.Copy(bytes, _land, 8100);

            // --- minerales: atomos (unidades de la referencia * SC) y enlaces
            const float SC = 0.06f;
            int ofs = 8100;
            int mineralCount = bytes[ofs++];
            var minAtoms = new List<(byte e, Vector3 p)>[mineralCount];
            var minBonds = new List<int>[mineralCount];
            for (int m = 0; m < mineralCount; m++)
            {
                int na = System.BitConverter.ToUInt16(bytes, ofs); ofs += 2;
                minAtoms[m] = new List<(byte, Vector3)>(na);
                for (int a = 0; a < na; a++)
                {
                    byte e = bytes[ofs++];
                    float x = System.BitConverter.ToSingle(bytes, ofs), y = System.BitConverter.ToSingle(bytes, ofs + 4), z = System.BitConverter.ToSingle(bytes, ofs + 8);
                    ofs += 12;
                    minAtoms[m].Add((e, new Vector3(x, y, z) * SC));
                }
                int nb = System.BitConverter.ToUInt16(bytes, ofs); ofs += 2;
                minBonds[m] = new List<int>(nb * 2);
                for (int b = 0; b < nb; b++)
                {
                    minBonds[m].Add(System.BitConverter.ToUInt16(bytes, ofs));
                    minBonds[m].Add(System.BitConverter.ToUInt16(bytes, ofs + 2));
                    ofs += 4;
                }
            }

            // Celdas de la red de granos (las mas cercanas al centro primero).
            var gridC = new List<Vector3>();
            for (int x = -3; x <= 3; x++)
                for (int y = -3; y <= 3; y++)
                    for (int z = -3; z <= 3; z++)
                        gridC.Add(new Vector3(x * 1.15f + (Rnd() - 0.5f) * 0.12f, y * 1.15f + (Rnd() - 0.5f) * 0.12f, z * 1.15f + (Rnd() - 0.5f) * 0.12f));
            gridC.Sort((a, b) => a.sqrMagnitude.CompareTo(b.sqrMagnitude));
            var grainList = new List<int>();
            for (int m = 0; m < mineralCount; m++) for (int k = 0; k < MineralGrains[m]; k++) grainList.Add(m);
            Shuffle(grainList);

            var center = new List<Vector3>();
            var offset = new List<Vector3>();
            var elem = new List<byte>();
            var gmin = new List<byte>();
            var bonds = new List<int>();
            var grainOf = new List<int>();
            var grainKeep = new bool[grainList.Count];
            for (int gi = 0; gi < grainList.Count; gi++)
            {
                grainKeep[gi] = gi == 0 || Rnd() < AtomGrainKeep;
                int m = grainList[gi];
                Vector3 c = gridC[gi];
                Quaternion rot = Quaternion.Euler(Rnd() * 360f, Rnd() * 360f, Rnd() * 360f);
                int b0 = center.Count;
                foreach (var a in minAtoms[m]) { center.Add(c); offset.Add(rot * a.p); elem.Add(a.e); gmin.Add((byte)m); grainOf.Add(gi); }
                foreach (int b in minBonds[m]) bonds.Add(b0 + b);
            }

            int n = center.Count;
            var L = new AppleParticles.Layout
            {
                count = n,
                pos = new Vector3[LevelCount][],
                size = new float[LevelCount][],
                color = new Color[LevelCount][],
                part = new byte[LevelCount][],
                phase = new float[n],
                jitter = new[] { 0f, 0f, 0f, 0f, 0f, 0.00012f, 0.0006f },
                electronLevel = -1,
                element = elem.ToArray(),
                mineral = gmin.ToArray(),
                bonds = bonds.ToArray(),
                bondLevel = 5
            };
            for (int l = 0; l < LevelCount; l++)
            {
                L.pos[l] = new Vector3[n];
                L.size[l] = new float[n];
                L.color[l] = new Color[n];
                L.part[l] = new byte[n];
            }

            // Semillas del granito.
            var gseedP = new Vector3[420];
            var gseedK = new int[420];
            for (int s = 0; s < 420; s++)
            {
                float u = Rnd(), acc = 0f; int k = 0;
                for (; k < 5; k++) { acc += GmW[k]; if (u < acc) break; }
                gseedK[s] = Mathf.Min(k, 4);
                gseedP[s] = new Vector3((Rnd() * 2f - 1f) * 1.9f, (Rnd() * 2f - 1f) * 1.3f, (Rnd() * 2f - 1f) * 1.2f);
            }

            var order = new int[n];
            for (int i = 0; i < n; i++) order[i] = i;
            for (int i = n - 1; i > 0; i--) { int j = _rng.Next(i + 1); (order[i], order[j]) = (order[j], order[i]); }

            const float R0 = 1.6f, R2 = 1.6f, RA = 1.0f;
            Vector3 Plane(float r)
            {
                float ang = Rnd() * Mathf.PI - Mathf.PI / 2f;
                return Rnd() < 0.5f ? new Vector3(0f, Mathf.Sin(ang) * r, Mathf.Cos(ang) * r) : new Vector3(Mathf.Cos(ang) * r, Mathf.Sin(ang) * r, 0f);
            }

            for (int ii = 0; ii < n; ii++)
            {
                int i = order[ii];
                L.phase[i] = Rnd();
                Vector3 p; Color c; float sz; byte pt;

                // ---- 0 planeta
                float u = Rnd();
                if (u < 0.8f) { Vector3 d = RDir(); c = SurfCol(d, out pt); p = d * R0; sz = 0.07f; }
                else if (u < 0.93f)
                {
                    Vector3 d; int tr = 0;
                    do { d = RDir(); tr++; } while (!IsCloud(d) && tr < 40);
                    p = d * (R0 * 1.025f); float w = 0.88f + 0.12f * Rnd(); c = C(0.95f * w, 0.96f * w, w); pt = 4; sz = 0.048f;
                }
                else { Vector3 d = RDir(); p = d * (R0 * (1.05f + Rnd() * 0.04f)); c = C(0.35f, 0.6f, 1f); pt = 5; sz = 0.03f; }
                Set(L, 0, i, p, sz, c, pt);

                // ---- 1 atmosfera (corte en cuña, capas en los planos del corte)
                u = Rnd(); sz = 0.042f;
                if (ii < 10) { p = new Vector3(-1.12f + ii * 0.016f, 0.98f + ii * 0.004f, 0.62f); c = C(1f, 0.86f, 0.3f); pt = 8; sz = 0.05f; }
                else if (u < 0.12f)
                {
                    Vector3 d; do { d = RDir(); } while (InWedge(d));
                    c = SurfCol(d, out byte sp); p = d * RA; sz = 0.05f; pt = (byte)(sp == 3 ? 11 : 10);
                }
                else if (u < 0.27f) { float f = Mathf.Sqrt(Rnd()); c = LayerCol(f, out _); p = Plane(f * RA * 0.995f); pt = 12; sz = 0.04f; }
                else if (u < 0.37f)
                {
                    Vector3 d; do { d = RDir(); } while (InWedge(d));
                    p = d * (2.5f * (0.9f + 0.1f * Rnd())); c = Mul(AtmC[4], 0.7f); pt = 4; sz = 0.026f;
                }
                else
                {
                    int li = 0; float w = Rnd(), acc = 0f;
                    for (; li < 5; li++) { acc += AtmW[li]; if (w < acc) break; }
                    li = Mathf.Min(li, 4);
                    float r = AtmR0[li] + (AtmR1[li] - AtmR0[li]) * (li == 4 ? Mathf.Pow(Rnd(), 1.5f) : Rnd());
                    p = Plane(r);
                    c = Mul(AtmC[li], 0.85f + 0.15f * Rnd()); pt = (byte)li; sz = li == 4 ? 0.032f : 0.042f;
                    if (Mathf.Abs(r - 1.1f) < 0.008f || Mathf.Abs(r - 1.3f) < 0.008f || Mathf.Abs(r - 1.46f) < 0.008f || Mathf.Abs(r - 1.9f) < 0.008f) c = Mul(c, 0.55f);
                    if (li == 1 && r > 1.15f && r < 1.23f) { c = C(0.66f, 0.48f, 1f); pt = 5; }
                    if (li == 3 && Mathf.Abs(p.y) / r > 0.8f && r < 1.7f) { c = C(0.3f, 1f, 0.55f); pt = 6; sz = 0.046f; }
                    if (li == 2 && Rnd() < 0.03f) { c = C(1f, 0.7f, 0.3f); pt = 7; }
                }
                Set(L, 1, i, p, sz, c, pt);

                // ---- 2 interior
                u = Rnd();
                if (u < 0.38f)
                {
                    Vector3 d; do { d = RDir(); } while (InWedge(d));
                    c = SurfCol(d, out _); p = d * R2; pt = 5; sz = 0.07f;
                }
                else
                {
                    float f = Mathf.Sqrt(Rnd()), a = Rnd() * Mathf.PI - Mathf.PI / 2f, fx = f;
                    if (Rnd() < 0.12f) fx = 0.962f + Rnd() * 0.038f;
                    float r = fx * R2;
                    c = LayerCol(fx, out pt);
                    p = Rnd() < 0.5f ? new Vector3(0f, Mathf.Sin(a) * r, Mathf.Cos(a) * r) : new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 0f);
                    if (Mathf.Abs(fx - 0.962f) < 0.006f || Mathf.Abs(fx - 0.896f) < 0.006f || Mathf.Abs(fx - 0.546f) < 0.006f || Mathf.Abs(fx - 0.19f) < 0.006f) c = Mul(c, 0.6f);
                    sz = 0.05f;
                }
                Set(L, 2, i, p, sz, c, pt);

                // ---- 3 placas (bloque de subduccion)
                u = Rnd();
                float bx, by, bz; int cls;
                if (u < 0.3f)
                {
                    bx = (Rnd() * 2f - 1f) * BX; bz = (Rnd() * 2f - 1f) * BZ; by = TopY(bx);
                    c = TopCol(bx, out pt); cls = pt;
                }
                else
                {
                    int tries = 0;
                    do { bx = (Rnd() * 2f - 1f) * BX; by = BY0 + Rnd() * (1.05f - BY0); cls = BlockCls(bx, by); tries++; } while (cls == 6 && tries < 50);
                    float f = Rnd();
                    bz = f < 0.68f ? BZ : f < 0.8f ? -BZ : (Rnd() * 2f - 1f) * BZ;
                    if (f >= 0.8f)
                    {
                        bx = Rnd() < 0.5f ? -BX : BX; cls = BlockCls(bx, by);
                        if (cls == 6) { by = BY0 + Rnd() * 0.4f; cls = BlockCls(bx, by); }
                    }
                    c = Mul(BCol[cls], 0.88f + 0.12f * Rnd());
                }
                Set(L, 3, i, new Vector3(bx, by, bz), 0.05f, c, (byte)cls);

                // ---- 4 roca: granito
                p = RockPt();
                int best = 0; float bd2 = float.MaxValue;
                for (int s = 0; s < 420; s++) { float dd = (p - gseedP[s]).sqrMagnitude; if (dd < bd2) { bd2 = dd; best = s; } }
                int gk = gseedK[best];
                c = Mul(GmC[gk], 0.85f + 0.15f * Rnd());
                if (p.z >= 0.749f) c = Mul(c, 1.08f);
                Set(L, 4, i, p, 0.062f, c, (byte)gk);

                // ---- 5 cristales, 6 atomos (parte = elemento)
                Vector3 ce = center[i], of = offset[i];
                byte e = elem[i];
                float rs = ElementRadius[e];
                Set(L, 5, i, ce + of, rs, ElementColor[e], e);
                Set(L, 6, i, ce * 1.45f + of * 2.4f, rs * 1.8f, ElementColor[e], e);
                if (!grainKeep[grainOf[i]]) L.size[6][i] = HiddenSize;
            }

            // --- etiquetas
            var labels = new List<AppleParticles.LabelDef>();
            void Lab(int lv, string t, Vector3 refPos) => labels.Add(new AppleParticles.LabelDef(lv, t, ToLocal(refPos, lv)));
            Lab(0, "Chile", LLV(-30f, -71f, R0));
            Lab(0, "Océano Pacífico", LLV(-20f, -100f, R0));
            Lab(0, "Océano Atlántico", LLV(5f, -30f, R0));
            Lab(0, "Antártida", LLV(-80f, -60f, R0));
            Lab(1, "Troposfera  <size=70%>0–12 km</size>", LA(0.75f, 1.05f));
            Lab(1, "Estratosfera  <size=70%>12–50 km</size>", LA(0.45f, 1.26f));
            Lab(1, "Capa de ozono", new Vector3(Mathf.Cos(-0.3f) * 1.19f, Mathf.Sin(-0.3f) * 1.19f, 0f));
            Lab(1, "Mesosfera  <size=70%>50–85 km</size>", LA(0.12f, 1.4f));
            Lab(1, "Termosfera  <size=70%>85–600 km</size>", LA(-0.25f, 1.7f));
            Lab(1, "Exosfera", LA(-0.6f, 2.2f));
            Lab(1, "Aurora", new Vector3(0f, 1.55f, 0.35f));
            Lab(1, "Estación Espacial", new Vector3(-1.1f, 0.97f, 0.55f));
            Lab(2, "Corteza  <size=70%>0–35 km</size>", LA(0.75f, R2 * 0.98f));
            Lab(2, "Manto superior", new Vector3(Mathf.Cos(0.55f) * R2 * 0.93f, Mathf.Sin(0.55f) * R2 * 0.93f, 0f));
            Lab(2, "Manto inferior", LA(-0.35f, R2 * 0.72f));
            Lab(2, "Núcleo externo (líquido)", new Vector3(Mathf.Cos(-0.45f) * R2 * 0.38f, Mathf.Sin(-0.45f) * R2 * 0.38f, 0f));
            Lab(2, "Núcleo interno (sólido)", new Vector3(0.08f, 0.12f, 0.08f));
            Lab(3, "Placa de Nazca", new Vector3(-0.6f, 0.25f, BZ));
            Lab(3, "Placa Sudamericana", new Vector3(1.75f, 0.4f, BZ));
            Lab(3, "Fosa de Atacama", new Vector3(TrenchX, -0.4f, BZ));
            Lab(3, "Volcán (Andes)", new Vector3(VolX, ContSurf(VolX), 0f));
            Lab(3, "Dorsal oceánica", new Vector3(RidgeX, 0.06f, BZ));
            Lab(3, "Astenosfera", new Vector3(-0.3f, -1.0f, BZ));
            Lab(3, "Magma", new Vector3(VolX, -0.3f, BZ));
            string[] rockNames = { "Cuarzo", "Feldespato potásico", "Plagioclasa", "Biotita (mica)" };
            for (int k = 0; k < 4; k++)
            {
                int s = -1;
                for (int q = 0; q < 420 && s < 0; q++)
                    if (gseedK[q] == k && gseedP[q].z > 0.3f && Mathf.Abs(gseedP[q].x) < 1.4f && Mathf.Abs(gseedP[q].y) < 0.9f) s = q;
                if (s < 0) for (int q = 0; q < 420 && s < 0; q++) if (gseedK[q] == k) s = q;
                if (s >= 0) Lab(4, rockNames[k], new Vector3(gseedP[s].x, gseedP[s].y, 0.76f));
            }
            string[] minLabel = { "Cuarzo  SiO<sub>2</sub>", "Olivino  Mg<sub>2</sub>SiO<sub>4</sub>", "Calcita  CaCO<sub>3</sub>", "Halita  NaCl", "Hematita  Fe<sub>2</sub>O<sub>3</sub>" };
            for (int m = 0; m < mineralCount; m++)
            {
                int gi = grainList.IndexOf(m);
                if (gi >= 0) Lab(5, minLabel[m], gridC[gi] + new Vector3(0f, 0.62f, 0f));
            }
            // Atomos: una etiqueta por elemento principal, en un atomo de ese elemento del lado del jugador.
            int[] atomLabels = { 0, 1, 3, 2, 4, 6 };
            Vector3[] want = { new Vector3(-0.06f, 0.06f, -0.08f), new Vector3(0.06f, 0.06f, -0.08f), new Vector3(0.06f, -0.06f, -0.08f), new Vector3(-0.06f, -0.06f, -0.08f), new Vector3(-0.09f, 0f, -0.06f), new Vector3(0.09f, 0f, -0.06f) };
            for (int k = 0; k < atomLabels.Length; k++)
            {
                int e = atomLabels[k], bi = -1; float bd = float.MaxValue;
                for (int i = 0; i < n; i++)
                {
                    if (elem[i] != e || L.size[6][i] <= HiddenSize * 2f) continue;
                    float dd = (L.pos[6][i] - want[k]).sqrMagnitude;
                    if (dd < bd) { bd = dd; bi = i; }
                }
                if (bi >= 0) labels.Add(new AppleParticles.LabelDef(6, ElementName[e] + "  " + ElementSymbol[e], L.pos[6][bi]));
            }
            L.labels = labels.ToArray();
            return L;
        }

        private static void Shuffle<T>(List<T> list)
        {
            for (int i = list.Count - 1; i > 0; i--) { int j = _rng.Next(i + 1); (list[i], list[j]) = (list[j], list[i]); }
        }

        private static void Set(AppleParticles.Layout L, int level, int i, Vector3 refPos, float refSize, Color c, byte part)
        {
            L.part[level][i] = part;
            L.pos[level][i] = ToLocal(refPos, level);
            L.size[level][i] = refSize * LevelScale[level];
            L.color[level][i] = c;
        }
    }
}
