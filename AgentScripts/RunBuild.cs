using System;
using System.Reflection;

public static class RunBuild
{
    public static void Apk()
    {
        Type t = null;
        foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
        {
            t ??= asm.GetType("ManzanaTierra.EditorTools.BuildTools");
        }
        if (t == null) throw new Exception("No se encontro BuildTools");
        try { t.GetMethod("BuildApk").Invoke(null, null); }
        catch (Exception ex)
        {
            var inner = ex.InnerException ?? ex;
            UnityEngine.Debug.LogError("[Agente] Fallo build: " + inner.Message + "\n" + inner.StackTrace);
            throw;
        }
    }
}
