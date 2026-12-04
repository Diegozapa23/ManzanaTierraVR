using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace ManzanaTierra.EditorTools
{
    /// <summary>Builds del APK para Quest. Salida: Builds/Molecula.apk.</summary>
    public static class BuildTools
    {
        private const string ApkPath = "Builds/Molecula.apk";

        [MenuItem("ManzanaTierra/3. Verificar build")]
        public static void Verify()
        {
            var options = new BuildPlayerOptions
            {
                scenes = new[] { "Assets/Scenes/ManzanaTierra.unity" },
                locationPathName = Path.GetFullPath(ApkPath),
                target = BuildTarget.Android,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            var summary = report.summary;
            Debug.Log($"[ManzanaTierra] Verificacion: {summary.result}, " +
                      $"{summary.totalSize / (1024f * 1024f):0.0} MB, " +
                      $"{summary.totalTime.TotalSeconds:0.0} s, " +
                      $"errores={summary.totalErrors}, advertencias={summary.totalWarnings}");
        }

        [MenuItem("ManzanaTierra/4. Construir APK")]
        public static void BuildApk()
        {
            string dir = Path.GetDirectoryName(Path.GetFullPath(ApkPath));
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);

            var options = new BuildPlayerOptions
            {
                scenes = new[] { "Assets/Scenes/ManzanaTierra.unity" },
                locationPathName = Path.GetFullPath(ApkPath),
                target = BuildTarget.Android,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            var summary = report.summary;
            if (summary.result == BuildResult.Succeeded)
            {
                Debug.Log($"[ManzanaTierra] APK listo: {Path.GetFullPath(ApkPath)} " +
                          $"({summary.totalSize / (1024f * 1024f):0.0} MB, " +
                          $"{summary.totalTime.TotalSeconds:0.0} s)");
            }
            else
            {
                Debug.LogError($"[ManzanaTierra] Fallo el build: {summary.result}, " +
                               $"errores={summary.totalErrors}");
            }
        }
    }
}
