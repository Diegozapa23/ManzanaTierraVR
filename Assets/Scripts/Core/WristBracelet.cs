using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ManzanaTierra
{
    /// <summary>
    /// Brazalete en el antebrazo izquierdo para pasar la manzana de fase:
    /// boton "&lt;" = fase anterior, boton "&gt;" = fase siguiente, y una pantallita con la fase.
    /// Se pulsa tocando el boton con el indice derecho (mano o punta del mando) o con el
    /// gatillo derecho estando encima. Sigue al mando / mano izquierda (el cuerpo del avatar
    /// se oculta despues de la intro) y la pantalla gira alrededor del brazo para mirar a los ojos.
    /// </summary>
    [DefaultExecutionOrder(1000)]
    public class WristBracelet : MonoBehaviour
    {
        public AppleExperience apple;
        public VRInput input;
        public ContentLibrary content;

        [Tooltip("Distancia del mando / mano hacia el codo donde va el brazalete.")]
        public float backFromHand = 0.10f;
        public float bandRadius = 0.042f;
        public float pokeRadius = 0.022f;
        public float triggerRadius = 0.05f;

        private Transform _visual, _panel;
        // 0 = < (anterior), 1 = > (siguiente), 2 = ✓ (empezar las preguntas; solo aparece cuando se puede).
        private const int ButtonCount = 3, CheckButton = 2;
        private Transform[] _buttons = new Transform[ButtonCount];
        private Renderer[] _buttonR = new Renderer[ButtonCount];
        private Transform[] _icons = new Transform[ButtonCount];
        private Color[] _buttonColor = { new Color(1f, 0.55f, 0.2f), new Color(0.3f, 0.9f, 0.45f), new Color(0.25f, 0.6f, 1f) };
        private float[] _pressT = new float[ButtonCount];
        private bool[] _inside = new bool[ButtonCount];
        private Transform _checkRoot;
        private bool _error;
        private bool _prevTrigger;
        private float _cooldown;
        private TextMeshPro _phaseText, _countText;
        private Renderer _screenR;
        private Renderer[] _glowR = new Renderer[2];
        private Color _screenColor = new Color(0.04f, 0.09f, 0.16f), _glowColor = new Color(0.35f, 0.85f, 1f);
        // Resaltado (cuando el villano explica cada parte): 0 = <, 1 = >, 2 = pantalla, 3 = todo, 4 = ✓.
        private readonly float[] _highlight = new float[5];

        public const int PartPrev = 0, PartNext = 1, PartScreen = 2, PartAll = 3, PartCheck = 4;
        private static int HighlightOf(int button) => button == CheckButton ? PartCheck : button;

        /// <summary>Hace parpadear una parte del brazalete durante unos segundos.</summary>
        public void Highlight(int part, float seconds)
        {
            if (part >= 0 && part < _highlight.Length) _highlight[part] = Mathf.Max(_highlight[part], seconds);
        }

        public static WristBracelet Instance { get; private set; }
        private MaterialPropertyBlock _mpb;
        private Vector3 _pos, _axis = Vector3.forward, _normal = Vector3.up;
        private bool _hasPose;
        private int _phase, _count = 1;
        private bool _appleWasShown = true; // fuerza a poner la pantalla de espera al empezar

        // Mientras se ve el cuerpo del jugador (intro), el brazalete va en su antebrazo.
        private PlayerAvatar _avatar;
        private Animator _avatarAnim;
        private Transform _lowerArm, _handBone;
        [Tooltip("Punto del antebrazo del avatar (0 = codo, 1 = muñeca).")]
        public float avatarForearmPoint = 0.78f;

        public bool Visible => _visual != null && _visual.gameObject.activeSelf;

        public static WristBracelet Create(AppleExperience apple, VRInput input, ContentLibrary content)
        {
            var go = new GameObject("Brazalete");
            var b = go.AddComponent<WristBracelet>();
            Instance = b;
            b.apple = apple;
            b.input = input != null ? input : VRInput.Instance;
            b.content = content;
            b.Build();
            return b;
        }

        // ------------------------------------------------------------------ construccion
        private Material Mat(Color c, string name)
        {
            Material src = content != null && content.button != null ? content.button : content.pedestal;
            var m = new Material(src) { name = name };
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
            if (m.HasProperty("_Color")) m.SetColor("_Color", c);
            if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", Texture2D.whiteTexture);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.6f);
            return m;
        }

        private static Transform Part(Transform parent, string name, Mesh mesh, Material mat, Vector3 pos, Quaternion rot)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = rot;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            return go.transform;
        }

        private TextMeshPro Text(Transform parent, string name, Vector3 pos, Vector2 size, float maxSize, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            var t = go.AddComponent<TextMeshPro>();
            if (content != null && content.labelFont != null) t.font = content.labelFont;
            t.rectTransform.sizeDelta = size;
            t.enableAutoSizing = true;
            t.fontSizeMin = 0.03f;
            t.fontSizeMax = maxSize;
            t.fontStyle = FontStyles.Bold;
            t.alignment = TextAlignmentOptions.Center;
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.color = color;
            return t;
        }

        private void Build()
        {
            _mpb = new MaterialPropertyBlock();
            _visual = new GameObject("Visual").transform;
            _visual.SetParent(transform, false);

            // Banda alrededor del brazo (el toro tiene su eje en Y; el eje del brazo es Z local).
            Quaternion yToZ = Quaternion.Euler(90f, 0f, 0f);
            Part(_visual, "Banda", MeshUtil.CreateTorus(bandRadius, 0.009f, 40, 8), Mat(new Color(0.13f, 0.15f, 0.22f), "BrazaleteBanda"), Vector3.zero, yToZ);
            var glow = Mat(_glowColor, "BrazaleteLuz");
            _glowR[0] = Part(_visual, "Luz1", MeshUtil.CreateTorus(bandRadius + 0.004f, 0.003f, 40, 6), glow, new Vector3(0f, 0f, -0.011f), yToZ).GetComponent<Renderer>();
            _glowR[1] = Part(_visual, "Luz2", MeshUtil.CreateTorus(bandRadius + 0.004f, 0.003f, 40, 6), glow, new Vector3(0f, 0f, 0.011f), yToZ).GetComponent<Renderer>();

            // Panel: x = a lo largo del brazo (de codo a mano), -z = hacia afuera (hacia los ojos).
            _panel = new GameObject("Panel").transform;
            _panel.SetParent(_visual, false);
            Part(_panel, "Placa", MeshUtil.CreateBox(new Vector3(0.155f, 0.052f, 0.008f)), Mat(new Color(0.13f, 0.15f, 0.22f), "BrazalPlaca"), Vector3.zero, Quaternion.identity);
            _screenR = Part(_panel, "Pantalla", MeshUtil.CreateBox(new Vector3(0.078f, 0.042f, 0.002f)), Mat(_screenColor, "BrazalPantalla"), new Vector3(0f, 0f, -0.0045f), Quaternion.identity).GetComponent<Renderer>();

            var cap = MeshUtil.CreateLathe(new[]
            {
                new Vector2(0.015f, 0f), new Vector2(0.015f, 0.005f), new Vector2(0.012f, 0.0085f), new Vector2(0.0f, 0.0095f)
            }, 24, false, true);
            string[] icons = { "<", ">" };
            for (int i = 0; i < 2; i++)
            {
                float x = i == 0 ? -0.057f : 0.057f;
                // Lathe en Y -> hacia afuera del panel (-Z).
                _buttons[i] = Part(_panel, i == 0 ? "BotonAnterior" : "BotonSiguiente", cap, Mat(_buttonColor[i], "BrazalBoton" + i),
                    new Vector3(x, 0f, -0.004f), Quaternion.Euler(-90f, 0f, 0f));
                _buttonR[i] = _buttons[i].GetComponent<Renderer>();
                var t = Text(_panel, "Icono" + i, new Vector3(x, 0.001f, -0.0146f), new Vector2(0.03f, 0.03f), 0.32f, new Color(0.08f, 0.08f, 0.1f));
                t.text = icons[i];
                _icons[i] = t.transform;
            }
            // Boton ✓ en una pestaña junto al panel (para empezar las preguntas).
            _checkRoot = new GameObject("Listo").transform;
            _checkRoot.SetParent(_panel, false);
            _checkRoot.localPosition = new Vector3(0f, 0.047f, 0f);
            Part(_checkRoot, "Pestana", MeshUtil.CreateBox(new Vector3(0.05f, 0.044f, 0.008f)), Mat(new Color(0.13f, 0.15f, 0.22f), "BrazalPestana"), Vector3.zero, Quaternion.identity);
            _buttons[CheckButton] = Part(_checkRoot, "BotonListo", cap, Mat(_buttonColor[CheckButton], "BrazalBoton2"),
                new Vector3(0f, 0f, -0.004f), Quaternion.Euler(-90f, 0f, 0f));
            _buttonR[CheckButton] = _buttons[CheckButton].GetComponent<Renderer>();
            var tick = new GameObject("IconoListo").transform;
            tick.SetParent(_checkRoot, false);
            tick.localPosition = new Vector3(0f, 0f, -0.0146f);
            var tickMat = Mat(Color.white, "BrazalTick");
            Part(tick, "Corto", MeshUtil.CreateBox(new Vector3(0.0085f, 0.0028f, 0.001f)), tickMat, new Vector3(-0.0042f, -0.0012f, 0f), Quaternion.Euler(0f, 0f, -45f));
            Part(tick, "Largo", MeshUtil.CreateBox(new Vector3(0.0155f, 0.0028f, 0.001f)), tickMat, new Vector3(0.0028f, 0.0018f, 0f), Quaternion.Euler(0f, 0f, 50f));
            _icons[CheckButton] = tick;
            _checkRoot.gameObject.SetActive(false);

            _phaseText = Text(_panel, "Fase", new Vector3(0f, 0.005f, -0.0062f), new Vector2(0.076f, 0.024f), 0.22f, Color.white);
            _countText = Text(_panel, "Numero", new Vector3(0f, -0.0135f, -0.0062f), new Vector2(0.05f, 0.01f), 0.07f, new Color(0.5f, 0.85f, 1f));

            _visual.gameObject.SetActive(false);
        }

        /// <summary>Actualiza la pantalla y que botones se pueden usar.</summary>
        public void SetPhase(int phase, int count, string name)
        {
            _phase = phase;
            _count = Mathf.Max(1, count);
            if (_phaseText != null) _phaseText.text = name;
            if (_countText != null) _countText.text = "Fase " + (phase + 1) + " / " + _count;
        }

        private bool AppleReady => apple != null && apple.IsShown;
        private bool Enabled(int i)
        {
            if (i == CheckButton) return QuizExperience.Instance != null && QuizExperience.Instance.CanStart;
            return AppleReady && (i == 0 ? _phase > 0 : _phase < _count - 1);
        }
        private bool CheckShown => QuizExperience.Instance != null && QuizExperience.Instance.ButtonVisible;

        /// <summary>true si esa mano esta usando el brazalete (para que el gatillo no cambie la manzana a la vez).</summary>
        public bool HandNear(HandState h)
        {
            if (!Visible || h == null || !h.isTracked) return false;
            return Vector3.Distance(h.indexTip, _panel.position) < 0.12f || Vector3.Distance(h.position, _panel.position) < 0.12f;
        }

        // ------------------------------------------------------------------ cada frame
        private void LateUpdate()
        {
            if (input == null) input = VRInput.Instance;
            bool onAvatar = AvatarPose(out Vector3 avPos, out Vector3 avAxis);
            bool show = input != null && !GameMenu.WaitingForStart && (onAvatar || input.Left.isTracked);
            if (_visual.gameObject.activeSelf != show) _visual.gameObject.SetActive(show);
            if (!show) { _hasPose = false; return; }

            // Sin manzana: la pantalla marca ERROR y los botones quedan apagados.
            bool ready = AppleReady;
            if (ready != _appleWasShown)
            {
                _appleWasShown = ready;
                _error = !ready;
                if (!ready)
                {
                    _phaseText.text = "ERROR";
                    _phaseText.color = new Color(1f, 0.3f, 0.28f);
                    _countText.text = apple != null && apple.IsEarth ? "Sin Tierra" : "Sin manzana";
                    _countText.color = new Color(1f, 0.6f, 0.55f);
                }
                else
                {
                    _phaseText.color = Color.white;
                    _countText.color = new Color(0.5f, 0.85f, 1f);
                    if (apple != null) SetPhase(apple.level, apple.LevelCount, AppleExperience.PhaseName(apple.level));
                }
            }
            bool check = CheckShown;
            if (_checkRoot.gameObject.activeSelf != check) _checkRoot.gameObject.SetActive(check);

            if (onAvatar) UpdatePose(avPos, avAxis, true);
            else
            {
                HandState h = input.Left;
                Vector3 axis = (h.rotation * Vector3.forward).normalized;          // hacia la mano
                UpdatePose(h.position - axis * backFromHand, axis, false);         // en el antebrazo
            }
            UpdatePress();
            UpdateLooks();
        }

        /// <summary>Muñeca del avatar (huesos) si su cuerpo se esta viendo y animando.</summary>
        private bool AvatarPose(out Vector3 pos, out Vector3 axis)
        {
            pos = Vector3.zero; axis = Vector3.forward;
            if (_avatar == null)
            {
                _avatar = FindAnyObjectByType<PlayerAvatar>();
                if (_avatar == null) return false;
                _avatarAnim = _avatar.GetComponent<Animator>();
                if (_avatarAnim != null && _avatarAnim.isHuman)
                {
                    _lowerArm = _avatarAnim.GetBoneTransform(HumanBodyBones.LeftLowerArm);
                    _handBone = _avatarAnim.GetBoneTransform(HumanBodyBones.LeftHand);
                }
            }
            if (!_avatar.enabled || _avatarAnim == null || !_avatarAnim.enabled || _lowerArm == null || _handBone == null) return false;
            Vector3 a = _lowerArm.position, b = _handBone.position;
            if ((b - a).sqrMagnitude < 1e-6f) return false;
            axis = (b - a).normalized;
            pos = Vector3.Lerp(a, b, avatarForearmPoint);
            return true;
        }

        private void UpdatePose(Vector3 pos, Vector3 axis, bool snap)
        {
            // La pantalla gira alrededor del brazo para quedar de cara a los ojos.
            Camera cam = input.headCamera != null ? input.headCamera : Camera.main;
            Vector3 toEye = cam != null ? cam.transform.position - pos : Vector3.up;
            Vector3 normal = Vector3.ProjectOnPlane(toEye, axis);
            if (normal.sqrMagnitude < 1e-6f) normal = Vector3.ProjectOnPlane(Vector3.up, axis);
            normal.Normalize();

            // Pegado al hueso: sin suavizado (si no, se queda atras en los movimientos rapidos).
            float k = _hasPose && !snap ? 1f - Mathf.Exp(-Time.deltaTime * 25f) : 1f;
            _pos = Vector3.Lerp(_pos, pos, k);
            _axis = Vector3.Slerp(_axis, axis, k).normalized;
            _normal = Vector3.Slerp(_normal, normal, _hasPose ? 1f - Mathf.Exp(-Time.deltaTime * 10f) : 1f).normalized;
            _hasPose = true;

            Vector3 n = Vector3.ProjectOnPlane(_normal, _axis).normalized;
            _visual.position = _pos;
            _visual.rotation = Quaternion.LookRotation(_axis, n);

            // Panel: right = eje del brazo, forward = -normal (el frente mira hacia afuera).
            Vector3 f = -n;
            _panel.position = _pos + n * (bandRadius + 0.012f);
            _panel.rotation = Quaternion.LookRotation(f, Vector3.Cross(f, _axis));
        }

        private void UpdatePress()
        {
            _cooldown -= Time.deltaTime;
            HandState r = input.Right;
            bool trigger = r.isTracked && r.triggerHeld;
            bool triggerDown = trigger && !_prevTrigger;
            _prevTrigger = trigger;

            for (int i = 0; i < ButtonCount; i++)
            {
                if (!_buttons[i].gameObject.activeInHierarchy) { _inside[i] = false; continue; }
                Vector3 top = _buttons[i].position - _panel.forward * 0.0095f;
                bool inside = false, near = false;
                if (r.isTracked)
                {
                    float d = Vector3.Distance(r.indexTip, top);
                    inside = d < pokeRadius;
                    near = d < triggerRadius || Vector3.Distance(r.position, top) < triggerRadius + 0.03f;
                }
                bool press = (inside && !_inside[i]) || (near && triggerDown);
                _inside[i] = inside || (_inside[i] && r.isTracked && Vector3.Distance(r.indexTip, top) < pokeRadius * 1.6f);

                if (press) Press(i);
            }

            // Sin visor: clic del raton sobre un boton.
            if (input.xrActive || Mouse.current == null || !Mouse.current.leftButton.wasPressedThisFrame) return;
            Camera cam = input.headCamera != null ? input.headCamera : Camera.main;
            if (cam == null) return;
            Ray ray = cam.ScreenPointToRay(Mouse.current.position.ReadValue());
            for (int i = 0; i < ButtonCount; i++)
            {
                if (!_buttons[i].gameObject.activeInHierarchy) continue;
                Vector3 c = _buttons[i].position - ray.origin;
                float along = Vector3.Dot(c, ray.direction);
                if (along > 0f && (c - ray.direction * along).magnitude < 0.02f) Press(i);
            }
        }

        private void Press(int i)
        {
            if (_cooldown > 0f || apple == null) return;
            _cooldown = 0.35f;
            _pressT[i] = 0.15f;
            if (i == CheckButton)
            {
                bool ok = Enabled(i);
                if (AudioManager.Instance != null) AudioManager.Instance.Play(ok ? SoundId.Click : SoundId.Close);
                if (ok) QuizExperience.Instance.Begin();
                return;
            }
            if (!Enabled(i) || apple.transitioning)
            {
                if (AudioManager.Instance != null) AudioManager.Instance.Play(SoundId.Close);
                return;
            }
            if (AudioManager.Instance != null) AudioManager.Instance.Play(SoundId.Click);
            if (i == 0) apple.PreviousLevel();
            else apple.NextLevel();
        }

        private void SetColor(Renderer r, Color c)
        {
            r.GetPropertyBlock(_mpb);
            _mpb.SetColor("_BaseColor", c);
            r.SetPropertyBlock(_mpb);
        }

        private void UpdateLooks()
        {
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * 9f);
            for (int h = 0; h < _highlight.Length; h++) _highlight[h] = Mathf.Max(0f, _highlight[h] - Time.deltaTime);
            bool all = _highlight[PartAll] > 0f;

            for (int i = 0; i < ButtonCount; i++)
            {
                bool pressed = _pressT[i] > 0f;
                if (pressed) _pressT[i] -= Time.deltaTime;
                bool lit = _highlight[HighlightOf(i)] > 0f || (all && i != CheckButton);
                float grow = lit ? 1f + 0.35f * pulse : 1f;
                float h = (pressed ? 0.45f : 1f) * grow;
                _buttons[i].localScale = new Vector3(grow, h, grow);
                // El simbolo < / > queda siempre encima de la tapa del boton.
                Vector3 ip = _icons[i].localPosition;
                _icons[i].localPosition = new Vector3(ip.x, ip.y, -(0.004f + 0.0095f * h + 0.0011f));
                _icons[i].localScale = Vector3.one * grow;
                Color c = _buttonColor[i];
                if (lit) c = Color.Lerp(c, Color.white, 0.5f * pulse);
                else if (!Enabled(i)) c = Color.Lerp(c, new Color(0.3f, 0.3f, 0.33f), 0.75f);
                else if (pressed) c = Color.Lerp(c, Color.white, 0.6f);
                SetColor(_buttonR[i], c);
            }

            bool screenLit = _highlight[PartScreen] > 0f || all;
            Color scr = _error ? Color.Lerp(new Color(0.22f, 0.03f, 0.03f), new Color(0.4f, 0.06f, 0.05f), 0.5f + 0.5f * Mathf.Sin(Time.time * 4f)) : _screenColor;
            SetColor(_screenR, screenLit ? Color.Lerp(scr, new Color(0.2f, 0.45f, 0.75f), pulse) : scr);
            Color g = all ? Color.Lerp(_glowColor, Color.white, pulse) : _glowColor;
            for (int i = 0; i < 2; i++) SetColor(_glowR[i], g);
            _visual.localScale = Vector3.one * (all ? 1f + 0.12f * pulse : 1f);
        }
    }
}
