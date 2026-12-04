using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ManzanaTierra
{
    /// <summary>
    /// Final de terror cuando el jugador pierde las preguntas: la manzana desaparece, se abre un
    /// agujero en el cielo, el villano se asoma, baja de un salto, se acerca diciendo "No te
    /// preocupes... no importa" y te abraza de lado como un amigo. Cuando giras la cabeza para
    /// mirarlo pone una sonrisa terrorifica, se apaga todo y salta a tu cara con un grito.
    /// En negro dice "Adios... no me sirves", sale "FIN DEL JUEGO" y el juego vuelve a empezar.
    /// </summary>
    public class VillainScare : MonoBehaviour
    {
        public static VillainScare Current { get; private set; }

        [Tooltip("Segundos en negro con el texto antes de reiniciar el juego.")]
        public float gameOverSeconds = 4.5f;
        public bool reloadScene = true;

        private AudioClip _voice;
        private SubtitleCue[] _cues;
        private Camera _cam;
        private Transform _villain, _headBone;
        private Animator _anim;
        private HumanPoseHandler _poser;
        private HumanPose _pose;
        private Vector3 _bodyPos0;
        private Quaternion _bodyRot0;
        private float[] _rest;
        private SkinnedMeshRenderer[] _mouthR;
        private int[] _mouthI;
        private Light _redLight;
        private AudioSource _src, _sfx;
        private Renderer _black;
        private Material _blackMat;
        private TextMeshPro _title, _sub;

        public static void Begin(AudioClip voice, SubtitleCue[] cues)
        {
            if (Current != null) return;
            var s = new GameObject("FinalTerror").AddComponent<VillainScare>();
            s._voice = voice;
            s._cues = cues;
            s.StartCoroutine(s.Run());
        }

        private void Awake() { Current = this; }
        private void OnDestroy() { if (Current == this) Current = null; }

        // ------------------------------------------------------------------ secuencia
        [Tooltip("Agujero del cielo: distancia delante del jugador y altura sobre sus ojos (m).")]
        public float holeDistance = 4f, holeHeight = 2.2f, holeRadius = 1.4f;
        [Tooltip("Peso maximo del blendshape de la boca (mas de 100 = exagerado, de terror).")]
        public float mouthMax = 220f;
        [Tooltip("Segundos maximos abrazado esperando a que el jugador lo mire.")]
        public float lookTimeout = 9f;
        [Tooltip("Grados entre la mirada y la cara del villano para contar que lo mira.")]
        public float lookAngle = 32f;
        [Tooltip("Segundos de la sonrisa terrorifica antes del susto.")]
        public float smileSeconds = 0.9f;

        public SubtitleCue[] calmSubtitles =
        {
            new SubtitleCue(0f, 1.6f, "No te preocupes..."),
            new SubtitleCue(1.65f, 3.4f, "no importa."),
        };

        private Transform _hole;
        private Material _holeMat;
        private AudioClip _calm;
        private float _humanScale = 1f;
        private Transform _grinMask;   // media luna con dientes (sonrisa terrorifica)
        private Vector3 _grinBaseScale = Vector3.one;
        private string _grinInfo = "";
        [Tooltip("Ancho de la sonrisa respecto a la boca, separacion de la cara (m) y curva (radio = media anchura x esto).")]
        public float grinWidth = 1.35f, grinMaxHalf = 0.105f, grinLift = 0.016f, grinRaise = 0.015f, grinCurve = 0.95f;
        private float _turnSign = 1f;  // signo de "Head Turn" que gira la cabeza hacia su izquierda

        private float FloorY => PlayerLocomotion.Instance != null ? PlayerLocomotion.Instance.transform.position.y : 0f;
        private Vector3 OnFloor(Vector3 p) { p.y = FloorY; return p; }
        private static Vector3 Flat(Vector3 v)
        {
            v.y = 0f;
            return v.sqrMagnitude < 1e-6f ? Vector3.forward : v.normalized;
        }

        private IEnumerator Run()
        {
            var input = VRInput.Instance;
            _cam = input != null && input.headCamera != null ? input.headCamera : Camera.main;
            if (_cam == null) yield break;

            _src = gameObject.AddComponent<AudioSource>();
            _src.playOnAwake = false; _src.spatialBlend = 0f;
            _sfx = gameObject.AddComponent<AudioSource>();
            _sfx.playOnAwake = false; _sfx.spatialBlend = 0f;
            _calm = Resources.Load<AudioClip>("Audio/VozVillanoTranquilo");
            BuildOverlay();
            if (SelectionCard.Instance != null) SelectionCard.Instance.Hide();

            // 0) La manzana desaparece.
            var apple = AppleExperience.Instance;
            if (apple != null && apple.IsShown) apple.Hide();
            if (WristBracelet.Instance != null) WristBracelet.Instance.gameObject.SetActive(false);
            if (AudioManager.Instance != null) AudioManager.Instance.Play(SoundId.Close);

            bool hasVillain = BuildVillain();
            if (hasVillain) _villain.gameObject.SetActive(false);
            if (_redLight != null) _redLight.enabled = false;
            yield return new WaitForSeconds(0.8f);

            // 1) Se abre el agujero en el cielo.
            BuildHole();
            if (AudioManager.Instance != null) AudioManager.Instance.Play(SoundId.Open);
            yield return AnimateHole(0f, 1f, 1.2f);
            yield return new WaitForSeconds(0.4f);

            Vector3 eye0 = _cam.transform.position;
            Vector3 fwd0 = Flat(_hole.position - eye0);

            if (hasVillain)
            {
                // 2) Se asoma y mira al jugador.
                _villain.gameObject.SetActive(true);
                for (float t = 0f; t < 2.4f; t += Time.deltaTime)
                {
                    Peek(Mathf.SmoothStep(0f, 1f, t / 1.2f), 0f);
                    yield return null;
                }

                // 3) Baja de un salto.
                yield return Jump(eye0, fwd0);
                StartCoroutine(AnimateHole(1f, 0f, 1f));

                // 4) Se acerca tranquilo: "No te preocupes... no importa."
                if (_calm != null)
                {
                    _src.clip = _calm;
                    _src.Play();
                    Subtitles.Ensure().Play(_src, calmSubtitles);
                }
                yield return WalkTo(OnFloor(eye0 + fwd0 * 1.3f), 0.6f);
                while (_src.isPlaying) { Stand(); yield return null; }

                // 5) Se pone a tu lado (rodea por la derecha, se gira y se arrima de costado) y te abraza.
                Vector3 right = Vector3.Cross(Vector3.up, fwd0).normalized;
                Vector3 eyeNow = _cam.transform.position;
                Vector3 side = OnFloor(eyeNow + right * 0.42f - fwd0 * 0.06f);
                Vector3 hugFacing = Quaternion.AngleAxis(-15f, Vector3.up) * fwd0;
                yield return WalkTo(OnFloor(eyeNow + right * 0.78f + fwd0 * 0.12f), 0.45f);
                yield return TurnTo(hugFacing, eyeNow);
                yield return SideStepTo(side, 0.3f);
                for (float t = 0f; t < 0.9f; t += Time.deltaTime)
                {
                    Hug(Mathf.SmoothStep(0f, 1f, t / 0.9f), 0f);
                    yield return null;
                }

                // 6) Espera a que gires la cabeza hacia el.
                float t0 = Time.time;
                while (Time.time - t0 < lookTimeout && !PlayerLooksAtVillain())
                {
                    Hug(1f, 0f);
                    yield return null;
                }

                // 7) Sonrisa terrorifica: se apaga la luz normal y queda solo una luz roja.
                GoDark();
                if (_redLight != null)
                {
                    _redLight.enabled = true;
                    _redLight.intensity = 1.8f;
                    Vector3 toV = _headBone.position - _cam.transform.position;
                    _redLight.transform.rotation = Quaternion.LookRotation((Flat(toV) + Vector3.up * 0.6f).normalized, Vector3.up);
                }
                for (float t = 0f; t < smileSeconds; t += Time.deltaTime)
                {
                    Hug(1f, Mathf.SmoothStep(0f, 1f, t / 0.25f));
                    yield return null;
                }

                // 8) Susto: a la cara, con un grito.
                _sfx.PlayOneShot(MakeScream(), 1f);
                for (float t = 0f; t < 0.85f; t += Time.deltaTime)
                {
                    Pose(1f, 0.4f, 0.25f, 1f);
                    ScreamPlace(screamDistance, 0.02f);
                    if (_redLight != null) _redLight.intensity = 2.2f + 0.6f * Random.value;
                    yield return null;
                }
            }

            // 9) Negro: "Adios... no me sirves." y fin.
            SetBlack(1f);
            if (hasVillain) _villain.gameObject.SetActive(false);
            if (Subtitles.Instance != null) Subtitles.Instance.Stop();
            yield return new WaitForSeconds(0.8f);
            if (_voice != null)
            {
                _src.Stop();
                _src.clip = _voice;
                _src.Play();
                if (_cues != null && _cues.Length > 0) Subtitles.Ensure().Play(_src, _cues);
                while (_src.isPlaying) yield return null;
            }
            _title.text = "FIN DEL JUEGO";
            _sub.text = "\"Adiós... no me sirves.\"";
            _title.gameObject.SetActive(true);
            _sub.gameObject.SetActive(true);
            yield return new WaitForSeconds(gameOverSeconds);
            if (reloadScene) SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex >= 0 ? SceneManager.GetActiveScene().buildIndex : 0);
        }

        private IEnumerator AnimateHole(float from, float to, float time)
        {
            if (_holeMat == null) yield break;
            for (float t = 0f; t < time; t += Time.deltaTime)
            {
                _holeMat.SetFloat("_Open", Mathf.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t / time)));
                yield return null;
            }
            _holeMat.SetFloat("_Open", to);
            if (to <= 0f && _hole != null) _hole.gameObject.SetActive(false);
        }

        private bool PlayerLooksAtVillain()
        {
            if (_headBone == null) return true;
            Vector3 to = _headBone.position - _cam.transform.position;
            return Vector3.Angle(_cam.transform.forward, to) < lookAngle;
        }

        /// <summary>Agujero negro en el cielo, delante y arriba del jugador, mirandolo.</summary>
        private void BuildHole()
        {
            var src = Resources.Load<Material>("Villano/AgujeroNegro");
            if (src != null) _holeMat = new Material(src);
            else { var sh = Shader.Find("ManzanaTierra/BlackHole"); if (sh != null) _holeMat = new Material(sh); }
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Destroy(q.GetComponent<Collider>());
            q.name = "AgujeroCielo";
            q.transform.SetParent(transform, false);
            q.transform.localScale = Vector3.one * holeRadius * 2f;
            var mr = q.GetComponent<MeshRenderer>();
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            if (_holeMat != null) { _holeMat.SetFloat("_Open", 0f); mr.sharedMaterial = _holeMat; }
            Vector3 eye = _cam.transform.position;
            Vector3 fwd = Flat(_cam.transform.forward);
            Vector3 pos = eye + fwd * holeDistance + Vector3.up * holeHeight;
            q.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(pos - eye, Vector3.up));
            _hole = q.transform;
        }

        // ------------------------------------------------------------------ poses
        /// <summary>Musculos de reposo: brazos abajo (el modelo viene en T).</summary>
        private float[] Relaxed()
        {
            var m = (float[])_rest.Clone();
            SetM(m, "Left Arm Down-Up", -0.75f); SetM(m, "Right Arm Down-Up", -0.75f);
            SetM(m, "Left Arm Front-Back", 0.3f); SetM(m, "Right Arm Front-Back", 0.3f);
            SetM(m, "Left Forearm Stretch", 0.7f); SetM(m, "Right Forearm Stretch", 0.7f);
            return m;
        }

        private void Apply(float[] m, float drop, float mouth, float grin)
        {
            _pose.muscles = m;
            _pose.bodyPosition = _bodyPos0 + Vector3.down * (drop / _humanScale);
            _pose.bodyRotation = _bodyRot0;
            _poser.SetHumanPose(ref _pose);
            for (int i = 0; i < _mouthR.Length; i++)
                if (_mouthR[i] != null) _mouthR[i].SetBlendShapeWeight(_mouthI[i], mouth * mouthMax);
            SetGrin(grin);
        }

        /// <summary>Boca al hablar con la voz que suena (suave).</summary>
        private float TalkMouth() => _src != null && _src.isPlaying && _src.clip == _calm
            ? 0.12f + 0.18f * Mathf.Abs(Mathf.Sin(Time.time * 10f)) : 0f;

        /// <summary>El villano asomado por el agujero: sale de cabeza, el cuerpo queda detras.</summary>
        private void Peek(float emerge, float mouth)
        {
            Vector3 eye = _cam.transform.position;
            Vector3 c = _hole.position;
            Vector3 toPlayer = (eye - c).normalized;
            _villain.rotation = Quaternion.LookRotation(Flat(toPlayer), Vector3.up) * Quaternion.Euler(80f, 0f, 0f);
            var m = (float[])_rest.Clone();
            SetM(m, "Left Arm Down-Up", 0.9f); SetM(m, "Right Arm Down-Up", 0.9f);
            SetM(m, "Left Arm Front-Back", 0.35f); SetM(m, "Right Arm Front-Back", 0.35f);
            SetM(m, "Left Forearm Stretch", 0.1f); SetM(m, "Right Forearm Stretch", 0.1f);
            SetM(m, "Head Tilt Left-Right", 0.45f);
            SetM(m, "Neck Nod Down-Up", 1f);
            SetM(m, "Head Nod Down-Up", 1f);
            Apply(m, 0f, mouth, 0f);
            Vector3 headTarget = c + toPlayer * Mathf.Lerp(-0.7f, 0.3f, emerge) - Vector3.up * 0.15f * emerge;
            if (_headBone != null) _villain.position += headTarget - _headBone.position;
        }

        // Valores de reposo de este modelo (medidos): pierna recta = "Upper Leg Front-Back" 0.6 y en
        // este rig Front-Back POSITIVO lleva piernas y brazos hacia ATRAS.
        private const float LegRest = 0.6f, ArmRest = 0.3f;
        private float _gait;      // fase del paso (radianes)

        /// <summary>Pose de caminar. phase avanza con la distancia recorrida; amount 0..1 = cuanto camina.</summary>
        private float[] WalkPose(float phase, float amount)
        {
            var m = Relaxed();
            float s = Mathf.Sin(phase), c = Mathf.Cos(phase);
            float A = 0.2f * amount;
            // Piernas: la izquierda va adelante cuando s > 0 (valor menor = adelante).
            SetM(m, "Left Upper Leg Front-Back", LegRest - A * s);
            SetM(m, "Right Upper Leg Front-Back", LegRest + A * s);
            // La rodilla se dobla mientras la pierna avanza en el aire.
            float swingL = Mathf.Max(0f, c), swingR = Mathf.Max(0f, -c);
            SetM(m, "Left Lower Leg Stretch", 1f - amount * (0.05f + 0.55f * swingL * swingL));
            SetM(m, "Right Lower Leg Stretch", 1f - amount * (0.05f + 0.55f * swingR * swingR));
            SetM(m, "Left Foot Up-Down", -0.25f * amount * swingL); // negativo = punta arriba
            SetM(m, "Right Foot Up-Down", -0.25f * amount * swingR);
            // Brazos al reves que las piernas, codos un poco doblados.
            float B = 0.22f * amount;
            SetM(m, "Left Arm Front-Back", ArmRest + B * s);
            SetM(m, "Right Arm Front-Back", ArmRest - B * s);
            SetM(m, "Left Forearm Stretch", 0.7f - 0.15f * amount * Mathf.Max(0f, -s));
            SetM(m, "Right Forearm Stretch", 0.7f - 0.15f * amount * Mathf.Max(0f, s));
            // Torso: gira un poco con cada paso, se inclina apenas hacia adelante y se mece de lado.
            SetM(m, "Spine Twist Left-Right", 0.06f * amount * s);
            SetM(m, "Chest Twist Left-Right", 0.05f * amount * s);
            SetM(m, "Spine Front-Back", 0.06f * amount);
            SetM(m, "Spine Left-Right", 0.04f * amount * s);
            SetM(m, "Head Tilt Left-Right", 0.12f - 0.03f * amount * s);
            SetM(m, "Head Nod Down-Up", -0.03f * amount);
            return m;
        }

        /// <summary>Bajada de las caderas al caminar (mas bajo con las piernas abiertas).</summary>
        private static float WalkDrop(float phase, float amount) => 0.022f * amount * Mathf.Abs(Mathf.Sin(phase));

        /// <summary>Salto desde el agujero hasta el suelo, delante del jugador.</summary>
        private IEnumerator Jump(Vector3 eye0, Vector3 fwd0)
        {
            Vector3 from = _villain.position;
            Quaternion fromRot = _villain.rotation;
            Vector3 land = OnFloor(eye0 + fwd0 * 2.6f);
            Quaternion face = Quaternion.LookRotation(-fwd0, Vector3.up);
            const float dur = 0.85f;
            for (float t = 0f; t < dur; t += Time.deltaTime)
            {
                float u = t / dur;
                _villain.position = Vector3.Lerp(from, land, u) + Vector3.up * (3.2f * 0.6f * u * (1f - u));
                _villain.rotation = Quaternion.Slerp(fromRot, face, Mathf.SmoothStep(0f, 1f, u * 1.5f));
                float tuck = Mathf.Sin(Mathf.PI * u);
                var m = Relaxed();
                SetM(m, "Left Upper Leg Front-Back", LegRest - 0.6f * tuck); SetM(m, "Right Upper Leg Front-Back", LegRest - 0.5f * tuck);
                SetM(m, "Left Lower Leg Stretch", 1f - 1.3f * tuck); SetM(m, "Right Lower Leg Stretch", 1f - 1.2f * tuck);
                SetM(m, "Left Arm Down-Up", Mathf.Lerp(-0.75f, 0.6f, tuck)); SetM(m, "Right Arm Down-Up", Mathf.Lerp(-0.75f, 0.6f, tuck));
                Apply(m, 0f, 0f, 0f);
                yield return null;
            }
            _villain.SetPositionAndRotation(land, face);
            if (AudioManager.Instance != null) AudioManager.Instance.Play(SoundId.Close);
            // Cae agachado (rodillas dobladas, caderas abajo) y se levanta despacio.
            for (float t = 0f; t < 0.7f; t += Time.deltaTime)
            {
                float k = 1f - Mathf.SmoothStep(0f, 1f, t / 0.7f);
                var m = Relaxed();
                SetM(m, "Left Upper Leg Front-Back", LegRest - 0.75f * k); SetM(m, "Right Upper Leg Front-Back", LegRest - 0.75f * k);
                SetM(m, "Left Lower Leg Stretch", 1f - 1.5f * k); SetM(m, "Right Lower Leg Stretch", 1f - 1.5f * k);
                SetM(m, "Left Foot Up-Down", -0.4f * k); SetM(m, "Right Foot Up-Down", -0.4f * k);
                SetM(m, "Spine Front-Back", 0.45f * k);
                SetM(m, "Left Arm Down-Up", -0.75f + 0.5f * k); SetM(m, "Right Arm Down-Up", -0.75f + 0.5f * k);
                Apply(m, 0.3f * k, 0f, 0f);
                yield return null;
            }
        }

        /// <summary>De pie, respirando, hablando si suena su voz.</summary>
        private void Stand()
        {
            var m = WalkPose(_gait, 0f);
            float b = Mathf.Sin(Time.time * 1.8f);
            SetM(m, "Chest Front-Back", 0.03f * b);
            SetM(m, "Head Nod Down-Up", 0.03f * b);
            Apply(m, 0f, TalkMouth(), 0f);
        }

        /// <summary>
        /// Camina de frente hasta el punto: arranca y frena suave, gira hacia donde va mientras
        /// camina (nunca camina de espaldas) y el paso avanza con la distancia (los pies no patinan).
        /// </summary>
        private IEnumerator WalkTo(Vector3 target, float speed)
        {
            const float stride = 0.3f;   // metros por paso
            float t = 0f;
            while (true)
            {
                Vector3 to = target - _villain.position; to.y = 0f;
                float rem = to.magnitude;
                if (rem < 0.01f) break;
                float vel = speed * Mathf.Min(1f, 0.25f + t / 0.5f) * Mathf.Clamp(rem / 0.22f, 0.45f, 1f);
                // Primero se gira hacia donde va; mientras gira mucho, avanza poco.
                Quaternion want = Quaternion.LookRotation(to / rem, Vector3.up);
                float ang = Quaternion.Angle(_villain.rotation, want);
                _villain.rotation = Quaternion.RotateTowards(_villain.rotation, want, 200f * Time.deltaTime);
                vel *= Mathf.Clamp01(1f - (ang - 20f) / 70f);
                float step = Mathf.Min(rem, vel * Time.deltaTime);
                _villain.position += to / rem * step;
                _gait += step / stride * Mathf.PI + (ang > 20f ? 4f * Time.deltaTime : 0f);
                float amount = Mathf.Clamp01(vel / speed * 1.3f);
                Apply(WalkPose(_gait, amount), WalkDrop(_gait, amount), TalkMouth(), 0f);
                t += Time.deltaTime;
                yield return null;
            }
            yield return SettleFeet();
        }

        /// <summary>
        /// Gira en su sitio con pasitos hasta mirar hacia facing. Gira por el lado que pasa mirando
        /// a lookAt (el jugador), asi nunca le da la espalda.
        /// </summary>
        private IEnumerator TurnTo(Vector3 facing, Vector3 lookAt)
        {
            float from = _villain.eulerAngles.y;
            float to = Quaternion.LookRotation(Flat(facing), Vector3.up).eulerAngles.y;
            float a = Mathf.DeltaAngle(from, to);              // camino corto
            float b = a > 0f ? a - 360f : a + 360f;            // camino largo
            Vector3 toP = Flat(lookAt - _villain.position);
            float pYaw = Quaternion.LookRotation(toP, Vector3.up).eulerAngles.y;
            // Elige el sentido cuyo punto medio mira mas hacia el jugador.
            float ma = Mathf.Abs(Mathf.DeltaAngle(from + a * 0.5f, pYaw));
            float mb = Mathf.Abs(Mathf.DeltaAngle(from + b * 0.5f, pYaw));
            float total = ma <= mb ? a : b;
            float done = 0f;
            while (Mathf.Abs(done) < Mathf.Abs(total))
            {
                float step = Mathf.Min(150f * Time.deltaTime, Mathf.Abs(total) - Mathf.Abs(done)) * Mathf.Sign(total);
                done += step;
                _villain.rotation = Quaternion.Euler(0f, from + done, 0f);
                _gait += Mathf.Abs(step) * Mathf.Deg2Rad * 2.2f;
                Apply(WalkPose(_gait, 0.4f), WalkDrop(_gait, 0.4f), TalkMouth(), 0f);
                yield return null;
            }
            yield return SettleFeet();
        }

        /// <summary>Se arrima de costado (pasos laterales), sin dejar de mirar al frente.</summary>
        private IEnumerator SideStepTo(Vector3 target, float speed)
        {
            Vector3 from = _villain.position;
            float dist = Vector3.Distance(from, target);
            float dur = Mathf.Max(0.5f, dist / speed);
            Vector3 localDir = _villain.InverseTransformDirection(target - from);
            float sign = localDir.x >= 0f ? 1f : -1f; // + = hacia su derecha
            for (float t = 0f; t < dur; t += Time.deltaTime)
            {
                float u = t / dur;
                _villain.position = Vector3.Lerp(from, target, Mathf.SmoothStep(0f, 1f, u));
                float ph = u * Mathf.PI * 2f * Mathf.Max(1f, Mathf.Round(dist / 0.16f));
                float amount = Mathf.Sin(Mathf.PI * u);
                var m = WalkPose(_gait, 0f);
                // Abre una pierna hacia el lado y luego junta la otra.
                float open = Mathf.Max(0f, Mathf.Sin(ph)) * 0.25f * amount;   // la pierna de adelante se abre
                float follow = Mathf.Max(0f, -Mathf.Sin(ph)) * 0.18f * amount; // y la otra la sigue
                string lead = sign > 0f ? "Right" : "Left", trail = sign > 0f ? "Left" : "Right";
                SetM(m, lead + " Upper Leg In-Out", open - 0.4f * follow);
                SetM(m, lead + " Lower Leg Stretch", 1f - 0.3f * open);
                SetM(m, trail + " Upper Leg In-Out", 0.4f * open - follow);
                SetM(m, trail + " Lower Leg Stretch", 1f - 0.5f * follow);
                SetM(m, "Spine Left-Right", -0.05f * sign * open);
                Apply(m, 0.012f * Mathf.Abs(Mathf.Sin(ph)) * amount, 0f, 0f);
                yield return null;
            }
            _villain.position = target;
        }

        /// <summary>Junta los pies suavemente al terminar de caminar.</summary>
        private IEnumerator SettleFeet()
        {
            float g0 = _gait;
            float g1 = Mathf.Round(g0 / Mathf.PI) * Mathf.PI; // piernas juntas
            for (float t = 0f; t < 0.25f; t += Time.deltaTime)
            {
                float k = t / 0.25f;
                _gait = Mathf.Lerp(g0, g1, k);
                Apply(WalkPose(_gait, 0.3f * (1f - k)), 0f, TalkMouth(), 0f);
                yield return null;
            }
            _gait = g1;
        }

        /// <summary>Abrazo de lado: el brazo izquierdo sobre los hombros del jugador, la cabeza hacia el.</summary>
        /// <param name="w">0..1 cuanto abraza.</param>
        /// <param name="grin">0..1 sonrisa terrorifica (con la boca muy abierta y la cabeza temblando).</param>
        private void Hug(float w, float grin)
        {
            var m = Relaxed();
            float t = Time.time;
            // En este modelo "Front-Back" positivo lleva el brazo izquierdo hacia atras:
            // 0.35 con el brazo casi recto deja la mano sobre el hombro lejano del jugador.
            SetM(m, "Left Arm Down-Up", Mathf.Lerp(-0.75f, 0.5f, w));
            SetM(m, "Left Arm Front-Back", Mathf.Lerp(0.3f, 0.35f, w));
            SetM(m, "Left Shoulder Down-Up", 0.6f * w);
            SetM(m, "Left Forearm Stretch", Mathf.Lerp(0.7f, 0.75f, w));
            SetM(m, "Left Hand Down-Up", -0.5f * w);
            SetM(m, "Spine Left-Right", 0.15f * w);
            // Se mece un poco, como un amigo; con la sonrisa la cabeza tiembla.
            float sway = 0.05f * Mathf.Sin(t * 1.6f) * w;
            SetM(m, "Chest Left-Right", sway);
            SetM(m, "Neck Turn Left-Right", _turnSign * 0.5f * w);
            SetM(m, "Head Turn Left-Right", _turnSign * 0.75f * w);
            SetM(m, "Head Tilt Left-Right", _turnSign * (0.25f * w + 0.06f * grin * Mathf.Sin(t * 31f)));
            SetM(m, "Head Nod Down-Up", 0.35f * w + 0.05f * grin * Mathf.Sin(t * 27f));
            Apply(m, 0f, grin > 0f ? 0f : TalkMouth(), grin);
        }

        // ------------------------------------------------------------------ ambiente
        private void GoDark()
        {
            foreach (var l in FindObjectsByType<Light>()) if (l != _redLight) l.enabled = false;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.05f, 0.005f, 0.005f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Exponential;
            RenderSettings.fogColor = Color.black;
            RenderSettings.fogDensity = 0.16f;
            RenderSettings.skybox = null;
            _cam.clearFlags = CameraClearFlags.SolidColor;
            _cam.backgroundColor = Color.black;
            // La manzana y lo demas se esconden: solo queda el villano en la oscuridad.
            var apple = AppleExperience.Instance;
            if (apple != null && apple.IsShown) apple.Hide();
            var quiz = QuizExperience.Instance;
            if (quiz != null) quiz.gameObject.SetActive(false);
            if (WristBracelet.Instance != null) WristBracelet.Instance.gameObject.SetActive(false);
            // Sala: solo se apagan sus mallas (el jugador puede colgar de ella).
            var room = FindAnyObjectByType<RoomBuilder>();
            Transform rig = PlayerLocomotion.Instance != null ? PlayerLocomotion.Instance.transform : _cam.transform.parent;
            if (room != null)
                foreach (var r in room.GetComponentsInChildren<Renderer>())
                    if (rig == null || !r.transform.IsChildOf(rig)) r.enabled = false;
        }

        private void BuildOverlay()
        {
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Destroy(q.GetComponent<Collider>());
            q.name = "Negro";
            q.transform.SetParent(_cam.transform, false);
            q.transform.localPosition = new Vector3(0f, 0f, 0.6f);
            q.transform.localScale = new Vector3(4f, 4f, 1f);
            _black = q.GetComponent<Renderer>();
            ContentLibrary content = AppBootstrap.Content;
            Shader unlit = Shader.Find("ManzanaTierra/UnlitTransparent");
            _blackMat = content != null && content.labelBackground != null ? new Material(content.labelBackground) : new Material(unlit);
            if (_blackMat.HasProperty("_BaseMap")) _blackMat.SetTexture("_BaseMap", Texture2D.whiteTexture);
            if (_blackMat.HasProperty("_ZTest")) _blackMat.SetFloat("_ZTest", (float)UnityEngine.Rendering.CompareFunction.Always);
            _blackMat.renderQueue = 4000;
            _black.sharedMaterial = _blackMat;
            _black.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            SetBlack(0f);

            _title = MakeText("Titulo", new Vector3(0f, 0.05f, 0.58f), 0.75f, new Color(0.85f, 0.08f, 0.06f), content);
            _title.fontStyle = FontStyles.Bold;
            _sub = MakeText("Subtitulo", new Vector3(0f, -0.06f, 0.58f), 0.32f, new Color(0.8f, 0.8f, 0.8f), content);
            _title.gameObject.SetActive(false);
            _sub.gameObject.SetActive(false);
        }

        private TextMeshPro MakeText(string name, Vector3 pos, float size, Color c, ContentLibrary content)
        {
            var go = new GameObject(name);
            go.transform.SetParent(_cam.transform, false);
            go.transform.localPosition = pos;
            var t = go.AddComponent<TextMeshPro>();
            if (content != null && content.labelFont != null) t.font = content.labelFont;
            t.fontSize = size;
            t.alignment = TextAlignmentOptions.Center;
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.rectTransform.sizeDelta = new Vector2(1.2f, 0.2f);
            t.color = c;
            var m = new Material(t.fontSharedMaterial);
            m.SetFloat("unity_GUIZTestMode", (float)UnityEngine.Rendering.CompareFunction.Always);
            m.renderQueue = 4001;
            t.fontSharedMaterial = m;
            return t;
        }

        private void SetBlack(float a)
        {
            if (_blackMat == null) return;
            _blackMat.SetColor("_BaseColor", new Color(0f, 0f, 0f, a));
            _black.enabled = a > 0.001f;
        }

        private IEnumerator Fade(float from, float to, float time)
        {
            for (float t = 0f; t < time; t += Time.deltaTime)
            {
                SetBlack(Mathf.Lerp(from, to, t / time));
                yield return null;
            }
            SetBlack(to);
        }

        // ------------------------------------------------------------------ villano
        private bool BuildVillain()
        {
            var prefab = Resources.Load<GameObject>("Villano/Villano");
            if (prefab == null) return false;
            var go = Instantiate(prefab, transform);
            go.name = "VillanoTerror";
            _villain = go.transform;
            _anim = go.GetComponent<Animator>();
            if (_anim == null || _anim.avatar == null || !_anim.isHuman) return false;
            _anim.applyRootMotion = false;
            _anim.enabled = false;
            _villain.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            _poser = new HumanPoseHandler(_anim.avatar, _villain);
            _pose = new HumanPose();
            _poser.GetHumanPose(ref _pose);
            _bodyPos0 = _pose.bodyPosition;
            _bodyRot0 = _pose.bodyRotation;
            _rest = (float[])_pose.muscles.Clone();
            _headBone = _anim.GetBoneTransform(HumanBodyBones.Head);

            var list = new System.Collections.Generic.List<SkinnedMeshRenderer>();
            var idx = new System.Collections.Generic.List<int>();
            foreach (var smr in go.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                smr.updateWhenOffscreen = true;
                if (smr.sharedMesh == null) continue;
                int b = smr.sharedMesh.GetBlendShapeIndex("Boca_Abierta");
                if (b >= 0) { list.Add(smr); idx.Add(b); }
            }
            _mouthR = list.ToArray();
            _mouthI = idx.ToArray();
            _humanScale = Mathf.Max(0.01f, _anim.humanScale);
            FindTurnSign();
            BuildGrinMask();

            // Luz roja desde abajo y de frente (iluminacion de terror). Direccional: el pipeline
            // movil de Quest no usa luces puntuales.
            var lgo = new GameObject("LuzRoja");
            lgo.transform.SetParent(transform, false);
            _redLight = lgo.AddComponent<Light>();
            _redLight.type = LightType.Directional;
            _redLight.color = new Color(1f, 0.1f, 0.06f);
            _redLight.intensity = 1.6f;
            _redLight.shadows = LightShadows.None;
            RenderSettings.sun = _redLight;
            return true;
        }

        private int M(string name) => System.Array.IndexOf(HumanTrait.MuscleName, name);

        private void SetM(float[] m, string name, float v)
        {
            int i = M(name);
            if (i >= 0) m[i] = v;
        }

        /// <param name="menace">0 = de pie, 1 = brazos arriba como garras.</param>
        /// <param name="lunge">inclinacion hacia el jugador.</param>
        /// <param name="mouth">boca abierta 0..1.</param>
        private void Pose(float menace, float lunge, float mouth, float grin = 0f)
        {
            var m = (float[])_rest.Clone();
            float t = Time.time;
            float a = Mathf.Lerp(-0.6f, 0.55f, menace);
            SetM(m, "Left Arm Down-Up", a); SetM(m, "Right Arm Down-Up", a);
            SetM(m, "Left Arm Front-Back", Mathf.Lerp(0.2f, 0.9f, menace)); SetM(m, "Right Arm Front-Back", Mathf.Lerp(0.2f, 0.9f, menace));
            SetM(m, "Left Shoulder Front-Back", menace); SetM(m, "Right Shoulder Front-Back", menace);
            SetM(m, "Left Forearm Stretch", Mathf.Lerp(0.6f, 0.1f, menace)); SetM(m, "Right Forearm Stretch", Mathf.Lerp(0.6f, 0.1f, menace));
            foreach (var side in new[] { "Left", "Right" })
                foreach (var f in new[] { "Index", "Middle", "Ring", "Little" })
                    for (int j = 1; j <= 3; j++) SetM(m, side + " " + f + " " + j + " Stretched", Mathf.Lerp(0.2f, -0.6f, menace));
            SetM(m, "Spine Front-Back", 0.35f * lunge + 0.12f * menace);
            SetM(m, "Chest Front-Back", 0.25f * lunge);
            // Cabeza ladeada y temblorosa.
            SetM(m, "Head Tilt Left-Right", 0.35f * (1f - lunge) + 0.08f * Mathf.Sin(t * 23f) * menace);
            SetM(m, "Head Nod Down-Up", -0.25f * (1f - lunge) + 0.3f * lunge);
            Apply(m, 0f, mouth, grin);
        }

        /// <summary>
        /// Sonrisa terrorifica: una media luna negra enorme con dientes en punta, pegada a la cara
        /// (hija del hueso de la cabeza). El centro, el ancho y hacia donde mira la boca salen de
        /// los vertices que mueve el blendshape "Boca_Abierta" en la pose de reposo.
        /// </summary>
        private void BuildGrinMask()
        {
            if (_headBone == null || _mouthR.Length == 0) return;
            int k = -1;
            for (int i = 0; i < _mouthR.Length; i++)
                if (_mouthR[i] != null && (k < 0 || _mouthR[i].sharedMesh.vertexCount > _mouthR[k].sharedMesh.vertexCount)) k = i;
            if (k < 0) return;
            var r = _mouthR[k];
            Mesh src = r.sharedMesh;
            var d = new Vector3[src.vertexCount];
            try { src.GetBlendShapeFrameVertices(_mouthI[k], src.GetBlendShapeFrameCount(_mouthI[k]) - 1, d, null, null); }
            catch { return; }
            var baked = new Mesh();
            r.BakeMesh(baked, true);
            Vector3[] bv = baked.vertices, bn = baked.normals;
            Destroy(baked);
            Vector3 c = Vector3.zero, n = Vector3.zero;
            int cnt = 0;
            var pts = new System.Collections.Generic.List<Vector3>();
            for (int i = 0; i < bv.Length && i < d.Length; i++)
            {
                if (d[i].sqrMagnitude < 1e-8f) continue;
                Vector3 w = r.transform.position + r.transform.rotation * bv[i];
                pts.Add(w);
                c += w;
                if (bn != null && i < bn.Length) n += r.transform.rotation * bn[i];
                cnt++;
            }
            if (cnt == 0) return;
            c /= cnt;
            n = n.sqrMagnitude > 1e-6f ? n.normalized : _villain.forward;
            if (Vector3.Dot(n, _villain.forward) < 0.4f) n = _villain.forward;
            float half = 0f;
            foreach (var q in pts) half = Mathf.Max(half, Mathf.Abs(Vector3.Dot(q - c, _villain.right)));
            half = Mathf.Clamp(half * grinWidth, 0.05f, grinMaxHalf);
            _grinInfo = "mouthC=" + c.ToString("F3") + " n=" + n.ToString("F2") + " half=" + half.ToString("F3") + " verts=" + cnt;

            ContentLibrary content = AppBootstrap.Content;
            Material mat = content != null && content.labelBackground != null ? new Material(content.labelBackground)
                : new Material(Shader.Find("ManzanaTierra/UnlitTransparent"));
            mat.name = "SonrisaTerror";
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", Texture2D.whiteTexture);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
            // Siempre encima de la cara (la cara es curva y taparia parte de la sonrisa). Solo se ve
            // cuando el villano te mira de frente, asi que no aparece a traves de nada raro.
            if (mat.HasProperty("_ZTest")) mat.SetFloat("_ZTest", (float)UnityEngine.Rendering.CompareFunction.Always);
            mat.renderQueue = 3100;

            var go = new GameObject("SonrisaTerror");
            Quaternion rot = Quaternion.LookRotation(n, _villain.up);
            go.transform.SetPositionAndRotation(c + n * grinLift + rot * Vector3.up * grinRaise, rot);
            go.transform.SetParent(_headBone, true);
            _grinBaseScale = go.transform.localScale;
            go.AddComponent<MeshFilter>().sharedMesh = GrinMesh(half, half * 0.62f, half * grinCurve);
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _grinMask = go.transform;
            go.SetActive(false);
        }

        private void SetGrin(float g)
        {
            if (_grinMask == null) return;
            bool on = g > 0.01f;
            if (_grinMask.gameObject.activeSelf != on) _grinMask.gameObject.SetActive(on);
            if (!on) return;
            float sx = Mathf.Lerp(0.25f, 1f, g), sy = Mathf.Lerp(0.05f, 1f, g);
            _grinMask.localScale = Vector3.Scale(_grinBaseScale, new Vector3(sx, sy, 1f));
        }

        /// <param name="W">media anchura (m).</param>
        /// <param name="H">alto en el centro (m).</param>
        /// <param name="R">radio de la curva de la cara (m): las puntas se van hacia atras.</param>
        private static Mesh GrinMesh(float W, float H, float R)
        {
            var v = new System.Collections.Generic.List<Vector3>();
            var col = new System.Collections.Generic.List<Color>();
            var tri = new System.Collections.Generic.List<int>();
            System.Func<float, float> top = u => H * 0.75f * u * u;                           // las comisuras suben
            System.Func<float, float> thick = u => H * Mathf.Pow(Mathf.Max(0f, 1f - u * u), 0.55f);
            System.Func<float, float, float, Vector3> P = (u, y, dz) =>
            {
                float x = u * W;
                return new Vector3(x, y, -x * x / (2f * R) + dz);
            };
            Color edge = new Color(0.32f, 0.02f, 0.03f), deep = new Color(0.02f, 0f, 0f);
            Color tooth = new Color(0.95f, 0.92f, 0.8f), toothRoot = new Color(0.7f, 0.62f, 0.5f);
            const int N = 32;
            for (int i = 0; i <= N; i++)
            {
                float u = -1f + 2f * i / N;
                float t = top(u), h = thick(u);
                v.Add(P(u, t, 0f)); col.Add(edge);
                v.Add(P(u, t - h * 0.5f, 0f)); col.Add(deep);
                v.Add(P(u, t - h, 0f)); col.Add(edge);
                if (i == 0) continue;
                int a = (i - 1) * 3, b = i * 3;
                for (int j = 0; j < 2; j++)
                {
                    tri.Add(a + j); tri.Add(b + j); tri.Add(b + j + 1);
                    tri.Add(a + j); tri.Add(b + j + 1); tri.Add(a + j + 1);
                }
            }
            // Dientes en punta, arriba y abajo.
            System.Action<int, float, bool> Teeth = (count, span, upper) =>
            {
                for (int i = 0; i < count; i++)
                {
                    float u0 = -span + 2f * span * i / count, u1 = -span + 2f * span * (i + 1) / count, um = (u0 + u1) * 0.5f;
                    float len = (upper ? 0.42f : 0.36f) * thick(um) * (0.8f + 0.4f * Mathf.Abs(Mathf.Sin(i * 2.3f)));
                    Vector3 p0 = upper ? P(u0, top(u0), 0.001f) : P(u0, top(u0) - thick(u0), 0.001f);
                    Vector3 p1 = upper ? P(u1, top(u1), 0.001f) : P(u1, top(u1) - thick(u1), 0.001f);
                    Vector3 tip = upper ? P(um, top(um) - len, 0.001f) : P(um, top(um) - thick(um) + len, 0.001f);
                    int s0 = v.Count;
                    v.Add(p0); v.Add(p1); v.Add(tip);
                    col.Add(toothRoot); col.Add(toothRoot); col.Add(tooth);
                    tri.Add(s0); tri.Add(s0 + 1); tri.Add(s0 + 2);
                }
            };
            Teeth(16, 0.9f, true);
            Teeth(15, 0.86f, false);
            var m = new Mesh { name = "SonrisaTerror" };
            m.SetVertices(v);
            m.SetColors(col);
            m.SetTriangles(tri, 0);
            m.RecalculateBounds();
            return m;
        }

        /// <summary>Que signo de "Head Turn Left-Right" gira la cara hacia la izquierda del villano.</summary>
        private void FindTurnSign()
        {
            if (_headBone == null) return;
            var m = (float[])_rest.Clone();
            Apply(m, 0f, 0f, 0f);
            Quaternion h0 = _headBone.rotation;
            SetM(m, "Head Turn Left-Right", 0.8f);
            Apply(m, 0f, 0f, 0f);
            Vector3 face = (_headBone.rotation * Quaternion.Inverse(h0)) * _villain.forward;
            // El jugador queda a la izquierda del villano (-x): elegir el signo que gira hacia alli.
            _turnSign = Vector3.Dot(face, -_villain.right) > 0f ? 1f : -1f;
            Apply((float[])_rest.Clone(), 0f, 0f, 0f);
        }

        [Tooltip("Distancia (m) de la cara del villano a los ojos en el susto final.")]
        public float screamDistance = 0.42f;

        /// <summary>Susto: la cara (centrada en la sonrisa) justo delante de la vista, de frente a la camara.</summary>
        private void ScreamPlace(float distance, float shake)
        {
            Transform cam = _cam.transform;
            Quaternion face = Quaternion.LookRotation(-cam.forward, cam.up)
                * Quaternion.Euler(Random.Range(-3f, 3f), Random.Range(-3f, 3f), Random.Range(-5f, 5f));
            _villain.rotation = face;
            Transform anchor = _grinMask != null ? _grinMask : _headBone;
            Vector3 target = cam.position + cam.forward * distance + Random.insideUnitSphere * shake;
            if (anchor != null) _villain.position += target - anchor.position;
            if (_redLight != null) _redLight.transform.rotation = Quaternion.LookRotation((cam.forward + Vector3.up * 0.55f).normalized, Vector3.up);
        }

        // ------------------------------------------------------------------ grito
        private static AudioClip MakeScream()
        {
            const int rate = 44100;
            float dur = 1.4f;
            int n = (int)(rate * dur);
            var data = new float[n];
            var rng = new System.Random(7);
            float lp = 0f;
            float p1 = 0f, p2 = 0f, p3 = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / rate;
                float env = Mathf.Min(1f, t / 0.02f) * Mathf.Exp(-t * 1.6f);
                float pitch = 1f + 0.35f * Mathf.Exp(-t * 3f);
                float vib = 1f + 0.04f * Mathf.Sin(t * 2f * Mathf.PI * 7f);
                p1 += 2f * Mathf.PI * 233f * pitch * vib / rate;
                p2 += 2f * Mathf.PI * 247f * pitch * vib / rate;
                p3 += 2f * Mathf.PI * 349f * pitch / rate;
                float saw = (Saw(p1) + Saw(p2) + 0.6f * Saw(p3)) / 2.6f;
                float noise = (float)rng.NextDouble() * 2f - 1f;
                lp += (noise - lp) * 0.35f;
                float hit = Mathf.Sin(2f * Mathf.PI * 48f * t) * Mathf.Exp(-t * 5f);
                float s = env * (0.55f * saw + 0.45f * lp) + 0.8f * hit;
                data[i] = Mathf.Clamp(s * 1.6f, -1f, 1f) * 0.9f;
            }
            var clip = AudioClip.Create("GritoTerror", n, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static float Saw(float phase)
        {
            float x = phase / (2f * Mathf.PI);
            return 2f * (x - Mathf.Floor(x + 0.5f));
        }
    }
}
