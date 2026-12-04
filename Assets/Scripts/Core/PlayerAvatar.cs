using UnityEngine;

namespace ManzanaTierra
{
    /// <summary>
    /// Cuerpo del jugador en primera persona (personaje humanoide).
    /// - El cuerpo se coloca bajo la camara (pies en el suelo del rig) y gira hacia donde mira.
    /// - Se escala para que sus ojos queden a la altura de la camara.
    /// - Las manos siguen a los mandos / manos con IK de Mecanim (OnAnimatorIK).
    /// - La cabeza se encoge a 0 para que la camara no vea su interior.
    /// - Solo se ve al empezar (intro "despierto perdido": se mira las manos y el torso);
    ///   despues se oculta del todo. Si el jugador se mueve antes, se oculta al instante.
    /// Necesita un Animator humanoide con un controller que tenga "IK Pass" activado.
    /// </summary>
    [DefaultExecutionOrder(10)] // despues de HmdPoseDriver, PlayerLocomotion y VRInput
    [RequireComponent(typeof(Animator))]
    public class PlayerAvatar : MonoBehaviour
    {
        public VRInput input;
        public Transform head;     // camara
        public Transform rig;      // origen del jugador (suelo)

        [Tooltip("La camara queda esta distancia por delante del centro de la cabeza (a la altura de la cara).")]
        public float faceOffset = 0.03f;
        [Tooltip("Del mando a la muñeca, hacia atras.")]
        public float controllerToWrist = 0.06f;
        public bool matchHeight = true;
        public bool hideHead = true;
        [Tooltip("Velocidad con la que el cuerpo gira hacia donde mira la cabeza.")]
        public float bodyTurnSpeed = 6f;

        [Header("Intro: el cuerpo solo se ve al empezar")]
        public bool showOnlyAtStart = true;
        [Tooltip("Segundos mirandose las manos y el cuerpo.")]
        public float introLookTime = 6f;
        [Tooltip("Segundos en que la vista sube antes de ocultar el cuerpo.")]
        public float introRaiseTime = 2f;

        [Tooltip("Giro de las muñecas durante la intro (grados a cada lado).")]
        public float wristTwist = 75f;
        [Tooltip("Distancia de las manos delante de la cara durante la intro: menos = brazos mas flexionados.")]
        public float introHandReach = 0.25f;

        [Header("Voz de la intro (\"¿Eh? ¿Qué? ¿Dónde estoy?\")")]
        [Tooltip("Vacio = se carga Resources/Audio/VozIntroPerdido.")]
        public AudioClip introVoice;
        [Range(0f, 1f)] public float introVoiceVolume = 1f;
        [Tooltip("Segundos tras pulsar Jugar antes de que suene la voz.")]
        public float introVoiceDelay = 0.4f;

        [Tooltip("Subtitulos de la voz de la intro (segundos dentro del audio).")]
        public SubtitleCue[] introSubtitles =
        {
            new SubtitleCue(0.20f, 1.30f, "¿Eh?"),
            new SubtitleCue(1.40f, 3.10f, "¿Qué? ¿Dónde estoy?"),
            new SubtitleCue(3.20f, 4.70f, "¿Qué es esto?"),
        };

        [Header("Voz del villano (bienvenida), despues de la voz de la intro")]
        [Tooltip("Vacio = se carga Resources/Audio/VozVillanoBienvenida (voz \"Villano Fu\").")]
        public AudioClip villainVoice;
        [Range(0f, 1f)] public float villainVoiceVolume = 1f;
        [Tooltip("Segundos entre el final de la voz de la intro y la aparicion del villano (agujero negro en el cielo).")]
        public float villainDelayAfterIntro = 3f;
        public SubtitleCue[] villainSubtitles =
        {
            new SubtitleCue(0.05f, 2.75f, "¡Bienveniiido a mi juego!"),
            new SubtitleCue(2.95f, 5.95f, "Aquí tendrás que aprender cómo funciona cada cosa,"),
            new SubtitleCue(6.05f, 8.25f, "y te haré preguntas."),
            new SubtitleCue(8.35f, 10.95f, "Si no, morirás... ¡digo, digo, perderás!"),
        };

        private AudioSource _voiceSource;
        private AudioSource _villainSource;
        private bool _voicePlayed;

        private float _introT;
        private Transform _leftHand, _rightHand, _leftLower, _rightLower;
        private bool _introDone;
        private Renderer[] _renderers;
        private bool _hiddenForMenu;

        /// <summary>True mientras el cuerpo se esta mostrando al empezar.</summary>
        public bool IntroActive => showOnlyAtStart && !_introDone;

        /// <summary>1 = mirando hacia abajo al cuerpo, 0 = vista ya levantada.</summary>
        public float IntroPitchWeight
        {
            get
            {
                if (!IntroActive) return 0f;
                if (_introT <= introLookTime) return 1f;
                float u = Mathf.Clamp01((_introT - introLookTime) / Mathf.Max(0.01f, introRaiseTime));
                return 1f - u * u * (3f - 2f * u);
            }
        }

        /// <summary>Termina la intro y oculta el cuerpo ya (p. ej. al empezar a caminar).</summary>
        public void EndIntro()
        {
            if (_introDone) return;
            _introDone = true;
            if (_renderers != null)
                foreach (var r in _renderers) if (r != null) r.enabled = false;
            if (_anim != null) _anim.enabled = false;
            enabled = false;
        }

        private Animator _anim;
        private Transform _headBone;
        private Transform _leftShoulder, _rightShoulder;
        private float _eyeHeight = 1.6f; // altura de los ojos del modelo a escala 1
        private float _yaw;
        private bool _ready;

        private void Start()
        {
            _anim = GetComponent<Animator>();
            _anim.applyRootMotion = false;
            _anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;

            if (input == null) input = VRInput.Instance;
            if (head == null && input != null && input.headCamera != null) head = input.headCamera.transform;
            if (head == null && Camera.main != null) head = Camera.main.transform;
            if (rig == null && head != null) rig = head.parent;

            _renderers = GetComponentsInChildren<Renderer>(true);
            foreach (var smr in GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                smr.updateWhenOffscreen = true; // la camara esta dentro de sus bounds
                smr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }

            _headBone = _anim.isHuman ? _anim.GetBoneTransform(HumanBodyBones.Head) : null;
            _leftShoulder = _anim.isHuman ? _anim.GetBoneTransform(HumanBodyBones.LeftUpperArm) : null;
            _rightShoulder = _anim.isHuman ? _anim.GetBoneTransform(HumanBodyBones.RightUpperArm) : null;
            if (_anim.isHuman)
            {
                _leftHand = _anim.GetBoneTransform(HumanBodyBones.LeftHand);
                _rightHand = _anim.GetBoneTransform(HumanBodyBones.RightHand);
                _leftLower = _anim.GetBoneTransform(HumanBodyBones.LeftLowerArm);
                _rightLower = _anim.GetBoneTransform(HumanBodyBones.RightLowerArm);
            }

            // Altura de los ojos del modelo: hueso de la cabeza + un poco (los ojos estan por encima).
            _anim.Update(0f);
            if (_headBone != null)
            {
                float s = Mathf.Max(0.001f, transform.lossyScale.y);
                _eyeHeight = (_headBone.position.y - transform.position.y) / s + 0.08f;
            }

            if (head != null) _yaw = head.eulerAngles.y;
            _ready = head != null;

            // Voz de la intro: 2D, suena una vez cuando empieza a verse el cuerpo.
            if (introVoice == null) introVoice = Resources.Load<AudioClip>("Audio/VozIntroPerdido");
            if (introVoice != null && showOnlyAtStart)
            {
                _voiceSource = gameObject.AddComponent<AudioSource>();
                _voiceSource.playOnAwake = false;
                _voiceSource.spatialBlend = 0f;
                _voiceSource.loop = false;
            }

            if (villainVoice == null) villainVoice = Resources.Load<AudioClip>("Audio/VozVillanoBienvenida");
            if (villainVoice != null && showOnlyAtStart)
            {
                _villainSource = gameObject.AddComponent<AudioSource>();
                _villainSource.playOnAwake = false;
                _villainSource.spatialBlend = 0f;
                _villainSource.loop = false;
            }
        }

        // La corrutina sigue aunque EndIntro desactive este componente (solo se corta si se desactiva el objeto).
        private System.Collections.IEnumerator PlayVillainAfterIntro(float wait)
        {
            yield return new WaitForSeconds(wait);
            if (_villainSource == null || villainVoice == null)
            {
                if (PlayerLocomotion.Instance != null) PlayerLocomotion.Instance.AllowWalking();
                yield break;
            }
            // El villano baja por la escalera desde el agujero negro y habla al llegar (VillainEvent).
            if (VillainEvent.Begin(villainVoice, villainSubtitles, villainVoiceVolume)) yield break;
            // Sin modelo: solo la voz; al terminar ya se puede caminar.
            _villainSource.clip = villainVoice;
            _villainSource.volume = villainVoiceVolume;
            _villainSource.Play();
            if (villainSubtitles != null && villainSubtitles.Length > 0)
                Subtitles.Ensure().Play(_villainSource, villainSubtitles);
            yield return new WaitForSeconds(villainVoice.length);
            if (PlayerLocomotion.Instance != null) PlayerLocomotion.Instance.AllowWalking();
        }

        private void PlayIntroVoice()
        {
            if (_voicePlayed || _voiceSource == null) return;
            _voicePlayed = true;
            _voiceSource.clip = introVoice;
            _voiceSource.volume = introVoiceVolume;
            _voiceSource.Play();
            if (introSubtitles != null && introSubtitles.Length > 0)
                Subtitles.Ensure().Play(_voiceSource, introSubtitles);
            if (_villainSource != null)
                StartCoroutine(PlayVillainAfterIntro(introVoice.length + villainDelayAfterIntro));
        }

        private void Update()
        {
            if (!_ready) return;

            // En el menu principal el cuerpo no se ve; la intro empieza al pulsar "Jugar".
            if (GameMenu.WaitingForStart)
            {
                if (!_hiddenForMenu) { SetRenderers(false); _hiddenForMenu = true; }
                _introT = 0f;
                return;
            }
            if (_hiddenForMenu)
            {
                _hiddenForMenu = false;
                if (!_introDone) SetRenderers(true);
                _introT = 0f;
            }

            if (showOnlyAtStart)
            {
                _introT += Time.deltaTime;
                if (!_voicePlayed && _introT >= introVoiceDelay) PlayIntroVoice();
                if (_introT >= introLookTime + introRaiseTime) { EndIntro(); return; }
            }

            float floorY = rig != null ? rig.position.y : 0f;

            // Escala: ojos del modelo a la altura real de la cabeza.
            if (matchHeight)
            {
                float camHeight = head.position.y - floorY;
                float k = Mathf.Clamp(camHeight / _eyeHeight, 0.6f, 1.4f);
                transform.localScale = Vector3.one * k;
            }

            // Giro del cuerpo hacia donde mira la cabeza (suavizado).
            float headYaw = head.eulerAngles.y;
            _yaw = Mathf.LerpAngle(_yaw, headYaw, 1f - Mathf.Exp(-bodyTurnSpeed * Time.deltaTime));
            transform.rotation = Quaternion.Euler(0f, _yaw, 0f);

            // Posicion: debajo de la cabeza, un poco hacia atras para que la camara este en la cara.
            Vector3 fwd = transform.forward;
            Vector3 p = head.position - fwd * (faceOffset * transform.localScale.x);
            transform.position = new Vector3(p.x, floorY, p.z);
        }

        private void OnAnimatorIK(int layerIndex)
        {
            if (!_ready || input == null) return;

            // Intro sin visor: las manos suben despacio y se mueven como si se las mirara, algo perdido.
            if (IntroActive && !input.xrActive)
            {
                IntroHand(AvatarIKGoal.LeftHand, AvatarIKHint.LeftElbow, input.Left, _leftShoulder, -1f);
                IntroHand(AvatarIKGoal.RightHand, AvatarIKHint.RightElbow, input.Right, _rightShoulder, 1f);
                return;
            }
            ApplyHand(AvatarIKGoal.LeftHand, AvatarIKHint.LeftElbow, input.Left, _leftShoulder, -1f);
            ApplyHand(AvatarIKGoal.RightHand, AvatarIKHint.RightElbow, input.Right, _rightShoulder, 1f);
        }

        private void ApplyHand(AvatarIKGoal goal, AvatarIKHint hint, HandState h, Transform shoulder, float side)
        {
            if (h == null || !h.isTracked)
            {
                _anim.SetIKPositionWeight(goal, 0f);
                _anim.SetIKRotationWeight(goal, 0f);
                _anim.SetIKHintPositionWeight(hint, 0f);
                return;
            }

            Vector3 wrist = h.position - h.rotation * Vector3.forward * controllerToWrist;
            _anim.SetIKPosition(goal, wrist);
            _anim.SetIKPositionWeight(goal, 1f);
            _anim.SetIKRotationWeight(goal, 0f);

            // Codos hacia abajo y un poco hacia fuera.
            if (shoulder != null)
            {
                Vector3 elbow = Vector3.Lerp(shoulder.position, wrist, 0.5f)
                                + Vector3.down * 0.25f + transform.right * (side * 0.15f);
                _anim.SetIKHintPosition(hint, elbow);
                _anim.SetIKHintPositionWeight(hint, 0.6f);
            }
        }

        private void SetRenderers(bool on)
        {
            if (_renderers == null) return;
            foreach (var r in _renderers) if (r != null) r.enabled = on;
        }

        private void IntroHand(AvatarIKGoal goal, AvatarIKHint hint, HandState h, Transform shoulder, float side)
        {
            float k = transform.localScale.x;
            Vector3 fwd = transform.forward, right = transform.right;
            Vector3 hp = head.position;
            float t = Time.time;

            // Abajo, a los lados del cuerpo -> delante del pecho, mirandolas.
            Vector3 low = hp + (fwd * 0.12f + right * (side * 0.24f) + Vector3.down * 0.78f) * k;
            Vector3 look = hp + (fwd * introHandReach + right * (side * 0.13f) + Vector3.down * 0.30f) * k
                         + (Vector3.up * (0.04f * Mathf.Sin(t * 1.3f + side * 1.7f))
                            + fwd * (0.03f * Mathf.Sin(t * 0.9f + side))
                            + right * (0.025f * Mathf.Sin(t * 0.7f - side * 0.8f))) * k;

            float rise = IntroRise();
            Vector3 target = Vector3.Lerp(low, look, rise);

            // Al levantar la vista, las manos vuelven a su posicion normal.
            if (h != null && h.isTracked)
                target = Vector3.Lerp(h.position - h.rotation * Vector3.forward * controllerToWrist, target, IntroPitchWeight);

            _anim.SetIKPosition(goal, target);
            _anim.SetIKPositionWeight(goal, 1f);
            _anim.SetIKRotationWeight(goal, 0f);
            if (shoulder != null)
            {
                Vector3 elbow = Vector3.Lerp(shoulder.position, target, 0.5f)
                                + Vector3.down * 0.32f + right * (side * 0.20f);
                _anim.SetIKHintPosition(hint, elbow);
                _anim.SetIKHintPositionWeight(hint, 0.85f);
            }
        }

        /// <summary>0..1: las manos suben desde los lados hasta delante del pecho (~2 s).</summary>
        private float IntroRise()
        {
            float r = Mathf.Clamp01(_introT / Mathf.Max(0.01f, Mathf.Min(2f, introLookTime * 0.4f)));
            return r * r * (3f - 2f * r);
        }

        /// <summary>Gira la muñeca alrededor del antebrazo (palma arriba / abajo) y la dobla un poco,
        /// como quien se mira las manos. Se aplica despues de la animacion y del IK.</summary>
        private void TwistWrist(Transform hand, Transform lower, float side, float weight)
        {
            if (hand == null || lower == null || weight <= 0f) return;
            float t = Time.time;
            Vector3 axis = (hand.position - lower.position).normalized;
            float twist = wristTwist * weight * Mathf.Sin(t * 1.25f + side * 1.1f);
            float flex = 18f * weight * Mathf.Sin(t * 0.8f + side * 2.3f);
            Vector3 flexAxis = Vector3.Cross(axis, Vector3.up);
            if (flexAxis.sqrMagnitude < 1e-4f) flexAxis = transform.right;
            hand.rotation = Quaternion.AngleAxis(flex, flexAxis.normalized) * Quaternion.AngleAxis(twist, axis) * hand.rotation;
        }

        private void LateUpdate()
        {
            if (IntroActive && input != null && !input.xrActive)
            {
                float w = IntroRise() * IntroPitchWeight;
                TwistWrist(_leftHand, _leftLower, -1f, w);
                TwistWrist(_rightHand, _rightLower, 1f, w);
            }
            if (hideHead && _headBone != null) _headBone.localScale = Vector3.zero;
        }
    }
}
