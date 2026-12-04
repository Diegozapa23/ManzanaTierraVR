using System.Collections.Generic;
using UnityEngine;

namespace ManzanaTierra
{
    /// <summary>
    /// Genera, para cada nivel, la posicion, el tamano y el color de las mismas
    /// particulas (estilo "manzana molecular"): manzana, corte, celulas, moleculas y atomos.
    /// Las formas se calculan en "unidades de referencia" (radio de la manzana ~1) y luego
    /// se pasan a metros con la escala de cada nivel. La referencia mira desde +z; en la
    /// escena el usuario mira desde -z, por eso z se invierte.
    /// </summary>
    public static class AppleParticles
    {
        public const int LevelCount = 6;

        /// <summary>Metros por unidad de referencia en cada nivel.</summary>
        public static readonly float[] LevelScale = { 0.074f, 0.066f, 0.06f, 0.055f, 0.045f, 0.036f };

        // Desde la fase 3 se muestran menos particulas para que se vean separadas (y pesa menos
        // en el Quest). Las ocultas quedan con tamano minimo: no se dibujan ni se pueden elegir.
        private const float CellFillerHide = 0.45f; // celulas: parte del relleno (vacuola, citoplasma)
        private const float MolKeep = 0.35f;        // moleculas: agua que se ve
        private const float AtomKeep = 0.16f;       // atomos: agua que se ve
        private const float OrbitalKeep = 0.6f;     // dentro del atomo: puntos de las nubes
        private const float HiddenSize = 1.5e-5f;

        public sealed class Layout
        {
            public int count;
            public Vector3[][] pos;   // [nivel][particula], metros, espacio local de la manzana
            public float[][] size;    // diametro en metros
            public Color[][] color;   // sRGB
            public float[] phase;     // 0..1, para la vibracion
            public byte[][] part;     // [nivel][particula]: que es (ver AppleParts)

            // Anclas para etiquetas (metros, espacio local).
            public Vector3 cellWall, cellVacuole, cellNucleus, cellMito, cellPlastid;

            // Nivel 5 (dentro del atomo de carbono): electrones que orbitan y anclas de etiquetas.
            public int[] electrons;        // indices de particula
            public Vector3[] electronAxis; // eje de giro de cada electron (espacio local)
            public float[] electronSpeed;  // grados por segundo
            public Vector3 atomNucleus, atomOrbital1s, atomOrbital2s, atomOrbital2p, atomElectron;

            // Generico (sirve para la manzana y la Tierra).
            public int LevelCount => pos != null ? pos.Length : 0;
            public float[] jitter;          // vibracion (m, local) por nivel
            public int electronLevel = -1;  // nivel donde giran los electrones (-1 = ninguno)
            public byte[] element;          // Tierra: elemento de cada particula (niveles de cristales/atomos)
            public byte[] mineral;          // Tierra: mineral del que viene cada particula
            public int[] bonds;             // Tierra: pares de particulas enlazadas (nivel bondLevel)
            public int bondLevel = -1;
            public LabelDef[] labels;       // Tierra: etiquetas de cada fase
        }

        public struct LabelDef
        {
            public int level; public string text; public Vector3 local;
            public LabelDef(int level, string text, Vector3 local) { this.level = level; this.text = text; this.local = local; }
        }

        // Elementos: H, O, C, N, K, P (mismos colores y radios que la referencia).
        private static readonly Color[] ElementColor =
        {
            new Color(0.93f, 0.93f, 0.93f), new Color(1f, 0.29f, 0.29f), new Color(0.54f, 0.54f, 0.54f),
            new Color(0.3f, 0.55f, 1f), new Color(0.7f, 0.42f, 1f), new Color(1f, 0.62f, 0.11f)
        };
        private static readonly float[] ElementSize = { 0.045f, 0.07f, 0.07f, 0.075f, 0.09f, 0.08f };

        private const float AngstromToRef = 0.078f;

        private struct MolDef { public string elements; public float[] xyz; }

        private static readonly MolDef Water = new MolDef
        {
            elements = "OHH",
            xyz = new[] { 0.007f, 0.398f, 0.0f, -0.767f, -0.185f, 0.0f, 0.76f, -0.213f, 0.0f }
        };

        private static readonly MolDef Glucose = new MolDef
        {
            elements = "OCCOCOCOCOCOHHHHHHHHHHHH",
            xyz = new[] { 1.916f, -2.849f, 0.135f, 1.709f, -1.533f, 0.653f, 0.897f, -0.688f, -0.342f, -0.401f, -1.273f, -0.593f, -1.469f, -0.715f, 0.156f, -1.229f, -0.887f, 1.542f, -1.671f, 0.778f, -0.191f, -2.588f, 0.946f, -1.29f, -0.35f, 1.45f, -0.591f, -0.372f, 2.85f, -0.265f, 0.827f, 0.782f, 0.111f, 2.04f, 1.469f, -0.214f, 2.477f, -3.318f, 0.775f, 1.19f, -1.636f, 1.609f, 2.691f, -1.082f, 0.829f, 1.42f, -0.743f, -1.306f, -2.379f, -1.269f, -0.099f, -1.414f, -1.828f, 1.713f, -2.125f, 1.299f, 0.66f, -2.297f, 0.348f, -2.005f, -0.2f, 1.41f, -1.677f, -1.193f, 3.204f, -0.659f, 0.708f, 0.865f, 1.198f, 1.814f, 2.421f, -0.15f }
        };

        private static readonly MolDef Fructose = new MolDef
        {
            elements = "OCCOOCCOCOCOHHHHHHHHHHHH",
            xyz = new[] { 3.237f, -0.624f, -0.132f, 2.306f, 0.336f, -0.639f, 0.971f, 0.288f, 0.145f, 1.29f, 0.131f, 1.533f, 0.316f, 1.549f, -0.064f, -0.903f, 1.666f, 0.677f, -1.906f, 0.577f, 0.292f, -2.326f, 0.725f, -1.079f, -1.274f, -0.809f, 0.426f, -2.156f, -1.805f, -0.127f, 0.063f, -0.875f, -0.324f, 0.646f, -2.17f, -0.117f, 3.977f, -0.659f, -0.763f, 2.77f, 1.322f, -0.527f, 2.143f, 0.167f, -1.709f, 2.114f, -0.402f, 1.513f, -1.316f, 2.653f, 0.441f, -0.688f, 1.647f, 1.751f, -2.812f, 0.646f, 0.903f, -2.535f, 1.667f, -1.221f, -1.13f, -1.07f, 1.481f, -2.56f, -1.374f, -0.909f, -0.124f, -0.788f, -1.401f, -0.102f, -2.799f, -0.151f }
        };

        private static System.Random _rng;
        private static float Rnd() => (float)_rng.NextDouble();

        private static Vector3 RDir()
        {
            float x, y, z, l;
            do
            {
                x = Rnd() * 2f - 1f; y = Rnd() * 2f - 1f; z = Rnd() * 2f - 1f;
                l = Mathf.Sqrt(x * x + y * y + z * z);
            } while (l > 1f || l < 0.01f);
            return new Vector3(x / l, y / l, z / l);
        }

        private static Vector3 InSphere(float r) => RDir() * (r * Mathf.Pow(Rnd(), 1f / 3f));

        // ------------------------------------------------------------ forma de manzana
        private static float Profile(float qy) =>
            1f - 0.4f * Mathf.Exp(-(1f - Mathf.Abs(qy)) * 8f) * (qy > 0f ? 1f : 0.65f);

        public static Vector3 ApplePoint(Vector3 q, float k)
        {
            float r = Profile(q.y), w = 1f + 0.13f * q.y;
            return new Vector3(q.x * r * w * k * 1.08f, q.y * r * k * 0.95f, q.z * r * w * k * 1.08f);
        }

        private static Color SkinColor(Vector3 q)
        {
            float ang = Mathf.Atan2(q.z, q.x), y = q.y;
            float st = 0.5f + 0.5f * Mathf.Sin(ang * 16f + y * 4f + Rnd() * 1.5f);
            float ao = 1f - 0.35f * Mathf.Exp(-(1f - Mathf.Abs(y)) * 6f);
            float yel = Mathf.Max(0f, -y - 0.2f) * 0.6f + (Rnd() < 0.03f ? 0.6f : 0f);
            if (Rnd() < 0.015f) return new Color(0.95f, 0.85f, 0.6f); // lenticelas
            return new Color((0.72f + 0.2f * st) * ao, (0.05f + 0.12f * st + yel * 0.5f) * ao, (0.06f + 0.03f * st) * ao);
        }

        private static Vector3 StemPoint()
        {
            float s = Rnd();
            Vector3 q = RDir();
            return new Vector3(0.022f * q.x + s * 0.07f, 0.62f + s * 0.42f, 0.022f * q.z + s * s * 0.05f);
        }

        private static Vector3 LeafPoint(out float green)
        {
            float a = Rnd(), b = Rnd() * 2f - 1f, w = Mathf.Sin(a * Mathf.PI) * 0.2f * b;
            green = 0.55f + 0.25f * (1f - Mathf.Abs(b));
            return new Vector3(0.08f + a * 0.6f, 0.9f + a * 0.22f - a * a * 0.12f + w * 0.25f, 0.06f + w);
        }

        /// <summary>Corte longitudinal: las dos mitades se abren como un libro.</summary>
        public static Vector3 CutTransform(Vector3 p, float s)
        {
            float th = s * 1.2f, c = Mathf.Cos(th), si = Mathf.Sin(th);
            return new Vector3(p.x * c + p.z * si + s * 1.15f, p.y, -p.x * si + p.z * c);
        }

        /// <summary>Unidades de referencia -> metros en el espacio local de la manzana.</summary>
        public static Vector3 ToLocal(Vector3 refPos, int level)
        {
            float k = LevelScale[level];
            return new Vector3(refPos.x * k, refPos.y * k, -refPos.z * k);
        }

        // ------------------------------------------------------------ generacion
        private struct Cell { public Vector3 c, nc; public Vector3[] mitoPos, mitoDir, plastid; }

        public static Layout Build(int seed = 1234)
        {
            _rng = new System.Random(seed);

            // --- moleculas (niveles 3 y 4): azucares grandes separados + agua + iones
            var centers = new List<Vector4>();
            var molCenter = new List<Vector3>();
            var molOffset = new List<Vector3>();
            var elem = new List<int>();
            var molKind = new List<byte>(); // AppleParts nivel 3
            var molId = new List<int>();     // a que molecula pertenece cada particula
            int molCount = 0;

            void AddMol(MolDef m, bool big, byte kind)
            {
                Vector3 c; int tries = 0; bool ok;
                do
                {
                    c = InSphere(2.0f); ok = true;
                    foreach (var q in centers)
                    {
                        if (Vector3.Distance(c, q) < q.w + (big ? 0.42f : 0.12f)) { ok = false; break; }
                    }
                    tries++;
                } while (!ok && tries < 60);
                if (big) centers.Add(new Vector4(c.x, c.y, c.z, 0.42f));
                int id = molCount++;

                Quaternion rot = Quaternion.Euler(Rnd() * 360f, Rnd() * 360f, Rnd() * 360f);
                for (int a = 0; a < m.elements.Length; a++)
                {
                    var v = new Vector3(m.xyz[a * 3], m.xyz[a * 3 + 1], m.xyz[a * 3 + 2]) * AngstromToRef;
                    molCenter.Add(c);
                    molOffset.Add(rot * v);
                    elem.Add(ElementIndex(m.elements[a]));
                    molKind.Add(kind);
                    molId.Add(id);
                }
            }

            for (int i = 0; i < 8; i++) AddMol(Fructose, true, AppleParts.MolFructose);
            for (int i = 0; i < 6; i++) AddMol(Glucose, true, AppleParts.MolGlucose);
            const int ions = 60;
            const int total = 20460; // 20 lotes de 1023: mas particulas = mas detalle
            int waters = (total - molCenter.Count - ions) / 3;
            for (int i = 0; i < waters; i++) AddMol(Water, false, AppleParts.MolWater);
            for (int i = 0; i < ions; i++)
            {
                float u = Rnd();
                int e = u < 0.67f ? 4 : u < 0.87f ? 3 : 5;
                molCenter.Add(InSphere(2.0f));
                molOffset.Add(Vector3.zero);
                elem.Add(e);
                molKind.Add(e == 4 ? AppleParts.MolPotassium : e == 3 ? AppleParts.MolNitrate : AppleParts.MolPhosphate);
                molId.Add(molCount++);
            }

            int n = molCenter.Count;
            var L = new Layout
            {
                count = n,
                pos = new Vector3[LevelCount][],
                size = new float[LevelCount][],
                color = new Color[LevelCount][],
                part = new byte[LevelCount][],
                phase = new float[n],
                jitter = new[] { 0f, 0f, 0f, 0.0004f, 0.0012f, 0.0009f },
                electronLevel = (int)AppleLevel.AtomInside
            };
            for (int l = 0; l < LevelCount; l++)
            {
                L.pos[l] = new Vector3[n];
                L.size[l] = new float[n];
                L.color[l] = new Color[n];
                L.part[l] = new byte[n];
            }

            // Orden aleatorio: al cambiar de nivel cada particula vuela a otro sitio.
            var order = new int[n];
            for (int i = 0; i < n; i++) order[i] = i;
            for (int i = n - 1; i > 0; i--) { int j = _rng.Next(i + 1); (order[i], order[j]) = (order[j], order[i]); }

            // --- celulas
            var cells = new List<Cell>();
            for (int x = -2; x <= 2; x++)
            for (int y = -2; y <= 2; y++)
            for (int z = -2; z <= 2; z++)
            {
                var c = new Vector3(x * 0.9f + (y % 2) * 0.45f + (Rnd() - 0.5f) * 0.08f,
                                    y * 0.84f + (Rnd() - 0.5f) * 0.08f,
                                    z * 0.9f + (Rnd() - 0.5f) * 0.08f);
                if (c.magnitude >= 1.6f) continue;
                Vector3 nd; do { nd = RDir(); } while (nd.z < 0.35f);
                var cell = new Cell
                {
                    c = c, nc = c + nd * 0.32f,
                    mitoPos = new Vector3[4], mitoDir = new Vector3[4], plastid = new Vector3[3]
                };
                for (int j = 0; j < 4; j++) { cell.mitoPos[j] = c + RDir() * 0.335f; cell.mitoDir[j] = RDir(); }
                for (int j = 0; j < 3; j++) cell.plastid[j] = c + RDir() * 0.33f;
                cells.Add(cell);
            }
            const float RC = 0.42f;
            Cell focus = cells[0];
            float Front(Cell cl) => cl.c.z - Mathf.Abs(cl.c.x) - Mathf.Abs(cl.c.y);
            foreach (var cl in cells) if (Front(cl) > Front(focus)) focus = cl;

            L.cellWall = ToLocal(focus.c + Vector3.up * RC, 2);
            L.cellVacuole = ToLocal(focus.c + new Vector3(-0.55f, -0.45f, 0.7f).normalized * 0.27f, 2);
            L.cellNucleus = ToLocal(focus.nc, 2);
            L.cellMito = ToLocal(focus.mitoPos[0], 2);
            L.cellPlastid = ToLocal(focus.plastid[0], 2);

            // --- atomo de carbono (nivel 5): 6 protones + 6 neutrones juntos en el nucleo
            const float NucR = 0.36f, NucSep = 0.27f;
            var nucleons = new List<Vector3>();
            for (int tries = 0; nucleons.Count < 12 && tries < 5000; tries++)
            {
                Vector3 q = InSphere(NucR);
                bool ok = true;
                foreach (var o in nucleons) if (Vector3.Distance(q, o) < NucSep) { ok = false; break; }
                if (ok) nucleons.Add(q);
            }
            while (nucleons.Count < 12) nucleons.Add(InSphere(NucR));
            L.electrons = new int[6];
            L.electronAxis = new Vector3[6];
            L.electronSpeed = new float[6];
            L.atomNucleus = ToLocal(new Vector3(0f, 0.36f, 0f), 5);
            L.atomOrbital1s = ToLocal(new Vector3(0.36f, -0.34f, 0.2f), 5);
            L.atomOrbital2p = ToLocal(new Vector3(0f, 1.5f, 0f), 5);
            L.atomOrbital2s = ToLocal(new Vector3(-1.3f, -1.1f, 0.6f), 5);

            for (int ii = 0; ii < n; ii++)
            {
                int i = order[ii];
                L.phase[i] = Rnd();

                // ---- nivel 0: manzana entera
                Vector3 p; Color c; float sz = 0.06f; byte pt;
                float u = Rnd();
                if (u < 0.012f) { p = StemPoint(); c = new Color(0.36f + 0.1f * Rnd(), 0.22f, 0.1f); sz = 0.045f; pt = 2; }
                else if (u < 0.04f) { p = LeafPoint(out float g); c = new Color(0.18f, g, 0.15f); sz = 0.045f; pt = 3; }
                else
                {
                    bool surf = Rnd() < 0.86f;
                    Vector3 q = RDir();
                    p = ApplePoint(q, surf ? 1f : Mathf.Pow(Rnd(), 1f / 3f) * 0.96f);
                    if (surf) { c = SkinColor(q); pt = 0; }
                    else { float v = 0.9f + 0.1f * Rnd(); c = new Color(0.97f * v, 0.9f * v, 0.68f * v); pt = 1; }
                }
                Set(L, 0, i, p, sz, c, pt);

                // ---- nivel 1: corte longitudinal
                float s = Rnd() < 0.5f ? -1f : 1f;
                u = Rnd(); sz = 0.06f;
                if (u < 0.012f) { p = CutTransform(StemPoint(), -1f); c = new Color(0.4f, 0.24f, 0.1f); sz = 0.045f; pt = 2; }
                else if (u < 0.035f) { p = CutTransform(LeafPoint(out float g), -1f); c = new Color(0.18f, g, 0.15f); sz = 0.045f; pt = 3; }
                else if (u < 0.53f)
                {
                    Vector3 q = RDir(); q.x = s * Mathf.Abs(q.x);
                    p = CutTransform(ApplePoint(q, 1f), s); c = SkinColor(q); sz = 0.058f; pt = 0;
                }
                else
                {
                    float a = Rnd() * Mathf.PI * 2f, qy = Mathf.Cos(a), qz = Mathf.Sin(a), rho = Mathf.Sqrt(Rnd());
                    float r = Profile(qy), w = 1f + 0.13f * qy;
                    float Y = qy * r * 0.95f * rho, Z = qz * r * w * 1.08f * rho;
                    float v = 0.92f + 0.08f * Rnd();
                    float sd = Mathf.Abs(Z) - 0.17f;
                    float seedF = Sq(sd / 0.055f) + Sq((Y - 0.03f) / 0.12f);
                    float loc = Sq(sd / 0.085f) + Sq((Y - 0.03f) / 0.17f);
                    float core = Sq(Z / 0.33f) + Sq(Y / 0.42f);
                    float vb = Mathf.Abs(Sq(Z / 0.6f) + Sq((Y + 0.02f) / 0.62f) - 1f);
                    if (rho > 0.968f) { c = new Color(0.75f, 0.08f, 0.08f); pt = 0; }
                    else if (seedF < 1f) { float e = seedF > 0.6f ? 0.55f : 1f; c = new Color(0.32f / e * 0.9f, 0.17f / e * 0.8f, 0.08f); sz = 0.055f; pt = 4; }
                    else if (loc < 1f) { c = new Color(0.93f * v, 0.95f * v, 0.86f * v); pt = 5; }
                    else if (Mathf.Abs(Z) < 0.035f && Y > 0.32f) { c = new Color(0.8f, 0.75f, 0.55f); pt = 6; }
                    else if (core < 1f) { c = new Color(0.86f * v, 0.9f * v, 0.62f * v); pt = 7; }
                    else if (vb < 0.05f && Rnd() < 0.75f) { c = new Color(0.55f, 0.72f, 0.3f); sz = 0.055f; pt = 8; }
                    else { c = new Color(0.98f * v, 0.92f * v, 0.7f * v); pt = 1; }
                    p = CutTransform(new Vector3(s * 0.004f, Y, Z), s);
                }
                Set(L, 1, i, p, sz, c, pt);

                // ---- nivel 2: celulas
                Cell cl = cells[ii % cells.Count];
                u = Rnd();
                if (u < 0.4f)
                {
                    Vector3 d; do { d = RDir(); } while (d.z > 0.4f); // pared abierta hacia el usuario
                    float bx = 1f / Mathf.Pow(Pow4(d.x) + Pow4(d.y) + Pow4(d.z), 0.25f) * 0.82f;
                    p = cl.c + d * (RC * Mathf.Min(1.15f, bx));
                    float t = 0.82f + 0.18f * Rnd();
                    c = new Color(0.48f * t, 0.78f * t, 0.34f * t); sz = 0.046f; pt = 0;
                }
                else if (u < 0.62f) { p = cl.c + RDir() * 0.27f; c = new Color(0.5f, 0.74f, 0.98f); sz = 0.03f; pt = 1; }
                else if (u < 0.69f) { p = cl.nc + RDir() * 0.075f; c = new Color(0.62f, 0.36f, 0.88f); sz = 0.036f; pt = 2; }
                else if (u < 0.7f) { p = cl.nc + RDir() * (0.03f * Mathf.Pow(Rnd(), 1f / 3f)); c = new Color(0.35f, 0.12f, 0.55f); sz = 0.03f; pt = 3; }
                else if (u < 0.78f)
                {
                    int m = (int)(Rnd() * 4f) & 3;
                    p = cl.mitoPos[m] + cl.mitoDir[m] * ((Rnd() - 0.5f) * 0.1f) + RDir() * 0.02f;
                    c = new Color(1f, 0.58f, 0.18f); sz = 0.026f; pt = 4;
                }
                else if (u < 0.84f)
                {
                    p = cl.plastid[Mathf.Min(2, (int)(Rnd() * 3f))] + RDir() * 0.04f;
                    c = Rnd() < 0.35f ? new Color(0.96f, 0.96f, 0.9f) : new Color(0.7f, 0.85f, 0.45f); sz = 0.024f; pt = 5;
                }
                else { p = cl.c + RDir() * (0.29f + Rnd() * 0.09f); c = new Color(0.68f, 0.76f, 0.5f); sz = 0.02f; pt = 6; }
                Set(L, 2, i, p, sz, c, pt);

                // ---- niveles 3 y 4: moleculas y atomos
                Vector3 ce = molCenter[i], of = molOffset[i];
                int el = elem[i];
                Set(L, 3, i, ce + of, ElementSize[el], ElementColor[el], molKind[i]);
                Set(L, 4, i, ce * 1.5f + of * 2.0f, ElementSize[el] * 1.35f, ElementColor[el], (byte)el);

                // ---- nivel 5: dentro del atomo de carbono (nucleo, electrones y nubes de orbitales)
                if (ii < 12)
                {
                    bool neutron = (ii & 1) == 1;
                    Set(L, 5, i, nucleons[ii], 0.38f, neutron ? new Color(0.62f, 0.64f, 0.7f) : new Color(1f, 0.25f, 0.25f), (byte)(neutron ? 1 : 0));
                }
                else if (ii < 18)
                {
                    // 2 electrones en la capa 1 (cerca) y 4 en la capa 2 (lejos), girando.
                    int k = ii - 12;
                    float r = k < 2 ? 0.55f + 0.1f * Rnd() : 1.25f + 0.35f * Rnd();
                    Vector3 axis = RDir();
                    Vector3 perp = Vector3.Cross(axis, RDir()).normalized;
                    L.electrons[k] = i;
                    L.electronAxis[k] = ToLocal(axis, 5).normalized;
                    L.electronSpeed[k] = (k < 2 ? 120f : 70f) * (0.8f + 0.4f * Rnd()) * (Rnd() < 0.5f ? -1f : 1f);
                    Set(L, 5, i, perp * r, 0.2f, new Color(1f, 0.86f, 0.2f), 2);
                    if (k == 2) L.atomElectron = ToLocal(perp * r, 5);
                }
                else
                {
                    float b = 0.6f + 0.4f * Rnd();
                    u = Rnd();
                    if (u < 0.22f) { p = RDir() * CloudR(() => GammaR(3, 0.16f)); c = new Color(0.35f * b, 0.85f * b, b); pt = 3; }
                    else if (u < 0.5f) { p = RDir() * CloudR(S2); c = new Color(0.3f * b, 0.48f * b, b); pt = 4; }
                    else { p = PDir(Rnd() < 0.5f ? 0 : 1) * CloudR(() => GammaR(5, 0.26f)); c = new Color(0.72f * b, 0.42f * b, b); pt = 5; }
                    Set(L, 5, i, p, 0.042f, c, pt);
                }
            }

            // --- menos particulas desde la fase 3 (moleculas de agua enteras, no atomos sueltos)
            var molR = new float[molCount];
            for (int k = 0; k < molCount; k++) molR[k] = Rnd();
            for (int i = 0; i < n; i++)
            {
                byte p2 = L.part[2][i];
                if ((p2 == 1 || p2 == 6) && Rnd() < CellFillerHide) L.size[2][i] = HiddenSize;
                if (molKind[i] == AppleParts.MolWater)
                {
                    float r = molR[molId[i]];
                    if (r > MolKeep) L.size[3][i] = HiddenSize;
                    if (r > AtomKeep) L.size[4][i] = HiddenSize;
                }
                if (L.part[5][i] >= 3 && Rnd() > OrbitalKeep) L.size[5][i] = HiddenSize;
            }

            return L;
        }

        private static void Set(Layout L, int level, int i, Vector3 refPos, float refSize, Color c, byte part)
        {
            L.part[level][i] = part;
            L.pos[level][i] = ToLocal(refPos, level);
            L.size[level][i] = refSize * LevelScale[level];
            L.color[level][i] = c;
        }

        // Distribuciones de los orbitales (como la referencia manzana_molecular.html).
        private static float GammaR(int k, float a)
        {
            float pr = 1f;
            for (int i = 0; i < k; i++) pr *= Mathf.Max(1e-6f, Rnd());
            return -a * Mathf.Log(pr);
        }

        private const float A2 = 0.26f;
        private static float F2(float r) => r * r * Sq(2f - r / A2) * Mathf.Exp(-r / A2);
        private static float _f2Max = -1f;

        private static float S2()
        {
            if (_f2Max < 0f) { _f2Max = 0f; for (float r = 0f; r < 4f; r += 0.01f) _f2Max = Mathf.Max(_f2Max, F2(r)); }
            for (int t = 0; t < 1000; t++) { float r = Rnd() * 4f; if (Rnd() * _f2Max < F2(r)) return r; }
            return 1f;
        }

        private static float CloudR(System.Func<float> g)
        {
            for (int t = 0; t < 100; t++) { float r = g(); if (r > 0.4f) return r; }
            return 0.5f;
        }

        private static Vector3 PDir(int ax)
        {
            for (int t = 0; t < 1000; t++)
            {
                Vector3 d = RDir();
                float c = d[ax] * d[ax];
                if (Rnd() < c * c) return d;
            }
            return ax == 0 ? Vector3.right : Vector3.up;
        }

        private static float Sq(float x) => x * x;
        private static float Pow4(float x) { x *= x; return x * x; }

        private static int ElementIndex(char e)
        {
            switch (e)
            {
                case 'H': return 0;
                case 'O': return 1;
                case 'C': return 2;
                case 'N': return 3;
                case 'K': return 4;
                default: return 5;
            }
        }
    }
}
