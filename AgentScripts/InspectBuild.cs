using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.XR.OpenXR;
using UnityEngine.XR.OpenXR.Features.MetaQuestSupport;

public static class InspectBuild
{
    public static void Run()
    {
        var sb = new StringBuilder();
        sb.AppendLine("activeBuildTarget=" + EditorUserBuildSettings.activeBuildTarget);
        sb.AppendLine("selectedBuildTargetGroup=" + EditorUserBuildSettings.selectedBuildTargetGroup);
        foreach (BuildTargetGroup g in new[] { BuildTargetGroup.Standalone, BuildTargetGroup.Android })
        {
            var settings = OpenXRSettings.GetSettingsForBuildTargetGroup(g);
            sb.AppendLine(g + " settings=" + (settings != null ? "yes" : "no"));
            if (settings != null)
            {
                var f = settings.GetFeature<MetaQuestFeature>();
                sb.AppendLine("  MetaQuestFeature=" + (f != null ? "yes enabled=" + f.enabled : "no"));
            }
        }
        Debug.Log(sb.ToString());
    }
}
