using TMPro;
using UnityEngine;

namespace ManzanaTierra
{
    /// <summary>
    /// Etiqueta 3D legible: fondo redondeado, texto TMP y linea fina hasta la pieza.
    /// Se orienta a la camara y se funde al aparecer/desaparecer.
    /// </summary>
    public class LabelView : MonoBehaviour
    {
        public TextMeshPro text;
        public MeshRenderer background;
        public LineRenderer line;
        public Transform anchor;
        public Vector3 offset;
        [Tooltip("0 = tamaño fijo. > 0 = la etiqueta crece con la distancia (escala por metro, minimo 1).")]
        public float growPerMeter;

        private Camera _cam;
        private MaterialPropertyBlock _mpb;
        private float _alpha;
        private float _target;
        private bool _renderersOn = true;
        private Color _textColor;
        private Color _lineColor;

        public void Init(LabelSystem system, string label, Transform anchorTransform, Vector3 localOffset)
        {
            _cam = system.cam;
            anchor = anchorTransform;
            offset = localOffset;
            _mpb = new MaterialPropertyBlock();
            _textColor = system.textColor;
            _lineColor = system.lineColor;

            var textGo = new GameObject("Text");
            textGo.transform.SetParent(transform, false);
            textGo.transform.localPosition = new Vector3(0f, 0f, -0.0015f);
            textGo.transform.localScale = Vector3.one * system.textScale;

            text = textGo.AddComponent<TextMeshPro>();
            text.font = system.content.labelFont;
            text.fontSize = system.fontSize;
            text.alignment = TextAlignmentOptions.Center;
            text.color = _textColor;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.overflowMode = TextOverflowModes.Overflow;
            text.isOrthographic = true;
            text.rectTransform.sizeDelta = new Vector2(4f, 0.9f);
            text.text = label;

            text.ForceMeshUpdate();
            Vector2 size = new Vector2(text.preferredWidth + 0.55f, text.preferredHeight + 0.38f);

            var bgGo = new GameObject("Background");
            bgGo.transform.SetParent(transform, false);
            bgGo.transform.localPosition = new Vector3(0f, 0f, 0.002f);
            bgGo.transform.localScale = new Vector3(size.x * system.textScale, size.y * system.textScale, 1f);
            var mf = bgGo.AddComponent<MeshFilter>();
            mf.sharedMesh = system.quadMesh;
            background = bgGo.AddComponent<MeshRenderer>();
            background.sharedMaterial = system.content.labelBackground;
            background.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            background.receiveShadows = false;
            background.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;

            var lineGo = new GameObject("Line");
            lineGo.transform.SetParent(transform, false);
            line = lineGo.AddComponent<LineRenderer>();
            line.sharedMaterial = system.content.line;
            line.useWorldSpace = true;
            line.positionCount = 2;
            line.widthMultiplier = system.lineWidth;
            line.alignment = LineAlignment.View;
            line.textureMode = LineTextureMode.Stretch;
            line.numCapVertices = 2;
            line.numCornerVertices = 0;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.receiveShadows = false;
            line.startColor = _lineColor;
            line.endColor = _lineColor;

            _alpha = 0f;
            _target = 0f;
            ApplyAlpha(0f);
            UpdatePose();
        }

        public void Show(bool instant = false)
        {
            _target = 1f;
            if (instant) { _alpha = 1f; ApplyAlpha(1f); }
            SetRenderers(true);
        }

        public void Hide(bool instant = false)
        {
            _target = 0f;
            if (instant) { _alpha = 0f; ApplyAlpha(0f); SetRenderers(false); }
        }

        public void SetText(string value)
        {
            if (text != null) text.text = value;
        }

        private void LateUpdate()
        {
            if (anchor == null) return;

            if (!Mathf.Approximately(_alpha, _target))
            {
                float k = 1f - Mathf.Exp(-14f * Time.deltaTime);
                _alpha = Mathf.Lerp(_alpha, _target, k);
                if (Mathf.Abs(_alpha - _target) < 0.01f) _alpha = _target;
                ApplyAlpha(_alpha);
                SetRenderers(_alpha > 0.01f);
            }

            if (_alpha <= 0.01f) return;
            UpdatePose();
        }

        private void UpdatePose()
        {
            if (anchor == null) return;
            Camera cam = _cam != null ? _cam : Camera.main;
            if (cam == null) return;

            Vector3 world = anchor.position + offset;
            transform.position = world;

            Vector3 toCam = cam.transform.position - world;
            if (toCam.sqrMagnitude > 0.0001f)
                transform.rotation = Quaternion.LookRotation(-toCam, Vector3.up);
            if (growPerMeter > 0f)
                transform.localScale = Vector3.one * Mathf.Max(1f, toCam.magnitude * growPerMeter);

            Vector3 start = anchor.position;
            Vector3 dir = world - start;
            float dist = dir.magnitude;
            if (dist > 0.02f && line != null)
            {
                line.enabled = true;
                line.SetPosition(0, start);
                line.SetPosition(1, world - dir / dist * 0.035f);
            }
            else if (line != null)
            {
                line.enabled = false;
            }
        }

        private void ApplyAlpha(float a)
        {
            if (text != null)
            {
                Color c = _textColor;
                c.a = a;
                text.color = c;
            }

            if (background != null)
            {
                background.GetPropertyBlock(_mpb);
                _mpb.SetColor("_BaseColor", new Color(1f, 1f, 1f, a * 0.92f));
                background.SetPropertyBlock(_mpb);
            }

            if (line != null)
            {
                Color lc = _lineColor;
                lc.a = a * 0.9f;
                line.startColor = lc;
                line.endColor = lc;
            }
        }

        private void SetRenderers(bool on)
        {
            if (_renderersOn == on) return;
            _renderersOn = on;
            if (text != null) text.enabled = on;
            if (background != null) background.enabled = on;
            if (line != null) line.enabled = on;
        }
    }

    /// <summary>Crea y actualiza todas las etiquetas de la experiencia.</summary>
    public class LabelSystem : MonoBehaviour
    {
        public static LabelSystem Instance { get; private set; }

        public Camera cam;
        public ContentLibrary content;
        public Color textColor = new Color(0.09f, 0.09f, 0.10f, 1f);
        public Color lineColor = new Color(0.25f, 0.25f, 0.27f, 1f);
        public float fontSize = 2.4f;
        public float textScale = 0.022f;
        public float lineWidth = 0.0022f;

        [HideInInspector] public Mesh quadMesh;

        private void Awake()
        {
            Instance = this;
            quadMesh = MeshUtil.CreateQuad();
        }

        public LabelView Create(string label, Transform anchor, Vector3 localOffset)
        {
            var go = new GameObject("Label " + label);
            var view = go.AddComponent<LabelView>();
            view.Init(this, label, anchor, localOffset);
            return view;
        }

        /// <summary>Crea un ancla vacia hija de parent, en posicion local.</summary>
        public Transform CreateAnchor(Transform parent, Vector3 localPosition, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            return go.transform;
        }
    }
}
