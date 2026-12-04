using UnityEngine;
using UnityEngine.Rendering;

namespace ManzanaTierra
{
    public enum AppleLevel
    {
        Whole = 0,
        Cut = 1,
        Cells = 2,
        Molecules = 3,
        Atoms = 4,
        AtomInside = 5
    }

    /// <summary>
    /// Manzana hecha de particulas (esferas dibujadas como impostores en el shader).
    /// Las mismas particulas forman todos los niveles y vuelan de una forma a la otra.
    /// Se dibujan con Graphics.DrawMeshInstanced en lotes de 1023; las matrices guardan
    /// la posicion local y el tamano, y el shader las lleva al mundo con _CloudToWorld,
    /// asi la nube sigue a la manzana (giro, balanceo) sin tocar el CPU cada frame.
    /// </summary>
    public class ParticleCloud : MonoBehaviour
    {
        private const int BatchSize = 1023;
        // Tamaño minimo: una matriz con escala 0 hace que Unity no dibuje el lote entero.
        private const float MinSize = 1e-5f;

        public Mesh mesh;
        public Material material;
        public VRInput input;
        public float morphDuration = 1.3f;
        public float handRadius = 0.10f;
        public float pushStrength = 0.035f;
        [Tooltip("true = las particulas se apartan de las manos. Apagado: la manzana no se deforma al tocarla.")]
        public bool handPush = false;
        [Tooltip("true = la manzana se queda quieta (sin vibrar ni girar electrones), p. ej. con algo seleccionado.")]
        public bool frozen;
        private float _still; // 0 = normal, 1 = quieta

        /// <summary>Vibracion (metros) por nivel: los atomos nunca estan quietos.</summary>
        private float Jit(int lvl) => _layout.jitter != null && lvl < _layout.jitter.Length ? _layout.jitter[lvl] : 0f;

        private sealed class Batch
        {
            public readonly Matrix4x4[] matrices = new Matrix4x4[BatchSize];
            public readonly Vector4[] colors = new Vector4[BatchSize];
            public MaterialPropertyBlock mpb;
            public int count;
        }

        private AppleParticles.Layout _layout;
        private Batch[] _batches;
        private Vector3[] _fromPos, _curPos;
        private float[] _fromSize, _curSize;
        private Color[] _fromCol, _curCol;
        private float _fromJitter, _curJitter;
        private int _level;
        private float _t = 1f;
        private bool _colorsDirty;

        public AppleParticles.Layout Layout => _layout;
        public AppleLevel Mode => (AppleLevel)_level;
        /// <summary>Posicion actual (espacio local) de una particula.</summary>
        public Vector3 ParticleLocal(int i) => _curPos != null ? _curPos[i] : Vector3.zero;
        public bool IsMorphing => _t < 1f || _assembling || _dispersing;
        public int LevelCount => _layout != null ? _layout.LevelCount : 0;

        // Seleccion: la parte elegida se ve normal (un poco mas grande) y el resto se apaga.
        private int _hlPart = -1;
        private float _hl, _hlTarget;
        public int HighlightedPart => _hlPart;

        /// <summary>Resalta todas las particulas de esa parte (-1 = ninguna).</summary>
        public void SetHighlight(int part)
        {
            if (part >= 0) { _hlPart = part; _hlTarget = 1f; }
            else _hlTarget = 0f;
        }

        /// <summary>Que parte es la particula i en el nivel actual.</summary>
        public int PartOf(int i) => _layout != null && _layout.part != null ? _layout.part[_level][i] : -1;

        /// <summary>
        /// Particula que toca un rayo (mundo): la mas cercana a la camara entre las que el rayo
        /// atraviesa. Si no toca ninguna, la mas cercana al rayo dentro de maxMiss metros. -1 = nada.
        /// </summary>
        public int Pick(Ray worldRay, float maxMiss)
        {
            if (_layout == null) return -1;
            Vector3 o = transform.InverseTransformPoint(worldRay.origin);
            Vector3 d = transform.InverseTransformDirection(worldRay.direction).normalized;
            float scale = Mathf.Max(1e-5f, transform.lossyScale.x);
            float miss = maxMiss / scale, minR = 0.012f / scale;
            int best = -1, near = -1; float bestT = float.MaxValue, nearD = miss * miss;
            for (int i = 0; i < _layout.count; i++)
            {
                if (_curSize[i] <= MinSize * 2f) continue;
                Vector3 v = _curPos[i] - o;
                float t = Vector3.Dot(v, d);
                if (t <= 0f) continue;
                float d2 = v.sqrMagnitude - t * t;
                float r = Mathf.Max(_curSize[i] * 0.6f, minR);
                if (d2 < r * r) { if (t < bestT) { bestT = t; best = i; } }
                else if (best < 0 && d2 < nearD) { nearD = d2; near = i; }
            }
            return best >= 0 ? best : near;
        }

        /// <summary>Particula mas cercana a un punto del mundo (dentro de radius metros). -1 = nada.</summary>
        public int PickNear(Vector3 worldPoint, float radius)
        {
            if (_layout == null) return -1;
            Vector3 q = transform.InverseTransformPoint(worldPoint);
            float r = radius / Mathf.Max(1e-5f, transform.lossyScale.x), best = r * r;
            int idx = -1;
            for (int i = 0; i < _layout.count; i++)
            {
                if (_curSize[i] <= MinSize * 2f) continue;
                float d2 = (_curPos[i] - q).sqrMagnitude;
                if (d2 < best) { best = d2; idx = i; }
            }
            return idx;
        }

        // Aparicion: las particulas llegan en espiral desde lejos y se juntan en la forma.
        private bool _assembling;
        private float _asmT, _asmDur;
        private Vector3[] _asmOff;
        private float[] _asmDelay;

        private void Awake()
        {
            if (mesh == null) mesh = MeshUtil.CreateQuad();
            // Las matrices de instancia estan en espacio local (cerca del origen): bounds
            // enormes para que Unity no descarte el lote por estar "fuera de camara".
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 1e6f);
            EnsureBuilt();
        }

        private void EnsureBuilt()
        {
            if (_layout != null) return;
            UseLayout(AppleParticles.Build());
        }

        /// <summary>Cambia las particulas por otra forma (p. ej. la Tierra). Empieza en su nivel 0.</summary>
        public void UseLayout(AppleParticles.Layout layout)
        {
            if (layout == null) return;
            _layout = layout;
            _level = 0;
            _t = 1f;
            _assembling = false;
            _dispersing = false;
            _asmOff = null;
            _hlTarget = 0f; _hl = 0f; _hlPart = -1;
            int n = _layout.count;

            _fromPos = new Vector3[n]; _curPos = new Vector3[n];
            _fromSize = new float[n]; _curSize = new float[n];
            _fromCol = new Color[n]; _curCol = new Color[n];

            int batchCount = (n + BatchSize - 1) / BatchSize;
            _batches = new Batch[batchCount];
            for (int b = 0; b < batchCount; b++)
            {
                var batch = new Batch { mpb = new MaterialPropertyBlock() };
                batch.count = Mathf.Min(BatchSize, n - b * BatchSize);
                for (int k = 0; k < batch.count; k++) batch.matrices[k] = Matrix4x4.identity;
                _batches[b] = batch;
            }

            System.Array.Copy(_layout.pos[0], _curPos, n);
            System.Array.Copy(_layout.size[0], _curSize, n);
            System.Array.Copy(_layout.color[0], _curCol, n);
            WriteAll();
        }

        /// <summary>Cambia de nivel. instant = sin animacion.</summary>
        public void SetMode(AppleLevel level, bool instant) => SetMode((int)level, instant);

        public void SetMode(int level, bool instant)
        {
            EnsureBuilt();
            _hlTarget = 0f; _hl = 0f; _hlPart = -1; // al cambiar de fase se quita la seleccion
            if (_assembling || _dispersing)
            {
                _assembling = false;
                _dispersing = false;
                System.Array.Copy(_layout.pos[_level], _curPos, _layout.count);
                System.Array.Copy(_layout.size[_level], _curSize, _layout.count);
            }
            _level = Mathf.Clamp(level, 0, _layout.LevelCount - 1);
            int n = _layout.count;

            if (instant)
            {
                System.Array.Copy(_layout.pos[_level], _curPos, n);
                System.Array.Copy(_layout.size[_level], _curSize, n);
                System.Array.Copy(_layout.color[_level], _curCol, n);
                _curJitter = Jit(_level);
                _t = 1f;
                WriteAll();
                return;
            }

            // Parte desde lo que se ve ahora (sirve aunque se interrumpa un vuelo).
            System.Array.Copy(_curPos, _fromPos, n);
            System.Array.Copy(_curSize, _fromSize, n);
            System.Array.Copy(_curCol, _fromCol, n);
            _fromJitter = _curJitter;
            _t = 0f;
        }

        /// <summary>
        /// Hace aparecer el nivel actual juntando las particulas poco a poco (sin saltos):
        /// cada una llega en espiral desde una nube grande, de abajo hacia arriba.
        /// </summary>
        public void Assemble(float duration)
        {
            EnsureBuilt();
            int n = _layout.count;
            if (_asmOff == null) { _asmOff = new Vector3[n]; _asmDelay = new float[n]; }
            var rng = new System.Random(77);
            Vector3[] to = _layout.pos[_level];
            float minY = float.MaxValue, maxY = float.MinValue, ext = 0f;
            for (int i = 0; i < n; i++) { minY = Mathf.Min(minY, to[i].y); maxY = Mathf.Max(maxY, to[i].y); ext = Mathf.Max(ext, to[i].magnitude); }
            for (int i = 0; i < n; i++)
            {
                Vector3 d = new Vector3((float)rng.NextDouble() * 2f - 1f, (float)rng.NextDouble() * 1.2f - 0.3f, (float)rng.NextDouble() * 2f - 1f);
                if (d.sqrMagnitude < 0.01f) d = Vector3.up;
                _asmOff[i] = d.normalized * (ext * (0.7f + 1.6f * (float)rng.NextDouble()));
                float h = Mathf.InverseLerp(minY, maxY, to[i].y);
                _asmDelay[i] = 0.55f * (0.55f * h + 0.45f * _layout.phase[i]);
            }
            _asmDur = Mathf.Max(0.2f, duration);
            _asmT = 0f;
            _assembling = true;
            _t = 1f;
            _curJitter = Jit(_level);
            System.Array.Copy(_layout.color[_level], _curCol, n);
            for (int i = 0; i < n; i++) { _curSize[i] = MinSize; _curPos[i] = to[i] + _asmOff[i]; }
            WriteAll();
        }

        // Desarmado: las particulas se van en espiral hacia afuera y se apagan (lo contrario de Assemble).
        private bool _dispersing;
        private Vector3[] _disFrom;
        private float[] _disSize;

        /// <summary>Las particulas se separan en espiral y desaparecen. Al terminar no se ve nada.</summary>
        public void Disperse(float duration)
        {
            EnsureBuilt();
            int n = _layout.count;
            _asmOff = new Vector3[n]; _asmDelay = new float[n];
            _disFrom = (Vector3[])_curPos.Clone();
            _disSize = (float[])_curSize.Clone();
            var rng = new System.Random(91);
            float minY = float.MaxValue, maxY = float.MinValue, ext = 0f;
            for (int i = 0; i < n; i++) { minY = Mathf.Min(minY, _curPos[i].y); maxY = Mathf.Max(maxY, _curPos[i].y); ext = Mathf.Max(ext, _curPos[i].magnitude); }
            for (int i = 0; i < n; i++)
            {
                Vector3 d = _curPos[i].sqrMagnitude > 1e-8f ? _curPos[i].normalized : Vector3.up;
                d += new Vector3((float)rng.NextDouble() - 0.5f, (float)rng.NextDouble() * 0.8f, (float)rng.NextDouble() - 0.5f);
                _asmOff[i] = d.normalized * (ext * (0.8f + 1.6f * (float)rng.NextDouble()));
                float h = Mathf.InverseLerp(maxY, minY, _curPos[i].y);
                _asmDelay[i] = 0.5f * (0.6f * h + 0.4f * _layout.phase[i]);
            }
            _asmDur = Mathf.Max(0.2f, duration);
            _asmT = 0f;
            _t = 1f;
            _assembling = false;
            _dispersing = true;
        }

        private void UpdateDisperse()
        {
            _asmT = Mathf.Min(1f, _asmT + Time.deltaTime / _asmDur);
            int n = _layout.count;
            for (int i = 0; i < n; i++)
            {
                float f = Mathf.Clamp01((_asmT - _asmDelay[i]) / 0.5f);
                float e = f * f * f; // ease in
                Vector3 off = Quaternion.AngleAxis(e * 140f, Vector3.up) * _asmOff[i] * e;
                _curPos[i] = _disFrom[i] + off;
                _curSize[i] = Mathf.Max(MinSize, _disSize[i] * (1f - Mathf.SmoothStep(0f, 1f, f)));
            }
            if (_asmT >= 1f)
            {
                _dispersing = false;
                for (int i = 0; i < n; i++) _curSize[i] = MinSize;
            }
            WriteAll();
        }

        private void UpdateAssemble()
        {
            _asmT = Mathf.Min(1f, _asmT + Time.deltaTime / _asmDur);
            Vector3[] to = _layout.pos[_level];
            float[] toSize = _layout.size[_level];
            int n = _layout.count;
            for (int i = 0; i < n; i++)
            {
                float f = Mathf.Clamp01((_asmT - _asmDelay[i]) / 0.45f);
                float e = 1f - (1f - f) * (1f - f) * (1f - f); // ease out
                float ang = (1f - e) * 140f;
                Vector3 off = Quaternion.AngleAxis(ang, Vector3.up) * _asmOff[i] * (1f - e);
                _curPos[i] = to[i] + off;
                _curSize[i] = Mathf.Max(MinSize, toSize[i] * Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(f * 2.2f)));
            }
            if (_asmT >= 1f)
            {
                _assembling = false;
                System.Array.Copy(to, _curPos, n);
                System.Array.Copy(toSize, _curSize, n);
            }
            WriteAll();
        }

        private void Update()
        {
            bool hlMoving = !Mathf.Approximately(_hl, _hlTarget);
            if (hlMoving)
            {
                _hl = Mathf.MoveTowards(_hl, _hlTarget, Time.deltaTime / 0.25f);
                if (_hl <= 0f && _hlTarget <= 0f) _hlPart = -1;
            }
            if (_assembling) { UpdateAssemble(); return; }
            if (_dispersing) { UpdateDisperse(); return; }
            _still = Mathf.MoveTowards(_still, frozen ? 1f : 0f, Time.deltaTime / 0.3f);
            if (_t >= 1f) { if (hlMoving) WriteAll(); if (!frozen) AnimateElectrons(); return; }
            _t = Mathf.Min(1f, _t + Time.deltaTime / Mathf.Max(0.05f, morphDuration));
            float f = EaseInOutCubic(_t);

            Vector3[] toPos = _layout.pos[_level];
            float[] toSize = _layout.size[_level];
            Color[] toCol = _layout.color[_level];
            int n = _layout.count;
            for (int i = 0; i < n; i++)
            {
                _curPos[i] = Vector3.LerpUnclamped(_fromPos[i], toPos[i], f);
                _curSize[i] = _fromSize[i] + (toSize[i] - _fromSize[i]) * f;
                _curCol[i] = Color.LerpUnclamped(_fromCol[i], toCol[i], f);
            }
            _curJitter = Mathf.Lerp(_fromJitter, Jit(_level), f);
            WriteAll();
        }

        /// <summary>Dentro del atomo los electrones dan vueltas alrededor del nucleo.</summary>
        private void AnimateElectrons()
        {
            if (_level != _layout.electronLevel || _layout.electrons == null) return;
            Vector3[] basePos = _layout.pos[_level];
            float time = Time.time;
            for (int k = 0; k < _layout.electrons.Length; k++)
            {
                int i = _layout.electrons[k];
                Vector3 p = Quaternion.AngleAxis(time * _layout.electronSpeed[k], _layout.electronAxis[k]) * basePos[i];
                _curPos[i] = p;
                Batch batch = _batches[i / BatchSize];
                int j = i % BatchSize;
                Matrix4x4 m = batch.matrices[j];
                m.m03 = p.x; m.m13 = p.y; m.m23 = p.z;
                batch.matrices[j] = m;
            }
        }

        private static float EaseInOutCubic(float x) =>
            x < 0.5f ? 4f * x * x * x : 1f - Mathf.Pow(-2f * x + 2f, 3f) / 2f;

        private void WriteAll()
        {
            float[] phase = _layout.phase;
            byte[] part = _layout.part != null ? _layout.part[_level] : null;
            bool hl = _hl > 0f && _hlPart >= 0 && part != null;
            for (int b = 0; b < _batches.Length; b++)
            {
                Batch batch = _batches[b];
                int start = b * BatchSize;
                for (int k = 0; k < batch.count; k++)
                {
                    int i = start + k;
                    Vector3 p = _curPos[i];
                    float s = _curSize[i];
                    Color c = _curCol[i];
                    if (hl)
                    {
                        if (part[i] == _hlPart) s *= 1f + 0.3f * _hl;
                        else
                        {
                            // Apagado y un poco transparente a la vista: gris oscuro y mas chico.
                            float g = (c.r + c.g + c.b) / 3f;
                            c = Color.Lerp(c, new Color(g, g, g) * 0.35f, 0.85f * _hl);
                            s *= 1f - 0.35f * _hl;
                        }
                    }
                    Matrix4x4 m = batch.matrices[k];
                    m.m00 = s; m.m11 = s; m.m22 = s;
                    m.m03 = p.x; m.m13 = p.y; m.m23 = p.z;
                    batch.matrices[k] = m;
                    batch.colors[k] = new Vector4(c.r, c.g, c.b, phase[i]);
                }
            }
            _colorsDirty = true;
        }

        private void LateUpdate()
        {
            if (_batches == null || material == null) return;

            Shader.SetGlobalVector("_HandL", HandVector(input != null ? input.Left : null));
            Shader.SetGlobalVector("_HandR", HandVector(input != null ? input.Right : null));
            Shader.SetGlobalFloat("_PushStrength", handPush ? pushStrength : 0f);

            Matrix4x4 toWorld = transform.localToWorldMatrix;
            for (int b = 0; b < _batches.Length; b++)
            {
                Batch batch = _batches[b];
                if (batch.count == 0) continue;
                if (_colorsDirty) batch.mpb.SetVectorArray("_Color", batch.colors);
                batch.mpb.SetMatrix("_CloudToWorld", toWorld);
                batch.mpb.SetFloat("_Jitter", _curJitter * (1f - _still));
                Graphics.DrawMeshInstanced(
                    mesh, 0, material, batch.matrices, batch.count, batch.mpb,
                    ShadowCastingMode.Off, false, gameObject.layer, null,
                    LightProbeUsage.Off);
            }
            _colorsDirty = false;
        }

        private Vector4 HandVector(HandState h)
        {
            if (h == null || !h.isTracked) return new Vector4(0f, -100f, 0f, 0.001f);
            Vector3 p = h.position;
            return new Vector4(p.x, p.y, p.z, handRadius);
        }
    }
}
