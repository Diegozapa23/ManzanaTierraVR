using System;
using System.Reflection;
using System.Text;
using UnityEngine;
using UnityEngine.XR.OpenXR;
using UnityEngine.XR.Management;
using UnityEditor;
using UnityEditor.XR.Management;

public static class Inspect4
{
    public static void Run()
    {
        var sb = new StringBuilder();
        var s = OpenXRSettings.GetSettingsForBuildTargetGroup(BuildTargetGroup.Android);

        foreach (var f in s.GetFeatures())
        {
            string n = f.GetType().Name;
            if (n == "MetaQuestFeature" || n == "FoveatedRenderingFeature" || n == "SpaceWarpFeature" || n == "OculusQuestFeature" || n == "MetaTemporalPixelSynthesisFeature")
            {
                sb.AppendLine("=== " + n + " ===");
                var so = new SerializedObject(f);
                var it = so.GetIterator();
                while (it.NextVisible(true))
                    sb.AppendLine($"  {it.propertyPath} ({it.propertyType}) = {it.displayName}");
                foreach (var p in f.GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
                    sb.AppendLine("  pub prop " + p);
                foreach (var p in f.GetType().GetFields(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
                    sb.AppendLine("  pub field " + p);
            }
        }

        sb.AppendLine("=== XRManagerSettings methods ===");
        foreach (var m in typeof(XRManagerSettings).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
            sb.AppendLine("  " + m);
        foreach (var p in typeof(XRManagerSettings).GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
            sb.AppendLine("  prop " + p);

        sb.AppendLine("=== XRGeneralSettings create test ===");
        var per = Resources.FindObjectsOfTypeAll<XRGeneralSettingsPerBuildTarget>();
        sb.AppendLine("instances: " + per.Length);
        if (per.Length > 0)
        {
            var obj = per[0];
            sb.AppendLine("has Android: " + obj.HasSettingsForBuildTarget(BuildTargetGroup.Android));
            sb.AppendLine("has Android manager: " + obj.HasManagerSettingsForBuildTarget(BuildTargetGroup.Android));
            sb.AppendLine("SettingsForBuildTarget Android: " + (obj.SettingsForBuildTarget(BuildTargetGroup.Android) != null));
            sb.AppendLine("ManagerSettingsForBuildTarget Android: " + (obj.ManagerSettingsForBuildTarget(BuildTargetGroup.Android) != null));
        }

        Debug.Log(sb.ToString());
    }
}
