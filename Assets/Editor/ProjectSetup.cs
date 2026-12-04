using System.Reflection;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.XR.Management;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.XR.Management;
using UnityEngine.XR.OpenXR;

namespace ManzanaTierra.EditorTools
{
    /// <summary>
    /// Deja el proyecto listo para Quest 3/3S: OpenXR Android, URP movil,
    /// IL2CPP/ARM64/Vulkan y calidad sin sombras.
    /// </summary>
    public static class ProjectSetup
    {
        [MenuItem("ManzanaTierra/0. Configurar proyecto")]
        public static void Run()
        {
            // La validacion de OpenXR usa selectedBuildTargetGroup (no activeBuildTarget):
            // si queda en Standalone, MetaQuestFeature no existe y el build lanza NullReferenceException.
            EditorUserBuildSettings.selectedBuildTargetGroup = BuildTargetGroup.Android;

            ConfigureXr();
            ConfigureXrPc();
            ConfigureUrp();
            ConfigureQuality();
            ConfigurePlayer();
            ConfigureInputHandling();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[ManzanaTierra] Proyecto configurado. Si cambió el input handling, reinicia el editor.");
        }

        // --------------------------------------------------------------- XR
        private static void ConfigureXr()
        {
            var method = typeof(XRGeneralSettingsPerBuildTarget).GetMethod(
                "GetOrCreate", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            var per = method != null ? method.Invoke(null, null) as XRGeneralSettingsPerBuildTarget : null;
            if (per == null)
            {
                Debug.LogError("[ManzanaTierra] No se pudo obtener XRGeneralSettingsPerBuildTarget.");
                return;
            }

            const BuildTargetGroup group = BuildTargetGroup.Android;
            if (!per.HasSettingsForBuildTarget(group)) per.CreateDefaultSettingsForBuildTarget(group);
            if (!per.HasManagerSettingsForBuildTarget(group)) per.CreateDefaultManagerSettingsForBuildTarget(group);

            XRGeneralSettings general = per.SettingsForBuildTarget(group);
            if (general != null) general.InitManagerOnStart = true;

            XRManagerSettings manager = per.ManagerSettingsForBuildTarget(group);
            if (manager != null)
            {
                manager.automaticLoading = true;
                manager.automaticRunning = true;

                var loader = AssetDatabase.LoadAssetAtPath<OpenXRLoader>("Assets/XR/Loaders/OpenXRLoader.asset");
                if (loader == null)
                {
                    loader = ScriptableObject.CreateInstance<OpenXRLoader>();
                    AssetDatabase.CreateAsset(loader, "Assets/XR/Loaders/OpenXRLoader.asset");
                }

                bool hasLoader = false;
                for (int i = 0; i < manager.activeLoaders.Count; i++)
                    if (manager.activeLoaders[i] == loader) hasLoader = true;
                if (!hasLoader) manager.TryAddLoader(loader, 0);
            }

            EditorUtility.SetDirty(per);
            if (general != null) EditorUtility.SetDirty(general);
            if (manager != null) EditorUtility.SetDirty(manager);

            var settings = OpenXRSettings.GetSettingsForBuildTargetGroup(group);
            if (settings == null)
            {
                Debug.LogError("[ManzanaTierra] No hay OpenXRSettings para Android.");
                return;
            }

            var so = new SerializedObject(settings);
            SetEnum(so, "m_renderMode", 1);            // Single Pass Instanced
            SetEnum(so, "m_foveatedRenderingApi", 1);  // SRP Foveation
            SetEnum(so, "m_depthSubmissionMode", 0);   // sin depth
            SetEnum(so, "m_latencyOptimization", 1); // PrioritizeInputPolling: menos latencia de entrada en Quest
            SetBool(so, "m_optimizeBufferDiscards", true);
            SetBool(so, "m_symmetricProjection", false);
            so.ApplyModifiedPropertiesWithoutUndo();

            EnableFeature(settings, "MetaQuestFeature");
            EnableFeature(settings, "HandTracking");
            EnableFeature(settings, "OculusTouchControllerProfile");
            EnableFeature(settings, "MetaQuestTouchPlusControllerProfile");
            EnableFeature(settings, "FoveatedRenderingFeature");

            ConfigureFeature(settings, "MetaQuestFeature", fso =>
            {
                SerializedProperty devices = fso.FindProperty("targetDevices");
                if (devices != null)
                {
                    for (int i = 0; i < devices.arraySize; i++)
                    {
                        SerializedProperty e = devices.GetArrayElementAtIndex(i);
                        SerializedProperty name = e.FindPropertyRelative("manifestName");
                        SerializedProperty enabled = e.FindPropertyRelative("enabled");
                        if (name != null && enabled != null)
                            enabled.boolValue = name.stringValue == "eureka" || name.stringValue == "quest3s";
                    }
                }
                SetBool(fso, "forceRemoveInternetPermission", true);
                SetBool(fso, "m_optimizeBufferDiscards", true);
                SetBool(fso, "lateLatchingMode", false);
                fso.ApplyModifiedPropertiesWithoutUndo();
            });

            ConfigureFeature(settings, "FoveatedRenderingFeature", fso =>
            {
                SetBool(fso, "useEyeTracking", false);
                SetBool(fso, "enableSubsampledLayout", false);
                SetBool(fso, "m_EnableDynamicFoveation", false);
                fso.ApplyModifiedPropertiesWithoutUndo();
            });

            EditorUtility.SetDirty(settings);
            Debug.Log("[ManzanaTierra] XR Android: OpenXR + Single Pass Instanced + FFR SRP + manos.");
        }

        /// <summary>
        /// OpenXR tambien en PC (Standalone): al pulsar Play en el editor con el Quest conectado
        /// por Link / Air Link el juego corre en el visor. Sin visor arranca en modo PC como siempre.
        /// </summary>
        [MenuItem("ManzanaTierra/0b. Activar VR en el editor (Link)")]
        public static void ConfigureXrPc()
        {
            var method = typeof(XRGeneralSettingsPerBuildTarget).GetMethod(
                "GetOrCreate", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            var per = method != null ? method.Invoke(null, null) as XRGeneralSettingsPerBuildTarget : null;
            if (per == null)
            {
                Debug.LogError("[ManzanaTierra] No se pudo obtener XRGeneralSettingsPerBuildTarget.");
                return;
            }

            const BuildTargetGroup group = BuildTargetGroup.Standalone;
            if (!per.HasSettingsForBuildTarget(group)) per.CreateDefaultSettingsForBuildTarget(group);
            if (!per.HasManagerSettingsForBuildTarget(group)) per.CreateDefaultManagerSettingsForBuildTarget(group);

            XRGeneralSettings general = per.SettingsForBuildTarget(group);
            if (general != null) general.InitManagerOnStart = true;

            XRManagerSettings manager = per.ManagerSettingsForBuildTarget(group);
            if (manager != null)
            {
                manager.automaticLoading = true;
                manager.automaticRunning = true;

                // Loader propio para PC (cada plataforma guarda su lista de loaders).
                const string path = "Assets/XR/Loaders/OpenXRLoaderPC.asset";
                var loader = AssetDatabase.LoadAssetAtPath<OpenXRLoader>(path);
                if (loader == null)
                {
                    loader = ScriptableObject.CreateInstance<OpenXRLoader>();
                    AssetDatabase.CreateAsset(loader, path);
                }

                bool hasLoader = false;
                for (int i = 0; i < manager.activeLoaders.Count; i++)
                    if (manager.activeLoaders[i] is OpenXRLoader) hasLoader = true;
                if (!hasLoader) manager.TryAddLoader(loader, 0);
            }

            EditorUtility.SetDirty(per);
            if (general != null) EditorUtility.SetDirty(general);
            if (manager != null) EditorUtility.SetDirty(manager);

            var settings = OpenXRSettings.GetSettingsForBuildTargetGroup(group);
            if (settings == null)
            {
                Debug.LogError("[ManzanaTierra] No hay OpenXRSettings para PC.");
                return;
            }

            var so = new SerializedObject(settings);
            SetEnum(so, "m_renderMode", 1);            // Single Pass Instanced, igual que en Quest
            SetEnum(so, "m_depthSubmissionMode", 0);
            so.ApplyModifiedPropertiesWithoutUndo();

            EnableFeature(settings, "OculusTouchControllerProfile");
            EnableFeature(settings, "MetaQuestTouchPlusControllerProfile");
            EnableFeature(settings, "HandTracking");

            EditorUtility.SetDirty(settings);
            AssetDatabase.SaveAssets();
            Debug.Log("[ManzanaTierra] XR PC: OpenXR (Link / Air Link) + mandos Touch + manos.");
        }

        private static void EnableFeature(OpenXRSettings settings, string typeName)
        {
            foreach (var f in settings.GetFeatures())
            {
                if (f.GetType().Name == typeName)
                {
                    f.enabled = true;
                    EditorUtility.SetDirty(f);
                    return;
                }
            }
            Debug.LogWarning("[ManzanaTierra] Feature OpenXR no encontrada: " + typeName);
        }

        private static void ConfigureFeature(OpenXRSettings settings, string typeName,
            System.Action<SerializedObject> action)
        {
            foreach (var f in settings.GetFeatures())
            {
                if (f.GetType().Name != typeName) continue;
                var so = new SerializedObject(f);
                action(so);
                EditorUtility.SetDirty(f);
                return;
            }
        }

        // -------------------------------------------------------------- URP
        private static void ConfigureUrp()
        {
            var urp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/Settings/Mobile_RPAsset.asset");
            if (urp == null)
            {
                Debug.LogError("[ManzanaTierra] No se encontró Mobile_RPAsset.");
                return;
            }

            var so = new SerializedObject(urp);
            SetInt(so, "m_MSAA", 4);
            SetFloat(so, "m_RenderScale", 1f);
            SetBool(so, "m_SupportsHDR", false);
            SetBool(so, "m_RequireDepthTexture", false);
            SetBool(so, "m_RequireOpaqueTexture", false);
            SetBool(so, "m_MainLightShadowsSupported", false);
            SetBool(so, "m_AdditionalLightShadowsSupported", false);
            SetBool(so, "m_SoftShadowsSupported", false);
            SetEnum(so, "m_AdditionalLightsRenderingMode", 0);
            SetInt(so, "m_AdditionalLightsPerObjectLimit", 1);
            SetFloat(so, "m_ShadowDistance", 0f);
            SetInt(so, "m_ShadowCascadeCount", 1);
            SetBool(so, "m_UseSRPBatcher", true);
            SetBool(so, "m_SupportsDynamicBatching", false);
            SetBool(so, "m_MixedLightingSupported", true);
            SetBool(so, "m_UseFastSRGBLinearConversion", true);
            SetEnum(so, "m_ColorGradingMode", 0);
            SetInt(so, "m_ColorGradingLutSize", 16);
            SetEnum(so, "m_GPUResidentDrawerMode", 0);
            so.ApplyModifiedPropertiesWithoutUndo();

            EditorUtility.SetDirty(urp);
            Debug.Log("[ManzanaTierra] URP movil: MSAA 4x, sin sombras, sin HDR, SRP Batcher.");
        }

        private static void ConfigureQuality()
        {
            var mobile = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/Settings/Mobile_RPAsset.asset");
            int current = QualitySettings.GetQualityLevel();
            for (int i = 0; i < QualitySettings.names.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = mobile;
                QualitySettings.antiAliasing = 0;
                QualitySettings.vSyncCount = 0;
                QualitySettings.shadows = UnityEngine.ShadowQuality.Disable;
                QualitySettings.shadowDistance = 0f;
                QualitySettings.pixelLightCount = 1;
                QualitySettings.anisotropicFiltering = AnisotropicFiltering.Disable;
                QualitySettings.softParticles = false;
                QualitySettings.realtimeReflectionProbes = false;
                QualitySettings.billboardsFaceCameraPosition = true;
            }
            QualitySettings.SetQualityLevel(current, false);
        }

        // ---------------------------------------------------------- Player
        private static void ConfigurePlayer()
        {
            PlayerSettings.companyName = "Fedik";
            PlayerSettings.productName = "Molécula";
            PlayerSettings.bundleVersion = "1.0";
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.gcIncremental = true;
            PlayerSettings.stripEngineCode = true;
            PlayerSettings.use32BitDisplayBuffer = true;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.fedik.manzanatierra");

            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.SetIl2CppCompilerConfiguration(NamedBuildTarget.Android, Il2CppCompilerConfiguration.Release);
            PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.Android, ManagedStrippingLevel.Medium);

            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel32;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.forceInternetPermission = false;
            PlayerSettings.Android.forceSDCardPermission = false;
            PlayerSettings.Android.blitType = AndroidBlitType.Never;
            PlayerSettings.Android.appCategory = "game";
            PlayerSettings.Android.bundleVersionCode = 1;
            PlayerSettings.Android.useCustomKeystore = false;

            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.Vulkan });

            PlayerSettings.SplashScreen.show = false;

            Debug.Log("[ManzanaTierra] Player: IL2CPP ARM64, Vulkan, minSdk 32, Linear.");
        }

        private static void ConfigureInputHandling()
        {
            var assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset");
            if (assets == null || assets.Length == 0) return;

            var so = new SerializedObject(assets[0]);
            SerializedProperty handler = so.FindProperty("activeInputHandler");
            if (handler != null && handler.intValue != 1)
            {
                handler.intValue = 1; // Input System Package (New): "Both" no es valido en Android
                so.ApplyModifiedPropertiesWithoutUndo();
                Debug.Log("[ManzanaTierra] Input handling = Input System (New). Reinicia el editor si Unity lo pide.");
            }
        }

        // ----------------------------------------------------------- helpers
        private static void SetBool(SerializedObject so, string name, bool value)
        {
            SerializedProperty p = so.FindProperty(name);
            if (p != null) p.boolValue = value;
        }

        private static void SetInt(SerializedObject so, string name, int value)
        {
            SerializedProperty p = so.FindProperty(name);
            if (p != null) p.intValue = value;
        }

        private static void SetFloat(SerializedObject so, string name, float value)
        {
            SerializedProperty p = so.FindProperty(name);
            if (p != null) p.floatValue = value;
        }

        private static void SetEnum(SerializedObject so, string name, int value)
        {
            SerializedProperty p = so.FindProperty(name);
            if (p != null) p.enumValueIndex = value;
        }
    }
}
