using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace SomethingWaits.DebugTools.Editor
{
    /// <summary>
    /// Compila el juego para Windows en Builds/ (ignorado por git), para jugar con varias ventanas o equipos.
    /// El de repartir va sin ayudas de desarrollo (usuario, 2026-12-24). Batch: -executeMethod SomethingWaits.DebugTools.Editor.PlayerBuilder.BuildWindows [-playerOutput Builds/OtraCarpeta/SomethingWaits.exe]
    /// </summary>
    public static class PlayerBuilder
    {
        public const string Output = "Builds/Windows/SomethingWaits.exe", TestOutput = "Builds/Pruebas/SomethingWaits.exe";

        [MenuItem("SOMETHING WAITS/Compilar juego para Windows", priority = 20)]
        public static void BuildWindows() => Build(Output, BuildOptions.None);

        /// <summary>Con las ayudas de desarrollo (F4, jugador automático) y el aviso «Development Build» en la esquina. No es para repartir.</summary>
        [MenuItem("SOMETHING WAITS/Compilar versión de pruebas (con F4)", priority = 21)]
        public static void BuildWindowsTest() => Build(TestOutput, BuildOptions.Development);

        private static void Build(string output, BuildOptions options)
        {
            string[] args = System.Environment.GetCommandLineArgs();
            int at = System.Array.IndexOf(args, "-playerOutput");
            if (at >= 0 && at + 1 < args.Length) output = args[at + 1];
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { PrototypeAssetBuilder.LabScenePath, PrototypeAssetBuilder.ForestScenePath, PrototypeAssetBuilder.ClimbScenePath },
                locationPathName = output,
                target = BuildTarget.StandaloneWindows64,
                options = options,
            });
            Debug.Log($"[PlayerBuilder] {report.summary.result}: {output}, {report.summary.totalErrors} errores");
            if (Application.isBatchMode) EditorApplication.Exit(report.summary.result == BuildResult.Succeeded ? 0 : 1);
        }
    }
}
