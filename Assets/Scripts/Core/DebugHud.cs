using UnityEngine;
using UnityEngine.InputSystem;

namespace ManzanaTierra
{
    /// <summary>
    /// Atajos de teclado y estado en pantalla para probar sin visor.
    /// Solo se muestra en el editor o en builds de desarrollo.
    /// </summary>
    public class DebugHud : MonoBehaviour
    {
        public AppleExperience apple;
        public PlanetExperience planet;

        private GUIStyle _style;
        private string _status = "";
        private float _timer;
        private float _fps;

        private void Awake()
        {
            _style = new GUIStyle
            {
                fontSize = 14,
                normal = { textColor = new Color(0.1f, 0.1f, 0.12f) }
            };
        }

        private void Update()
        {
            Keyboard kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.spaceKey.wasPressedThisFrame && apple != null) apple.LevelDown();
                if (kb.bKey.wasPressedThisFrame && AppBootstrap.Instance != null) AppBootstrap.Instance.HandleSecondaryButton();
                if (kb.digit1Key.wasPressedThisFrame && apple != null) apple.SetLevel(0, false);
                if (kb.digit2Key.wasPressedThisFrame && apple != null) apple.SetLevel(1, false);
                if (kb.digit3Key.wasPressedThisFrame && apple != null) apple.SetLevel(2, false);
                if (kb.digit4Key.wasPressedThisFrame && apple != null) apple.SetLevel(3, false);
                if (kb.digit5Key.wasPressedThisFrame && apple != null) apple.SetLevel(4, false);
                if (kb.digit6Key.wasPressedThisFrame && apple != null) apple.SetLevel(5, false);
                if (kb.digit7Key.wasPressedThisFrame && apple != null) apple.SetLevel(6, false);
                // T: salta al nivel 2 (la Tierra) para probar.
                if (kb.tKey.wasPressedThisFrame && QuizExperience.Instance != null) QuizExperience.Instance.StartEarthLevel();
                if (kb.oKey.wasPressedThisFrame && planet != null) planet.Toggle();
                if (kb.rKey.wasPressedThisFrame)
                {
                    if (apple != null) apple.SetLevel(0, true);
                    if (planet != null && planet.IsOpen) planet.Close();
                }
            }

            _timer -= Time.unscaledDeltaTime;
            _fps = Mathf.Lerp(_fps, 1f / Mathf.Max(0.0001f, Time.unscaledDeltaTime), 0.1f);
            if (_timer <= 0f)
            {
                _timer = 0.25f;
                string appleState = apple != null ? apple.LevelName : "-";
                string planetState = planet != null ? (planet.IsOpen ? "abierto" : "cerrado") : "-";
                _status = $"FPS {_fps:0}   |   Manzana: {appleState}   |   Planeta: {planetState}\n" +
                          "Espacio: descomponer   B: recomponer   1-4: nivel   O: abrir/cerrar   R: reiniciar   Agarrar: pellizco";
            }
        }

        private void OnGUI()
        {
            if (!Application.isEditor && !Debug.isDebugBuild) return;
            GUI.Box(new Rect(12f, 12f, 760f, 62f), GUIContent.none);
            GUI.Label(new Rect(22f, 18f, 740f, 50f), _status, _style);
        }
    }
}
