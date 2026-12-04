using System.Collections;
using UnityEngine;

namespace ManzanaTierra
{
    /// <summary>
    /// Tierra de 60 cm: cerrada gira con la mano; el gatillo abre la cuña.
    /// Cada capa se puede sacar y vuelve a su sitio; el boton cierra.
    /// </summary>
    public class PlanetExperience : MonoBehaviour
    {
        public static PlanetExperience Instance { get; private set; }

        public ContentLibrary content;
        public VRInput input;
        public Transform planetRoot;
        public WorldButton toggleButton;
        public float openDistance = 0.17f;

        public bool IsOpen => _open;

        private Transform _closedRoot;
        private Transform _wedgeRoot;
        private Transform _slice;
        private Transform _atmosphere;
        private Grabbable _sliceGrab;
        private Transform[] _layers;
        private Grabbable[] _layerGrabs;
        private LabelView[] _labels;
        private Coroutine _anim;
        private bool _open;
        private bool _animating;
        private bool _prevTriggerL;
        private bool _prevTriggerR;

        private static readonly Vector3 CapDir = PlanetShape.Dir(Mathf.PI * 0.5f, PlanetShape.PhiStart + Mathf.PI * 2f);
        private static readonly Vector3 CapNormal = PlanetShape.PhiDir(PlanetShape.PhiStart + Mathf.PI * 2f);

        private void Awake()
        {
            Instance = this;
            if (planetRoot == null) planetRoot = transform;
        }

        private void Start()
        {
            if (content == null) content = AppBootstrap.Content;
            if (input == null) input = VRInput.Instance;

            BuildVisuals();
            BuildLabels();
            SetClosedImmediate();

            if (toggleButton != null)
            {
                toggleButton.OnPressed += Toggle;
                toggleButton.SetLabel("Abrir planeta");
            }
        }

        private void Update()
        {
            if (input == null) return;

            bool l = input.Left.isTracked && input.Left.triggerHeld;
            bool r = input.Right.isTracked && input.Right.triggerHeld;
            bool pressed = (l && !_prevTriggerL) || (r && !_prevTriggerR);
            _prevTriggerL = l;
            _prevTriggerR = r;

            if (pressed && !_animating && NearPlanet() && !NearToggle()) Toggle();
        }

        private bool NearPlanet()
        {
            for (int i = 0; i < 2; i++)
            {
                HandState h = i == 0 ? input.Left : input.Right;
                if (h.isTracked && Vector3.Distance(h.position, planetRoot.position) < 0.50f) return true;
            }
            return false;
        }

        private bool NearToggle()
        {
            if (toggleButton == null) return false;
            for (int i = 0; i < 2; i++)
            {
                HandState h = i == 0 ? input.Left : input.Right;
                if (h.isTracked && Vector3.Distance(h.position, toggleButton.transform.position) < 0.14f) return true;
            }
            return false;
        }

        public void Toggle()
        {
            if (_animating) return;
            if (_open) Close();
            else Open();
        }

        public void Open()
        {
            if (_open || _animating) return;
            _open = true;
            _anim = StartCoroutine(OpenRoutine());
        }

        public void Close()
        {
            if (!_open || _animating) return;
            _open = false;
            _anim = StartCoroutine(CloseRoutine());
        }

        private void SetClosedImmediate()
        {
            _closedRoot.gameObject.SetActive(true);
            _wedgeRoot.gameObject.SetActive(false);
            _atmosphere.gameObject.SetActive(true);
            _slice.localPosition = Vector3.zero;
            _slice.localRotation = Quaternion.identity;
            _sliceGrab.enabled = false;
            SetLabels(false, true);
        }

        private IEnumerator OpenRoutine()
        {
            _animating = true;
            if (AudioManager.Instance != null) AudioManager.Instance.Play(SoundId.Open);

            SetLabels(false, false);
            ResetLayers();
            _sliceGrab.enabled = false;
            _slice.localPosition = Vector3.zero;
            _slice.localRotation = Quaternion.identity;

            _wedgeRoot.gameObject.SetActive(true);
            _closedRoot.gameObject.SetActive(false);

            Vector3 targetPos = CapNormal * openDistance + Vector3.up * 0.02f;
            Quaternion targetRot = Quaternion.Euler(0f, -22f, 0f);

            float t = 0f;
            const float duration = 0.55f;
            while (t < 1f)
            {
                t += Time.deltaTime / duration;
                float e = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t));
                _slice.localPosition = Vector3.LerpUnclamped(Vector3.zero, targetPos, e);
                _slice.localRotation = Quaternion.SlerpUnclamped(Quaternion.identity, targetRot, e);
                yield return null;
            }

            _slice.localPosition = targetPos;
            _slice.localRotation = targetRot;
            _sliceGrab.CaptureHome();
            _sliceGrab.enabled = true;

            SetLabels(true, false);
            if (toggleButton != null) toggleButton.SetLabel("Cerrar planeta");
            _anim = null;
            _animating = false;
        }

        private IEnumerator CloseRoutine()
        {
            _animating = true;
            if (AudioManager.Instance != null) AudioManager.Instance.Play(SoundId.Close);

            SetLabels(false, false);
            _sliceGrab.enabled = false;
            ResetLayers();

            Vector3 startPos = _slice.localPosition;
            Quaternion startRot = _slice.localRotation;

            float t = 0f;
            const float duration = 0.5f;
            while (t < 1f)
            {
                t += Time.deltaTime / duration;
                float e = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t));
                _slice.localPosition = Vector3.LerpUnclamped(startPos, Vector3.zero, e);
                _slice.localRotation = Quaternion.SlerpUnclamped(startRot, Quaternion.identity, e);
                yield return null;
            }

            _slice.localPosition = Vector3.zero;
            _slice.localRotation = Quaternion.identity;
            _wedgeRoot.gameObject.SetActive(false);
            _closedRoot.gameObject.SetActive(true);

            if (toggleButton != null) toggleButton.SetLabel("Abrir planeta");
            _anim = null;
            _animating = false;
        }

        private void ResetLayers()
        {
            if (_layers == null) return;
            for (int i = 0; i < _layers.Length; i++)
            {
                Transform layer = _layers[i];
                layer.localPosition = Vector3.zero;
                layer.localRotation = Quaternion.identity;
                Grabbable g = _layerGrabs[i];
                if (g != null)
                {
                    g.isHeld = false;
                    g.heldBy = -1;
                    g.returning = false;
                }
            }
        }

        // ----------------------------------------------------------- visuales
        private void BuildVisuals()
        {
            var closedGo = new GameObject("ClosedEarth");
            _closedRoot = closedGo.transform;
            _closedRoot.SetParent(planetRoot, false);
            var closedMf = closedGo.AddComponent<MeshFilter>();
            closedMf.sharedMesh = MeshUtil.CreateIcosphere(4);
            closedGo.transform.localScale = Vector3.one * PlanetShape.CrustOuter;
            var closedMr = closedGo.AddComponent<MeshRenderer>();
            closedMr.sharedMaterial = content.crustSurface;
            closedMr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            closedMr.receiveShadows = false;

            var wedgeGo = new GameObject("Wedge");
            _wedgeRoot = wedgeGo.transform;
            _wedgeRoot.SetParent(planetRoot, false);

            _layers = new Transform[4];
            _layerGrabs = new Grabbable[4];

            _layers[0] = MakeLayer("Crust", PlanetShape.CreateCrust(),
                new[] { content.crustSurface, content.crustCut },
                PlanetShape.CrustOuter * 0.5f + PlanetShape.CrustInner * 0.5f, 0f);
            _layers[1] = MakeLayer("Mantle", PlanetShape.CreateMantle(),
                new[] { content.mantle },
                PlanetShape.CrustInner * 0.5f + PlanetShape.MantleInner * 0.5f, 1f);
            _layers[2] = MakeLayer("OuterCore", PlanetShape.CreateOuterCore(),
                new[] { content.outerCore },
                PlanetShape.MantleInner * 0.5f + PlanetShape.OuterCoreInner * 0.5f, 2f);
            _layers[3] = MakeLayer("InnerCore", PlanetShape.CreateInnerCore(),
                new[] { content.innerCore },
                PlanetShape.OuterCoreInner * 0.5f, 3f);

            var sliceGo = new GameObject("Slice");
            _slice = sliceGo.transform;
            _slice.SetParent(_wedgeRoot, false);
            var sliceMf = sliceGo.AddComponent<MeshFilter>();
            sliceMf.sharedMesh = PlanetShape.CreateSlice();
            var sliceMr = sliceGo.AddComponent<MeshRenderer>();
            sliceMr.sharedMaterials = new[]
            {
                content.crustSurface, content.crustCut, content.mantle, content.outerCore, content.innerCore
            };
            sliceMr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            sliceMr.receiveShadows = false;

            var sliceGrabPoint = new GameObject("GrabPoint");
            sliceGrabPoint.transform.SetParent(_slice, false);
            sliceGrabPoint.transform.localPosition = new Vector3(0f, 0f, -0.255f);
            _sliceGrab = sliceGo.AddComponent<Grabbable>();
            _sliceGrab.grabPoint = sliceGrabPoint.transform;
            _sliceGrab.radius = 0.085f;
            _sliceGrab.returnOnRelease = true;
            _sliceGrab.CaptureHome();
            _sliceGrab.enabled = false;

            var atmoGo = new GameObject("Atmosphere");
            _atmosphere = atmoGo.transform;
            _atmosphere.SetParent(planetRoot, false);
            var atmoMf = atmoGo.AddComponent<MeshFilter>();
            atmoMf.sharedMesh = MeshUtil.CreateIcosphere(4);
            atmoGo.transform.localScale = Vector3.one * 0.315f;
            var atmoMr = atmoGo.AddComponent<MeshRenderer>();
            atmoMr.sharedMaterial = content.atmosphere;
            atmoMr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            atmoMr.receiveShadows = false;

            // Rotacion del planeta: se agarra por la parte superior.
            var grabPoint = new GameObject("GrabTop");
            grabPoint.transform.SetParent(planetRoot, false);
            grabPoint.transform.localPosition = new Vector3(0f, PlanetShape.CrustOuter * 0.97f, 0f);
            var planetGrab = planetRoot.gameObject.AddComponent<Grabbable>();
            planetGrab.grabPoint = grabPoint.transform;
            planetGrab.radius = 0.095f;
            planetGrab.rotateOnly = true;
            planetGrab.returnOnRelease = false;
        }

        private Transform MakeLayer(string name, Mesh mesh, Material[] materials, float grabRadius, float index)
        {
            var go = new GameObject(name);
            go.transform.SetParent(_wedgeRoot, false);
            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterials = materials;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;

            var gp = new GameObject("GrabPoint");
            gp.transform.SetParent(go.transform, false);
            gp.transform.localPosition = CapDir * grabRadius;

            var grab = go.AddComponent<Grabbable>();
            grab.grabPoint = gp.transform;
            grab.radius = 0.070f;
            grab.allowPull = true;
            grab.pullAxisLocal = CapNormal;
            grab.maxPull = 0.13f;
            grab.returnOnRelease = true;
            grab.CaptureHome();

            _layers[(int)index] = go.transform;
            _layerGrabs[(int)index] = grab;
            return go.transform;
        }

        private void BuildLabels()
        {
            LabelSystem labels = LabelSystem.Instance;
            if (labels == null)
            {
                Debug.LogError("[ManzanaTierra] Falta LabelSystem en la escena.");
                return;
            }

            Transform crust = _layers[0];
            Transform mantle = _layers[1];
            Transform outer = _layers[2];
            Transform inner = _layers[3];

            Vector3 oceanDir = PlanetShape.Dir(75f * Mathf.Deg2Rad, 250f * Mathf.Deg2Rad);

            _labels = new[]
            {
                labels.Create("Corteza", labels.CreateAnchor(crust, CapDir * 0.293f, "A_Corteza"), new Vector3(-0.15f, 0.08f, -0.32f)),
                labels.Create("Manto", labels.CreateAnchor(mantle, CapDir * 0.238f, "A_Manto"), new Vector3(-0.15f, 0.00f, -0.32f)),
                labels.Create("Núcleo externo", labels.CreateAnchor(outer, CapDir * 0.149f, "A_Externo"), new Vector3(-0.15f, -0.08f, -0.32f)),
                labels.Create("Núcleo interno", labels.CreateAnchor(inner, CapDir * 0.054f, "A_Interno"), new Vector3(-0.08f, -0.17f, -0.32f)),
                labels.Create("Atmósfera", labels.CreateAnchor(planetRoot, new Vector3(0f, 0.315f, 0f), "A_Atmosfera"), new Vector3(0f, 0.12f, -0.32f)),
                labels.Create("Océanos", labels.CreateAnchor(crust, oceanDir * 0.30f, "A_Oceanos"), new Vector3(-0.16f, 0.06f, -0.32f))
            };
        }

        private void SetLabels(bool show, bool instant)
        {
            if (_labels == null) return;
            for (int i = 0; i < _labels.Length; i++)
            {
                if (show) _labels[i].Show(instant);
                else _labels[i].Hide(instant);
            }
        }
    }
}
