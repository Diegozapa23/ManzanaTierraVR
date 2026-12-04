using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ManzanaTierra
{
    /// <summary>
    /// Manzana de particulas descomponible: entera -> corte -> celulas -> moleculas -> atomos.
    /// Las mismas particulas vuelan de un nivel al siguiente (ParticleCloud).
    /// Gatillo = descomponer; B/Y = recomponer.
    /// </summary>
    public class AppleExperience : MonoBehaviour
    {
        public static AppleExperience Instance { get; private set; }

        public ContentLibrary content;
        public VRInput input;
        public Transform appleRoot;
        public ParticleCloud cloud;
        public WorldButton nextButton;
        public WorldButton prevButton;

        [Tooltip("Tamaño de la manzana y sus niveles (1 = tamaño real ~16 cm). Se calcula con targetHeight si es > 0.")]
        public float displayScale = 7.5f;

        [Tooltip("Alto de la manzana entera en metros (0 = usar displayScale).")]
        public float targetHeight = 6f;
        [Tooltip("Punto del suelo donde se apoya la manzana (con su base baja).")]
        public Vector3 floorPoint = new Vector3(0f, 0f, 3.6f);
        public float pedestalHeight = 0.2f;
        public float pedestalRadius = 1.9f;
        [Tooltip("Segundos que tardan las particulas en juntarse al aparecer.")]
        public float appearDuration = 3.4f;
        [Tooltip("false = sin los botones flotantes viejos; las fases se cambian con el brazalete.")]
        public bool useWorldButtons = false;
        [Tooltip("Al aparecer, la manzana se pone detras del jugador (de cara a el), segun hacia donde mire.")]
        public bool appearBehindPlayer = true;
        [Tooltip("Distancia (m) entre la cabeza del jugador y el centro de la manzana cuando aparece detras.")]
        public float behindDistance = 6.2f;
        [Tooltip("Altura maxima (m) del centro de las fases grandes: lo que quede mas abajo se mete en el suelo.")]
        public float maxCenterHeight = 3.2f;
        [Tooltip("Separacion de las etiquetas (como si la manzana midiera esto de escala); no crece con la manzana gigante.")]
        public float labelOffsetScale = 10f;
        [Tooltip("Las etiquetas crecen con la distancia para leerse desde lejos (escala por metro).")]
        public float labelGrowPerMeter = 0.45f;
        [Tooltip("Los modelos grandes de moleculas y atomos no pasan de este tamaño de escala.")]
        public float propMaxScale = 14f;
        [Tooltip("Margen sobre el suelo de las fases que no caben a la altura de la manzana.")]
        public float floorMargin = 0.15f;

        [Tooltip("false = la manzana no aparece al iniciar (sigue en la escena; se muestra con Show()).")]
        public bool showOnStart = false;
        [Tooltip("Pedestal y sombra de la manzana (los crea RoomBuilder); se ocultan con ella.")]
        public GameObject stand;

        /// <summary>La manzana esta visible y responde a toques, clics y botones.</summary>
        public bool IsShown { get; private set; }

        // Fases que el jugador ya vio (para ofrecer las preguntas cuando vio las seis).
        private bool[] _seen = new bool[AppleParticles.LevelCount];
        public int PhasesSeen { get { int n = 0; foreach (bool b in _seen) if (b) n++; return n; } }
        public bool AllPhasesSeen => PhasesSeen >= _seen.Length;

        [Header("Seleccionar: tocar / apuntar a la manzana muestra que es (no cambia de fase)")]
        [Tooltip("Radio de la zona de toque en tamaño real; se multiplica por displayScale.")]
        public float touchRadius = 0.10f;
        public float touchCooldown = 0.5f;
        [Tooltip("Si el rayo no toca ninguna particula, se elige la mas cercana a esta distancia (m).")]
        public float pickMiss = 0.15f;
        [Tooltip("Con la mano dentro de la manzana: radio (m) para elegir la particula mas cercana al dedo.")]
        public float touchPickRadius = 0.09f;
        public Color pointerColor = new Color(0.35f, 0.85f, 1f, 0.9f);
        [Tooltip("Tamaño de la tarjeta que explica lo seleccionado (1 = como las etiquetas).")]
        public float selectionCardScale = 1.8f;

        public int level;
        public bool transitioning;

        [Header("Nivel 2: la Tierra")]
        [Tooltip("0 = manzana, 1 = Tierra (las mismas particulas cambian de forma).")]
        public int world;
        [Tooltip("Diametro (m) del planeta en la fase 1 de la Tierra.")]
        public float earthHeight = 6f;
        [Tooltip("Segundos en que la manzana se deshace antes de formarse la Tierra.")]
        public float disperseDuration = 2.4f;
        public bool IsEarth => world == 1;
        public int LevelCount => cloud != null && cloud.Layout != null ? cloud.LevelCount : AppleParticles.LevelCount;
        private int MaxLevel => LevelCount - 1;
        private LabelView[][] _appleLabels, _earthLabels;
        private GameObject _bonds;

        private Transform _moleculeRoot;
        private Transform _atomRoot;
        private Transform[] _moleculeProps;
        private Transform[] _atomProps;
        private LabelView[][] _labels;
        private Coroutine _transition;
        private Coroutine _appear;
        private float[] _centerY;
        private WristBracelet _bracelet;
        private Transform _electronAnchor;
        private readonly System.Collections.Generic.List<LabelView> _allLabels = new System.Collections.Generic.List<LabelView>();
        private readonly System.Collections.Generic.List<Vector3> _labelBaseOffset = new System.Collections.Generic.List<Vector3>();
        private bool _prevTriggerL;
        private bool _prevTriggerR;
        private float[] _levelRadius;
        private readonly LineRenderer[] _pointer = new LineRenderer[2];
        private LabelView _selLabel;
        private Transform _selAnchor;
        private int _selPart = -1;
        private int _selIndex = -1;
        private bool _wasTouching;
        private float _nextTouchTime;

        public string LevelName
        {
            get
            {
                if (IsEarth) return PhaseName(level);
                switch ((AppleLevel)level)
                {
                    case AppleLevel.Whole: return "Manzana entera";
                    case AppleLevel.Cut: return "Corte";
                    case AppleLevel.Cells: return "Celulas";
                    case AppleLevel.Molecules: return "Moleculas";
                    case AppleLevel.Atoms: return "Atomos";
                    default: return "Dentro del atomo";
                }
            }
        }

        private void Awake()
        {
            Instance = this;
            if (appleRoot == null) appleRoot = transform;
            // La manzana se queda quieta: sin balanceo ni giro (FloatBob ademas la devolvia a su
            // posicion inicial cada frame y no dejaba ponerla detras del jugador).
            foreach (var bob in appleRoot.GetComponents<FloatBob>()) Destroy(bob);
            // RoomBuilder pone el pedestal donde esta la manzana (x, z) en su Start.
            appleRoot.position = floorPoint + Vector3.up * 1f;
        }

        private void Start()
        {
            if (content == null) content = AppBootstrap.Content;
            if (input == null) input = VRInput.Instance;

            IsShown = true; // se construye visible y luego se oculta si toca
            BuildVisuals(); // calcula displayScale y la altura de cada fase
            BuildLabels();
            SetLevel(0, true);

            if (useWorldButtons)
            {
                if (nextButton != null) nextButton.OnPressed += NextLevel;
                if (prevButton != null) prevButton.OnPressed += PreviousLevel;
            }
            else
            {
                if (nextButton != null) nextButton.gameObject.SetActive(false);
                if (prevButton != null) prevButton.gameObject.SetActive(false);
            }
            _bracelet = WristBracelet.Create(this, input, content);
            QuizExperience.Ensure(content, input);

            if (!showOnStart) Hide();
        }

        /// <summary>Muestra la manzana (entera) con su pedestal, etiquetas y botones.</summary>
        public void Show()
        {
            if (IsShown) return;
            IsShown = true;
            appleRoot.gameObject.SetActive(true);
            if (stand != null) stand.SetActive(true);
            _wasTouching = true;
            SetLevel(0, true);
        }

        /// <summary>
        /// Muestra la manzana poco a poco: la base sube del suelo y las particulas se juntan
        /// en espiral hasta formar la manzana. Devuelve cuanto tarda.
        /// </summary>
        public float Appear()
        {
            if (appearBehindPlayer) PlaceBehindPlayer();
            Show();
            cloud.Assemble(appearDuration);
            transitioning = true;
            ShowLabels(-1, true);
            if (_appear != null) StopCoroutine(_appear);
            _appear = StartCoroutine(AppearRoutine());
            return appearDuration;
        }

        /// <summary>Pone la manzana detras del jugador (segun hacia donde mira), mirandolo de frente.</summary>
        public void PlaceBehindPlayer()
        {
            Camera cam = input != null && input.headCamera != null ? input.headCamera : Camera.main;
            if (cam == null) return;
            Vector3 fwd = Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up);
            if (fwd.sqrMagnitude < 1e-4f) fwd = Vector3.forward;
            fwd.Normalize();
            Vector3 head = cam.transform.position;
            Vector3 floor = new Vector3(head.x, floorPoint.y, head.z) - fwd * behindDistance;
            // Lo que en la manzana mira a -Z (frente, cortes, etiquetas) queda hacia el jugador.
            PlaceAt(floor, Quaternion.LookRotation(-fwd, Vector3.up));
        }

        /// <summary>Mueve la manzana (con su base y etiquetas) a otro punto del suelo.</summary>
        public void PlaceAt(Vector3 floor, Quaternion facing)
        {
            floorPoint = floor;
            appleRoot.rotation = facing;
            SetRootHeight(CenterY(level));
            if (stand != null)
            {
                foreach (Transform c in stand.transform)
                    c.position = new Vector3(floor.x, c.position.y, floor.z);
            }
            for (int i = 0; i < _allLabels.Count; i++)
                if (_allLabels[i] != null) _allLabels[i].offset = facing * _labelBaseOffset[i];
        }

        private IEnumerator AppearRoutine()
        {
            Transform ped = stand != null ? stand.transform.Find("Pedestal") : null;
            Transform shadow = stand != null ? stand.transform.Find("BlobShadow") : null;
            Vector3 pedScale = ped != null ? ped.localScale : Vector3.one;
            Vector3 shScale = shadow != null ? shadow.localScale : Vector3.one;
            float baseTime = Mathf.Min(0.9f, appearDuration * 0.3f);
            for (float t = 0f; t < 1f; t += Time.deltaTime / baseTime)
            {
                float e = Mathf.SmoothStep(0f, 1f, t);
                if (ped != null) ped.localScale = new Vector3(pedScale.x * Mathf.Lerp(0.3f, 1f, e), pedScale.y * Mathf.Max(0.001f, e), pedScale.z * Mathf.Lerp(0.3f, 1f, e));
                if (shadow != null) shadow.localScale = shScale * Mathf.Max(0.001f, e);
                yield return null;
            }
            if (ped != null) ped.localScale = pedScale;
            if (shadow != null) shadow.localScale = shScale;
            while (cloud.IsMorphing) yield return null;
            transitioning = false;
            ShowLabels(level, false);
            _appear = null;
        }

        /// <summary>Oculta la manzana sin eliminarla: no se ve ni reacciona.</summary>
        public void Hide()
        {
            IsShown = false;
            ClearSelection(false);
            ShowPointer(0, false, default, 0f);
            ShowPointer(1, false, default, 0f);
            if (_transition != null) StopCoroutine(_transition);
            _transition = null;
            if (_appear != null) StopCoroutine(_appear);
            _appear = null;
            transitioning = false;
            ShowLabels(-1, true);
            if (nextButton != null) nextButton.gameObject.SetActive(false);
            if (prevButton != null) prevButton.gameObject.SetActive(false);
            if (stand != null) stand.SetActive(false);
            if (appleRoot != null && appleRoot != transform) appleRoot.gameObject.SetActive(false);
        }

        private void Update()
        {
            if (input == null || !IsShown) return;

            // La etiqueta "Electron" sigue a uno de los electrones que giran.
            if (_bonds != null) _bonds.SetActive(IsEarth && level == cloud.Layout.bondLevel && !transitioning && _selPart < 0);
            if (_electronAnchor != null && !IsEarth && level == (int)AppleLevel.AtomInside && cloud.Layout.electrons != null)
                _electronAnchor.localPosition = cloud.ParticleLocal(cloud.Layout.electrons[2]);

            // Con un menu abierto la manzana no reacciona (ni gatillo, ni toque, ni clic).
            if (GameMenu.Blocking) { _wasTouching = true; ShowPointer(0, false, default, 0f); ShowPointer(1, false, default, 0f); return; }

            // Mandos: apuntar a la manzana (sale un rayo) y gatillo = seleccionar lo que se apunta.
            for (int i = 0; i < 2; i++)
            {
                HandState h = i == 0 ? input.Left : input.Right;
                bool trig = h.isTracked && h.triggerHeld;
                bool down = trig && !(i == 0 ? _prevTriggerL : _prevTriggerR);
                if (i == 0) _prevTriggerL = trig; else _prevTriggerR = trig;

                bool controller = h.isTracked && h.source == HandSource.Controller;
                bool onBracelet = _bracelet != null && i == 1 && _bracelet.HandNear(h);
                var ray = new Ray(h.position, h.rotation * Vector3.forward);
                float enter = 0f;
                bool aim = controller && !onBracelet && !transitioning && RayHitsApple(ray, out enter);
                ShowPointer(i, aim, ray, aim ? enter : 0f);
                if (down && aim) SelectByRay(ray);
            }

            // Mano (o punta del mando) metida en la manzana: al pasar el dedo junto a una pieza
            // se elige esa pieza (hay que alejarse de ella para volver a elegir).
            bool touching = false;
            for (int i = 0; i < 2; i++)
            {
                HandState h = i == 0 ? input.Left : input.Right;
                if (!Touching(h)) continue;
                int idx = cloud.PickNear(h.indexTip, touchPickRadius);
                if (idx < 0) continue;
                touching = true;
                if (!_wasTouching && !transitioning && Time.time >= _nextTouchTime)
                {
                    _nextTouchTime = Time.time + touchCooldown;
                    if (cloud.PartOf(idx) != _selPart) Select(idx);
                }
            }
            _wasTouching = touching;

            // Sin visor: clic izquierdo sobre la manzana.
            if (!input.xrActive && Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame && !transitioning)
            {
                Camera cam = input.headCamera != null ? input.headCamera : Camera.main;
                if (cam != null)
                {
                    Ray ray = cam.ScreenPointToRay(Mouse.current.position.ReadValue());
                    if (RayHitsApple(ray, out _)) SelectByRay(ray);
                }
            }
        }

        private float TouchRadiusWorld => touchRadius * displayScale;
        /// <summary>Escala local de los modelos de moleculas/atomos (para que no queden gigantes y lejos).</summary>
        private float PropScale => displayScale > propMaxScale ? propMaxScale / displayScale : 1f;

        private bool Touching(HandState h)
        {
            if (h == null || !h.isTracked || appleRoot == null) return false;
            return Vector3.Distance(h.indexTip, appleRoot.position) < LevelRadius;
        }

        private float LevelRadius => _levelRadius != null ? _levelRadius[Mathf.Clamp(level, 0, _levelRadius.Length - 1)] : TouchRadiusWorld;

        /// <summary>El rayo pasa por la esfera que envuelve la fase actual; enter = distancia de entrada.</summary>
        private bool RayHitsApple(Ray ray, out float enter)
        {
            enter = 0f;
            if (appleRoot == null) return false;
            Vector3 oc = appleRoot.position - ray.origin;
            float t = Vector3.Dot(oc, ray.direction);
            float r = LevelRadius;
            float d2 = oc.sqrMagnitude - t * t;
            if (t < 0f || d2 > r * r) return false;
            enter = Mathf.Max(0f, t - Mathf.Sqrt(r * r - d2));
            return true;
        }

        private void ShowPointer(int i, bool on, Ray ray, float length)
        {
            if (_pointer[i] == null)
            {
                if (!on) return;
                var go = new GameObject(i == 0 ? "RayoIzq" : "RayoDer");
                var lr = go.AddComponent<LineRenderer>();
                lr.sharedMaterial = content.line;
                lr.useWorldSpace = true;
                lr.positionCount = 2;
                lr.widthMultiplier = 0.004f;
                lr.numCapVertices = 2;
                lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                lr.receiveShadows = false;
                lr.startColor = pointerColor;
                Color end = pointerColor; end.a = 0.25f;
                lr.endColor = end;
                _pointer[i] = lr;
            }
            if (_pointer[i].enabled != on) _pointer[i].enabled = on;
            if (!on) return;
            _pointer[i].SetPosition(0, ray.origin);
            _pointer[i].SetPosition(1, ray.GetPoint(Mathf.Max(0.05f, length)));
        }

        // ----------------------------------------------------------- seleccion
        private void SelectByRay(Ray ray)
        {
            int idx = cloud.Pick(ray, pickMiss);
            if (idx >= 0) Select(idx);
            else ClearSelection(true);
        }

        /// <summary>
        /// Muestra que es la particula elegida: su parte se resalta (el resto se apaga) y aparece
        /// una tarjeta con el nombre y una explicacion corta. Elegir la misma parte otra vez la quita.
        /// </summary>
        public void Select(int idx)
        {
            int part = cloud.PartOf(idx);
            if (part < 0) return;
            if (part == _selPart) { ClearSelection(true); return; }
            ClearSelection(false);

            _selPart = part;
            _selIndex = idx;
            cloud.SetHighlight(part);
            if (_labels != null && level < _labels.Length) HideSet(_labels[level], false);
            if (AudioManager.Instance != null) AudioManager.Instance.Play(SoundId.Click);

            // La explicacion sale en una tarjeta fija a un costado de la vista; la manzana se queda quieta.
            cloud.frozen = true;
            string text = (IsEarth ? EarthParts.Card(cloud.Layout, level, part, idx) : AppleParts.Card(level, part, 0))
                + "\n\n<size=55%><color=#9AA4B5>Toca la misma parte otra vez para cerrar.</color></size>";
            SelectionCard.Ensure().Show(text, new Color(0.35f, 0.85f, 1f));
        }

        /// <summary>Quita la seleccion. restoreLabels = vuelven las etiquetas de la fase.</summary>
        public void ClearSelection(bool restoreLabels)
        {
            bool had = _selPart >= 0;
            _selPart = -1;
            _selIndex = -1;
            if (cloud != null) cloud.SetHighlight(-1);
            if (cloud != null) cloud.frozen = false;
            if (SelectionCard.Instance != null) SelectionCard.Instance.Hide();
            if (_selLabel != null) Destroy(_selLabel.gameObject);
            if (_selAnchor != null) Destroy(_selAnchor.gameObject);
            _selLabel = null;
            _selAnchor = null;
            if (had && restoreLabels && !transitioning && _labels != null && level < _labels.Length) ShowSet(_labels[level], true, false);
        }

        private bool NearButton()
        {
            if (input == null) return false;
            if (_bracelet != null && _bracelet.HandNear(input.Right)) return true;
            if (!useWorldButtons || (nextButton == null && prevButton == null)) return false;
            Vector3 a = nextButton != null ? nextButton.transform.position : Vector3.zero;
            Vector3 b = prevButton != null ? prevButton.transform.position : Vector3.zero;
            for (int i = 0; i < 2; i++)
            {
                HandState h = i == 0 ? input.Left : input.Right;
                if (!h.isTracked) continue;
                if (nextButton != null && Vector3.Distance(h.position, a) < 0.13f) return true;
                if (prevButton != null && Vector3.Distance(h.position, b) < 0.13f) return true;
            }
            return false;
        }

        public void NextLevel()
        {
            if (level < MaxLevel) SetLevel(level + 1, false);
        }

        public void PreviousLevel()
        {
            if (level > 0) SetLevel(level - 1, false);
        }

        // Alias usados por AppBootstrap / HUD.
        public void LevelDown() => NextLevel();
        public void LevelUp() => PreviousLevel();

        public void SetLevel(int newLevel, bool instant)
        {
            if (!IsShown) return; // oculta: teclas del HUD y boton B no hacen nada
            ClearSelection(false);
            newLevel = Mathf.Clamp(newLevel, 0, MaxLevel);
            int old = level;
            level = newLevel;
            if (newLevel < _seen.Length) _seen[newLevel] = true;

            if (instant)
            {
                if (_transition != null) StopCoroutine(_transition);
                _transition = null;
                ApplyImmediate(newLevel);
                ShowLabels(newLevel, true);
                transitioning = false;
                return;
            }

            if (newLevel == old && !transitioning) return;
            if (_transition != null) StopCoroutine(_transition);
            _transition = StartCoroutine(TransitionTo(old, newLevel));
        }

        private void ApplyImmediate(int target)
        {
            cloud.SetMode(target, true);
            SetRootHeight(CenterY(target));

            _moleculeRoot.gameObject.SetActive(!IsEarth && target == (int)AppleLevel.Molecules);
            _moleculeRoot.localScale = Vector3.one * PropScale;
            _atomRoot.gameObject.SetActive(!IsEarth && target == (int)AppleLevel.Atoms);
            _atomRoot.localScale = Vector3.one * PropScale;

            UpdateButtons(target);
        }

        private void UpdateButtons(int target)
        {
            if (useWorldButtons)
            {
                if (nextButton != null) nextButton.gameObject.SetActive(target < MaxLevel);
                if (prevButton != null) prevButton.gameObject.SetActive(target > 0);
            }
            if (_bracelet != null) _bracelet.SetPhase(target, MaxLevel + 1, PhaseName(target));
        }

        public static string PhaseName(int lvl)
        {
            if (Instance != null && Instance.IsEarth)
                return EarthParticles.PhaseNames[Mathf.Clamp(lvl, 0, EarthParticles.PhaseNames.Length - 1)];
            switch ((AppleLevel)lvl)
            {
                case AppleLevel.Whole: return "Manzana";
                case AppleLevel.Cut: return "Corte";
                case AppleLevel.Cells: return "Células";
                case AppleLevel.Molecules: return "Moléculas";
                case AppleLevel.Atoms: return "Átomos";
                default: return "Dentro del átomo";
            }
        }

        // ----------------------------------------------------------- altura por fase
        private float CenterY(int lvl) =>
            _centerY != null && lvl >= 0 && lvl < _centerY.Length ? _centerY[lvl] : appleRoot.position.y;

        private void SetRootHeight(float y)
        {
            appleRoot.position = new Vector3(floorPoint.x, y, floorPoint.z);
        }

        /// <summary>
        /// La manzana entera se apoya en su base; las fases mas grandes suben lo justo
        /// para no meterse en el suelo.
        /// </summary>
        private void ComputeHeights()
        {
            var lay = cloud.Layout;
            int levels = lay.LevelCount;
            var low = new float[levels];
            float minY0 = float.MaxValue, maxY0 = float.MinValue;
            foreach (var p in lay.pos[0]) { minY0 = Mathf.Min(minY0, p.y); maxY0 = Mathf.Max(maxY0, p.y); }
            float h = IsEarth ? earthHeight : targetHeight;
            if (h > 0f && maxY0 > minY0) displayScale = h / (maxY0 - minY0);
            appleRoot.localScale = Vector3.one * displayScale;

            var ys = new float[lay.count];
            for (int l = 0; l < levels; l++)
            {
                for (int i = 0; i < lay.count; i++) ys[i] = lay.pos[l][i].y;
                System.Array.Sort(ys);
                low[l] = ys[Mathf.Clamp((int)(lay.count * 0.01f), 0, lay.count - 1)];
            }
            _levelRadius = new float[levels];
            for (int l = 0; l < levels; l++)
            {
                float m = 0f;
                foreach (var q in lay.pos[l]) m = Mathf.Max(m, q.magnitude);
                _levelRadius[l] = m * displayScale * 0.92f;
            }
            _centerY = new float[levels];
            float c0 = floorPoint.y + pedestalHeight - minY0 * displayScale;
            _centerY[0] = c0;
            for (int l = 1; l < levels; l++)
                _centerY[l] = Mathf.Min(Mathf.Max(c0, floorPoint.y + floorMargin - low[l] * displayScale), Mathf.Max(c0, floorPoint.y + maxCenterHeight));
        }

        private IEnumerator TransitionTo(int oldLevel, int target)
        {
            transitioning = true;
            HideLabels(oldLevel, false);

            if (AudioManager.Instance != null) AudioManager.Instance.Play(SoundId.Level);

            cloud.SetMode(target, false);
            float fromY = appleRoot.position.y, toY = CenterY(target);

            Transform propsOut = PropsFor(oldLevel);
            Transform propsIn = PropsFor(target);
            if (propsIn == propsOut) propsOut = null;
            if (propsIn != null)
            {
                propsIn.gameObject.SetActive(true);
                propsIn.localScale = Vector3.one * (0.02f * PropScale);
            }

            // Los modelos grandes salen al principio del vuelo y entran al final.
            float duration = Mathf.Max(0.2f, cloud.morphDuration);
            float t = 0f;
            while (t < 1f)
            {
                t += Time.deltaTime / duration;
                float tt = Mathf.Clamp01(t);
                float ey = tt < 0.5f ? 4f * tt * tt * tt : 1f - Mathf.Pow(-2f * tt + 2f, 3f) / 2f;
                SetRootHeight(Mathf.Lerp(fromY, toY, ey));
                if (propsOut != null)
                    propsOut.localScale = Vector3.one * (PropScale * Mathf.Lerp(1f, 0.02f, Mathf.SmoothStep(0f, 1f, tt / 0.35f)));
                if (propsIn != null)
                    propsIn.localScale = Vector3.one * (PropScale * Mathf.Lerp(0.02f, 1f, Mathf.SmoothStep(0f, 1f, (tt - 0.55f) / 0.45f)));
                yield return null;
            }

            if (propsOut != null)
            {
                propsOut.localScale = Vector3.one * PropScale;
                propsOut.gameObject.SetActive(false);
            }
            if (propsIn != null) propsIn.localScale = Vector3.one * PropScale;
            SetRootHeight(toY);

            UpdateButtons(target);
            ShowLabels(target, false);
            _transition = null;
            transitioning = false;
        }

        private Transform PropsFor(int lvl)
        {
            if (IsEarth) return null;
            if (lvl == (int)AppleLevel.Molecules) return _moleculeRoot;
            if (lvl == (int)AppleLevel.Atoms) return _atomRoot;
            return null;
        }

        // ----------------------------------------------------------- nivel 2: la Tierra
        private Coroutine _toEarth;

        /// <summary>
        /// La manzana se deshace en espiral y las particulas se juntan formando la Tierra en el mismo
        /// lugar (sus 7 fases se recorren con el brazalete). Devuelve cuanto tarda en total.
        /// </summary>
        public float GoToEarth()
        {
            if (IsEarth || cloud == null) return 0f;
            if (!IsShown) { IsShown = true; appleRoot.gameObject.SetActive(true); if (stand != null) stand.SetActive(true); }
            if (_toEarth != null) StopCoroutine(_toEarth);
            _toEarth = StartCoroutine(EarthRoutine());
            return disperseDuration + 0.3f + appearDuration;
        }

        private IEnumerator EarthRoutine()
        {
            ClearSelection(false);
            if (_transition != null) StopCoroutine(_transition);
            _transition = null;
            if (_appear != null) StopCoroutine(_appear);
            _appear = null;
            transitioning = true;
            ShowLabels(-1, false);
            if (_moleculeRoot != null) _moleculeRoot.gameObject.SetActive(false);
            if (_atomRoot != null) _atomRoot.gameObject.SetActive(false);
            if (AudioManager.Instance != null) AudioManager.Instance.Play(SoundId.Level);

            cloud.Disperse(disperseDuration);
            while (cloud.IsMorphing) yield return null;
            yield return new WaitForSeconds(0.3f);

            world = 1;
            var lay = EarthParticles.Build();
            if (lay == null) { transitioning = false; yield break; }
            cloud.UseLayout(lay);
            level = 0;
            _seen = new bool[lay.LevelCount];
            _seen[0] = true;
            ComputeHeights();
            SetRootHeight(CenterY(0));
            if (_earthLabels == null) BuildEarthLabels();
            _labels = _earthLabels;
            BuildBonds();
            UpdateButtons(0);

            cloud.Assemble(appearDuration);
            if (AudioManager.Instance != null) AudioManager.Instance.Play(SoundId.Level);
            while (cloud.IsMorphing) yield return null;
            transitioning = false;
            ShowLabels(level, false);
            _toEarth = null;
        }

        private void BuildEarthLabels()
        {
            LabelSystem labels = LabelSystem.Instance;
            var defs = cloud.Layout.labels;
            _earthLabels = new LabelView[cloud.LevelCount][];
            for (int l = 0; l < _earthLabels.Length; l++)
            {
                var set = new System.Collections.Generic.List<LabelView>();
                if (labels != null && defs != null)
                    foreach (var d in defs)
                    {
                        if (d.level != l) continue;
                        // Hacia afuera del centro (al lado) y hacia el jugador.
                        Vector3 side = new Vector3(d.local.x, d.local.y, 0f);
                        side = side.sqrMagnitude > 1e-8f ? side.normalized : Vector3.up;
                        Vector3 off = new Vector3(side.x * 0.1f, side.y * 0.07f + 0.03f, -0.13f);
                        var v = labels.Create(d.text, labels.CreateAnchor(appleRoot, d.local, "T_" + l + "_" + set.Count), off * labelOffsetScale);
                        v.growPerMeter = labelGrowPerMeter;
                        _allLabels.Add(v);
                        _labelBaseOffset.Add(v.offset);
                        v.offset = appleRoot.rotation * v.offset;
                        v.Hide(true);
                        set.Add(v);
                    }
                _earthLabels[l] = set.ToArray();
            }
        }

        /// <summary>Enlaces de los cristales (lineas grises), solo en esa fase.</summary>
        private void BuildBonds()
        {
            if (_bonds != null) Destroy(_bonds);
            var lay = cloud.Layout;
            if (lay.bonds == null || lay.bondLevel < 0 || content == null || content.line == null) return;
            Vector3[] p = lay.pos[lay.bondLevel];
            int nb = lay.bonds.Length / 2;
            var verts = new Vector3[nb * 2];
            var cols = new Color[nb * 2];
            var idx = new int[nb * 2];
            var col = new Color(0.6f, 0.64f, 0.71f, 0.55f);
            for (int i = 0; i < nb * 2; i++) { verts[i] = p[lay.bonds[i]]; cols[i] = col; idx[i] = i; }
            var mesh = new Mesh { name = "Enlaces", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.vertices = verts;
            mesh.colors = cols;
            mesh.SetIndices(idx, MeshTopology.Lines, 0);
            mesh.RecalculateBounds();
            _bonds = new GameObject("Enlaces");
            _bonds.transform.SetParent(cloud.transform, false);
            _bonds.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = _bonds.AddComponent<MeshRenderer>();
            mr.sharedMaterial = content.line;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            _bonds.SetActive(false);
        }

        // ----------------------------------------------------------- visuales
        private void BuildVisuals()
        {
            // La manzana entera tambien es de particulas (como la referencia "manzana molecular").
            var cloudGo = new GameObject("Particles");
            cloudGo.transform.SetParent(appleRoot, false);
            cloud = cloudGo.AddComponent<ParticleCloud>();
            cloud.material = content.particle;
            cloud.input = input;
            cloud.morphDuration = 1.6f;
            ComputeHeights();

            BuildMoleculeProps();
            BuildAtomProps();
        }

        private void BuildMoleculeProps()
        {
            var root = new GameObject("Molecules");
            _moleculeRoot = root.transform;
            _moleculeRoot.SetParent(appleRoot, false);

            _moleculeProps = new Transform[3];
            _moleculeProps[0] = MakeProp(_moleculeRoot, MoleculeFactory.CreateWater(content.molecule),
                new Vector3(-0.235f, 0.035f, -0.02f), 1f);
            _moleculeProps[1] = MakeProp(_moleculeRoot, MoleculeFactory.CreateFructose(content.molecule),
                new Vector3(0f, -0.16f, -0.12f), 1.05f);
            _moleculeProps[2] = MakeProp(_moleculeRoot, MoleculeFactory.CreateCellulose(content.molecule),
                new Vector3(0.235f, 0.04f, -0.02f), 0.85f);

            _moleculeRoot.gameObject.SetActive(false);
        }

        private void BuildAtomProps()
        {
            var root = new GameObject("Atoms");
            _atomRoot = root.transform;
            _atomRoot.SetParent(appleRoot, false);

            _atomProps = new Transform[3];
            _atomProps[0] = MakeProp(_atomRoot, MoleculeFactory.CreateAtom("Carbono", MoleculeFactory.Carbon, 0.034f, content.molecule),
                new Vector3(-0.225f, 0.02f, -0.02f), 1f);
            _atomProps[1] = MakeProp(_atomRoot, MoleculeFactory.CreateAtom("Hidrogeno", MoleculeFactory.Hydrogen, 0.022f, content.molecule),
                new Vector3(0f, -0.16f, -0.12f), 1f);
            _atomProps[2] = MakeProp(_atomRoot, MoleculeFactory.CreateAtom("Oxigeno", MoleculeFactory.Oxygen, 0.030f, content.molecule),
                new Vector3(0.225f, 0.03f, -0.02f), 1f);

            _atomRoot.gameObject.SetActive(false);
        }

        private Transform MakeProp(Transform root, GameObject go, Vector3 localPosition, float scale)
        {
            go.transform.SetParent(root, false);
            go.transform.localPosition = localPosition;
            go.transform.localScale = Vector3.one * scale;

            var grab = go.AddComponent<Grabbable>();
            grab.radius = 0.075f * Mathf.Min(displayScale, propMaxScale);
            grab.returnOnRelease = true;
            grab.CaptureHome();
            return go.transform;
        }

        // ----------------------------------------------------------- etiquetas
        private void BuildLabels()
        {
            LabelSystem labels = LabelSystem.Instance;
            if (labels == null)
            {
                Debug.LogError("[ManzanaTierra] Falta LabelSystem en la escena.");
                return;
            }

            var lay = cloud.Layout;
            Vector3 A(Vector3 refPos, int lvl) => AppleParticles.ToLocal(refPos, lvl);
            Vector3 Cut(float x, float y, float z, float side) =>
                AppleParticles.ToLocal(AppleParticles.CutTransform(new Vector3(x, y, z), side), 1);
            LabelView L(string text, Vector3 local, Vector3 offset) =>
                labels.Create(text, labels.CreateAnchor(appleRoot, local, "A_" + text), offset * labelOffsetScale);

            _labels = new LabelView[AppleParticles.LevelCount][];
            _appleLabels = _labels;

            _labels[0] = new[]
            {
                L("Piel roja", A(AppleParticles.ApplePoint(new Vector3(0.45f, 0.2f, 0.87f), 1f), 0), new Vector3(0.12f, 0.03f, -0.16f)),
                L("Tallo", A(new Vector3(0.07f, 1.02f, 0.05f), 0), new Vector3(-0.07f, 0.09f, -0.14f)),
                L("Hoja", A(new Vector3(0.45f, 1.08f, 0.08f), 0), new Vector3(0.10f, 0.08f, -0.14f))
            };

            _labels[1] = new[]
            {
                L("Piel (epidermis)", Cut(0f, 0.3f, 1.0f, 1f), new Vector3(0.14f, 0.01f, -0.12f)),
                L("Pulpa", Cut(0f, -0.45f, 0.55f, 1f), new Vector3(0.08f, -0.11f, -0.14f)),
                L("Haz vascular", Cut(0f, 0.43f, 0.45f, 1f), new Vector3(0.05f, 0.12f, -0.14f)),
                L("Semilla", Cut(0f, 0.03f, -0.17f, -1f), new Vector3(-0.14f, 0.02f, -0.12f)),
                L("Corazón (carpelo)", Cut(0f, -0.3f, 0.08f, -1f), new Vector3(-0.09f, -0.11f, -0.14f)),
                L("Tallo", Cut(0.03f, 0.85f, 0f, -1f), new Vector3(-0.06f, 0.10f, -0.14f))
            };

            _labels[2] = new[]
            {
                L("Pared celular", lay.cellWall, new Vector3(-0.09f, 0.14f, -0.14f)),
                L("Vacuola", lay.cellVacuole, new Vector3(-0.18f, -0.03f, -0.12f)),
                L("Núcleo", lay.cellNucleus, new Vector3(0.03f, -0.16f, -0.14f)),
                L("Mitocondria", lay.cellMito, new Vector3(0.17f, 0.08f, -0.13f)),
                L("Plastidio", lay.cellPlastid, new Vector3(0.17f, -0.08f, -0.13f))
            };

            _labels[3] = new[]
            {
                labels.Create("Agua  H2O", labels.CreateAnchor(_moleculeProps[0], Vector3.zero, "A_Agua"), new Vector3(-0.02f, 0.09f, -0.12f) * labelOffsetScale),
                labels.Create("Fructosa", labels.CreateAnchor(_moleculeProps[1], Vector3.zero, "A_Fructosa"), new Vector3(0.13f, -0.02f, -0.08f) * labelOffsetScale),
                labels.Create("Celulosa", labels.CreateAnchor(_moleculeProps[2], Vector3.zero, "A_Celulosa"), new Vector3(0f, 0.10f, -0.12f) * labelOffsetScale)
            };

            _labels[4] = new[]
            {
                labels.Create("Carbono  C", labels.CreateAnchor(_atomProps[0], Vector3.zero, "A_C"), new Vector3(-0.06f, 0.085f, -0.12f) * labelOffsetScale),
                labels.Create("Hidrógeno  H", labels.CreateAnchor(_atomProps[1], Vector3.zero, "A_H"), new Vector3(0.12f, -0.02f, -0.08f) * labelOffsetScale),
                labels.Create("Oxígeno  O", labels.CreateAnchor(_atomProps[2], Vector3.zero, "A_O"), new Vector3(0.06f, 0.085f, -0.12f) * labelOffsetScale)
            };

            _labels[5] = new[]
            {
                L("Núcleo: 6 protones + 6 neutrones", lay.atomNucleus, new Vector3(0.05f, 0.035f, -0.10f)),
                labels.Create("Electrón", _electronAnchor = labels.CreateAnchor(appleRoot, lay.atomElectron, "A_Electron"), new Vector3(-0.05f, 0.04f, -0.10f) * labelOffsetScale),
                L("Orbital 1s", lay.atomOrbital1s, new Vector3(0.06f, -0.04f, -0.10f)),
                L("Orbital 2p", lay.atomOrbital2p, new Vector3(0.04f, 0.02f, -0.10f)),
                L("Orbital 2s", lay.atomOrbital2s, new Vector3(-0.06f, -0.03f, -0.10f))
            };

            // Las separaciones de las etiquetas estan en mundo: se guardan para girarlas con la manzana.
            foreach (var set in _labels)
                foreach (var v in set)
                {
                    v.growPerMeter = labelGrowPerMeter;
                    _allLabels.Add(v);
                    _labelBaseOffset.Add(v.offset);
                    v.offset = appleRoot.rotation * v.offset;
                }
        }

        private void ShowLabels(int target, bool instant)
        {
            if (_labels == null) return;
            for (int i = 0; i < _labels.Length; i++) ShowSet(_labels[i], i == target, instant);
        }

        private void HideLabels(int target, bool instant)
        {
            if (_labels == null || target < 0 || target >= _labels.Length) return;
            HideSet(_labels[target], instant);
        }

        private static void ShowSet(LabelView[] set, bool on, bool instant)
        {
            if (set == null) return;
            for (int i = 0; i < set.Length; i++)
            {
                if (on) set[i].Show(instant);
                else set[i].Hide(instant);
            }
        }

        private static void HideSet(LabelView[] set, bool instant)
        {
            if (set == null) return;
            for (int i = 0; i < set.Length; i++) set[i].Hide(instant);
        }
    }
}
