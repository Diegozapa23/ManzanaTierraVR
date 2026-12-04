using System;
using System.Reflection;
using System.Text;
using UnityEngine;
using UnityEngine.XR.OpenXR;
using UnityEditor;
using UnityEditor.XR.Management;

public static class Inspect3
{
    public static void Run()
    {
        var sb = new StringBuilder();

        sb.AppendLine("=== OpenXR settings per group ===");
        foreach (BuildTargetGroup g in new[] { BuildTargetGroup.Android, BuildTargetGroup.Standalone })
        {
            var s = OpenXRSettings.GetSettingsForBuildTargetGroup(g);
            sb.AppendLine($"GROUP {g} settings={(s != null)}");
            if (s == null) continue;
            sb.AppendLine("  asset=" + AssetDatabase.GetAssetPath(s));
            var so = new SerializedObject(s);
            foreach (var name in new[] { "m_renderMode", "m_latencyOptimization", "m_depthSubmissionMode", "m_foveatedRenderingApi", "m_spacewarpMotionVectorTextureFormat", "m_symmetricProjection", "m_optimizeBufferDiscards" })
            {
                var p = so.FindProperty(name);
                if (p != null)
                {
                    string extra = p.propertyType == SerializedPropertyType.Enum
                        ? " [" + string.Join(",", p.enumDisplayNames) + "]"
                        : "";
                    sb.AppendLine($"  {name}={p.intValue}{extra}");
                }
            }
            foreach (var f in s.GetFeatures())
                sb.AppendLine($"  FEATURE {f.GetType().Name} | {f.GetType().FullName} | enabled={f.enabled}");
        }

        sb.AppendLine("=== XRGeneralSettingsPerBuildTarget ===");
        var t = typeof(XRGeneralSettingsPerBuildTarget);
        foreach (var m in t.GetMethods(BindingFlags.Public | BindingFlags.Static | BindingFlags.Instance | BindingFlags.DeclaredOnly))
            sb.AppendLine("  method " + m);
        foreach (var p in t.GetProperties(BindingFlags.Public | BindingFlags.Static | BindingFlags.Instance | BindingFlags.DeclaredOnly))
            sb.AppendLine("  prop " + p);
        foreach (var g in AssetDatabase.FindAssets("t:XRGeneralSettingsPerBuildTarget"))
            sb.AppendLine("  asset: " + AssetDatabase.GUIDToAssetPath(g));

        sb.AppendLine("=== MetaQuest feature search ===");
        foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
        {
            Type[] types;
            try { types = asm.GetTypes(); } catch { continue; }
            foreach (var ty in types)
            {
                if (ty.FullName != null && ty.FullName.Contains("MetaQuest") && ty.Name.Contains("Feature"))
                    sb.AppendLine("  " + ty.FullName + " in " + asm.GetName().Name);
            }
        }

        Debug.Log(sb.ToString());
    }
}
