using System;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEngine;

public static class InspectCategory
{
    public static void Run()
    {
        var sb = new StringBuilder();
        foreach (var p in typeof(PlayerSettings.Android).GetProperties(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic))
            if (p.Name.IndexOf("categor", StringComparison.OrdinalIgnoreCase) >= 0 || p.Name.IndexOf("game", StringComparison.OrdinalIgnoreCase) >= 0)
                sb.AppendLine(p.Name + " : " + p.PropertyType.FullName + " writable=" + p.CanWrite);
        Debug.Log(sb.Length == 0 ? "Sin propiedades" : sb.ToString());
    }
}
