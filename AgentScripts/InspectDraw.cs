using System.Text;
using UnityEngine;
using System.Reflection;

public static class InspectDraw
{
    public static void Run()
    {
        var sb = new StringBuilder();
        foreach (var m in typeof(Graphics).GetMethods(BindingFlags.Public | BindingFlags.Static))
        {
            if (m.Name != "DrawMeshInstanced") continue;
            sb.Append("DrawMeshInstanced(");
            var ps = m.GetParameters();
            for (int i = 0; i < ps.Length; i++)
            {
                if (i > 0) sb.Append(", ");
                sb.Append(ps[i].ParameterType.Name).Append(' ').Append(ps[i].Name);
            }
            sb.AppendLine(")");
        }
        Debug.Log(sb.ToString());
    }
}
