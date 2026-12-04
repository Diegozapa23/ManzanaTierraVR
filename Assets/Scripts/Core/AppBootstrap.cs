using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;

namespace ManzanaTierra
{
    /// <summary>
    /// Arranque de la app: refresco de pantalla, FFR, origen de seguimiento y
    /// enrutado de los botones B/Y. No hace asignaciones por frame.
    /// </summary>
    public class AppBootstrap : MonoBehaviour
    {
        public static AppBootstrap Instance { get; private set; }
        public static ContentLibrary Content => Instance != null ? Instance.library : null;

        public ContentLibrary library;
        public Transform rig;
        public VRInput input;
        public bool prefer90Hz = true;

        private readonly List<XRDisplaySubsystem> _displays = new List<XRDisplaySubsystem>(1);
        private readonly List<XRInputSubsystem> _inputs = new List<XRInputSubsystem>(1);
        private bool _configured;

        private void Awake()
        {
            Instance = this;
            Application.targetFrameRate = 72;
            QualitySettings.vSyncCount = 0;
            QualitySettings.antiAliasing = 0;
            QualitySettings.shadowDistance = 0f;
            QualitySettings.pixelLightCount = 1;
            QualitySettings.realtimeReflectionProbes = false;
            QualitySettings.billboardsFaceCameraPosition = true;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
        }

        private void Start()
        {
            ConfigureXr();

            // Movimiento del jugador (stick / WASD) sobre el rig.
            if (rig != null && rig.GetComponent<PlayerLocomotion>() == null)
            {
                var loco = rig.gameObject.AddComponent<PlayerLocomotion>();
                loco.input = input;
            }
            if (input != null && input.rig == null) input.rig = rig;

            // Menu del juego (si la escena no lo trae ya).
            if (GameMenu.Instance == null)
            {
                var menu = gameObject.AddComponent<GameMenu>();
                menu.input = input;
            }
        }

        private void Update()
        {
            if (!_configured) ConfigureXr();

            if (input != null && (input.Right.secondaryDown || input.Left.secondaryDown))
                HandleSecondaryButton();
        }

        private void ConfigureXr()
        {
            SubsystemManager.GetSubsystems(_displays);
            SubsystemManager.GetSubsystems(_inputs);
            if (_displays.Count == 0) return;

            var display = _displays[0];
            if (display == null || !display.running) return;

            // El runtime de Quest decide los Hz (72 por defecto). Para pedir 90 Hz
            // hace falta la extension XR_FB_display_refresh_rate, que el paquete
            // OpenXR de Unity no expone; se puede añadir luego con Meta XR SDK.
            display.TryGetDisplayRefreshRate(out float hz);

            // Fixed Foveated Rendering: 0 off, 1 low, 2 medium, 3 high.
            display.foveatedRenderingLevel = 2f;

            if (_inputs.Count > 0 && _inputs[0] != null)
            {
                bool floor = _inputs[0].TrySetTrackingOriginMode(TrackingOriginModeFlags.Floor);
                if (!floor && rig != null) rig.localPosition = new Vector3(0f, 1.6f, 0f);
                else if (floor && rig != null) rig.localPosition = Vector3.zero;
            }

            _configured = true;
            Debug.Log($"[ManzanaTierra] XR listo: {SystemInfo.deviceModel}, refresh={hz:0}Hz, FFR=2");
        }

        /// <summary>B/Y: cierra el planeta si está abierto; si no, sube un nivel de la manzana.</summary>
        public void HandleSecondaryButton()
        {
            var planet = PlanetExperience.Instance;
            if (planet != null && planet.IsOpen)
            {
                planet.Close();
                return;
            }
            var apple = AppleExperience.Instance;
            if (apple != null) apple.LevelUp();
        }
    }

}
