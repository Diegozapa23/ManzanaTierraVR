using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using XRCommonUsages = UnityEngine.XR.CommonUsages;
using XRInputDevices = UnityEngine.XR.InputDevices;
using XRNode = UnityEngine.XR.XRNode;

namespace ManzanaTierra
{
    /// <summary>
    /// Menu del juego en 3D (se ve con visor y sin el):
    /// - Menu principal al arrancar: Jugar / Como jugar / Salir. La intro del cuerpo empieza al pulsar Jugar.
    /// - Pausa (Esc o boton menu del mando izquierdo): Continuar / Reiniciar / Menu principal.
    /// Visor: laser desde el mando + gatillo (o pellizco con la mano). Sin visor: raton, o flechas + Enter.
    /// Se ejecuta despues del resto para que el clic que cierra el menu no llegue tambien a la manzana.
    /// </summary>
    [DefaultExecutionOrder(100)]
    public class GameMenu : MonoBehaviour
    {
        public static GameMenu Instance { get; private set; }

        /// <summary>Hay un menu abierto: el resto del juego no debe reaccionar a la entrada.</summary>
        public static bool Blocking => Instance != null && Instance._page != Page.None;

        /// <summary>Todavia en el menu principal: el juego (y la intro) no ha empezado.</summary>
        public static bool WaitingForStart => Instance != null && !Instance._started;

        private static bool s_skipMainMenu; // "Reiniciar" recarga la escena sin pasar por el menu

        public VRInput input;
        public string title = "MOLÉCULA";
        public string subtitle = "Un viaje del fruto al átomo";
        [Tooltip("Distancia del menu delante de los ojos (m).")]
        public float distance = 0.65f;

        private enum Page { None, Main, HowTo, Pause }

        private sealed class MenuButton
        {
            public Transform t;
            public Renderer r;
            public TextMeshPro text;
            public System.Action action;
            public float press;
        }

        private static readonly Color PanelColor = Color.white;
        private static readonly Color ButtonColor = new Color(0.90f, 0.91f, 0.94f, 1f);
        private static readonly Color ButtonHover = new Color(1f, 0.80f, 0.78f, 1f);
        private static readonly Color TitleColor = new Color(0.76f, 0.11f, 0.13f);
        private static readonly Color TextColor = new Color(0.12f, 0.12f, 0.15f);
        private static readonly Color SoftText = new Color(0.40f, 0.40f, 0.46f);

        private const float PanelW = 0.60f, PanelH = 0.50f;
        private const float ButtonW = 0.30f, ButtonH = 0.058f;

        private Page _page = Page.None;
        private bool _started;
        private Transform _head;
        private Transform _root;
        private Transform _content;
        private readonly List<MenuButton> _buttons = new List<MenuButton>();
        private MaterialPropertyBlock _mpb;
        private Material _panelMat, _buttonMat, _textMat;
        private LineRenderer _laser;
        private int _focus = -1;
        private bool _prevTrigL, _prevTrigR, _prevPinchL, _prevPinchR, _prevMenuButton;
        private float _openAnim;
        private bool _placedWithHmd;
        private bool _following;
        private float _savedTimeScale = 1f;

        private ContentLibrary Content => AppBootstrap.Content;

        private void Awake()
        {
            Instance = this;
            _started = s_skipMainMenu;
            s_skipMainMenu = false;
            if (!_started) _page = Page.Main; // bloquea desde el primer frame; se construye en Start
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (_panelMat != null) { Destroy(_panelMat.GetTexture("_BaseMap")); Destroy(_panelMat); }
            if (_buttonMat != null) { Destroy(_buttonMat.GetTexture("_BaseMap")); Destroy(_buttonMat); }
            if (_textMat != null) Destroy(_textMat);
            Time.timeScale = 1f;
        }

        private void Start()
        {
            if (input == null) input = VRInput.Instance;
            if (input != null && input.headCamera != null) _head = input.headCamera.transform;
            if (_head == null && Camera.main != null) _head = Camera.main.transform;
            _mpb = new MaterialPropertyBlock();
            BuildRoot();
            if (_page == Page.Main) Open(Page.Main);
        }

        // ------------------------------------------------------------ paginas

        private void Open(Page page)
        {
            bool wasClosed = !_root.gameObject.activeSelf;
            _page = page;
            ClearContent();

            switch (page)
            {
                case Page.Main:
                    AddText(title, new Vector2(0f, 0.165f), 0.40f, TitleColor, FontStyles.Bold);
                    AddText(subtitle, new Vector2(0f, 0.105f), 0.26f, SoftText, FontStyles.Normal);
                    AddButton("Jugar", 0.025f, StartGame);
                    AddButton("Cómo jugar", -0.050f, () => Open(Page.HowTo));
                    AddButton("Salir", -0.125f, Quit);
                    AddText("Visor: apunta y pulsa el gatillo   ·   PC: clic o Enter",
                        new Vector2(0f, -0.200f), 0.21f, SoftText, FontStyles.Normal);
                    break;

                case Page.HowTo:
                    AddText("CÓMO JUGAR", new Vector2(0f, 0.185f), 0.40f, TitleColor, FontStyles.Bold);
                    AddText(
                        "<b><color=#C21C21>Con visor</color></b>\n" +
                        "Stick izq.: caminar\n" +
                        "Stick der.: girar\n" +
                        "Toca la manzana:\nsiguiente nivel\n" +
                        "Botón menú: pausa",
                        new Vector2(-0.135f, -0.005f), 0.23f, TextColor, FontStyles.Normal,
                        new Vector2(0.26f, 0.26f), TextAlignmentOptions.TopLeft);
                    AddText(
                        "<b><color=#C21C21>Sin visor</color></b>\n" +
                        "WASD: caminar\n" +
                        "Q / E: girar\n" +
                        "Clic der. + ratón: mirar\n" +
                        "Clic en la manzana:\nsiguiente nivel\n" +
                        "Esc: pausa",
                        new Vector2(0.150f, -0.005f), 0.23f, TextColor, FontStyles.Normal,
                        new Vector2(0.26f, 0.26f), TextAlignmentOptions.TopLeft);
                    AddButton("Volver", -0.185f, () => Open(Page.Main));
                    break;

                case Page.Pause:
                    AddText("PAUSA", new Vector2(0f, 0.160f), 0.55f, TitleColor, FontStyles.Bold);
                    AddButton("Continuar", 0.040f, Resume);
                    AddButton("Reiniciar", -0.035f, Restart);
                    AddButton("Menú principal", -0.110f, BackToMainMenu);
                    AddText("Esc o botón menú: continuar",
                        new Vector2(0f, -0.200f), 0.21f, SoftText, FontStyles.Normal);
                    break;
            }

            _focus = _buttons.Count > 0 ? 0 : -1;
            if (wasClosed)
            {
                PlaceInFrontOfPlayer();
                _root.gameObject.SetActive(true);
                _openAnim = 0f;
            }
        }

        private void Close()
        {
            _page = Page.None;
            ClearContent();
            _root.gameObject.SetActive(false);
            if (_laser != null) _laser.enabled = false;
        }

        // ------------------------------------------------------------ acciones

        private void StartGame()
        {
            _started = true;
            Close();
        }

        private void Pause()
        {
            _savedTimeScale = Time.timeScale > 0f ? Time.timeScale : 1f;
            Time.timeScale = 0f;
            Open(Page.Pause);
        }

        private void Resume()
        {
            Time.timeScale = _savedTimeScale;
            Close();
        }

        private void Restart()
        {
            Time.timeScale = 1f;
            s_skipMainMenu = true;
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }

        private void BackToMainMenu()
        {
            Time.timeScale = 1f;
            s_skipMainMenu = false;
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }

        private void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        // ------------------------------------------------------------ bucle

        private void Update()
        {
            if (_root == null) return;
            float dt = Time.unscaledDeltaTime;

            // Abrir / cerrar la pausa.
            if (MenuButtonDown())
            {
                if (_page == Page.None && _started) Pause();
                else if (_page == Page.Pause) Resume();
                else if (_page == Page.HowTo) Open(Page.Main);
            }

            if (_page == Page.None) { ReadTriggers(out _, out _); return; }

            // Aparicion suave.
            FollowHeadInVr(dt);
            _openAnim = Mathf.MoveTowards(_openAnim, 1f, dt * 5f);
            float e = 1f - (1f - _openAnim) * (1f - _openAnim);
            _root.localScale = Vector3.one * Mathf.Lerp(0.85f, 1f, e);

            bool click = false;
            int hovered = -1;
            bool xr = input != null && input.xrActive;

            if (xr)
            {
                ReadTriggers(out bool clickL, out bool clickR);
                int hl = -1, hr = -1;
                float dl = 0f, dr = 0f;
                if (input.Left.isTracked) hl = Pick(input.Left.position, input.Left.rotation * Vector3.forward, out dl);
                if (input.Right.isTracked) hr = Pick(input.Right.position, input.Right.rotation * Vector3.forward, out dr);

                // El laser sale de la mano que apunta a un boton (la derecha por defecto).
                bool useLeft = hr < 0 && hl >= 0;
                HandState h = useLeft ? input.Left : input.Right;
                hovered = useLeft ? hl : hr;
                click = useLeft ? clickL : clickR;
                if (hovered < 0) click = false;
                UpdateLaser(h, hovered >= 0 ? (useLeft ? dl : dr) : 1.2f);
            }
            else
            {
                if (_laser != null) _laser.enabled = false;
                Mouse mouse = Mouse.current;
                Camera cam = _head != null ? _head.GetComponent<Camera>() : Camera.main;
                if (mouse != null && cam != null)
                {
                    Ray ray = cam.ScreenPointToRay(mouse.position.ReadValue());
                    hovered = Pick(ray.origin, ray.direction, out _);
                    if (hovered >= 0)
                    {
                        if (mouse.delta.ReadValue().sqrMagnitude > 0.01f) _focus = hovered;
                        click = mouse.leftButton.wasPressedThisFrame;
                    }
                }

                Keyboard kb = Keyboard.current;
                if (kb != null && _buttons.Count > 0)
                {
                    if (kb.downArrowKey.wasPressedThisFrame || kb.sKey.wasPressedThisFrame) _focus = (_focus + 1) % _buttons.Count;
                    if (kb.upArrowKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame) _focus = (_focus - 1 + _buttons.Count) % _buttons.Count;
                    if (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame)
                    {
                        hovered = _focus;
                        click = true;
                    }
                }
                if (hovered < 0) hovered = _focus;
            }

            if (xr && hovered >= 0) _focus = hovered;

            // Aspecto de los botones.
            for (int i = 0; i < _buttons.Count; i++)
            {
                MenuButton b = _buttons[i];
                bool hot = i == hovered || (!xr && i == _focus);
                b.press = Mathf.MoveTowards(b.press, 0f, dt * 6f);
                float s = (hot ? 1.04f : 1f) * (1f - 0.08f * b.press);
                b.t.localScale = new Vector3(ButtonW * s, ButtonH * s, 1f);
                _mpb.SetColor("_BaseColor", hot ? ButtonHover : ButtonColor);
                b.r.SetPropertyBlock(_mpb);
            }

            if (click && hovered >= 0 && hovered < _buttons.Count)
            {
                MenuButton b = _buttons[hovered];
                b.press = 1f;
                if (AudioManager.Instance != null) AudioManager.Instance.Play(SoundId.Click);
                b.action?.Invoke();
            }
        }

        private bool MenuButtonDown()
        {
            bool down = false;
            Keyboard kb = Keyboard.current;
            if (kb != null && kb.escapeKey.wasPressedThisFrame) down = true;

            var dev = XRInputDevices.GetDeviceAtXRNode(XRNode.LeftHand);
            bool held = false;
            if (dev.isValid) dev.TryGetFeatureValue(XRCommonUsages.menuButton, out held);
            if (held && !_prevMenuButton) down = true;
            _prevMenuButton = held;
            return down;
        }

        private void ReadTriggers(out bool clickL, out bool clickR)
        {
            clickL = clickR = false;
            if (input == null) return;
            bool tl = input.Left.isTracked && input.Left.triggerHeld;
            bool tr = input.Right.isTracked && input.Right.triggerHeld;
            bool pl = input.Left.isTracked && input.Left.source == HandSource.Hand && input.Left.pinchHeld;
            bool pr = input.Right.isTracked && input.Right.source == HandSource.Hand && input.Right.pinchHeld;
            clickL = (tl && !_prevTrigL) || (pl && !_prevPinchL);
            clickR = (tr && !_prevTrigR) || (pr && !_prevPinchR);
            _prevTrigL = tl; _prevTrigR = tr; _prevPinchL = pl; _prevPinchR = pr;
        }

        /// <summary>Boton bajo el rayo (o -1). Interseccion rayo-plano con cada quad, sin fisica.</summary>
        private int Pick(Vector3 origin, Vector3 dir, out float distance)
        {
            distance = 0f;
            int best = -1;
            float bestD = float.MaxValue;
            for (int i = 0; i < _buttons.Count; i++)
            {
                Transform t = _buttons[i].t;
                Vector3 n = t.forward;
                float denom = Vector3.Dot(dir, n);
                if (Mathf.Abs(denom) < 1e-4f) continue;
                float d = Vector3.Dot(t.position - origin, n) / denom;
                if (d < 0f || d > 5f) continue;
                Vector3 local = t.InverseTransformPoint(origin + dir * d);
                // Margen generoso (algo mas que el boton) para que sea facil de apuntar.
                if (Mathf.Abs(local.x) <= 0.54f && Mathf.Abs(local.y) <= 0.62f && d < bestD)
                {
                    bestD = d;
                    best = i;
                }
            }
            distance = bestD;
            return best;
        }

        private void UpdateLaser(HandState h, float length)
        {
            if (_laser == null) return;
            if (h == null || !h.isTracked) { _laser.enabled = false; return; }
            _laser.enabled = true;
            Vector3 dir = h.rotation * Vector3.forward;
            _laser.SetPosition(0, h.position);
            _laser.SetPosition(1, h.position + dir * length);
        }

        // ------------------------------------------------------------ construccion

        private void BuildRoot()
        {
            var rootGo = new GameObject("MenuDelJuego");
            _root = rootGo.transform;

            // Texturas redondeadas generadas aqui: el panel es opaco (tapa la manzana y sus etiquetas)
            // y los botones tienen forma de pastilla. Usan el shader UnlitTransparent del proyecto.
            if (Content != null && Content.labelBackground != null)
            {
                _panelMat = new Material(Content.labelBackground) { name = "MenuPanel" };
                _panelMat.SetTexture("_BaseMap", RoundedTexture(300, 250, 22f, new Color(0.80f, 0.80f, 0.84f), 2.5f));
                _buttonMat = new Material(Content.labelBackground) { name = "MenuBoton" };
                _buttonMat.SetTexture("_BaseMap", RoundedTexture(300, 58, 29f, Color.white, 0f));
                // Se dibuja despues de etiquetas y lineas de la manzana: el menu siempre queda delante.
                _panelMat.renderQueue = 3100;
                _buttonMat.renderQueue = 3101;
            }

            var panel = CreateQuad("Panel", _root, Vector3.zero, new Vector3(PanelW, PanelH, 1f), 0, _panelMat);
            _mpb.SetColor("_BaseColor", PanelColor);
            panel.GetComponent<Renderer>().SetPropertyBlock(_mpb);

            var contentGo = new GameObject("Contenido");
            _content = contentGo.transform;
            _content.SetParent(_root, false);

            var laserGo = new GameObject("LaserMenu");
            laserGo.transform.SetParent(transform, false);
            _laser = laserGo.AddComponent<LineRenderer>();
            _laser.useWorldSpace = true;
            _laser.positionCount = 2;
            _laser.widthMultiplier = 0.004f;
            _laser.numCapVertices = 2;
            _laser.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _laser.receiveShadows = false;
            if (Content != null && Content.line != null) _laser.sharedMaterial = Content.line;
            _laser.startColor = new Color(0.85f, 0.15f, 0.15f, 0.9f);
            _laser.endColor = new Color(0.85f, 0.15f, 0.15f, 0.15f);
            _laser.enabled = false;

            rootGo.SetActive(false);
        }

        /// <summary>
        /// Con visor: el menu se coloca de nuevo en cuanto llega la primera pose real de la cabeza
        /// (al arrancar la pose aun no existe) y, si el jugador gira o se aleja mucho, lo sigue suave.
        /// </summary>
        private void FollowHeadInVr(float dt)
        {
            if (_head == null || input == null || !input.hmdActive) return;

            if (!_placedWithHmd)
            {
                if (_head.localPosition.sqrMagnitude < 1e-6f) return; // sin pose todavia
                _placedWithHmd = true;
                PlaceInFrontOfPlayer();
                return;
            }

            GetTargetPose(out Vector3 pos, out Quaternion rot);
            float angle = Quaternion.Angle(_root.rotation, rot);
            float dist = Vector3.Distance(_root.position, pos);
            if (!_following && (angle > 40f || dist > 0.35f)) _following = true;
            if (_following)
            {
                float k = 1f - Mathf.Exp(-dt * 4f);
                _root.position = Vector3.Lerp(_root.position, pos, k);
                _root.rotation = Quaternion.Slerp(_root.rotation, rot, k);
                if (angle < 2f && dist < 0.02f) _following = false;
            }
        }

        private void GetTargetPose(out Vector3 pos, out Quaternion rot)
        {
            Vector3 fwd = _head.forward;
            fwd.y = 0f;
            if (fwd.sqrMagnitude < 1e-4f) fwd = _head.parent != null ? _head.parent.forward : Vector3.forward;
            fwd.Normalize();
            pos = _head.position + fwd * distance + Vector3.down * 0.04f;
            rot = Quaternion.LookRotation(fwd, Vector3.up);
        }

        private void PlaceInFrontOfPlayer()
        {
            if (_head == null) return;
            GetTargetPose(out Vector3 pos, out Quaternion rot);
            _root.position = pos;
            _root.rotation = rot;
            _following = false;
        }

        /// <summary>Rectangulo redondeado blanco con borde y bordes suavizados (alfa).</summary>
        private static Texture2D RoundedTexture(int w, int h, float radius, Color border, float borderPx)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "MenuRedondeado" };
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                // Distancia con signo a un rectangulo redondeado (negativa dentro).
                float qx = Mathf.Abs(x + 0.5f - w * 0.5f) - (w * 0.5f - radius);
                float qy = Mathf.Abs(y + 0.5f - h * 0.5f) - (h * 0.5f - radius);
                float outside = new Vector2(Mathf.Max(qx, 0f), Mathf.Max(qy, 0f)).magnitude;
                float d = outside + Mathf.Min(Mathf.Max(qx, qy), 0f) - radius;
                float a = Mathf.Clamp01(0.5f - d);
                Color c = Color.white;
                if (borderPx > 0f) c = Color.Lerp(Color.white, border, Mathf.Clamp01(d + borderPx + 0.5f));
                c.a = a;
                px[y * w + x] = c;
            }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            return tex;
        }

        private GameObject CreateQuad(string name, Transform parent, Vector3 localPos, Vector3 scale, int order, Material mat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            go.AddComponent<MeshFilter>().sharedMesh = MeshUtil.CreateQuad();
            var mr = go.AddComponent<MeshRenderer>();
            if (mat != null) mr.sharedMaterial = mat;
            else if (Content != null) mr.sharedMaterial = Content.labelBackground;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            mr.sortingOrder = order;
            return go;
        }

        private TextMeshPro AddText(string text, Vector2 pos, float size, Color color, FontStyles style,
            Vector2? box = null, TextAlignmentOptions align = TextAlignmentOptions.Center)
        {
            var go = new GameObject("Texto");
            go.transform.SetParent(_content, false);
            go.transform.localPosition = new Vector3(pos.x, pos.y, -0.004f);
            var tmp = go.AddComponent<TextMeshPro>();
            if (Content != null && Content.labelFont != null) tmp.font = Content.labelFont;
            tmp.text = text;
            tmp.fontSize = size;
            tmp.fontStyle = style;
            tmp.color = color;
            tmp.alignment = align;
            tmp.textWrappingMode = box.HasValue ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
            tmp.overflowMode = TextOverflowModes.Overflow;
            tmp.rectTransform.sizeDelta = box ?? new Vector2(PanelW - 0.04f, 0.08f);
            tmp.GetComponent<MeshRenderer>().sortingOrder = 2;
            if (_textMat == null)
            {
                _textMat = new Material(tmp.fontSharedMaterial) { name = "MenuTexto" };
                _textMat.renderQueue = 3102;
            }
            tmp.fontSharedMaterial = _textMat;
            return tmp;
        }

        private void AddButton(string label, float y, System.Action action)
        {
            var q = CreateQuad("Boton_" + label, _content, new Vector3(0f, y, -0.002f),
                new Vector3(ButtonW, ButtonH, 1f), 1, _buttonMat);
            var text = AddText(label, new Vector2(0f, y), 0.30f, TextColor, FontStyles.Bold);
            text.rectTransform.sizeDelta = new Vector2(ButtonW, ButtonH);
            _buttons.Add(new MenuButton { t = q.transform, r = q.GetComponent<Renderer>(), text = text, action = action });
        }

        private void ClearContent()
        {
            _buttons.Clear();
            if (_content == null) return;
            for (int i = _content.childCount - 1; i >= 0; i--) Destroy(_content.GetChild(i).gameObject);
        }
    }
}
