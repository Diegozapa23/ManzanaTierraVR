using System;
using TMPro;
using UnityEngine;

namespace ManzanaTierra
{
    /// <summary>Una linea de subtitulo: se ve entre start y end (segundos del audio).</summary>
    [Serializable]
    public struct SubtitleCue
    {
        public float start;
        public float end;
        public string text;

        public SubtitleCue(float start, float end, string text)
        {
            this.start = start;
            this.end = end;
            this.text = text;
        }
    }

    /// <summary>
    /// Subtitulos pensados para VR: el texto flota en el mundo, un poco por debajo de la mirada,
    /// y sigue la cabeza con retraso suave (nunca pegado a la cara). Se dibuja por encima de todo
    /// (las manos de la intro no lo tapan). Va sincronizado con el tiempo del AudioSource.
    /// </summary>
    [DefaultExecutionOrder(200)] // despues de mover la cabeza y el cuerpo
    public class Subtitles : MonoBehaviour
    {
        public static Subtitles Instance { get; private set; }

        [Tooltip("Distancia del texto a los ojos (m).")]
        public float distance = 1.3f;
        [Tooltip("Grados por debajo del centro de la mirada.")]
        public float downAngle = 15f;
        [Tooltip("Tamaño de letra (unidades de TextMeshPro en el mundo).")]
        public float fontSize = 0.75f;
        [Tooltip("Rapidez con la que el texto sigue la cabeza.")]
        public float followSpeed = 5f;
        [Header("Pegados a la vista (como en la pantalla de un video)")]
        [Tooltip("true = el subtitulo va fijo en la parte de abajo de la vista, sin retraso.")]
        public bool lockToView = true;
        [Tooltip("Distancia a los ojos cuando va pegado a la vista (m).")]
        public float viewDistance = 1.0f;
        [Tooltip("Grados por debajo del centro de la vista cuando va pegado (se usa el mayor con downAngle).")]
        public float viewDownAngle = 18f;
        [Tooltip("Tamaño de letra cuando va pegado a la vista.")]
        public float viewFontSize = 0.5f;
        public Color textColor = Color.white;
        public Color backgroundColor = new Color(0.03f, 0.035f, 0.05f, 0.9f);
        [Tooltip("false = estilo pelicula: sin fondo, letras blancas con contorno y sombra negra.")]
        public bool showBackground = false;
        [Tooltip("Grosor del contorno negro de las letras (estilo pelicula).")]
        public float outlineWidth = 0.32f;

        private const float BasePadX = 0.06f, BasePadY = 0.035f, BaseCorner = 0.045f, BaseMaxWidth = 1.2f;
        // Margenes y ancho proporcionales al tamaño de letra.
        private float K => lockToView ? viewFontSize / 0.75f : fontSize / 0.75f;
        private float PadX => BasePadX * K;
        private float PadY => BasePadY * K;
        private float Corner => BaseCorner * K;
        private float MaxWidth => BaseMaxWidth * K * (lockToView ? 1.15f : 1f);
        private const float FadeTime = 0.15f;

        private Transform _head;
        private Transform _root;
        private TextMeshPro _text;
        private MeshFilter _bgFilter;
        private Mesh _bgMesh;
        private Material _bgMat, _textMat;

        private AudioSource _source;
        private SubtitleCue[] _cues;
        private float _manualUntil = -1f;
        private string _shown;
        private float _alpha;
        private bool _snapNext = true;

        /// <summary>Crea el sistema si aun no existe.</summary>
        public static Subtitles Ensure()
        {
            if (Instance != null) return Instance;
            return new GameObject("Subtitulos").AddComponent<Subtitles>();
        }

        /// <summary>Muestra los subtitulos de un audio, sincronizados con su reproduccion.</summary>
        public void Play(AudioSource source, SubtitleCue[] cues)
        {
            _source = source;
            _cues = cues;
            _manualUntil = -1f;
        }

        /// <summary>Muestra un texto suelto durante unos segundos.</summary>
        public void Show(string text, float seconds)
        {
            _source = null;
            _cues = new[] { new SubtitleCue(0f, seconds, text) };
            _manualUntil = Time.unscaledTime + seconds;
            _manualStart = Time.unscaledTime;
        }

        private float _manualStart;

        public void Stop()
        {
            _source = null;
            _cues = null;
            _manualUntil = -1f;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            Build();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (_bgMat != null) Destroy(_bgMat);
            if (_textMat != null) Destroy(_textMat);
            if (_bgMesh != null) Destroy(_bgMesh);
        }

        private void Build()
        {
            _root = new GameObject("Panel").transform;
            _root.SetParent(transform, false);

            // Fondo: rectangulo redondeado generado a la medida del texto.
            var bg = new GameObject("Fondo");
            bg.transform.SetParent(_root, false);
            _bgFilter = bg.AddComponent<MeshFilter>();
            _bgMesh = new Mesh { name = "SubtituloFondo" };
            _bgMesh.MarkDynamic();
            _bgFilter.sharedMesh = _bgMesh;
            var mr = bg.AddComponent<MeshRenderer>();
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            Shader unlit = Shader.Find("ManzanaTierra/UnlitTransparent");
            ContentLibrary content = AppBootstrap.Content;
            if (content != null && content.labelBackground != null) _bgMat = new Material(content.labelBackground);
            else if (unlit != null) _bgMat = new Material(unlit);
            if (_bgMat != null)
            {
                _bgMat.name = "SubtituloFondo";
                if (_bgMat.HasProperty("_BaseMap")) _bgMat.SetTexture("_BaseMap", Texture2D.whiteTexture);
                if (_bgMat.HasProperty("_ZTest")) _bgMat.SetFloat("_ZTest", (float)UnityEngine.Rendering.CompareFunction.Always);
                _bgMat.renderQueue = 3200;
                mr.sharedMaterial = _bgMat;
            }

            // Texto.
            var tgo = new GameObject("Texto");
            tgo.transform.SetParent(_root, false);
            tgo.transform.localPosition = new Vector3(0f, 0f, -0.002f);
            _text = tgo.AddComponent<TextMeshPro>();
            if (content != null && content.labelFont != null) _text.font = content.labelFont;
            _text.fontSize = lockToView ? viewFontSize : fontSize;
            _text.fontStyle = FontStyles.Bold;
            _text.alignment = TextAlignmentOptions.CenterGeoAligned; // centrado por la forma real de las letras
            _text.textWrappingMode = TextWrappingModes.Normal;
            _text.overflowMode = TextOverflowModes.Overflow;
            _text.rectTransform.sizeDelta = new Vector2(MaxWidth, 0.3f);
            _text.text = string.Empty;
            _textMat = new Material(_text.fontSharedMaterial) { name = "SubtituloTexto" };
            // Siempre por encima: las manos o la manzana no tapan el subtitulo.
            // (el shader movil de TMP usa ZTest [unity_GUIZTestMode] sin declararla: se fija igual)
            _textMat.SetFloat("unity_GUIZTestMode", (float)UnityEngine.Rendering.CompareFunction.Always);
            _textMat.renderQueue = 3201;
            if (!showBackground)
            {
                // Estilo pelicula: contorno negro y una sombra suave para leerse sobre cualquier fondo.
                _textMat.SetFloat("_OutlineWidth", outlineWidth);
                _textMat.SetColor("_OutlineColor", Color.black);
                _textMat.EnableKeyword("UNDERLAY_ON");
                // Sombra ancha y suave alrededor: se lee aunque detras este todo blanco.
                _textMat.SetColor("_UnderlayColor", new Color(0f, 0f, 0f, 0.9f));
                _textMat.SetFloat("_UnderlayOffsetX", 0.35f);
                _textMat.SetFloat("_UnderlayOffsetY", -0.35f);
                _textMat.SetFloat("_UnderlayDilate", 0.9f);
                _textMat.SetFloat("_UnderlaySoftness", 0.6f);
                mr.enabled = false;
            }
            _text.fontSharedMaterial = _textMat;
            _text.fontStyle = FontStyles.Bold;

            _root.gameObject.SetActive(false);
        }

        private void LateUpdate()
        {
            if (_head == null)
            {
                VRInput input = VRInput.Instance;
                if (input != null && input.headCamera != null) _head = input.headCamera.transform;
                else if (Camera.main != null) _head = Camera.main.transform;
                if (_head == null) return;
            }

            string wanted = CurrentText();
            // Con un menu abierto (pausa) el subtitulo no estorba.
            if (GameMenu.Blocking) wanted = null;

            float dt = Time.unscaledDeltaTime;
            if (!string.IsNullOrEmpty(wanted) && wanted != _shown)
            {
                if (_shown == null || _alpha <= 0.01f) SetText(wanted);
                else _alpha = Mathf.MoveTowards(_alpha, 0f, dt / FadeTime); // cruce rapido entre lineas
                if (_alpha <= 0.01f) SetText(wanted);
            }
            else
            {
                float target = string.IsNullOrEmpty(wanted) ? 0f : 1f;
                _alpha = Mathf.MoveTowards(_alpha, target, dt / FadeTime);
                if (_alpha <= 0f && string.IsNullOrEmpty(wanted)) _shown = null;
            }

            bool visible = _alpha > 0.001f && _shown != null;
            if (_root.gameObject.activeSelf != visible) _root.gameObject.SetActive(visible);
            if (!visible) { _snapNext = true; return; }

            ApplyAlpha();
            FollowHead(dt);
        }

        private string CurrentText()
        {
            if (_cues == null) return null;
            float t;
            if (_source != null)
            {
                if (!_source.isPlaying) { _cues = null; _source = null; return null; }
                t = _source.time;
            }
            else
            {
                if (Time.unscaledTime > _manualUntil) { _cues = null; return null; }
                t = Time.unscaledTime - _manualStart;
            }
            for (int i = 0; i < _cues.Length; i++)
                if (t >= _cues[i].start && t < _cues[i].end) return _cues[i].text;
            return null;
        }

        private void SetText(string text)
        {
            _shown = text;
            _text.text = text;
            Vector2 size = _text.GetPreferredValues(text, MaxWidth, 0f);
            float w = Mathf.Min(size.x, MaxWidth) + PadX * 2f;
            float h = size.y + PadY * 2f;
            _text.rectTransform.sizeDelta = new Vector2(MaxWidth, size.y + 0.02f);
            BuildRoundedRect(_bgMesh, w, h, Corner);
        }

        private void ApplyAlpha()
        {
            Color tc = textColor; tc.a *= _alpha;
            _text.color = tc;
            if (_bgMat != null && _bgMat.HasProperty("_BaseColor"))
            {
                Color bc = backgroundColor; bc.a *= _alpha;
                _bgMat.SetColor("_BaseColor", bc);
            }
        }

        private void FollowHead(float dt)
        {
            if (lockToView)
            {
                // Fijo en la vista: abajo y al centro, gira con la cabeza (sin retraso).
                // Pegado a la vista siempre a viewDownAngle: mas abajo queda en el borde borroso del lente.
                Quaternion tilt = Quaternion.Euler(viewDownAngle, 0f, 0f);
                Quaternion r = _head.rotation * tilt;
                _root.SetPositionAndRotation(_head.position + r * Vector3.forward * viewDistance, r);
                return;
            }

            // Direccion de la mirada sin balanceo lateral, inclinada un poco hacia abajo.
            Vector3 fwd = _head.forward;
            Vector3 flat = new Vector3(fwd.x, 0f, fwd.z);
            if (flat.sqrMagnitude < 1e-4f) flat = Vector3.ProjectOnPlane(_head.up * -Mathf.Sign(fwd.y), Vector3.up);
            if (flat.sqrMagnitude < 1e-4f) flat = Vector3.forward;
            flat.Normalize();
            float pitch = Mathf.Asin(Mathf.Clamp(fwd.y, -1f, 1f)) * Mathf.Rad2Deg - downAngle;
            pitch = Mathf.Clamp(pitch, -75f, 60f);
            Vector3 right = Vector3.Cross(Vector3.up, flat);
            Vector3 dir = Quaternion.AngleAxis(-pitch, right) * flat;

            Vector3 pos = _head.position + dir * distance;
            Quaternion rot = Quaternion.LookRotation(dir, Vector3.up);

            if (_snapNext)
            {
                _root.SetPositionAndRotation(pos, rot);
                _snapNext = false;
                return;
            }
            float k = 1f - Mathf.Exp(-dt * followSpeed);
            _root.SetPositionAndRotation(Vector3.Lerp(_root.position, pos, k), Quaternion.Slerp(_root.rotation, rot, k));
        }

        /// <summary>Rectangulo de esquinas redondeadas centrado en el origen (abanico desde el centro).</summary>
        internal static void BuildRoundedRect(Mesh mesh, float w, float h, float r)
        {
            const int seg = 6;
            r = Mathf.Min(r, Mathf.Min(w, h) * 0.5f);
            float hx = w * 0.5f - r, hy = h * 0.5f - r;
            var verts = new Vector3[1 + 4 * (seg + 1)];
            var uvs = new Vector2[verts.Length];
            verts[0] = Vector3.zero;
            int n = 1;
            Vector2[] centers = { new Vector2(hx, hy), new Vector2(-hx, hy), new Vector2(-hx, -hy), new Vector2(hx, -hy) };
            for (int c = 0; c < 4; c++)
            {
                for (int i = 0; i <= seg; i++)
                {
                    float a = (c * 90f + i * 90f / seg) * Mathf.Deg2Rad;
                    verts[n++] = new Vector3(centers[c].x + Mathf.Cos(a) * r, centers[c].y + Mathf.Sin(a) * r, 0f);
                }
            }
            for (int i = 0; i < verts.Length; i++) uvs[i] = new Vector2(0.5f, 0.5f);

            int ring = verts.Length - 1;
            var tris = new int[ring * 3];
            for (int i = 0; i < ring; i++)
            {
                tris[i * 3] = 0;
                tris[i * 3 + 1] = 1 + (i + 1) % ring;
                tris[i * 3 + 2] = 1 + i;
            }

            mesh.Clear();
            mesh.vertices = verts;
            mesh.uv = uvs;
            var cols = new Color32[verts.Length];
            for (int i = 0; i < cols.Length; i++) cols[i] = new Color32(255, 255, 255, 255);
            mesh.colors32 = cols;
            mesh.triangles = tris;
            mesh.RecalculateBounds();
        }
    }
}
