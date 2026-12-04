using UnityEditor;
using UnityEngine;

public static class ImportTmp
{
    public static void Run()
    {
        AssetDatabase.ImportPackage("Packages/com.unity.ugui/Package Resources/TMP Essential Resources.unitypackage", false);
        Debug.Log("TMP essential import requested");
    }
}
