using System;
using System.Reflection;
using UnityEngine;

public static class SetState
{
    public static void Apple(int level)
    {
        var t = Find("ManzanaTierra.AppleExperience");
        t.GetMethod("SetLevel").Invoke(GetInstance(t), new object[] { level, true });
        Debug.Log("[Agente] Manzana nivel " + level);
    }

    public static void Planet(bool open)
    {
        var t = Find("ManzanaTierra.PlanetExperience");
        object inst = GetInstance(t);
        string method = open ? "Open" : "Close";
        t.GetMethod(method).Invoke(inst, null);
        Debug.Log("[Agente] Planeta " + method);
    }

    private static Type Find(string name)
    {
        foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
        {
            var t = asm.GetType(name);
            if (t != null) return t;
        }
        throw new Exception("No se encontro " + name);
    }

    private static object GetInstance(Type t)
    {
        return t.GetProperty("Instance", BindingFlags.Static | BindingFlags.Public).GetValue(null);
    }
}
