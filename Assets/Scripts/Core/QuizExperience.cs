using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ManzanaTierra
{
    /// <summary>
    /// Las preguntas del villano. Cuando el jugador ya vio las seis fases de la manzana, el villano
    /// pregunta si esta listo y aparece el boton ✓ en el brazalete. Al presionarlo sale un panel
    /// delante del jugador con una pregunta por fase y cuatro opciones (rayo del mando + gatillo,
    /// tocar con el dedo o clic del raton). Acierto: "¡Imposible! Respondiste bien...". Primer
    /// error: "Te daré una oportunidad más". Segundo error: "Adiós, no me sirves" y final de terror.
    /// </summary>
    public class QuizExperience : MonoBehaviour
    {
        public struct Question
        {
            public string q, explain;
            public string[] options;
            public int answer;
            public Question(string q, string[] options, int answer, string explain)
            { this.q = q; this.options = options; this.answer = answer; this.explain = explain; }
        }

        // Una pregunta por fase (lo que explican las tarjetas de la manzana).
        public static readonly Question[] AppleQuestions =
        {
            new Question("¿Qué pigmento le da el color rojo a la piel de la manzana?",
                new[] { "Clorofila", "Antocianinas", "Caroteno", "Melanina" }, 1,
                "Las antocianinas se forman con la luz del sol: el lado que mira al sol es más rojo."),
            new Question("¿Por qué una manzana flota en el agua?",
                new[] { "Porque tiene grasa", "Hasta un 25 % de su volumen es aire", "Porque su piel es impermeable", "Porque sus semillas son livianas" }, 1,
                "Entre las células de la pulpa hay espacios con aire que la hacen menos densa que el agua."),
            new Question("¿Qué parte ocupa casi toda la célula de la pulpa y guarda el jugo?",
                new[] { "El núcleo", "La mitocondria", "La vacuola", "La pared celular" }, 2,
                "La vacuola guarda agua, azúcares y ácido málico, y ocupa casi toda la célula."),
            new Question("¿Cuál es la molécula más abundante en una manzana?",
                new[] { "Glucosa", "Agua  H<sub>2</sub>O", "Fructosa", "Fosfato" }, 1,
                "Cerca del 85 % de la manzana es agua."),
            new Question("¿De qué elemento hay MÁS átomos en una manzana?",
                new[] { "Carbono", "Oxígeno", "Hidrógeno", "Potasio" }, 2,
                "Cada molécula de agua tiene dos hidrógenos: casi 2 de cada 3 átomos son H."),
            new Question("¿Cuántos protones tiene un átomo de carbono?",
                new[] { "4", "6", "8", "12" }, 1,
                "El carbono tiene 6 protones: ese número es el que lo hace carbono."),
        };

        // Nivel 2 (la Tierra): una pregunta por fase.
        public static readonly Question[] EarthQuestions =
        {
            new Question("¿Qué parte de la superficie de la Tierra está cubierta de agua?",
                new[] { "Cerca del 30 %", "Cerca del 50 %", "Cerca del 71 %", "Cerca del 90 %" }, 2,
                "Los océanos cubren el 71 % de la superficie y guardan el 97 % del agua del planeta."),
            new Question("¿En qué capa de la atmósfera está la capa de ozono?",
                new[] { "Troposfera", "Estratosfera", "Mesosfera", "Termosfera" }, 1,
                "Está en la estratosfera, entre 15 y 35 km de altura, y nos protege de los rayos ultravioleta."),
            new Question("¿En qué estado está el núcleo EXTERNO de la Tierra?",
                new[] { "Sólido", "Líquido", "Gaseoso", "Plasma" }, 1,
                "Es hierro y níquel líquidos. Su movimiento genera el campo magnético terrestre."),
            new Question("¿Qué placa se hunde bajo Sudamérica frente a Chile?",
                new[] { "Placa del Pacífico", "Placa de Nazca", "Placa Antártica", "Placa de Cocos" }, 1,
                "La placa de Nazca se hunde bajo la Sudamericana a unos 6–7 cm por año: es una subducción."),
            new Question("¿Qué tipo de roca es el granito?",
                new[] { "Sedimentaria", "Metamórfica", "Ígnea", "Orgánica" }, 2,
                "Es ígnea: magma que se enfrió lentamente bajo la superficie."),
            new Question("¿Qué mineral es la sal común?",
                new[] { "Cuarzo", "Halita", "Calcita", "Hematita" }, 1,
                "La halita (NaCl) tiene una red cúbica: por eso los granos de sal son cubitos."),
            new Question("¿Cuál es el elemento más abundante en la CORTEZA terrestre?",
                new[] { "Hierro", "Silicio", "Oxígeno", "Aluminio" }, 2,
                "El oxígeno es el 46 % de la corteza, unido al silicio y otros elementos en los minerales."),
        };

        /// <summary>0 = preguntas de la manzana, 1 = de la Tierra.</summary>
        public int stage;
        public Question[] Questions => stage == 1 ? EarthQuestions : AppleQuestions;
        private bool _won;

        [Tooltip("Errores permitidos: al pasarse de este numero se pierde (final de terror).")]
        public int mistakesAllowed = 1;
        public float panelDistance = 1.3f;
        public float promptDelay = 1.5f;

        public static QuizExperience Instance { get; private set; }

        private enum State { Waiting, Prompted, Asking, Feedback, Result, Intro }
        private State _state = State.Waiting;
        private float _readyTime = -1f;
        private int _q, _correct, _wrong;
        private bool _voiceBusy;

        private ContentLibrary _content;
        private VRInput _input;
        private AudioSource _voice;
        private AudioClip _clipReady, _clipChance, _clipWin, _clipLose;
        private AudioClip _clipEarthIntro, _clipEarthReady, _clipEarthWin, _clipGood4Earth;
        private AudioClip[] _clipGood;

        private Transform _root;
        private TextMeshPro _header, _title, _status, _question, _feedback, _contText;
        private Renderer[] _badgeR = new Renderer[4];
        private TextMeshPro[] _badgeText = new TextMeshPro[4];
        private Renderer[] _progR;
        private int[] _results; // 0 = pendiente, 1 = bien, 2 = mal
        private Material _textMat;
        private Transform[] _opt = new Transform[4];
        private Renderer[] _optR = new Renderer[4];
        private TextMeshPro[] _optText = new TextMeshPro[4];
        private Transform _cont;
        private Renderer _contR;
        private LineRenderer[] _rays = new LineRenderer[2];
        private bool[] _pokeInside = new bool[2];
        private bool[] _prevTrigger = new bool[2];
        private int _hover = -1;
        private int _picked = -1;
        private float _cooldown;
        private MaterialPropertyBlock _mpb;

        private static readonly Vector2 OptSize = new Vector2(0.86f, 0.085f);
        private static readonly Vector2 ContSize = new Vector2(0.34f, 0.075f);
        private const float OptTop = 0.1f, OptStep = 0.1f, ContY = -0.405f;
        private static readonly Color OptColor = new Color(0.17f, 0.22f, 0.34f), OkColor = new Color(0.2f, 0.62f, 0.3f), BadColor = new Color(0.75f, 0.2f, 0.18f);

        /// <summary>El boton ✓ del brazalete se muestra (el villano ya pregunto si esta listo).</summary>
        public bool ButtonVisible => _state == State.Prompted;
        /// <summary>Se puede empezar (el boton ✓ hace algo).</summary>
        public bool CanStart => _state == State.Prompted && AppleExperience.Instance != null && AppleExperience.Instance.IsShown;
        public bool IsOpen => _state == State.Asking || _state == State.Feedback || _state == State.Result;

        // Subtitulos de las voces (tiempos medidos sobre los audios).
        public SubtitleCue[] readySubtitles =
        {
            new SubtitleCue(0f, 3.4f, "Vaya, vaya... ya viste las seis fases."),
            new SubtitleCue(3.6f, 5.0f, "¿Estás listo?"),
            new SubtitleCue(5.15f, 9.7f, "Presiona el botón azul de tu brazalete, y empezamos con las preguntas."),
        };
        // Una frase distinta para cada acierto (1º, 2º, 3º, 4º, 5º y siguientes).
        [System.NonSerialized] public SubtitleCue[][] goodSubtitles =
        {
            new[] { new SubtitleCue(0f, 3.1f, "¡Imposible! Respondiste bien...") },
            new[] { new SubtitleCue(0f, 2.0f, "Hmm... otra vez bien."), new SubtitleCue(2.2f, 4.35f, "Pura suerte, seguro.") },
            new[] { new SubtitleCue(0f, 1.1f, "¿Otra más?"), new SubtitleCue(1.3f, 3.7f, "Me estás empezando a molestar.") },
            new[] { new SubtitleCue(0f, 3.2f, "¡Grrr! ¿Cómo sabes tanto de manzanas?") },
            new[] { new SubtitleCue(0f, 3.05f, "Esto... no puede estar pasando.") },
        };
        public SubtitleCue[] chanceSubtitles =
        {
            new SubtitleCue(0f, 2.6f, "Mmm... te equivocaste."),
            new SubtitleCue(2.7f, 5.45f, "Te daré una oportunidad más."),
        };
        public SubtitleCue[] winSubtitles =
        {
            new SubtitleCue(0f, 2.1f, "Bueno... ganaste."),
            new SubtitleCue(2.4f, 4.85f, "¿Preparado para el siguiente nivel?"),
        };
        public SubtitleCue[] earthIntroSubtitles =
        {
            new SubtitleCue(0f, 3.3f, "Bien... la manzana era muy fácil."),
            new SubtitleCue(3.6f, 6.2f, "Ahora, algo mucho más grande:"),
            new SubtitleCue(6.5f, 7.7f, "¡La Tierra!"),
            new SubtitleCue(7.8f, 10.95f, "Usa tu brazalete para ver sus siete fases."),
            new SubtitleCue(11f, 14.24f, "Y esta vez... no seré tan amable."),
        };
        public SubtitleCue[] earthReadySubtitles =
        {
            new SubtitleCue(0f, 3.05f, "Ya viste las siete fases de la Tierra."),
            new SubtitleCue(3.15f, 5.9f, "Presiona el botón azul de tu brazalete..."),
            new SubtitleCue(6.1f, 7.76f, "...si te atreves."),
        };
        [System.NonSerialized] public SubtitleCue[] good4EarthSubtitles =
        {
            new SubtitleCue(0f, 3.6f, "¡Grrr! ¿Cómo sabes tanto de la Tierra?"),
        };
        public SubtitleCue[] earthWinSubtitles =
        {
            new SubtitleCue(0f, 1.9f, "¡No! ¡Imposible!"),
            new SubtitleCue(2.0f, 3.5f, "Me ganaste otra vez..."),
            new SubtitleCue(3.6f, 5.52f, "...pero esto no se quedará así."),
        };
        public SubtitleCue[] loseSubtitles =
        {
            new SubtitleCue(0f, 2.8f, "Otra vez mal..."),
            new SubtitleCue(2.85f, 4.4f, "Adiós. ¡No me sirves!"),
        };

        public static QuizExperience Ensure(ContentLibrary content, VRInput input)
        {
            if (Instance != null) return Instance;
            var go = new GameObject("Preguntas");
            var q = go.AddComponent<QuizExperience>();
            q._content = content;
            q._input = input;
            return q;
        }

        private void Awake()
        {
            Instance = this;
            _mpb = new MaterialPropertyBlock();
            _voice = gameObject.AddComponent<AudioSource>();
            _voice.playOnAwake = false;
            _voice.spatialBlend = 0f;
            _clipReady = Resources.Load<AudioClip>("Audio/VozVillanoListo");
            _clipGood = new[]
            {
                Resources.Load<AudioClip>("Audio/VozVillanoBien"),
                Resources.Load<AudioClip>("Audio/VozVillanoBien2"),
                Resources.Load<AudioClip>("Audio/VozVillanoBien3"),
                Resources.Load<AudioClip>("Audio/VozVillanoBien4"),
                Resources.Load<AudioClip>("Audio/VozVillanoBien5"),
            };
            _clipChance = Resources.Load<AudioClip>("Audio/VozVillanoOportunidad");
            _clipWin = Resources.Load<AudioClip>("Audio/VozVillanoGana");
            _clipLose = Resources.Load<AudioClip>("Audio/VozVillanoAdios");
            _clipEarthIntro = Resources.Load<AudioClip>("Audio/VozVillanoTierra");
            _clipEarthReady = Resources.Load<AudioClip>("Audio/VozVillanoListoTierra");
            _clipEarthWin = Resources.Load<AudioClip>("Audio/VozVillanoGanaTierra");
            _clipGood4Earth = Resources.Load<AudioClip>("Audio/VozVillanoBien4Tierra");
        }

        private void Start()
        {
            if (_content == null) _content = AppBootstrap.Content;
            if (_input == null) _input = VRInput.Instance;
            Build();
        }

        // ------------------------------------------------------------------ construccion
        private Material Mat(Color c, string name)
        {
            Material src = _content != null && _content.button != null ? _content.button : (_content != null ? _content.pedestal : null);
            var m = src != null ? new Material(src) : new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            m.name = name;
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
            if (m.HasProperty("_Color")) m.SetColor("_Color", c);
            if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", Texture2D.whiteTexture);
            return m;
        }

        private Transform Box(Transform parent, string name, Vector3 size, Material mat, Vector3 pos)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.AddComponent<MeshFilter>().sharedMesh = MeshUtil.CreateBox(size);
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return go.transform;
        }

        private TextMeshPro Text(Transform parent, string name, Vector3 pos, Vector2 size, float fontSize, Color color, TextAlignmentOptions align, bool wrap)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            var t = go.AddComponent<TextMeshPro>();
            if (_content != null && _content.labelFont != null) t.font = _content.labelFont;
            t.rectTransform.sizeDelta = size;
            t.enableAutoSizing = true;
            t.fontSizeMin = fontSize * 0.5f;
            t.fontSizeMax = fontSize;
            t.alignment = align;
            t.textWrappingMode = wrap ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
            t.color = color;
            return t;
        }

        // Material plano (sin luz, con transparencia) para el panel redondeado.
        private Material Flat(Color c, int queue, string name)
        {
            Shader unlit = Shader.Find("ManzanaTierra/UnlitTransparent");
            Material m = _content != null && _content.labelBackground != null ? new Material(_content.labelBackground)
                : (unlit != null ? new Material(unlit) : Mat(c, name));
            m.name = name;
            if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", Texture2D.whiteTexture);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
            m.renderQueue = queue;
            return m;
        }

        private Transform Round(Transform parent, string name, float w, float h, float r, Material mat, Vector3 pos)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            var mesh = new Mesh { name = name };
            Subtitles.BuildRoundedRect(mesh, w, h, r);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            return go.transform;
        }

        private TextMeshPro Label(string name, Vector3 pos, Vector2 size, float fontSize, Color color, TextAlignmentOptions align, bool wrap)
        {
            var t = Text(_root, name, pos, size, fontSize, color, align, wrap);
            if (_textMat == null)
            {
                _textMat = new Material(t.fontSharedMaterial) { name = "QuizTexto" };
                _textMat.renderQueue = 3100; // siempre encima de las placas
            }
            t.fontSharedMaterial = _textMat;
            return t;
        }

        private static readonly Color Cyan = new Color(0.35f, 0.85f, 1f);
        private static readonly Color BadgeColor = new Color(0.27f, 0.35f, 0.53f);

        private void Build()
        {
            _root = new GameObject("PanelPreguntas").transform;
            _root.SetParent(transform, false);
            const float Z = -0.002f;

            // Marco con brillo, fondo y barra de titulo.
            Round(_root, "Borde", 1.03f, 1.01f, 0.055f, Flat(new Color(0.35f, 0.85f, 1f, 0.55f), 2999, "QuizBorde"), new Vector3(0f, 0f, 0.003f));
            Round(_root, "Fondo", 1.0f, 0.98f, 0.05f, Flat(new Color(0.045f, 0.06f, 0.11f, 0.97f), 3000, "QuizFondo"), Vector3.zero);
            Round(_root, "Barra", 0.94f, 0.075f, 0.03f, Flat(new Color(0.09f, 0.14f, 0.24f, 1f), 3001, "QuizBarra"), new Vector3(0f, 0.425f, Z));
            _title = Label("Titulo", new Vector3(-0.2f, 0.425f, Z * 3), new Vector2(0.48f, 0.05f), 0.3f, Cyan, TextAlignmentOptions.Left, false);
            _title.fontStyle = FontStyles.Bold;
            _title.characterSpacing = 6f;
            _title.text = "PRUEBA DEL VILLANO";
            _header = Label("Contador", new Vector3(0.22f, 0.425f, Z * 3), new Vector2(0.44f, 0.05f), 0.28f, Color.white, TextAlignmentOptions.Right, false);
            _header.fontStyle = FontStyles.Bold;

            // Progreso: un segmento por pregunta.
            BuildProgress();
            _status = Label("Estado", new Vector3(0f, 0.328f, Z * 3), new Vector2(0.88f, 0.035f), 0.22f, new Color(0.65f, 0.72f, 0.85f), TextAlignmentOptions.Center, false);

            _question = Label("Pregunta", new Vector3(0f, 0.235f, Z * 3), new Vector2(0.88f, 0.15f), 0.55f, Color.white, TextAlignmentOptions.Center, true);
            _question.fontStyle = FontStyles.Bold;

            var optMat = Flat(OptColor, 3001, "QuizOpcion");
            var badgeMat = Flat(BadgeColor, 3002, "QuizLetra");
            string[] letters = { "A", "B", "C", "D" };
            for (int i = 0; i < 4; i++)
            {
                float y = OptTop - i * OptStep;
                _opt[i] = Round(_root, "Opcion" + i, OptSize.x, OptSize.y, 0.03f, optMat, new Vector3(0f, y, Z));
                _optR[i] = _opt[i].GetComponent<Renderer>();
                var badge = Round(_opt[i], "Letra", 0.062f, 0.062f, 0.018f, badgeMat, new Vector3(-OptSize.x * 0.5f + 0.05f, 0f, Z));
                _badgeR[i] = badge.GetComponent<Renderer>();
                _badgeText[i] = Label("LetraTexto" + i, new Vector3(-OptSize.x * 0.5f + 0.05f, y, Z * 4), new Vector2(0.06f, 0.06f), 0.36f, Color.white, TextAlignmentOptions.Center, false);
                _badgeText[i].fontStyle = FontStyles.Bold;
                _badgeText[i].text = letters[i];
                _optText[i] = Label("TextoOpcion" + i, new Vector3(0.045f, y, Z * 4), new Vector2(OptSize.x - 0.13f, OptSize.y - 0.01f), 0.4f, Color.white, TextAlignmentOptions.Left, false);
            }

            _feedback = Label("Explicacion", new Vector3(0f, -0.31f, Z * 3), new Vector2(0.88f, 0.1f), 0.34f, Color.white, TextAlignmentOptions.Center, true);
            _cont = Round(_root, "Continuar", ContSize.x, ContSize.y, 0.035f, Flat(new Color(0.25f, 0.6f, 1f), 3001, "QuizContinuar"), new Vector3(0f, ContY, Z));
            _contR = _cont.GetComponent<Renderer>();
            _contText = Label("TextoContinuar", new Vector3(0f, ContY, Z * 4), new Vector2(ContSize.x - 0.04f, ContSize.y - 0.01f), 0.38f, Color.white, TextAlignmentOptions.Center, false);
            _contText.fontStyle = FontStyles.Bold;

            for (int i = 0; i < 2; i++)
            {
                var lgo = new GameObject(i == 0 ? "RayoPreguntaIzq" : "RayoPreguntaDer");
                lgo.transform.SetParent(transform, false);
                var lr = lgo.AddComponent<LineRenderer>();
                if (_content != null && _content.line != null) lr.sharedMaterial = _content.line;
                lr.positionCount = 2;
                lr.useWorldSpace = true;
                lr.widthMultiplier = 0.006f;
                lr.startColor = lr.endColor = new Color(0.4f, 0.9f, 1f);
                lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                lr.enabled = false;
                _rays[i] = lr;
            }
            _root.gameObject.SetActive(false);
        }

        private int _progCount = -1;

        /// <summary>Barra de progreso: un segmento por pregunta del set actual.</summary>
        private void BuildProgress()
        {
            int n = Questions.Length;
            if (_progCount == n) return;
            if (_progR != null) foreach (var r in _progR) if (r != null) Destroy(r.gameObject);
            _progCount = n;
            _progR = new Renderer[n];
            _results = new int[n];
            var progMat = Flat(Color.white, 3001, "QuizProgreso");
            float segW = 0.88f / n;
            for (int i = 0; i < n; i++)
                _progR[i] = Round(_root, "Progreso" + i, segW - 0.016f, 0.014f, 0.007f, progMat,
                    new Vector3(-0.44f + segW * (i + 0.5f), 0.365f, -0.002f)).GetComponent<Renderer>();
        }

        // ------------------------------------------------------------------ flujo
        private void Update()
        {
            if (_input == null) _input = VRInput.Instance;
            var apple = AppleExperience.Instance;

            if (_state == State.Waiting)
            {
                // Ya vio las seis fases y el villano termino de hablar: pregunta si esta listo.
                bool ready = apple != null && apple.IsShown && apple.AllPhasesSeen && !apple.transitioning && VillainEvent.Current == null;
                if (!ready) _readyTime = -1f;
                else if (_readyTime < 0f) _readyTime = Time.time + promptDelay;
                else if (Time.time >= _readyTime) Prompt();
            }

            if (IsOpen) UpdatePanelInput();
            else HideRays();
        }

        private void Prompt()
        {
            _state = State.Prompted;
            float len = stage == 1 && _clipEarthReady != null ? Say(_clipEarthReady, earthReadySubtitles) : Say(_clipReady, readySubtitles);
            var br = WristBracelet.Instance;
            if (br != null) br.Highlight(WristBracelet.PartCheck, Mathf.Max(6f, len + 4f));
        }

        private float Say(AudioClip clip, SubtitleCue[] cues)
        {
            if (clip == null) return 0f;
            _voice.Stop();
            _voice.clip = clip;
            _voice.Play();
            if (cues != null && cues.Length > 0) Subtitles.Ensure().Play(_voice, cues);
            return clip.length;
        }

        /// <summary>Boton ✓ del brazalete: empieza las preguntas.</summary>
        public void Begin()
        {
            if (!CanStart) return;
            if (_voice.isPlaying) { _voice.Stop(); Subtitles.Ensure().Stop(); }
            PlacePanel();
            _root.gameObject.SetActive(true);
            BuildProgress();
            _q = 0;
            _correct = 0;
            _wrong = 0;
            _won = false;
            for (int i = 0; i < _results.Length; i++) _results[i] = 0;
            ShowQuestion();
        }

        private void PlacePanel()
        {
            Camera cam = _input != null && _input.headCamera != null ? _input.headCamera : Camera.main;
            if (cam == null) return;
            Vector3 head = cam.transform.position;
            Vector3 fwd = Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up);
            if (fwd.sqrMagnitude < 1e-4f) fwd = Vector3.forward;
            fwd.Normalize();
            Vector3 pos = head + fwd * panelDistance;
            pos.y = head.y - 0.12f;
            _root.position = pos;
            // Inclinado un poco hacia arriba, de cara a los ojos.
            _root.rotation = Quaternion.LookRotation(pos - head, Vector3.up);
        }

        private void ShowQuestion()
        {
            _state = State.Asking;
            _picked = -1;
            var qq = Questions[_q];
            _header.text = "Pregunta " + (_q + 1) + " / " + Questions.Length;
            _status.text = "Fase " + (_q + 1) + "  ·  " + AppleExperience.PhaseName(_q) + "      "
                + (_wrong > 0 ? "<color=#FF6B5E>Última oportunidad</color>" : "<color=#5BE37A>Tienes 1 oportunidad extra</color>");
            _question.text = qq.q;
            for (int i = 0; i < 4; i++)
            {
                bool has = i < qq.options.Length;
                _opt[i].gameObject.SetActive(has);
                _optText[i].gameObject.SetActive(has);
                _badgeText[i].gameObject.SetActive(has);
                if (has) _optText[i].text = qq.options[i];
            }
            _feedback.text = "Apunta con el mando y aprieta el gatillo, o toca una respuesta con el dedo.";
            _feedback.color = new Color(0.7f, 0.75f, 0.85f);
            _cont.gameObject.SetActive(false);
            _contText.gameObject.SetActive(false);
            _cooldown = 0.4f;
        }

        private void Answer(int i)
        {
            if (_state != State.Asking || i < 0 || i >= Questions[_q].options.Length) return;
            var qq = Questions[_q];
            _picked = i;
            bool ok = i == qq.answer;
            if (ok) _correct++; else _wrong++;
            _results[_q] = ok ? 1 : 2;
            if (AudioManager.Instance != null) AudioManager.Instance.Play(ok ? SoundId.Level : SoundId.Close);
            _feedback.text = (ok ? "<color=#5BE37A><b>¡Correcto!</b></color>  " : "<color=#FF6B5E><b>Incorrecto.</b></color>  ") + qq.explain;
            _feedback.color = Color.white;
            _state = State.Feedback;

            if (!ok && _wrong > mistakesAllowed)
            {
                // Se acabaron las oportunidades: final de terror.
                _cont.gameObject.SetActive(false);
                _contText.gameObject.SetActive(false);
                StartCoroutine(LoseRoutine());
                return;
            }
            if (ok)
            {
                int g = Mathf.Clamp(_correct - 1, 0, _clipGood.Length - 1);
                // Si falta un audio, usa el primero.
                if (_clipGood[g] == null) g = 0;
                if (stage == 1 && g == 3 && _clipGood4Earth != null) Say(_clipGood4Earth, good4EarthSubtitles);
                else Say(_clipGood[g], goodSubtitles[Mathf.Min(g, goodSubtitles.Length - 1)]);
            }
            else Say(_clipChance, chanceSubtitles);
            _contText.text = _q + 1 < Questions.Length ? "Siguiente  >" : "Ver resultado";
            _cont.gameObject.SetActive(true);
            _contText.gameObject.SetActive(true);
            _cooldown = 0.6f;
        }

        private void Continue()
        {
            if (_state == State.Feedback)
            {
                _q++;
                if (_q < Questions.Length) ShowQuestion();
                else ShowResult();
            }
            else if (_state == State.Result) Close();
        }

        private IEnumerator LoseRoutine()
        {
            _state = State.Result;
            yield return new WaitForSeconds(1.6f);
            _root.gameObject.SetActive(false);
            HideRays();
            VillainScare.Begin(_clipLose, loseSubtitles);
        }

        private void ShowResult()
        {
            _state = State.Result;
            _header.text = "Resultado";
            _status.text = "";
            _question.text = "<color=#5BE37A>¡GANASTE!</color>";
            for (int i = 0; i < 4; i++) { _opt[i].gameObject.SetActive(false); _optText[i].gameObject.SetActive(false); _badgeText[i].gameObject.SetActive(false); }
            _optText[0].gameObject.SetActive(true);
            _optText[0].alignment = TextAlignmentOptions.Center;
            _optText[0].text = "Respuestas correctas: <b>" + _correct + " de " + Questions.Length + "</b>";
            _won = true;
            _feedback.text = stage == 0 ? "Le ganaste al villano... por ahora. Prepárate para el siguiente nivel."
                : "¡Completaste el nivel 2! El villano no puede creerlo.";
            _feedback.color = Color.white;
            _contText.text = stage == 0 ? "Siguiente nivel  >" : "Cerrar";
            _cont.gameObject.SetActive(true);
            _contText.gameObject.SetActive(true);
            _cooldown = 0.8f;
            if (AudioManager.Instance != null) AudioManager.Instance.Play(SoundId.Level);
            if (stage == 1 && _clipEarthWin != null) Say(_clipEarthWin, earthWinSubtitles);
            else Say(_clipWin, winSubtitles);
        }

        private void Close()
        {
            _optText[0].alignment = TextAlignmentOptions.Left;
            _root.gameObject.SetActive(false);
            HideRays();
            // Gano con la manzana: empieza el nivel 2 (la Tierra).
            if (_won && stage == 0) { StartCoroutine(EarthLevelRoutine()); return; }
            // Se puede volver a jugar con el ✓ del brazalete.
            _state = State.Prompted;
        }

        /// <summary>Nivel 2: la manzana se deshace, se forma la Tierra y el villano lo presenta.</summary>
        public void StartEarthLevel()
        {
            if (stage == 1) return;
            if (_root != null) _root.gameObject.SetActive(false);
            HideRays();
            StartCoroutine(EarthLevelRoutine());
        }

        private IEnumerator EarthLevelRoutine()
        {
            stage = 1;
            _won = false;
            _state = State.Intro;
            var apple = AppleExperience.Instance;
            float build = apple != null ? apple.GoToEarth() : 0f;
            // La voz empieza cuando la manzana ya se deshizo y la Tierra se empieza a formar.
            yield return new WaitForSeconds(apple != null ? apple.disperseDuration + 0.6f : 0f);
            float len = Say(_clipEarthIntro, earthIntroSubtitles);
            yield return new WaitForSeconds(Mathf.Max(build - apple.disperseDuration - 0.6f, len));
            var br = WristBracelet.Instance;
            if (br != null) br.Highlight(3, 4f);
            BuildProgress();
            // Cuando vea las siete fases, el villano pregunta si esta listo.
            _state = State.Waiting;
            _readyTime = -1f;
        }

        // ------------------------------------------------------------------ entrada
        private Vector2 Local(Vector3 world, out float z)
        {
            Vector3 l = _root.InverseTransformPoint(world);
            z = l.z;
            return new Vector2(l.x, l.y);
        }

        /// <summary>Que boton hay en ese punto del panel: 0..3 opciones, 4 = continuar, -1 nada.</summary>
        private int ButtonAt(Vector2 p)
        {
            if (_state == State.Asking)
            {
                for (int i = 0; i < 4; i++)
                {
                    if (!_opt[i].gameObject.activeSelf) continue;
                    float y = OptTop - i * OptStep;
                    if (Mathf.Abs(p.x) < OptSize.x * 0.5f && Mathf.Abs(p.y - y) < OptSize.y * 0.5f) return i;
                }
            }
            else if (_cont.gameObject.activeSelf)
            {
                if (Mathf.Abs(p.x) < ContSize.x * 0.5f && Mathf.Abs(p.y - ContY) < ContSize.y * 0.5f) return 4;
            }
            return -1;
        }

        private bool RayOnPanel(Ray ray, out Vector3 hit, out Vector2 local)
        {
            hit = Vector3.zero; local = Vector2.zero;
            var plane = new Plane(-_root.forward, _root.position);
            if (!plane.Raycast(ray, out float enter) || enter <= 0f || enter > 8f) return false;
            hit = ray.GetPoint(enter);
            local = Local(hit, out _);
            return Mathf.Abs(local.x) < 0.55f && Mathf.Abs(local.y) < 0.5f;
        }

        private void Click(int b)
        {
            if (b < 0 || _cooldown > 0f) return;
            _cooldown = 0.35f;
            if (b == 4) { if (AudioManager.Instance != null) AudioManager.Instance.Play(SoundId.Click); Continue(); }
            else Answer(b);
        }

        private void UpdatePanelInput()
        {
            _cooldown -= Time.deltaTime;
            _hover = -1;
            if (_input != null)
            {
                for (int i = 0; i < 2; i++)
                {
                    HandState h = i == 0 ? _input.Left : _input.Right;
                    bool trig = h.isTracked && h.triggerHeld;
                    bool down = trig && !_prevTrigger[i];
                    _prevTrigger[i] = trig;

                    // Tocar con el dedo.
                    bool inside = false;
                    if (h.isTracked)
                    {
                        Vector2 p = Local(h.indexTip, out float z);
                        int b = ButtonAt(p);
                        inside = b >= 0 && z > -0.06f && z < 0.03f;
                        if (inside && !_pokeInside[i]) Click(b);
                        if (b >= 0 && inside) _hover = b;
                    }
                    _pokeInside[i] = inside;

                    // Rayo del mando.
                    bool aim = false;
                    if (h.isTracked && h.source == HandSource.Controller && !inside)
                    {
                        var ray = new Ray(h.position, h.rotation * Vector3.forward);
                        if (RayOnPanel(ray, out Vector3 hit, out Vector2 lp))
                        {
                            aim = true;
                            _rays[i].SetPosition(0, ray.origin);
                            _rays[i].SetPosition(1, hit);
                            int b = ButtonAt(lp);
                            if (b >= 0) _hover = b;
                            if (down) Click(b);
                        }
                    }
                    _rays[i].enabled = aim;
                }
            }

            // Sin visor: raton.
            if (_input != null && !_input.xrActive && Mouse.current != null)
            {
                Camera cam = _input.headCamera != null ? _input.headCamera : Camera.main;
                if (cam != null)
                {
                    Ray ray = cam.ScreenPointToRay(Mouse.current.position.ReadValue());
                    if (RayOnPanel(ray, out _, out Vector2 lp))
                    {
                        int b = ButtonAt(lp);
                        if (b >= 0) _hover = b;
                        if (Mouse.current.leftButton.wasPressedThisFrame) Click(b);
                    }
                }
            }

            UpdateColors();
        }

        private void HideRays()
        {
            for (int i = 0; i < 2; i++) if (_rays[i] != null) _rays[i].enabled = false;
        }

        private void SetColor(Renderer r, Color c)
        {
            r.GetPropertyBlock(_mpb);
            _mpb.SetColor("_BaseColor", c);
            _mpb.SetColor("_Color", c);
            r.SetPropertyBlock(_mpb);
        }

        private void UpdateColors()
        {
            var qq = Questions[Mathf.Clamp(_q, 0, Questions.Length - 1)];
            for (int i = 0; i < 4; i++)
            {
                Color c = OptColor;
                if (_state == State.Asking && _hover == i) c = new Color(0.3f, 0.45f, 0.7f);
                if (_state == State.Feedback)
                {
                    if (i == qq.answer) c = OkColor;
                    else if (i == _picked) c = BadColor;
                    else c = Color.Lerp(OptColor, Color.black, 0.35f);
                }
                SetColor(_optR[i], c);
                Color bc = BadgeColor;
                if (_state == State.Feedback && (i == qq.answer || i == _picked)) bc = Color.Lerp(c, Color.white, 0.25f);
                else if (_state == State.Asking && _hover == i) bc = Cyan;
                SetColor(_badgeR[i], bc);
            }
            for (int i = 0; i < _progR.Length; i++)
            {
                Color pc = _results[i] == 1 ? OkColor : _results[i] == 2 ? BadColor
                    : (i == _q && _state != State.Result ? Cyan : new Color(0.25f, 0.29f, 0.38f));
                SetColor(_progR[i], pc);
            }
            Color cc = new Color(0.25f, 0.6f, 1f);
            if (_hover == 4) cc = Color.Lerp(cc, Color.white, 0.35f);
            SetColor(_contR, cc);
        }
    }
}
