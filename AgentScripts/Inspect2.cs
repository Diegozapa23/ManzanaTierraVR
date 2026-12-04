using System;
using System.Text;
using UnityEngine;
using UnityEngine.XR.OpenXR;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.XR.Management;
using UnityEngine.Rendering.Universal;

public static class Inspect2
{
    public static void Run()
    {
        var sb = new StringBuilder();
        sb.AppendLine("=== OpenXR Android features ===");
        var settings = OpenXRSettings.Instance;
        sb.AppendLine("settings asset: " + (settings != null));
        if (settings != null)
        {
            sb.AppendLine("settings type: " + settings.GetType().FullName);
            var so = new SerializedObject(settings);
            var it = so.GetIterator();
            while (it.NextVisible(true))
                if (it.depth == 0)
                    sb.AppendLine($"  prop {it.propertyPath} = {it.propertyType}");
            foreach (var f in settings.GetFeatures())
            {
                sb.AppendLine($"FEATURE {f.name} | {f.GetType().FullName} | enabled={f.enabled}");
                if (f.GetType().Name.Contains("MetaQuest"))
                {
                    var fso = new SerializedObject(f);
                    var fit = fso.GetIterator();
                    while (fit.NextVisible(true))
                        if (fit.depth == 0)
                            sb.AppendLine($"    MQPROP {fit.propertyPath} ({fit.propertyType}) = {fit.displayName}");
                }
            }
        }

        sb.AppendLine("=== XR general settings Android ===");
        var gen = XRGeneralSettingsPerBuildTarget.XRGeneralSettingsForBuildTarget(BuildTargetGroup.Android);
        sb.AppendLine("general: " + (gen != null));
        if (gen != null)
        {
            sb.AppendLine("manager: " + (gen.Manager != null));
            if (gen.Manager != null)
            {
                sb.AppendLine("automaticLoading: " + gen.Manager.automaticLoading + " automaticRunning: " + gen.Manager.automaticRunning);
                sb.AppendLine("activeLoaders: " + gen.Manager.activeLoaders.Count);
                foreach (var l in gen.Manager.activeLoaders)
                    sb.AppendLine("  loader: " + (l != null ? l.GetType().FullName : "null"));
            }
        }

        sb.AppendLine("=== URP mobile asset ===");
        var urp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/Settings/Mobile_RPAsset.asset");
        sb.AppendLine("urp: " + (urp != null));
        if (urp != null)
        {
            var so = new SerializedObject(urp);
            var it = so.GetIterator();
            while (it.NextVisible(true))
                if (it.depth == 0)
                    sb.AppendLine($"  URP {it.propertyPath} = {it.propertyType}");
        }

        sb.AppendLine("=== Player ===");
        sb.AppendLine("active target: " + EditorUserBuildSettings.activeBuildTarget);
        sb.AppendLine("scripting backend: " + PlayerSettings.GetScriptingBackend(NamedBuildTarget.Android));
        sb.AppendLine("architectures: " + PlayerSettings.Android.targetArchitectures);
        sb.AppendLine("minSdk: " + PlayerSettings.Android.minSdkVersion + " targetSdk: " + PlayerSettings.Android.targetSdkVersion);
        sb.AppendLine("gfx: " + string.Join(",", PlayerSettings.GetGraphicsAPIs(BuildTarget.Android)));
        sb.AppendLine("default gfx: " + PlayerSettings.GetUseDefaultGraphicsAPIs(BuildTarget.Android));

        sb.AppendLine("=== Quality ===");
        for (int i = 0; i < QualitySettings.names.Length; i++)
        {
            QualitySettings.SetQualityLevel(i, false);
            sb.AppendLine($"  {i} {QualitySettings.names[i]} pipeline={(QualitySettings.renderPipeline != null ? QualitySettings.renderPipeline.name : "null")}");
        }

        Debug.Log(sb.ToString());
    }
}
