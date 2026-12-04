using System;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEngine;

public static class InspectLatency
{
    public static void Run()
    {
        var sb = new StringBuilder();
        var t = typeof(PlayerSettings.Android);
        foreach (var p in t.GetProperties(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic))
            if (p.Name.IndexOf("latency", StringComparison.OrdinalIgnoreCase) >= 0)
                sb.AppendLine("Android." + p.Name + " : " + p.PropertyType.Name + " = " + (p.CanRead ? SafeGet(p) : "?"));
        foreach (var p in typeof(PlayerSettings).GetProperties(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic))
            if (p.Name.IndexOf("latency", StringComparison.OrdinalIgnoreCase) >= 0)
                sb.AppendLine("PlayerSettings." + p.Name + " : " + p.PropertyType.Name + " = " + (p.CanRead ? SafeGet(p) : "?"));
        Debug.Log(sb.Length == 0 ? "Sin propiedades de latencia" : sb.ToString());
    }

    private static string SafeGet(PropertyInfo p)
    {
        try { return Convert.ToString(p.GetValue(null, null)); }
        catch (Exception ex) { return "error: " + ex.GetType().Name; }
    }
}
