using System.IO;
using ManzanaTierra;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace ManzanaTierra.EditorTools
{
    /// <summary>
    /// Genera la escena completa desde codigo: texturas, materiales, habitacion,
    /// rig XR, managers, manzana, planeta y botones. Se ejecuta desde el menu
    /// ManzanaTierra/2. Construir escena.
    /// </summary>
    public static class SceneBuilder
    {
        private const string ScenePath = "Assets/Scenes/ManzanaTierra.unity";
        private const string LibraryPath = "Assets/Generated/ContentLibrary.asset";

        /// <summary>false = la Tierra (planeta, su gestor y su boton) queda escondida.</summary>
        private const bool IncluirPlaneta = false;

        [MenuItem("ManzanaTierra/2. Construir escena")]
        public static void Run()
        {
            EnsureFolder("Assets/Scenes");
            EnsureFolder("Assets/Generated");

            GeneratedTextures textures = TextureFactory.GenerateAll();
            GeneratedMaterials mats = MaterialFactory.GenerateAll(textures);
            ContentLibrary library = CreateLibrary(mats, textures);

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            scene.name = "ManzanaTierra";

            ConfigureRenderSettings();
            Camera cam = CreateXrRig(out Transform rig);
            VRInput input = CreateManagers(cam, rig, library, out AppleExperience apple,
                out PlanetExperience planet);

            CreateRoom(library);

            WorldButton next = CreateButton("NextButton", "Descomponer",
                new Vector3(-0.5f, 1.0f, 0.55f), library, input);
            WorldButton prev = CreateButton("PrevButton", "Recomponer",
                new Vector3(0.5f, 1.0f, 0.55f), library, input);
            WorldButton toggle = CreateButton("PlanetButton", "Abrir planeta",
                new Vector3(0.40f, 1.10f, 0.58f), library, input);

            CreateApple(library, input, apple, next, prev);
            CreatePlanet(library, input, planet, toggle);
            CreateCharacter();
            if (!IncluirPlaneta)
            {
                planet.gameObject.SetActive(false);
                planet.planetRoot.gameObject.SetActive(false);
                toggle.gameObject.SetActive(false);
            }

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(ScenePath, true)
            };
            AssetDatabase.SaveAssets();
            Debug.Log("[ManzanaTierra] Escena construida y guardada en " + ScenePath);
        }

        // ------------------------------------------------------------- assets
        private static ContentLibrary CreateLibrary(GeneratedMaterials m, GeneratedTextures t)
        {
            var lib = AssetDatabase.LoadAssetAtPath<ContentLibrary>(LibraryPath);
            if (lib == null)
            {
                lib = ScriptableObject.CreateInstance<ContentLibrary>();
                AssetDatabase.CreateAsset(lib, LibraryPath);
            }

            lib.roomWall = m.roomWall;
            lib.roomFloor = m.roomFloor;
            lib.pedestal = m.pedestal;
            lib.blobShadow = m.blobShadow;

            lib.appleSkin = m.appleSkin;
            lib.applePulp = m.applePulp;
            lib.appleSeed = m.appleSeed;
            lib.stem = m.stem;
            lib.leaf = m.leaf;
            lib.particle = m.particle;
            lib.molecule = m.molecule;

            lib.crustSurface = m.crustSurface;
            lib.crustCut = m.crustCut;
            lib.mantle = m.mantle;
            lib.outerCore = m.outerCore;
            lib.innerCore = m.innerCore;
            lib.atmosphere = m.atmosphere;

            lib.labelBackground = m.labelBackground;
            lib.line = m.line;
            lib.button = m.button;

            lib.labelBackgroundTexture = t.labelBackground;
            lib.blobShadowTexture = t.blobShadow;
            lib.labelFont = LoadFont();

            EditorUtility.SetDirty(lib);
            return lib;
        }

        private static TMP_FontAsset LoadFont()
        {
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(
                "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
            if (font == null && TMP_Settings.instance != null)
                font = TMP_Settings.defaultFontAsset;
            if (font == null)
                Debug.LogError("[ManzanaTierra] No se encontro la fuente TMP por defecto.");
            return font;
        }

        // ----------------------------------------------------------- escena
        private static void ConfigureRenderSettings()
        {
            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.72f, 0.73f, 0.76f);
            // Niebla del color del fondo: el suelo se funde en el horizonte (no se ven bordes).
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.94f, 0.94f, 0.96f);
            RenderSettings.fogStartDistance = 10f;
            RenderSettings.fogEndDistance = 40f;
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
            RenderSettings.customReflectionTexture = null;

            var lightGo = new GameObject("Directional Light");
            lightGo.transform.rotation = Quaternion.Euler(48f, -32f, 0f);
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = new Color(1f, 0.97f, 0.92f);
            light.intensity = 1.15f;
            light.shadows = LightShadows.None;
            light.renderMode = LightRenderMode.ForcePixel;
        }

        private static Camera CreateXrRig(out Transform rig)
        {
            var rigGo = new GameObject("XRRig");
            rig = rigGo.transform;
            // El jugador nace en el origen: ambos objetos quedan al alcance del brazo (~0,6-0,8 m).
            rig.position = Vector3.zero;

            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            camGo.transform.SetParent(rig, false);
            camGo.transform.localPosition = new Vector3(0f, 1.60f, 0f);

            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.94f, 0.94f, 0.96f);
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 60f;
            cam.fieldOfView = 60f;
            cam.allowHDR = false;
            cam.allowMSAA = true;
            cam.depthTextureMode = DepthTextureMode.None;
            cam.useOcclusionCulling = false;

            camGo.AddComponent<AudioListener>();

            var data = camGo.AddComponent<UniversalAdditionalCameraData>();
            data.renderType = CameraRenderType.Base;
            data.renderPostProcessing = false;
            data.antialiasing = AntialiasingMode.None;
            data.renderShadows = false;

            var driver = camGo.AddComponent<HmdPoseDriver>();
            driver.head = camGo.transform;
            return cam;
        }

        private static VRInput CreateManagers(Camera cam, Transform rig, ContentLibrary library,
            out AppleExperience apple, out PlanetExperience planet)
        {
            var managers = new GameObject("Managers");

            var input = managers.AddComponent<VRInput>();
            input.headCamera = cam;

            var bootstrap = managers.AddComponent<AppBootstrap>();
            bootstrap.library = library;
            bootstrap.rig = rig;
            bootstrap.input = input;
            bootstrap.prefer90Hz = true;

            var labels = managers.AddComponent<LabelSystem>();
            labels.cam = cam;
            labels.content = library;

            managers.AddComponent<GrabSystem>();
            managers.AddComponent<GameMenu>().input = input;
            managers.AddComponent<AudioManager>();

            var appleGo = new GameObject("AppleManager");
            apple = appleGo.AddComponent<AppleExperience>();
            apple.content = library;
            apple.input = input;

            var planetGo = new GameObject("PlanetManager");
            planet = planetGo.AddComponent<PlanetExperience>();
            planet.content = library;
            planet.input = input;

            var hudGo = new GameObject("DebugHud");
            var hud = hudGo.AddComponent<DebugHud>();
            hud.apple = apple;
            hud.planet = planet;

            return input;
        }

        private static void CreateRoom(ContentLibrary library)
        {
            var go = new GameObject("Room");
            var room = go.AddComponent<RoomBuilder>();
            room.content = library;
        }

        private static void CreateApple(ContentLibrary library, VRInput input,
            AppleExperience apple, WorldButton next, WorldButton prev)
        {
            var go = new GameObject("Apple");
            go.transform.position = new Vector3(0f, 1.65f, 2.30f);
            go.AddComponent<FloatBob>().spinDegreesPerSecond = 4f;

            apple.content = library;
            apple.input = input;
            apple.appleRoot = go.transform;
            apple.nextButton = next;
            apple.prevButton = prev;
        }

        public const string CharacterPath = "Assets/Characters/PersonajeMolecula.fbx";
        public const string AvatarControllerPath = "Assets/Characters/AvatarIK.controller";

        /// <summary>Controller minimo para el avatar: un estado vacio y "IK Pass" activado
        /// (necesario para que PlayerAvatar.OnAnimatorIK mueva las manos).</summary>
        public static UnityEditor.Animations.AnimatorController EnsureAvatarController()
        {
            var ctrl = AssetDatabase.LoadAssetAtPath<UnityEditor.Animations.AnimatorController>(AvatarControllerPath);
            if (ctrl == null)
            {
                ctrl = UnityEditor.Animations.AnimatorController.CreateAnimatorControllerAtPath(AvatarControllerPath);
                ctrl.layers[0].stateMachine.AddState("Quieto");
            }
            var layers = ctrl.layers;
            if (!layers[0].iKPass)
            {
                layers[0].iKPass = true;
                ctrl.layers = layers;
                EditorUtility.SetDirty(ctrl);
                AssetDatabase.SaveAssets();
            }
            return ctrl;
        }

        /// <summary>Personaje principal (de personaje molecula.blend1): es el cuerpo del jugador
        /// en primera persona; PlayerAvatar lo pone bajo la camara y mueve sus manos.</summary>
        public static GameObject CreateCharacter()
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(CharacterPath);
            if (model == null)
            {
                Debug.LogWarning("[ManzanaTierra] No se encontro " + CharacterPath);
                return null;
            }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(model);
            go.name = "Jugador"; // la malla hija ya se llama PersonajeMolecula
            SetupPlayerAvatar(go);
            return go;
        }

        public static void SetupPlayerAvatar(GameObject go)
        {
            var anim = go.GetComponent<Animator>();
            if (anim == null) anim = go.AddComponent<Animator>();
            if (anim.avatar == null)
            {
                foreach (var o in AssetDatabase.LoadAllAssetsAtPath(CharacterPath))
                    if (o is Avatar av) { anim.avatar = av; break; }
            }
            anim.runtimeAnimatorController = EnsureAvatarController();
            anim.applyRootMotion = false;
            anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            if (go.GetComponent<PlayerAvatar>() == null) go.AddComponent<PlayerAvatar>();
            foreach (var r in go.GetComponentsInChildren<Renderer>())
            {
                r.shadowCastingMode = ShadowCastingMode.Off;
                r.receiveShadows = false;
            }
        }

        private static void CreatePlanet(ContentLibrary library, VRInput input,
            PlanetExperience planet, WorldButton toggle)
        {
            var go = new GameObject("Planet");
            go.transform.position = new Vector3(0.40f, 1.50f, 0.78f);

            planet.content = library;
            planet.input = input;
            planet.planetRoot = go.transform;
            planet.toggleButton = toggle;
        }

        private static WorldButton CreateButton(string name, string text, Vector3 position,
            ContentLibrary library, VRInput input)
        {
            var go = new GameObject(name);
            go.transform.position = position;
            go.transform.localScale = new Vector3(0.13f, 0.042f, 1f);

            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = MeshUtil.CreateQuad();
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = library.labelBackground;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;

            var labelGo = new GameObject("Text");
            labelGo.transform.SetParent(go.transform, false);
            labelGo.transform.localPosition = new Vector3(0f, 0f, -0.002f);
            labelGo.transform.localScale = Vector3.one * 0.011f;
            var label = labelGo.AddComponent<TextMeshPro>();
            label.text = text;
            label.font = library.labelFont;
            label.fontSize = 2.2f;
            label.color = new Color(0.10f, 0.10f, 0.12f);
            label.alignment = TextAlignmentOptions.Center;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.overflowMode = TextOverflowModes.Overflow;
            label.isOrthographic = true;
            label.rectTransform.sizeDelta = new Vector2(11f, 2f);

            var button = go.AddComponent<WorldButton>();
            button.label = text;
            button.labelText = label;
            button.input = input;
            return button;
        }

        // -------------------------------------------------------------- utils
        private static void EnsureFolder(string folder)
        {
            if (AssetDatabase.IsValidFolder(folder)) return;
            string parent = Path.GetDirectoryName(folder)?.Replace('\\', '/');
            string leaf = Path.GetFileName(folder);
            if (!string.IsNullOrEmpty(parent) && !AssetDatabase.IsValidFolder(parent))
                EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, leaf);
        }
    }
}
