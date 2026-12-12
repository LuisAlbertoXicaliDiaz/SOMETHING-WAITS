using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace SomethingWaits.DebugTools.Editor
{
    /// <summary>
    /// Compila el juego para Windows en Builds/ (ignorado por git), para jugar con varias ventanas o equipos.
    /// Batch: -executeMethod SomethingWaits.DebugTools.Editor.PlayerBuilder.BuildWindows
    /// </summary>
    public static class PlayerBuilder
    {
        public const string Output = "Builds/Windows/SomethingWaits.exe";

        [MenuItem("SOMETHING WAITS/Compilar juego para Windows", priority = 20)]
        public static void BuildWindows()
        {
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { PrototypeAssetBuilder.LabScenePath, PrototypeAssetBuilder.ClimbScenePath },
                locationPathName = Output,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.Development,
            });
            Debug.Log($"[PlayerBuilder] {report.summary.result}: {Output}, {report.summary.totalErrors} errores");
            if (Application.isBatchMode) EditorApplication.Exit(report.summary.result == BuildResult.Succeeded ? 0 : 1);
        }
    }
}
