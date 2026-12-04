using TMPro;
using UnityEngine;

namespace ManzanaTierra
{
    /// <summary>
    /// Tarjeta de informacion pegada a un costado de la vista (como en la pantalla de un juego):
    /// muestra que es la parte de la manzana que se selecciono. Siempre se dibuja encima.
    /// </summary>
    public class SelectionCard : MonoBehaviour
    {
        public static SelectionCard Instance { get; private set; }

        [Tooltip("Distancia a los ojos (m).")]
        public float distance = 1.0f;
        [Tooltip("Grados hacia la derecha del centro de la vista.")]
        public float yaw = 24f;
        [Tooltip("Grados hacia abajo del centro de la vista.")]
        public float pitch = 2f;
        [Tooltip("Ancho del texto (m).")]
        public float width = 0.40f;
        public float fontSize = 0.40f;
        public float padding = 0.03f;
        public Color backgroundColor = new Color(0.03f, 0.04f, 0.07f, 0.88f);
        public Color accentColor = new Color(0.35f, 0.85f, 1f, 1f);

        private Transform _head, _root, _bg, _bar;
        private Mesh _bgMesh, _barMesh;
        private Material _bgMat, _barMat, _textMat;
        private TextMeshPro _text;
        private float _alpha, _target;

        public bool Showing => _target > 0f;

        public static SelectionCard Ensure()
        {
            if (Instance != null) return Instance;
            return new GameObject("TarjetaSeleccion").AddComponent<SelectionCard>();
        }

        private void Awake()
        {
            Instance = this;
            Build();
        }

        private Material MakeMat(string name, int queue)
        {
            ContentLibrary content = AppBootstrap.Content;
            Shader unlit = Shader.Find("ManzanaTierra/UnlitTransparent");
            Material m = null;
            if (content != null && content.labelBackground != null) m = new Material(content.labelBackground);
            else if (unlit != null) m = new Material(unlit);
            if (m == null) return null;
            m.name = name;
            if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", Texture2D.whiteTexture);
            if (m.HasProperty("_ZTest")) m.SetFloat("_ZTest", (float)UnityEngine.Rendering.CompareFunction.Always);
            m.renderQueue = queue;
            return m;
        }

        private Transform MeshPart(string name, Mesh mesh, Material mat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(_root, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            return go.transform;
        }

        private void Build()
        {
            _root = new GameObject("Tarjeta").transform;
            _root.SetParent(transform, false);

            _bgMesh = new Mesh { name = "TarjetaFondo" };
            _bgMat = MakeMat("TarjetaFondo", 3300);
            _bg = MeshPart("Fondo", _bgMesh, _bgMat);
            _barMesh = new Mesh { name = "TarjetaBarra" };
            _barMat = MakeMat("TarjetaBarra", 3301);
            _bar = MeshPart("Barra", _barMesh, _barMat);

            var tgo = new GameObject("Texto");
            tgo.transform.SetParent(_root, false);
            tgo.transform.localPosition = new Vector3(0f, 0f, -0.002f);
            _text = tgo.AddComponent<TextMeshPro>();
            ContentLibrary content = AppBootstrap.Content;
            if (content != null && content.labelFont != null) _text.font = content.labelFont;
            _text.fontSize = fontSize;
            _text.alignment = TextAlignmentOptions.TopLeft;
            _text.textWrappingMode = TextWrappingModes.Normal;
            _text.overflowMode = TextOverflowModes.Overflow;
            _text.rectTransform.sizeDelta = new Vector2(width, 0.1f);
            _text.rectTransform.pivot = new Vector2(0.5f, 1f);
            _textMat = new Material(_text.fontSharedMaterial) { name = "TarjetaTexto" };
            _textMat.SetFloat("unity_GUIZTestMode", (float)UnityEngine.Rendering.CompareFunction.Always);
            _textMat.renderQueue = 3302;
            _text.fontSharedMaterial = _textMat;

            _root.gameObject.SetActive(false);
        }

        /// <summary>Muestra la tarjeta con este texto (TMP rich text, sin cortes de linea manuales).</summary>
        public void Show(string text, Color accent)
        {
            accentColor = accent;
            _text.text = text;
            _text.ForceMeshUpdate();
            float h = Mathf.Max(0.05f, _text.preferredHeight);
            float w = width + padding * 2f;
            float total = h + padding * 2f;
            // El texto cuelga desde arriba; la tarjeta queda centrada en su punto de la vista.
            _text.rectTransform.localPosition = new Vector3(padding * 0.5f, total * 0.5f - padding, -0.002f);
            Subtitles.BuildRoundedRect(_bgMesh, w + padding, total, 0.025f);
            _bg.localPosition = new Vector3(padding * 0.5f, 0f, 0f);
            Subtitles.BuildRoundedRect(_barMesh, 0.012f, total - 0.03f, 0.006f);
            _bar.localPosition = new Vector3(-w * 0.5f + 0.004f, 0f, -0.001f);
            _target = 1f;
            _root.gameObject.SetActive(true);
            ApplyAlpha();
        }

        public void Hide() { _target = 0f; }

        private void LateUpdate()
        {
            _alpha = Mathf.MoveTowards(_alpha, _target, Time.deltaTime / 0.18f);
            bool visible = _alpha > 0.001f;
            if (_root.gameObject.activeSelf != visible) _root.gameObject.SetActive(visible);
            if (!visible) return;

            if (_head == null)
            {
                var input = VRInput.Instance;
                if (input != null && input.headCamera != null) _head = input.headCamera.transform;
                else if (Camera.main != null) _head = Camera.main.transform;
                if (_head == null) return;
            }
            // Pegada a la vista: a un costado, sin retraso.
            Quaternion r = _head.rotation * Quaternion.Euler(pitch, yaw, 0f);
            _root.SetPositionAndRotation(_head.position + r * Vector3.forward * distance, r);
            _root.localScale = Vector3.one * (0.92f + 0.08f * _alpha);
            ApplyAlpha();
        }

        private void ApplyAlpha()
        {
            Color c = Color.white; c.a = _alpha;
            _text.color = c;
            if (_bgMat != null) { Color b = backgroundColor; b.a *= _alpha; _bgMat.SetColor("_BaseColor", b); }
            if (_barMat != null) { Color a = accentColor; a.a *= _alpha; _barMat.SetColor("_BaseColor", a); }
        }
    }
}
