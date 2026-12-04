using System.Collections.Generic;
using UnityEngine;

namespace ManzanaTierra
{
    /// <summary>
    /// Objeto agarrable. Tres modos: rotar en el sitio (planeta), deslizar por un eje
    /// (capas) o seguir la mano libremente (moleculas, atomos, trozo).
    /// </summary>
    public class Grabbable : MonoBehaviour
    {
        public Transform grabPoint;
        public float radius = 0.09f;

        [Header("Modo")]
        public bool rotateOnly;
        public bool allowPull;
        public Vector3 pullAxisLocal = Vector3.up;
        public float maxPull = 0.14f;

        [Header("Retorno")]
        public bool returnOnRelease = true;
        public float returnDuration = 0.35f;

        public System.Action onGrab;
        public System.Action onRelease;

        [HideInInspector] public bool isHeld;
        [HideInInspector] public int heldBy = -1;
        [HideInInspector] public Vector3 homeLocalPosition;
        [HideInInspector] public Quaternion homeLocalRotation;
        [HideInInspector] public Vector3 grabOffsetWorld;
        [HideInInspector] public Quaternion grabRotOffset;
        [HideInInspector] public Vector3 pullStartLocal;
        [HideInInspector] public Vector3 pullStartHand;
        [HideInInspector] public Vector3 pullAxisWorld;
        [HideInInspector] public Vector3 lastHandPosition;
        [HideInInspector] public Quaternion lastHandRotation;
        [HideInInspector] public float returnT;
        [HideInInspector] public bool returning;

        public Vector3 Center => grabPoint != null ? grabPoint.position : transform.position;

        private void Awake()
        {
            CaptureHome();
        }

        private void OnEnable()
        {
            GrabSystem.Register(this);
        }

        private void OnDisable()
        {
            GrabSystem.Unregister(this);
            if (isHeld) isHeld = false;
        }

        /// <summary>Fija la pose "de casa" (llamar tras colocar el objeto).</summary>
        public void CaptureHome()
        {
            homeLocalPosition = transform.localPosition;
            homeLocalRotation = transform.localRotation;
        }
    }

    /// <summary>Detecta el gesto de agarre y mueve el objeto mas cercano a cada mano.</summary>
    public class GrabSystem : MonoBehaviour
    {
        public static GrabSystem Instance { get; private set; }

        public VRInput input;

        private static readonly List<Grabbable> Items = new List<Grabbable>(32);
        private readonly bool[] _latched = new bool[2];

        public static void Register(Grabbable g)
        {
            if (g != null && !Items.Contains(g)) Items.Add(g);
        }

        public static void Unregister(Grabbable g)
        {
            Items.Remove(g);
        }

        private void Awake()
        {
            Instance = this;
        }

        private void Update()
        {
            if (input == null) return;

            HandleHand(input.Left, 0);
            HandleHand(input.Right, 1);

            for (int i = 0; i < Items.Count; i++)
            {
                Grabbable g = Items[i];
                if (g == null || !g.returning) continue;
                UpdateReturn(g);
            }
        }

        private void HandleHand(HandState h, int index)
        {
            bool pinching = h.isTracked && h.IsPinching;

            if (!pinching)
            {
                _latched[index] = false;
                ReleaseHeldBy(index);
                return;
            }

            if (_latched[index]) return;

            Grabbable best = null;
            float bestDist = float.MaxValue;
            for (int i = 0; i < Items.Count; i++)
            {
                Grabbable g = Items[i];
                if (g == null || g.isHeld || g.returning || !g.isActiveAndEnabled) continue;
                float d = Vector3.Distance(h.position, g.Center);
                if (d <= g.radius && d < bestDist)
                {
                    bestDist = d;
                    best = g;
                }
            }

            if (best != null)
            {
                BeginGrab(best, h, index);
                _latched[index] = true;
            }
        }

        private void BeginGrab(Grabbable g, HandState h, int index)
        {
            g.isHeld = true;
            g.heldBy = index;
            g.returning = false;
            g.lastHandPosition = h.position;
            g.lastHandRotation = h.rotation;

            if (g.rotateOnly)
            {
                // Nada mas: se rota con el delta de la mano.
            }
            else if (g.allowPull)
            {
                g.pullStartLocal = g.transform.localPosition;
                g.pullStartHand = h.position;
                g.pullAxisWorld = g.transform.parent != null
                    ? g.transform.parent.TransformDirection(g.pullAxisLocal).normalized
                    : g.pullAxisLocal.normalized;
            }
            else
            {
                g.grabOffsetWorld = g.transform.position - h.position;
                g.grabRotOffset = Quaternion.Inverse(h.rotation) * g.transform.rotation;
            }

            g.onGrab?.Invoke();
            if (AudioManager.Instance != null) AudioManager.Instance.Play(SoundId.Grab);
        }

        private void ReleaseHeldBy(int index)
        {
            for (int i = 0; i < Items.Count; i++)
            {
                Grabbable g = Items[i];
                if (g == null || !g.isHeld || g.heldBy != index) continue;
                g.isHeld = false;
                g.heldBy = -1;
                g.onRelease?.Invoke();
                if (g.returnOnRelease && !g.rotateOnly)
                {
                    g.returning = true;
                    g.returnT = 0f;
                }
                if (AudioManager.Instance != null) AudioManager.Instance.Play(SoundId.Release);
            }
        }

        private void LateUpdate()
        {
            if (input == null) return;

            for (int i = 0; i < Items.Count; i++)
            {
                Grabbable g = Items[i];
                if (g == null || !g.isHeld) continue;
                HandState h = input.Get(g.heldBy == 0);
                if (!h.isTracked) continue;
                UpdateHeld(g, h);
            }
        }

        private static void UpdateHeld(Grabbable g, HandState h)
        {
            if (g.rotateOnly)
            {
                Quaternion delta = h.rotation * Quaternion.Inverse(g.lastHandRotation);
                g.transform.rotation = delta * g.transform.rotation;
            }
            else if (g.allowPull)
            {
                Vector3 delta = h.position - g.pullStartHand;
                float distance = Mathf.Clamp(Vector3.Dot(delta, g.pullAxisWorld), 0f, g.maxPull);
                Vector3 target = g.pullStartLocal;
                if (g.transform.parent != null)
                    target = g.transform.parent.InverseTransformPoint(
                        g.transform.parent.TransformPoint(g.pullStartLocal) + g.pullAxisWorld * distance);
                else
                    target = g.pullStartLocal + g.pullAxisWorld * distance;
                g.transform.localPosition = Vector3.Lerp(g.transform.localPosition, target, 1f - Mathf.Exp(-22f * Time.deltaTime));
            }
            else
            {
                Vector3 target = h.position + g.grabOffsetWorld;
                float k = 1f - Mathf.Exp(-20f * Time.deltaTime);
                g.transform.position = Vector3.Lerp(g.transform.position, target, k);
                g.transform.rotation = Quaternion.Slerp(g.transform.rotation, h.rotation * g.grabRotOffset, k);
            }

            g.lastHandPosition = h.position;
            g.lastHandRotation = h.rotation;
        }

        private static void UpdateReturn(Grabbable g)
        {
            g.returnT += Time.deltaTime / Mathf.Max(0.01f, g.returnDuration);
            float t = Mathf.Clamp01(g.returnT);
            float e = t * t * (3f - 2f * t);
            g.transform.localPosition = Vector3.Lerp(g.transform.localPosition, g.homeLocalPosition, e);
            g.transform.localRotation = Quaternion.Slerp(g.transform.localRotation, g.homeLocalRotation, e);
            if (t >= 1f)
            {
                g.transform.localPosition = g.homeLocalPosition;
                g.transform.localRotation = g.homeLocalRotation;
                g.returning = false;
            }
        }
    }
}
