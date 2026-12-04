using UnityEngine;
using UnityEngine.InputSystem;

namespace ManzanaTierra
{
    /// <summary>
    /// Mueve al jugador (el rig XR) dentro de la sala.
    /// Visor: stick izquierdo = caminar hacia donde miras, stick derecho = giro por saltos de 30°.
    /// Sin visor: WASD / flechas = caminar, Q/E = girar, clic derecho + raton = mirar, Shift = correr.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public class PlayerLocomotion : MonoBehaviour
    {
        public VRInput input;
        public Transform head;

        [Header("Movimiento")]
        public float speed = 1.4f;
        public float runMultiplier = 2f;
        public float deadZone = 0.15f;

        [Header("Giro")]
        public float snapAngle = 30f;
        public float desktopTurnSpeed = 90f;
        public float mouseSensitivity = 0.15f;
        [Tooltip("Sin visor: inclinacion inicial de la vista hacia abajo (grados) para ver manos y cuerpo.")]
        public float desktopStartPitch = 50f;
        [Tooltip("Sin visor: inclinacion a la que sube la vista cuando termina la intro.")]
        public float introEndPitch = 5f;
        [Tooltip("Balanceo de la cabeza durante la intro (grados), como desorientado.")]
        public float introSway = 6f;

        [Header("Limites de la sala (mitad del ancho/fondo, ya con margen)")]
        public float halfWidth = 2.7f;
        public float halfDepth = 2.7f;

        [Header("Quieto en su lugar: solo gira la cabeza")]
        [Tooltip("false = no se puede caminar (ni stick ni teclas WASD).")]
        public bool canWalk = false;
        [Tooltip("Cuanto puede girar a cada lado desde donde empezo (grados). 180 = puede darse vuelta para mirar atras.")]
        public float maxTurnYaw = 180f;
        [Tooltip("Limite para mirar abajo / arriba con el raton (grados).")]
        public float minPitch = -55f, maxPitch = 65f;
        [Tooltip("Con visor: cuanto se puede inclinar el cuerpo (m) antes de que la vista se quede en su lugar.")]
        public float maxLean = 0.35f;

        public static PlayerLocomotion Instance { get; private set; }

        /// <summary>Desde ahora se puede caminar (stick izquierdo / WASD).</summary>
        public void AllowWalking()
        {
            canWalk = true;
            _hasAnchor = false;
            // Ya libre: se puede girar y mirar sin limites.
            maxTurnYaw = 1e6f;
            minPitch = -85f;
            maxPitch = 85f;
        }

        private void Awake() { Instance = this; }

        private float _turned;          // giro acumulado del rig (grados)
        private bool _hasAnchor;
        private Vector3 _anchor;        // donde esta parado el jugador (cabeza, en el suelo)

        private bool _snapReady = true;
        private float _pitch;
        private PlayerAvatar _avatar;
        private bool _autoRaise;
        private float _sway;

        private void Start()
        {
            if (input == null) input = VRInput.Instance;
            if (head == null && input != null && input.headCamera != null) head = input.headCamera.transform;
            if (head == null && Camera.main != null) head = Camera.main.transform;

            // Sin visor la vista empieza mirando un poco hacia abajo (se ven las manos y el cuerpo).
            // Con visor, HmdPoseDriver sobrescribe la rotacion con la de la cabeza real.
            if (head != null)
            {
                // Con el menu principal abierto se mira al frente (al menu); al pulsar Jugar baja sola.
                _pitch = GameMenu.WaitingForStart ? 0f : desktopStartPitch;
                head.localRotation = Quaternion.Euler(_pitch, 0f, 0f);
            }

            _avatar = FindFirstObjectByType<PlayerAvatar>();

            // Los limites salen del tamaño real de la sala (con 30 cm de margen a las paredes).
            var room = FindFirstObjectByType<RoomBuilder>();
            if (room != null)
            {
                halfWidth = Mathf.Max(0.5f, room.width * 0.5f - 0.3f);
                halfDepth = Mathf.Max(0.5f, room.depth * 0.5f - 0.3f);
            }
            var cam = head != null ? head.GetComponent<Camera>() : null;
            if (cam != null && room != null)
            {
                float diag = Mathf.Sqrt(room.width * room.width + room.depth * room.depth + room.height * room.height);
                cam.farClipPlane = Mathf.Max(cam.farClipPlane, diag + 2f);
            }
        }

        private void Update()
        {
            if (head == null) return;

            // Menu abierto: nada de caminar ni girar; sin visor la vista se centra en el menu.
            if (GameMenu.Blocking)
            {
                if (input == null || !input.xrActive)
                {
                    _pitch = Mathf.MoveTowards(_pitch, 0f, 120f * Time.unscaledDeltaTime);
                    _sway = Mathf.MoveTowards(_sway, 0f, 30f * Time.unscaledDeltaTime);
                    head.localRotation = Quaternion.Euler(_pitch, _sway, 0f);
                }
                return;
            }

            float dt = Time.deltaTime;

            Vector2 move = Vector2.zero;
            float turnDegrees = 0f;
            bool run = false;

            if (input != null && input.xrActive)
            {
                if (input.Left.isTracked && input.Left.source == HandSource.Controller) move = input.Left.stick;

                float turn = input.Right.isTracked && input.Right.source == HandSource.Controller ? input.Right.stick.x : 0f;
                if (Mathf.Abs(turn) > 0.7f && _snapReady)
                {
                    turnDegrees = Mathf.Sign(turn) * snapAngle;
                    _snapReady = false;
                }
                else if (Mathf.Abs(turn) < 0.3f)
                {
                    _snapReady = true;
                }
            }
            else
            {
                bool looked = ReadDesktop(ref move, ref turnDegrees, ref run, dt);
                UpdateIntroView((canWalk && move != Vector2.zero) || turnDegrees != 0f, looked, dt);
            }

            // Con visor tambien: si camina o gira durante la intro, el cuerpo se oculta ya.
            if (input != null && input.xrActive && _avatar != null && _avatar.IntroActive
                && ((canWalk && move.magnitude >= deadZone) || turnDegrees != 0f))
                _avatar.EndIntro();

            if (move.magnitude < deadZone || !canWalk) move = Vector2.zero;
            else move = Vector2.ClampMagnitude(move, 1f);

            // Giro limitado a un rango alrededor de hacia donde empezo mirando.
            if (turnDegrees != 0f)
            {
                float next = Mathf.Clamp(_turned + turnDegrees, -maxTurnYaw, maxTurnYaw);
                turnDegrees = next - _turned;
                _turned = next;
            }
            if (turnDegrees != 0f) transform.RotateAround(head.position, Vector3.up, turnDegrees);

            if (move != Vector2.zero)
            {
                Vector3 fwd = head.forward; fwd.y = 0f;
                if (fwd.sqrMagnitude < 1e-4f) fwd = transform.forward;
                fwd.Normalize();
                Vector3 right = Vector3.Cross(Vector3.up, fwd);
                Vector3 delta = (fwd * move.y + right * move.x) * (speed * (run ? runMultiplier : 1f) * dt);
                transform.position += delta;
            }

            ClampToRoom();
            if (!canWalk) StayInPlace();
        }

        /// <summary>
        /// Sin caminar: con visor, si el jugador se mueve de verdad mas de maxLean, el mundo no se
        /// acerca (la vista se queda en su lugar). Sin visor no hay nada que corregir.
        /// </summary>
        private void StayInPlace()
        {
            if (GameMenu.WaitingForStart) return;
            Vector3 h = head.position; h.y = 0f;
            if (!_hasAnchor) { _anchor = h; _hasAnchor = true; return; }
            Vector3 off = h - _anchor;
            float d = off.magnitude;
            if (d > maxLean) transform.position -= off * ((d - maxLean) / d);
        }

        /// <summary>Sin visor: al empezar la vista mira al cuerpo con un leve balanceo y luego sube sola.
        /// Caminar, girar o mirar con el raton termina la intro (el cuerpo se oculta).</summary>
        private void UpdateIntroView(bool moved, bool looked, float dt)
        {
            if (_avatar != null && _avatar.IntroActive)
            {
                if (moved || looked)
                {
                    _avatar.EndIntro();
                    _autoRaise = !looked;
                }
                else
                {
                    float w = _avatar.IntroPitchWeight;
                    // MoveTowards: al pulsar Jugar la vista baja suave desde el menu hasta el cuerpo.
                    _pitch = Mathf.MoveTowards(_pitch, Mathf.Lerp(introEndPitch, desktopStartPitch, w), 80f * dt);
                    float t = Time.time;
                    _sway = introSway * w * (0.7f * Mathf.Sin(t * 0.55f) + 0.3f * Mathf.Sin(t * 1.3f + 1f));
                    head.localRotation = Quaternion.Euler(_pitch, _sway, _sway * -0.3f);
                    if (!_avatar.IntroActive) _autoRaise = true; // la intro acabo este frame
                    return;
                }
            }

            // Despues de la intro (o si se corto caminando): la vista termina de subir sola.
            if (_autoRaise)
            {
                if (looked) { _autoRaise = false; return; }
                _pitch = Mathf.MoveTowards(_pitch, introEndPitch, 70f * dt);
                _sway = Mathf.MoveTowards(_sway, 0f, 20f * dt);
                head.localRotation = Quaternion.Euler(_pitch, _sway, 0f);
                if (Mathf.Approximately(_pitch, introEndPitch) && Mathf.Approximately(_sway, 0f)) _autoRaise = false;
            }
        }

        /// <returns>true si el jugador miro con el raton este frame.</returns>
        private bool ReadDesktop(ref Vector2 move, ref float turnDegrees, ref bool run, float dt)
        {
            Keyboard kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed) move.y += 1f;
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed) move.y -= 1f;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) move.x += 1f;
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) move.x -= 1f;
                if (kb.eKey.isPressed) turnDegrees += desktopTurnSpeed * dt;
                if (kb.qKey.isPressed) turnDegrees -= desktopTurnSpeed * dt;
                run = kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed;
            }

            // Clic derecho + raton: mirar alrededor (giro del rig + inclinacion de la cabeza).
            Mouse mouse = Mouse.current;
            if (mouse != null && mouse.rightButton.isPressed)
            {
                Vector2 d = mouse.delta.ReadValue() * mouseSensitivity;
                turnDegrees += d.x;
                _pitch = Mathf.Clamp(_pitch - d.y, minPitch, maxPitch);
                _sway = 0f;
                head.localRotation = Quaternion.Euler(_pitch, 0f, 0f);
                return d.sqrMagnitude > 0.0001f;
            }
            return false;
        }

        private void ClampToRoom()
        {
            // Se limita la cabeza (no el origen del rig), que es donde esta el jugador.
            Vector3 h = head.position;
            float cx = Mathf.Clamp(h.x, -halfWidth, halfWidth);
            float cz = Mathf.Clamp(h.z, -halfDepth, halfDepth);
            if (!Mathf.Approximately(cx, h.x) || !Mathf.Approximately(cz, h.z))
                transform.position += new Vector3(cx - h.x, 0f, cz - h.z);
        }
    }
}
