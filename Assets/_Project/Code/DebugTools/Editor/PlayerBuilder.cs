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
        public static void BuildWindows() => WhenStopped(() => Build(Output, BuildOptions.None));

        /// <summary>
        /// Como el de repartir, y en la misma carpeta, pero quien crea la partida puede pulsar F5 (usuario, 2026-12-31: «solo a esta versión»).
        /// El símbolo vale para esta compilación y no se guarda en el proyecto: la siguiente normal sale sin él.
        /// </summary>
        [MenuItem("SOMETHING WAITS/Compilar con modo Dios (F5, no repartir)", priority = 22)]
        public static void BuildWindowsGod() => WhenStopped(() => Build(Output, BuildOptions.None, "SW_GOD"));

        /// <summary>Con las ayudas de desarrollo (F4, jugador automático) y el aviso «Development Build» en la esquina. No es para repartir.</summary>
        [MenuItem("SOMETHING WAITS/Compilar versión de pruebas (con F4)", priority = 21)]
        public static void BuildWindowsTest() => WhenStopped(() => Build(TestOutput, BuildOptions.Development));

        /// <summary>
        /// Compilar con el Play en marcha lo cierra sin avisar a los paquetes, y el siguiente Play no puede crear partida
        /// («Allowed types is not equal…»): se para antes, y se compila cuando ya ha terminado de salir.
        /// </summary>
        internal static void WhenStopped(System.Action build)
        {
            if (!EditorApplication.isPlaying) { build(); return; }
            void Stopped(PlayModeStateChange change)
            {
                if (change != PlayModeStateChange.EnteredEditMode) return;
                EditorApplication.playModeStateChanged -= Stopped;
                EditorApplication.delayCall += () => build();
            }
            EditorApplication.playModeStateChanged += Stopped;
            EditorApplication.ExitPlaymode();
        }

        /// <summary>Instalador de Microsoft sin modificar, junto al .exe: sin Visual C++ no arrancan las salas de Epic (ADR-0010).</summary>
        private static void AddVisualC(string output)
        {
            const string source = "Redist/VC_redist.x64.exe";
            if (!System.IO.File.Exists(source)) { Debug.LogWarning($"[PlayerBuilder] Falta {source}: el juego sale sin el instalador de Visual C++."); return; }
            System.IO.File.Copy(source, System.IO.Path.Combine(System.IO.Path.GetDirectoryName(output), "Instalar si fallan las salas - Visual C++.exe"), true);
        }

        private static void Build(string output, BuildOptions options, params string[] defines)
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
                extraScriptingDefines = defines,
            });
            if (report.summary.result == BuildResult.Succeeded) AddVisualC(output);
            Debug.Log($"[PlayerBuilder] {report.summary.result}: {output}, {report.summary.totalErrors} errores");
            if (Application.isBatchMode) EditorApplication.Exit(report.summary.result == BuildResult.Succeeded ? 0 : 1);
        }
    }
}
