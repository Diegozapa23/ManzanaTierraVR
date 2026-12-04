using System;
using System.Reflection;
using UnityEditor;

public static class SetupAndBuildScene
{
    public static void Run()
    {
        Type setup = null, builder = null;
        foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
        {
            setup ??= asm.GetType("ManzanaTierra.EditorTools.ProjectSetup");
            builder ??= asm.GetType("ManzanaTierra.EditorTools.SceneBuilder");
        }
        if (setup == null || builder == null)
        {
            UnityEngine.Debug.LogError("[Agente] No se encontraron ProjectSetup/SceneBuilder.");
            return;
        }
        try
        {
            setup.GetMethod("Run", BindingFlags.Static | BindingFlags.Public).Invoke(null, null);
            builder.GetMethod("Run", BindingFlags.Static | BindingFlags.Public).Invoke(null, null);
        }
        catch (Exception ex)
        {
            Exception inner = ex.InnerException ?? ex;
            UnityEngine.Debug.LogError("[Agente] Fallo setup/escena: " + inner.GetType().FullName + ": " + inner.Message + "\n" + inner.StackTrace);
            throw;
        }
    }
}
