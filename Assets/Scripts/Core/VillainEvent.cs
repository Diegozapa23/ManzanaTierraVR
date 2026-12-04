using System.Collections;
using UnityEngine;

namespace ManzanaTierra
{
    /// <summary>
    /// Aparicion del villano (peluche, Resources/Villano):
    /// aparece un agujero negro en el cielo y de el baja una escalera de mano de madera;
    /// el villano sale de espaldas del agujero y baja trepando; la escalera sube y el agujero se cierra;
    /// habla mirando al jugador (boca sincronizada con el audio + subtitulos);
    /// abre un agujero negro en el suelo, se tira dentro y el agujero se cierra.
    /// Todo se construye en tiempo de ejecucion y se destruye al terminar.
    /// La animacion del cuerpo es procedural (HumanPoseHandler, avatar humanoide).
    /// </summary>
    public class VillainEvent : MonoBehaviour
    {
        public static VillainEvent Current { get; private set; }

        [Header("Escalera de mano")]
        [Tooltip("Distancia (en el suelo) del jugador al pie de la escalera.")]
        public float ladderBaseDistance = 4.2f;
        public float ladderHeight = 5.4f;
        [Tooltip("Cuanto mas lejos esta la parte de arriba (inclinacion).")]
        public float ladderLean = 1.0f;
        public float ladderWidth = 0.55f;
        public float rungSpacing = 0.3f;
        [Tooltip("Segundos por travesaño al bajar.")]
        public float climbTimePerRung = 0.3f;

        [Header("Villano")]
        [Tooltip("Distancia del jugador a la que se queda hablando.")]
        public float standDistance = 3.4f;
        public float stepTime = 0.36f;
        [Tooltip("Grados bajo la vista para los subtitulos mientras habla (para no taparlo).")]
        public float subtitleDownAngle = 30f;

        public enum Gesture { Bienvenida, SenalaSuelo, Explica, TeSenala, Amenaza, Retracta, Hombros }

        [System.Serializable]
        public struct VoiceGesture
        {
            public float start, end;   // segundos dentro del audio
            public Gesture gesture;
            public VoiceGesture(float s, float e, Gesture g) { start = s; end = e; gesture = g; }
        }

        [Tooltip("Gestos sincronizados con la voz (segundos dentro del audio VozVillanoBienvenida).")]
        public VoiceGesture[] gestures =
        {
            new VoiceGesture(0.00f, 2.75f, Gesture.Bienvenida),   // ¡Bienvenidooo a mi juego!
            new VoiceGesture(2.90f, 3.70f, Gesture.SenalaSuelo),  // Aquí...
            new VoiceGesture(3.60f, 6.00f, Gesture.Explica),      // ...tendrás que aprender cómo funciona cada cosa,
            new VoiceGesture(6.00f, 8.25f, Gesture.TeSenala),     // y te haré preguntas.
            new VoiceGesture(8.25f, 9.10f, Gesture.Amenaza),      // Si no, morirás...
            new VoiceGesture(9.10f, 10.05f, Gesture.Retracta),    // ¡digo, digo...
            new VoiceGesture(10.00f, 11.20f, Gesture.Hombros),    // ...perderás!
        };

        [Header("Segunda parte: presenta la manzana (misma voz)")]
        [Tooltip("Vacio = Resources/Audio/VozVillanoManzana.")]
        public AudioClip appleVoice;
        public SubtitleCue[] appleSubtitles =
        {
            new SubtitleCue(0.00f, 1.80f, "¡Mira, atrás tuyo!"),
            new SubtitleCue(1.85f, 5.10f, "Está atomizada, y quiero que la observes bien."),
            new SubtitleCue(5.30f, 9.30f, "Presiona la manzana para ver cómo se compone y qué contiene."),
            new SubtitleCue(9.45f, 12.32f, "En base a eso, te haré un par de preguntas."),
        };

        [Header("Tercera parte: explica el brazalete (misma voz, justo despues)")]
        [Tooltip("Vacio = Resources/Audio/VozVillanoBrazalete.")]
        public AudioClip braceletVoice;
        public SubtitleCue[] braceletSubtitles =
        {
            new SubtitleCue(0.00f, 4.20f, "Y mira tu brazo izquierdo: ese brazalete es tu control."),
            new SubtitleCue(4.50f, 9.90f, "Tiene seis fases, desde la manzana entera hasta el interior de un átomo."),
            new SubtitleCue(10.20f, 13.20f, "Con el botón verde avanzas a la siguiente fase,"),
            new SubtitleCue(13.30f, 16.30f, "y con el naranja retrocedes a la anterior."),
            new SubtitleCue(16.50f, 19.50f, "En la pantallita ves en qué fase estás."),
            new SubtitleCue(19.80f, 23.70f, "Para apretar un botón, tócalo con el dedo de tu otra mano,"),
            new SubtitleCue(23.80f, 26.90f, "o acerca el otro mando y aprieta el gatillo."),
        };

        [System.Serializable]
        public struct BraceletCue
        {
            public float start, end;
            [Tooltip("0 = boton <, 1 = boton >, 2 = pantalla, 3 = todo el brazalete")]
            public int part;
            public BraceletCue(float start, float end, int part) { this.start = start; this.end = end; this.part = part; }
        }

        [Tooltip("Que parte del brazalete parpadea mientras la nombra.")]
        public BraceletCue[] braceletHighlights =
        {
            new BraceletCue(0.00f, 4.20f, WristBracelet.PartAll),
            new BraceletCue(4.50f, 9.90f, WristBracelet.PartScreen),
            new BraceletCue(10.20f, 13.20f, WristBracelet.PartNext),
            new BraceletCue(13.30f, 16.30f, WristBracelet.PartPrev),
            new BraceletCue(16.50f, 19.50f, WristBracelet.PartScreen),
            new BraceletCue(19.80f, 26.90f, WristBracelet.PartNext),
            new BraceletCue(19.80f, 26.90f, WristBracelet.PartPrev),
        };

        [Header("Agujeros (circulos negros sin animacion propia)")]
        public float skyHoleRadius = 1.4f;
        public float floorHoleRadius = 0.95f;
        [Tooltip("Segundos que tarda un agujero en abrirse o cerrarse.")]
        public float holeOpenTime = 0.5f;

        // ---------- datos de la secuencia ----------
        private AudioClip _voice;
        private SubtitleCue[] _cues;
        private float _volume = 1f;
        private Vector3 _anchor;      // punto del suelo bajo el jugador al empezar
        private Quaternion _frame;    // hacia donde miraba el jugador (solo giro horizontal)

        private Transform _villain;
        private Animator _anim;
        private HumanPoseHandler _poser;
        private HumanPose _pose;
        private Vector3 _bodyPos0;
        private Quaternion _bodyRot0;
        private float _humanScale = 1f;
        private float[] _rest;
        private SkinnedMeshRenderer[] _mouthRenderers;
        private int[] _mouthIndex;
        private AudioSource _src;
        private readonly float[] _samples = new float[256];
        private float _mouth;
        private bool _pausedVoice;

        private Transform _skyHole, _floorHole;
        private Material _skyMat, _floorMat;
        private Transform[] _rungs;
        private Vector3[] _rungSize;
        private Transform[] _rails;
        private float _railLength;
        private Vector3 _ladderBottom, _ladderTop, _ladderUp, _towardPlayer;

        // ---------- parametros de pose (los mueven las corrutinas; LateUpdate los aplica) ----------
        private float _legSwing;               // +1 = pierna izquierda adelante, -1 = derecha adelante
        private float _liftL, _liftR;          // 0..1 rodilla levantada
        private float _crouch;                 // 0..1 agachado
        private float _armsUp;                 // 0..1 brazos arriba (salto)
        private float _talk;                   // 0..1 gestos de hablar
        private float _climb;                  // 0..1 pose de trepar
        private float _climbPhase;             // radianes del ciclo de trepar
        private float _bodyDrop;               // metros que baja la cadera
        private float _lean;                   // + = inclinado hacia delante
        private float _lookDown;               // 0..1 mira al suelo (cuando se abre el agujero)
        private float _surprise;               // 0..1 brazos abiertos de sorpresa
        private float _t;

        // ---------- indices de musculos ----------
        private static int M(string name)
        {
            string[] n = HumanTrait.MuscleName;
            for (int i = 0; i < n.Length; i++) if (n[i] == name) return i;
            Debug.LogWarning("[Villano] musculo no encontrado: " + name);
            return -1;
        }
        private int _spineFB, _chestFB, _chestTwist, _headNod, _headTilt;
        private int _lulFB, _rulFB, _llls, _rlls, _lfUD, _rfUD;
        private int _laDU, _raDU, _laFB, _raFB, _lfaS, _rfaS;
        private int _lsDU, _rsDU, _headTurn;
        private int[] _fingersL, _fingersR;     // "Stretched" de los cuatro dedos (sin pulgar)
        private int[] _indexR;                  // indice derecho (para señalar)

        private static int[] Muscles(string prefix, string[] fingers)
        {
            var list = new System.Collections.Generic.List<int>();
            string[] n = HumanTrait.MuscleName;
            for (int i = 0; i < n.Length; i++)
                foreach (var f in fingers)
                    if (n[i].StartsWith(prefix + " " + f + " ") && n[i].EndsWith("Stretched")) list.Add(i);
            return list.ToArray();
        }

        /// <summary>Empieza la aparicion delante del jugador. Devuelve false si falta el modelo.</summary>
        public static bool Begin(AudioClip voice, SubtitleCue[] cues, float volume)
        {
            if (Current != null) return true;
            var prefab = Resources.Load<GameObject>("Villano/Villano");
            if (prefab == null) { Debug.LogWarning("[Villano] Falta Resources/Villano/Villano"); return false; }
            var ev = new GameObject("EventoVillano").AddComponent<VillainEvent>();
            ev._voice = voice; ev._cues = cues; ev._volume = volume;
            ev.StartCoroutine(ev.Run(prefab));
            return true;
        }

        private void Awake() { Current = this; }
        private void OnDestroy()
        {
            if (Current == this) Current = null;
            if (_skyMat != null) Destroy(_skyMat);
            if (_floorMat != null) Destroy(_floorMat);
        }

        // =====================================================================
        private IEnumerator Run(GameObject prefab)
        {
            ComputeFrame();
            BuildVillain(prefab);
            BuildLadder();
            BuildSkyHole();
            _villain.gameObject.SetActive(false);

            // 1) Agujero negro en el cielo.
            Sfx(SoundId.Open);
            yield return Animate(holeOpenTime, u => _skyMat.SetFloat("_Open", Smooth(u)));
            yield return Wait(0.3f);

            // 2) La escalera de mano baja desde el agujero (largueros crecen, travesaños aparecen de arriba a abajo).
            int n = _rungs.Length;
            float build = n * 0.05f + 0.25f;
            StartCoroutine(Animate(build, u => SetRails(Smooth(u))));
            for (int i = n - 1; i >= 0; i--)
            {
                StartCoroutine(ScaleRung(i, true, 0.2f));
                yield return Wait(0.05f);
            }
            Sfx(SoundId.Click);
            yield return Wait(0.45f);

            // 3) El villano sale de espaldas del agujero y baja trepando.
            Quaternion facingLadder = _frame;                       // de espaldas al jugador
            Vector3 hidden = _ladderTop + _frame * Vector3.forward * 0.7f;
            float topH = ladderHeight - rungSpacing;
            _villain.SetPositionAndRotation(hidden, facingLadder);
            _climb = 1f;
            _villain.gameObject.SetActive(true);
            yield return null;

            Vector3 firstHold = ClimbPoint(topH);
            yield return Animate(0.9f, u =>
            {
                _villain.position = Vector3.Lerp(hidden, firstHold, Smooth(u));
                _climbPhase = u * Mathf.PI;
            });

            float duration = topH / rungSpacing * climbTimePerRung;
            float phase0 = _climbPhase;
            int lastRung = -1;
            yield return Animate(duration, u =>
            {
                float h = Mathf.Lerp(topH, 0f, u);
                _villain.position = ClimbPoint(h);
                _climbPhase = phase0 + (topH - h) / rungSpacing * Mathf.PI;
                int r = Mathf.FloorToInt(h / rungSpacing);
                if (r != lastRung) { lastRung = r; if (r % 2 == 0) Sfx(SoundId.Click); }
            });

            // Se baja de la escalera: paso atras, se suelta y se gira hacia el jugador.
            Vector3 foot = _villain.position;
            Vector3 off = W(new Vector3(0f, 0f, standDistance));
            yield return Animate(0.45f, u =>
            {
                _villain.position = Vector3.Lerp(foot, off, Smooth(u)) + Vector3.up * (0.05f * Mathf.Sin(Mathf.PI * u));
                _climb = 1f - Smooth(u);
                _legSwing = -0.5f * Mathf.Sin(Mathf.PI * u);
                _liftR = 0.5f * Mathf.Sin(Mathf.PI * u);
            });
            _climb = 0f; _legSwing = 0f; _liftR = 0f;
            StartCoroutine(RemoveLadderAndSky());
            yield return TurnTo(PlayerPosition(), 0.55f);

            // 4) Habla.
            yield return Talk();

            // 5) Se abre un agujero negro justo debajo de el: mira abajo, se sorprende y cae dentro.
            Vector3 holePos = new Vector3(_villain.position.x, _anchor.y + 0.012f, _villain.position.z);
            BuildFloorHole(holePos);
            Sfx(SoundId.Open);
            StartCoroutine(Animate(holeOpenTime, u => _floorMat.SetFloat("_Open", Smooth(u))));
            yield return Animate(0.4f, u => _lookDown = Smooth(u));
            yield return Animate(0.25f, u => { _surprise = Smooth(u); _lookDown = 1f - 0.5f * Smooth(u); });
            yield return Wait(0.2f);
            yield return Fall();
            _villain.gameObject.SetActive(false);
            // El villano ya no esta: el jugador puede caminar (por ejemplo, alrededor de la manzana).
            if (PlayerLocomotion.Instance != null) PlayerLocomotion.Instance.AllowWalking();
            if (_src != null) _src.Stop();
            yield return Wait(0.35f);
            Sfx(SoundId.Close);
            yield return Animate(holeOpenTime, u => _floorMat.SetFloat("_Open", 1f - Smooth(u)));

            // 6) Segunda parte: aparece la manzana y la voz del villano (ya sin cuerpo) la presenta.
            yield return Wait(0.8f);
            yield return ShowApple();
            if (appleVoice == null) appleVoice = Resources.Load<AudioClip>("Audio/VozVillanoManzana");
            if (appleVoice != null)
            {
                _src.clip = appleVoice;
                _src.volume = _volume;
                _src.Play();
                if (appleSubtitles != null && appleSubtitles.Length > 0) Subtitles.Ensure().Play(_src, appleSubtitles);
                while (_src != null && (_src.isPlaying || _pausedVoice)) yield return null;
            }

            // 7) Explica el brazalete del brazo izquierdo; cada parte parpadea cuando la nombra.
            yield return Wait(0.6f);
            if (braceletVoice == null) braceletVoice = Resources.Load<AudioClip>("Audio/VozVillanoBrazalete");
            if (braceletVoice != null)
            {
                _src.clip = braceletVoice;
                _src.volume = _volume;
                _src.Play();
                if (braceletSubtitles != null && braceletSubtitles.Length > 0) Subtitles.Ensure().Play(_src, braceletSubtitles);
                var lit = new bool[braceletHighlights != null ? braceletHighlights.Length : 0];
                while (_src != null && (_src.isPlaying || _pausedVoice))
                {
                    float at = _src.time;
                    var br = WristBracelet.Instance;
                    for (int i = 0; i < lit.Length; i++)
                    {
                        var cue = braceletHighlights[i];
                        if (!lit[i] && at >= cue.start && at < cue.end && br != null)
                        {
                            lit[i] = true;
                            br.Highlight(cue.part, cue.end - at);
                        }
                    }
                    yield return null;
                }
            }

            Destroy(gameObject);
        }

        // =====================================================================
        // Construccion
        private void ComputeFrame()
        {
            Camera cam = (VRInput.Instance != null && VRInput.Instance.headCamera != null) ? VRInput.Instance.headCamera : Camera.main;
            Transform head = cam != null ? cam.transform : null;
            Transform rig = head != null ? head.parent : null;
            float floorY = rig != null ? rig.position.y : 0f;
            Vector3 fwd = head != null ? head.forward : Vector3.forward;
            fwd.y = 0f;
            if (fwd.sqrMagnitude < 1e-4f) fwd = Vector3.forward;
            _frame = Quaternion.LookRotation(fwd.normalized, Vector3.up);
            Vector3 p = head != null ? head.position : Vector3.zero;
            _anchor = new Vector3(p.x, floorY, p.z);
        }

        /// <summary>Del marco del jugador (x derecha, y arriba, z delante) al mundo.</summary>
        private Vector3 W(Vector3 local) => _anchor + _frame * local;

        private Vector3 PlayerPosition()
        {
            Camera cam = Camera.main;
            if (VRInput.Instance != null && VRInput.Instance.headCamera != null) cam = VRInput.Instance.headCamera;
            return cam != null ? cam.transform.position : _anchor;
        }

        /// <summary>Donde estan los pies del villano cuando pisa la escalera a la altura h.</summary>
        private Vector3 ClimbPoint(float h)
        {
            Vector3 onLadder = _ladderBottom + _ladderUp * (h / Mathf.Max(0.1f, _ladderUp.y));
            return onLadder + _towardPlayer * 0.2f;
        }

        private void BuildVillain(GameObject prefab)
        {
            var go = Instantiate(prefab, transform);
            go.name = "Villano";
            _villain = go.transform;
            _anim = go.GetComponent<Animator>();
            _anim.applyRootMotion = false;
            _anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            _anim.enabled = false; // la pose la ponemos nosotros

            // Pose de referencia en el origen: SetHumanPose interpreta la posicion del cuerpo relativa al personaje.
            _villain.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            _humanScale = Mathf.Max(0.01f, _anim.humanScale);
            _poser = new HumanPoseHandler(_anim.avatar, _villain);
            _pose = new HumanPose();
            _poser.GetHumanPose(ref _pose);
            _bodyPos0 = _pose.bodyPosition;
            _bodyRot0 = _pose.bodyRotation;
            _rest = (float[])_pose.muscles.Clone();

            _spineFB = M("Spine Front-Back"); _chestFB = M("Chest Front-Back"); _chestTwist = M("Chest Twist Left-Right");
            _headNod = M("Head Nod Down-Up"); _headTilt = M("Head Tilt Left-Right");
            _lulFB = M("Left Upper Leg Front-Back"); _rulFB = M("Right Upper Leg Front-Back");
            _llls = M("Left Lower Leg Stretch"); _rlls = M("Right Lower Leg Stretch");
            _lfUD = M("Left Foot Up-Down"); _rfUD = M("Right Foot Up-Down");
            _laDU = M("Left Arm Down-Up"); _raDU = M("Right Arm Down-Up");
            _laFB = M("Left Arm Front-Back"); _raFB = M("Right Arm Front-Back");
            _lfaS = M("Left Forearm Stretch"); _rfaS = M("Right Forearm Stretch");
            _lsDU = M("Left Shoulder Down-Up"); _rsDU = M("Right Shoulder Down-Up"); _headTurn = M("Head Turn Left-Right");
            _fingersL = Muscles("Left", new[] { "Index", "Middle", "Ring", "Little" });
            _fingersR = Muscles("Right", new[] { "Index", "Middle", "Ring", "Little" });
            _indexR = Muscles("Right", new[] { "Index" });

            // Reposo: brazos abajo y codos un poco doblados (el modelo viene en T).
            _rest[_laDU] = _rest[_raDU] = -0.75f;
            _rest[_laFB] = _rest[_raFB] = 0.3f;
            _rest[_lfaS] = _rest[_rfaS] = 0.7f;

            // Boca: blendshape "Boca_Abierta" en el cuerpo y en la cavidad.
            var smrs = go.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            var list = new System.Collections.Generic.List<SkinnedMeshRenderer>();
            var idx = new System.Collections.Generic.List<int>();
            foreach (var smr in smrs)
            {
                smr.updateWhenOffscreen = true;
                if (smr.sharedMesh == null) continue;
                int b = smr.sharedMesh.GetBlendShapeIndex("Boca_Abierta");
                if (b >= 0) { list.Add(smr); idx.Add(b); }
            }
            _mouthRenderers = list.ToArray();
            _mouthIndex = idx.ToArray();

            // La voz va en el objeto del evento (sigue sonando aunque el villano ya no este).
            _src = gameObject.AddComponent<AudioSource>();
            _src.playOnAwake = false;
            _src.spatialBlend = 0f;
        }

        private Material LoadMat(string path, string fallbackShader)
        {
            var m = Resources.Load<Material>(path);
            if (m != null) return new Material(m);
            var sh = Shader.Find(fallbackShader);
            return sh != null ? new Material(sh) : null;
        }

        private Transform MakeQuad(string name, Material mat, float size)
        {
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Destroy(q.GetComponent<Collider>());
            q.name = name;
            q.transform.SetParent(transform, false);
            q.transform.localScale = Vector3.one * size;
            var mr = q.GetComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            return q.transform;
        }

        private void BuildSkyHole()
        {
            _skyMat = LoadMat("Villano/AgujeroNegro", "ManzanaTierra/BlackHole");
            _skyMat.SetFloat("_Open", 0f);
            _skyHole = MakeQuad("AgujeroCielo", _skyMat, skyHoleRadius * 2f);
            // Centrado un poco por encima de la punta de la escalera, mirando al jugador.
            _skyHole.SetPositionAndRotation(_ladderTop + Vector3.up * 0.75f + _frame * Vector3.forward * 0.12f, _frame);
        }

        private void BuildFloorHole(Vector3 pos)
        {
            _floorMat = LoadMat("Villano/AgujeroNegro", "ManzanaTierra/BlackHole");
            _floorMat.SetFloat("_Open", 0f);
            _floorHole = MakeQuad("AgujeroSuelo", _floorMat, floorHoleRadius * 2f);
            _floorHole.SetPositionAndRotation(pos, _frame * Quaternion.Euler(90f, 0f, 0f));
        }

        private void BuildLadder()
        {
            var wood = Resources.Load<Material>("Villano/Escalon");
            var root = new GameObject("EscaleraDeMano").transform;
            root.SetParent(transform, false);

            _ladderBottom = W(new Vector3(0f, 0f, ladderBaseDistance));
            _ladderTop = W(new Vector3(0f, ladderHeight, ladderBaseDistance + ladderLean));
            _ladderUp = (_ladderTop - _ladderBottom).normalized;
            Vector3 right = _frame * Vector3.right;
            _towardPlayer = Vector3.Cross(_ladderUp, right).normalized; // perpendicular a la escalera, hacia el jugador
            if (Vector3.Dot(_towardPlayer, _frame * Vector3.back) < 0f) _towardPlayer = -_towardPlayer;
            Quaternion ladderRot = Quaternion.LookRotation(-_towardPlayer, _ladderUp);

            // Largueros: pivote arriba, crecen hacia abajo.
            _rails = new Transform[2];
            _railLength = (_ladderTop - _ladderBottom).magnitude + 0.15f;
            for (int k = 0; k < 2; k++)
            {
                float x = (k == 0 ? -1f : 1f) * ladderWidth * 0.5f;
                var pivot = new GameObject("Larguero" + k).transform;
                pivot.SetParent(root, false);
                pivot.SetPositionAndRotation(_ladderTop + right * x + _ladderUp * 0.15f, Quaternion.LookRotation(-_ladderUp, -_towardPlayer));
                var beam = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Destroy(beam.GetComponent<Collider>());
                beam.name = "Viga";
                beam.transform.SetParent(pivot, false);
                beam.transform.localPosition = new Vector3(0f, 0f, 0.5f);
                beam.transform.localScale = new Vector3(0.055f, 0.085f, 1f);
                var mr = beam.GetComponent<MeshRenderer>();
                if (wood != null) mr.sharedMaterial = wood;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                pivot.localScale = new Vector3(1f, 1f, 0.0001f);
                pivot.gameObject.SetActive(false);
                _rails[k] = pivot;
            }

            // Travesaños.
            int count = Mathf.Max(2, Mathf.FloorToInt(ladderHeight / rungSpacing));
            _rungs = new Transform[count];
            _rungSize = new Vector3[count];
            for (int i = 0; i < count; i++)
            {
                float h = rungSpacing * (i + 1) - 0.02f;
                Vector3 p = _ladderBottom + _ladderUp * (h / _ladderUp.y);
                var r = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                Destroy(r.GetComponent<Collider>());
                r.name = "Travesaño" + i;
                r.transform.SetParent(root, false);
                r.transform.SetPositionAndRotation(p, ladderRot * Quaternion.Euler(0f, 0f, 90f));
                _rungSize[i] = new Vector3(0.04f, ladderWidth * 0.5f, 0.04f); // cilindro: alto 2 en Y
                r.transform.localScale = Vector3.zero;
                var mr = r.GetComponent<MeshRenderer>();
                if (wood != null) mr.sharedMaterial = wood;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                _rungs[i] = r.transform;
            }
        }

        private void SetRails(float fraction)
        {
            if (_rails == null) return;
            foreach (var r in _rails)
            {
                if (r == null) continue;
                // Con largo 0 la seccion de la viga seguiria viendose: se oculta.
                r.gameObject.SetActive(fraction > 0.002f);
                r.localScale = new Vector3(1f, 1f, Mathf.Max(0.0001f, _railLength * fraction));
            }
        }

        private IEnumerator ScaleRung(int i, bool show, float dur)
        {
            Transform r = _rungs[i];
            Vector3 size = _rungSize[i];
            yield return Animate(dur, u => r.localScale = size * (show ? Smooth(u) : 1f - Smooth(u)));
        }

        private IEnumerator RemoveLadderAndSky()
        {
            // La escalera sube y se mete en el agujero: travesaños de abajo a arriba, largueros se recogen hacia arriba.
            int n = _rungs.Length;
            StartCoroutine(Animate(n * 0.04f + 0.2f, u => SetRails(1f - Smooth(u))));
            for (int i = 0; i < n; i++)
            {
                StartCoroutine(ScaleRung(i, false, 0.15f));
                yield return Wait(0.04f);
            }
            yield return Wait(0.3f);
            Sfx(SoundId.Close);
            yield return Animate(holeOpenTime, u => _skyMat.SetFloat("_Open", 1f - Smooth(u)));
            if (_skyHole != null) _skyHole.gameObject.SetActive(false);
        }

        // =====================================================================
        // Movimiento del villano
        private IEnumerator TurnTo(Vector3 target, float dur)
        {
            Vector3 d = target - _villain.position; d.y = 0f;
            if (d.sqrMagnitude < 1e-4f) yield break;
            Quaternion a = _villain.rotation, b = Quaternion.LookRotation(d.normalized, Vector3.up);
            yield return Animate(dur, u =>
            {
                _villain.rotation = Quaternion.Slerp(a, b, Smooth(u));
                _legSwing = 0.25f * Mathf.Sin(Mathf.PI * u);   // pasito al girar
                _liftL = 0.4f * Mathf.Sin(Mathf.PI * u);
            });
            _legSwing = 0f; _liftL = 0f;
        }

        private IEnumerator Talk()
        {
            yield return Animate(0.35f, u => _talk = u);
            if (_voice != null)
            {
                _src.clip = _voice;
                _src.volume = _volume;
                _src.Play();
                Subtitles subs = null;
                float oldAngle = 0f;
                if (_cues != null && _cues.Length > 0)
                {
                    // Subtitulos mas abajo para no tapar al villano mientras habla.
                    subs = Subtitles.Ensure();
                    oldAngle = subs.downAngle;
                    subs.downAngle = Mathf.Max(oldAngle, subtitleDownAngle);
                    subs.Play(_src, _cues);
                }
                while (_src != null && (_src.isPlaying || _pausedVoice))
                {
                    // Sigue mirando al jugador si este se mueve.
                    Vector3 d = PlayerPosition() - _villain.position; d.y = 0f;
                    if (d.sqrMagnitude > 1e-3f)
                        _villain.rotation = Quaternion.Slerp(_villain.rotation, Quaternion.LookRotation(d.normalized), 1f - Mathf.Exp(-4f * Time.deltaTime));
                    yield return null;
                }
                if (subs != null) subs.downAngle = oldAngle;
            }
            else yield return Wait(3f);
            _mouth = 0f;
            yield return Animate(0.35f, u => _talk = 1f - u);
            yield return Wait(0.3f);
        }

        /// <summary>
        /// La manzana aparece poco a poco (sus particulas se juntan en espiral). La voz empieza
        /// ("¡Mira!") cuando ya se reconoce la forma, antes de que termine de juntarse.
        /// </summary>
        private IEnumerator ShowApple()
        {
            var apple = AppleExperience.Instance;
            if (apple == null || apple.IsShown || apple.appleRoot == null) yield break;
            apple.Appear();
            Sfx(SoundId.Level);
            // La voz empieza mientras la manzana se va formando.
            yield return Wait(0.4f);
        }

        private IEnumerator Fall()
        {
            // Cae recto hacia abajo, cada vez mas rapido, con los brazos arriba; el suelo tapa lo que queda debajo.
            Sfx(SoundId.Grab);
            Vector3 c = _villain.position;
            yield return Animate(0.8f, u =>
            {
                _villain.position = c + Vector3.down * (2.9f * u * u);
                _armsUp = Smooth(Mathf.Min(1f, u * 3f));
                _surprise = 1f - _armsUp;
                _lookDown = 0.5f * (1f - u);
                _liftL = 0.3f * Smooth(u); _liftR = 0.45f * Smooth(u);
            });
        }

        // =====================================================================
        private void Update()
        {
            _t += Time.deltaTime;
            if (_src == null) return;
            // Con el menu de pausa (timeScale 0) la voz tambien se pausa.
            if (Time.timeScale == 0f && _src.isPlaying) { _src.Pause(); _pausedVoice = true; }
            else if (Time.timeScale > 0f && _pausedVoice) { _src.UnPause(); _pausedVoice = false; }
        }

        private void LateUpdate()
        {
            if (_villain == null || !_villain.gameObject.activeInHierarchy || _poser == null) return;

            // Boca: volumen del audio -> blendshape.
            float target = 0f;
            if (_src != null && _src.isPlaying)
            {
                _src.GetOutputData(_samples, 0);
                float sum = 0f;
                for (int i = 0; i < _samples.Length; i++) sum += _samples[i] * _samples[i];
                float rms = Mathf.Sqrt(sum / _samples.Length) / Mathf.Max(0.05f, _src.volume);
                target = Mathf.Clamp01((rms - 0.012f) * 9f);
            }
            float k = target > _mouth ? 1f - Mathf.Exp(-30f * Time.deltaTime) : 1f - Mathf.Exp(-14f * Time.deltaTime);
            _mouth = Mathf.Lerp(_mouth, target, k);
            for (int i = 0; i < _mouthRenderers.Length; i++)
                if (_mouthRenderers[i] != null) _mouthRenderers[i].SetBlendShapeWeight(_mouthIndex[i], _mouth * 100f);

            ApplyPose();
        }

        private static void Set(float[] m, int i, float v) { if (i >= 0) m[i] = Mathf.Clamp(v, -1f, 1f); }
        private static void Blend(float[] m, int i, float v, float w) { if (i >= 0) m[i] = Mathf.Clamp(Mathf.Lerp(m[i], v, w), -1f, 1f); }

        // Convencion de este avatar: en los musculos "Front-Back" negativo = hacia delante; "Down-Up" positivo = arriba;
        // "Stretch" 1 = estirado.
        private void ApplyPose()
        {
            var m = (float[])_rest.Clone();
            float sw = _legSwing;
            float t = _t;

            // Piernas.
            float fwdL = sw > 0f ? 0.5f * sw : 0.3f * sw;
            float fwdR = -sw > 0f ? 0.5f * -sw : 0.3f * -sw;
            Set(m, _lulFB, _rest[_lulFB] - fwdL - 0.75f * _crouch - 0.35f * _liftL);
            Set(m, _rulFB, _rest[_rulFB] - fwdR - 0.75f * _crouch - 0.35f * _liftR);
            Set(m, _llls, 1f - 1.2f * _liftL - 1.4f * _crouch);
            Set(m, _rlls, 1f - 1.2f * _liftR - 1.4f * _crouch);
            Set(m, _lfUD, 0.35f * _crouch + 0.2f * _liftL);
            Set(m, _rfUD, 0.35f * _crouch + 0.2f * _liftR);

            // Brazos: balanceo contrario a las piernas.
            float armL = _rest[_laFB] + 0.35f * sw;
            float armR = _rest[_raFB] - 0.35f * sw;
            float duL = _rest[_laDU], duR = _rest[_raDU];
            float elL = _rest[_lfaS], elR = _rest[_rfaS];

            // Gestos al hablar (villano teatral, medio alegre).
            if (_talk > 0f)
            {
                float g = _talk * (0.6f + 0.4f * _mouth);
                duL += g * (0.55f + 0.3f * Mathf.Sin(t * 2.6f));
                duR += g * (0.45f + 0.35f * Mathf.Sin(t * 2.1f + 1.7f));
                armL -= g * (0.65f + 0.25f * Mathf.Sin(t * 1.7f + 0.4f));
                armR -= g * (0.55f + 0.3f * Mathf.Sin(t * 2.3f + 2.2f));
                elL -= g * (0.8f + 0.3f * Mathf.Sin(t * 3.1f));
                elR -= g * (0.7f + 0.35f * Mathf.Sin(t * 2.7f + 1.1f));
            }

            Set(m, _laDU, duL); Set(m, _raDU, duR);
            Set(m, _laFB, armL); Set(m, _raFB, armR);
            Set(m, _lfaS, elL); Set(m, _rfaS, elR);

            // Tronco y cabeza.
            float bob = _talk * 0.06f * Mathf.Sin(t * 5.2f);
            Set(m, _spineFB, -0.35f * _lean - 0.3f * _crouch);
            Set(m, _chestFB, -0.2f * _lean + 0.15f * _talk * Mathf.Sin(t * 1.3f));
            Set(m, _chestTwist, 0.18f * _talk * Mathf.Sin(t * 1.1f) + 0.12f * sw);
            Set(m, _headNod, 0.25f * _mouth * _talk - 0.15f * _lean + bob);
            Set(m, _headTilt, 0.22f * _talk * Mathf.Sin(t * 0.9f + 0.5f));

            // Gestos sincronizados con lo que dice.
            float gDrop = 0f;
            if (_talk > 0f && _src != null && _src.clip != null && gestures != null && (_src.isPlaying || _pausedVoice))
            {
                float at = _src.time;
                foreach (var g in gestures)
                {
                    float w = _talk * Mathf.Clamp01((at - g.start) / 0.22f) * Mathf.Clamp01((g.end - at) / 0.22f);
                    if (w > 0f) gDrop = Mathf.Max(gDrop, ApplyGesture(m, g.gesture, w, at - g.start, t));
                }
            }

            // Sorpresa al ver el agujero bajo sus pies, y mirar al suelo.
            if (_surprise > 0f)
            {
                float w = _surprise;
                Blend(m, _laDU, -0.05f, w); Blend(m, _raDU, -0.05f, w);
                Blend(m, _laFB, -0.25f, w); Blend(m, _raFB, -0.25f, w);
                Blend(m, _lfaS, 0.5f, w); Blend(m, _rfaS, 0.5f, w);
                Blend(m, _lsDU, 0.5f, w); Blend(m, _rsDU, 0.5f, w);
                Fingers(m, _fingersL, 1f, w); Fingers(m, _fingersR, 1f, w);
            }
            if (_lookDown > 0f)
            {
                Blend(m, _headNod, -0.75f, _lookDown);
                Blend(m, _spineFB, -0.2f, _lookDown);
                Blend(m, _chestFB, -0.2f, _lookDown);
            }
            // Al caer: brazos arriba.
            if (_armsUp > 0f)
            {
                Blend(m, _laDU, 0.95f, _armsUp); Blend(m, _raDU, 0.95f, _armsUp);
                Blend(m, _laFB, 0f, _armsUp); Blend(m, _raFB, 0f, _armsUp);
                Blend(m, _lfaS, 0.9f, _armsUp); Blend(m, _rfaS, 0.9f, _armsUp);
                Fingers(m, _fingersL, 1f, _armsUp); Fingers(m, _fingersR, 1f, _armsUp);
            }

            // Trepar: manos agarrando travesaños arriba (alternando) y rodillas que suben al pisar el siguiente.
            if (_climb > 0f)
            {
                float w = _climb;
                float s = Mathf.Sin(_climbPhase);
                float liftL = Mathf.Max(0f, s), liftR = Mathf.Max(0f, -s);
                Blend(m, _lulFB, _rest[_lulFB] - 0.45f - 0.55f * liftL, w);
                Blend(m, _rulFB, _rest[_rulFB] - 0.45f - 0.55f * liftR, w);
                Blend(m, _llls, 0.55f - 1.2f * liftL, w);
                Blend(m, _rlls, 0.55f - 1.2f * liftR, w);
                Blend(m, _lfUD, 0.25f, w);
                Blend(m, _rfUD, 0.25f, w);
                // Mano contraria a la pierna que sube va mas arriba.
                Blend(m, _laDU, 0.45f + 0.35f * liftR - 0.15f * liftL, w);
                Blend(m, _raDU, 0.45f + 0.35f * liftL - 0.15f * liftR, w);
                Blend(m, _laFB, -0.55f, w);
                Blend(m, _raFB, -0.55f, w);
                Blend(m, _lfaS, 0.15f + 0.4f * liftR, w);
                Blend(m, _rfaS, 0.15f + 0.4f * liftL, w);
                Blend(m, _spineFB, -0.2f, w);
                Blend(m, _headNod, -0.25f, w);   // mira hacia abajo, a donde pisa
            }

            _pose.muscles = m;
            float drop = _bodyDrop + 0.42f * _crouch + 0.12f * _climb + gDrop
                         - 0.03f * _talk * Mathf.Abs(Mathf.Sin(t * 2.6f));
            _pose.bodyPosition = _bodyPos0 + Vector3.down * (drop / _humanScale);
            _pose.bodyRotation = _bodyRot0;
            _poser.SetHumanPose(ref _pose);
        }

        private static void Fingers(float[] m, int[] idx, float v, float w)
        {
            if (idx == null) return;
            foreach (int i in idx) Blend(m, i, v, w);
        }

        /// <summary>Aplica un gesto con peso w. local = segundos desde que empezo. Devuelve cuanto baja el cuerpo.</summary>
        private float ApplyGesture(float[] m, Gesture g, float w, float local, float t)
        {
            switch (g)
            {
                case Gesture.Bienvenida: // brazos abiertos, presentando "su" juego, algo echado atras
                {
                    float b = 0.08f * Mathf.Sin(t * 3f);
                    Blend(m, _laDU, 0.15f + b, w); Blend(m, _raDU, 0.15f + b, w);
                    Blend(m, _laFB, -0.1f, w); Blend(m, _raFB, -0.1f, w);
                    Blend(m, _lfaS, 0.85f, w); Blend(m, _rfaS, 0.85f, w);
                    Blend(m, _lsDU, 0.25f, w); Blend(m, _rsDU, 0.25f, w);
                    Blend(m, _spineFB, 0.15f, w); Blend(m, _headNod, 0.2f, w);
                    Fingers(m, _fingersL, 1f, w); Fingers(m, _fingersR, 1f, w);
                    return 0f;
                }
                case Gesture.SenalaSuelo: // "Aqui": señala el suelo y lo mira
                    Blend(m, _raDU, -0.22f, w); Blend(m, _raFB, -0.85f, w); Blend(m, _rfaS, 0.97f, w);
                    Point(m, w);
                    Blend(m, _headNod, -0.35f, w); Blend(m, _spineFB, -0.1f, w);
                    return 0f;
                case Gesture.Explica: // manos delante, alternando, explicando "como funciona cada cosa"
                {
                    float a = t * 4f;
                    Blend(m, _laDU, -0.3f + 0.15f * Mathf.Sin(a), w); Blend(m, _raDU, -0.3f - 0.15f * Mathf.Sin(a), w);
                    Blend(m, _laFB, -0.45f + 0.12f * Mathf.Cos(a), w); Blend(m, _raFB, -0.45f - 0.12f * Mathf.Cos(a), w);
                    Blend(m, _lfaS, 0.05f + 0.2f * Mathf.Sin(a + 0.6f), w); Blend(m, _rfaS, 0.05f - 0.2f * Mathf.Sin(a + 0.6f), w);
                    Fingers(m, _fingersL, 0.6f, w); Fingers(m, _fingersR, 0.6f, w);
                    Blend(m, _headNod, 0.12f * Mathf.Sin(a * 0.5f), w);
                    return 0f;
                }
                case Gesture.TeSenala: // "te hare preguntas": te señala con el dedo, la otra mano en la cadera
                {
                    float poke = 0.07f * Mathf.Max(0f, Mathf.Sin(t * 8f));
                    Blend(m, _raDU, -0.08f, w); Blend(m, _raFB, -0.85f - poke, w); Blend(m, _rfaS, 0.98f, w);
                    Point(m, w);
                    Blend(m, _laDU, -0.55f, w); Blend(m, _laFB, 0.45f, w); Blend(m, _lfaS, -0.3f, w);
                    Blend(m, _headTilt, 0.3f, w); Blend(m, _spineFB, -0.12f, w);
                    return 0f;
                }
                case Gesture.Amenaza: // "si no, moriras": se inclina hacia ti con las manos como garras
                    Blend(m, _laDU, 0.05f, w); Blend(m, _raDU, 0.05f, w);
                    Blend(m, _laFB, -0.6f, w); Blend(m, _raFB, -0.6f, w);
                    Blend(m, _lfaS, 0.25f, w); Blend(m, _rfaS, 0.25f, w);
                    Fingers(m, _fingersL, -0.45f, w); Fingers(m, _fingersR, -0.45f, w);
                    Blend(m, _spineFB, -0.65f, w); Blend(m, _chestFB, -0.4f, w);
                    Blend(m, _headNod, 0.3f, w); // te mira desde abajo
                    return 0.12f * w;
                case Gesture.Retracta: // "digo, digo": se echa atras agitando las palmas y niega con la cabeza
                {
                    float s = Mathf.Sin(t * 14f);
                    Blend(m, _laDU, -0.32f + 0.12f * s, w); Blend(m, _raDU, -0.32f - 0.12f * s, w);
                    Blend(m, _laFB, -0.4f, w); Blend(m, _raFB, -0.4f, w);
                    Blend(m, _lfaS, -0.4f + 0.15f * s, w); Blend(m, _rfaS, -0.4f - 0.15f * s, w);
                    Fingers(m, _fingersL, 1f, w); Fingers(m, _fingersR, 1f, w);
                    Blend(m, _spineFB, 0.3f, w);
                    Blend(m, _headTurn, 0.35f * Mathf.Sin(t * 11f), w);
                    Blend(m, _lsDU, 0.35f, w); Blend(m, _rsDU, 0.35f, w);
                    return 0f;
                }
                case Gesture.Hombros: // "perderas": se encoge de hombros, palmas arriba
                {
                    float up = Mathf.Sin(Mathf.Clamp01(local / 0.7f) * Mathf.PI);
                    Blend(m, _laDU, -0.45f, w); Blend(m, _raDU, -0.45f, w);
                    Blend(m, _laFB, -0.05f, w); Blend(m, _raFB, -0.05f, w);
                    Blend(m, _lfaS, 0.3f, w); Blend(m, _rfaS, 0.3f, w);
                    Blend(m, _lsDU, 0.2f + 0.6f * up, w); Blend(m, _rsDU, 0.2f + 0.6f * up, w);
                    Blend(m, _headTilt, -0.3f, w); Blend(m, _spineFB, 0.1f, w);
                    Fingers(m, _fingersL, 1f, w); Fingers(m, _fingersR, 1f, w);
                    return 0f;
                }
            }
            return 0f;
        }

        /// <summary>Mano derecha señalando: indice estirado, el resto cerrado.</summary>
        private void Point(float[] m, float w)
        {
            Fingers(m, _fingersR, -0.8f, w);
            Fingers(m, _indexR, 1f, w);
        }

        // =====================================================================
        // Utilidades
        private static void Sfx(SoundId id) { if (AudioManager.Instance != null) AudioManager.Instance.Play(id); }

        private static IEnumerator Wait(float s) { yield return new WaitForSeconds(s); }

        private static float Smooth(float u) { u = Mathf.Clamp01(u); return u * u * (3f - 2f * u); }

        private static IEnumerator Animate(float dur, System.Action<float> f)
        {
            float t = 0f;
            while (t < dur)
            {
                f(Mathf.Clamp01(t / dur));
                yield return null;
                t += Time.deltaTime;
            }
            f(1f);
        }
    }
}
