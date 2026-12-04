using System;
using System.Reflection;
using System.Text;
using UnityEngine;
using UnityEngine.XR.OpenXR;
using UnityEngine.XR.OpenXR.Features;
using UnityEditor;
using UnityEditor.XR.OpenXR.Features;

public static class Inspect
{
    public static void Run()
    {
        var sb = new StringBuilder();

        sb.AppendLine("=== TMP ===");
        sb.AppendLine("TMP_Settings.instance: " + (TMPro.TMP_Settings.instance != null));
        var font = TMPro.TMP_Settings.defaultFontAsset;
        sb.AppendLine("default font: " + (font != null ? font.name + " / " + AssetDatabase.GetAssetPath(font) : "NULL"));
        sb.AppendLine("TMP assembly: " + typeof(TMPro.TMP_Text).Assembly.GetName().Name);

        sb.AppendLine("=== OpenXR ===");
        var settings = OpenXRSettings.Instance;
        sb.AppendLine("OpenXRSettings: " + (settings != null));
        if (settings != null)
        {
            foreach (var f in settings.GetFeatures())
            {
                var attr = f.GetType().GetCustomAttribute<OpenXRFeatureAttribute>();
                string id = attr != null ? attr.FeatureId : "?";
                sb.AppendLine($"  {f.name} | {f.GetType().FullName} | id={id} | enabled={f.enabled}");
            }
        }

        sb.AppendLine("=== XR Management ===");
        var xrType = Type.GetType("UnityEditor.XR.Management.XRGeneralSettingsPerBuildTarget, Unity.XR.Management.Editor");
        sb.AppendLine("XRGeneralSettingsPerBuildTarget editor type: " + (xrType != null));
        var loaderType = Type.GetType("UnityEngine.XR.OpenXR.OpenXRLoader, Unity.XR.OpenXR");
        sb.AppendLine("OpenXRLoader: " + (loaderType != null));

        sb.AppendLine("=== URP ===");
        var urpType = Type.GetType("UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset, Unity.RenderPipelines.Universal.Runtime");
        sb.AppendLine("URP asset type: " + (urpType != null));
        foreach (var g in AssetDatabase.FindAssets("t:UniversalRenderPipelineAsset"))
            sb.AppendLine("  URP asset: " + AssetDatabase.GUIDToAssetPath(g));

        sb.AppendLine("=== Project ===");
        sb.AppendLine("Active build target: " + EditorUserBuildSettings.activeBuildTarget);
        sb.AppendLine("Color space: " + PlayerSettings.colorSpace);
        sb.AppendLine("Graphics APIs (Android): " + string.Join(", ", PlayerSettings.GetGraphicsAPIs(BuildTarget.Android)));
        sb.AppendLine("Scenes: " + string.Join(", ", System.IO.Directory.GetFiles("Assets/Scenes")));

        Debug.Log(sb.ToString());
    }
}
