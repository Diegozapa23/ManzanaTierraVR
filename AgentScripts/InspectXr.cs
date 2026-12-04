using System;
using System.Reflection;
using System.Text;
using UnityEngine;
using UnityEngine.XR;

public static class InspectXr
{
    public static void Run()
    {
        var sb = new StringBuilder();
        var t = typeof(XRDisplaySubsystem);
        foreach (var p in t.GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
            sb.AppendLine("PROP " + p.PropertyType.Name + " " + p.Name + " canWrite=" + p.CanWrite);
        foreach (var m in t.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
            sb.AppendLine("METHOD " + m);
        sb.AppendLine("XRDisplaySubsystemDescriptor fields:");
        foreach (var p in typeof(XRDisplaySubsystemDescriptor).GetProperties(BindingFlags.Public | BindingFlags.Instance))
            sb.AppendLine("  " + p);
        Debug.Log(sb.ToString());
    }
}
