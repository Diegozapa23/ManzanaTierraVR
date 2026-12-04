using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class InspectScene
{
    public static void Run()
    {
        var sb = new StringBuilder();
        Scene s = SceneManager.GetActiveScene();
        sb.AppendLine("Scene: " + s.path + " roots=" + s.rootCount);
        foreach (var root in s.GetRootGameObjects())
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                var comps = t.GetComponents<Component>();
                for (int i = 0; i < comps.Length; i++)
                {
                    if (comps[i] == null)
                        sb.AppendLine("MISSING SCRIPT: " + t.name + " slot " + i + " path=" + GetPath(t));
                }
            }
            sb.AppendLine("ROOT " + root.name + " children=" + root.transform.childCount);
        }
        Debug.Log(sb.ToString());
    }

    private static string GetPath(Transform t)
    {
        string p = t.name;
        while (t.parent != null) { t = t.parent; p = t.name + "/" + p; }
        return p;
    }
}
