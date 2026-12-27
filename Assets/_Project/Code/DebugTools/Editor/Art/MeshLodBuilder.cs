using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace SomethingWaits.DebugTools.Editor
{
    /// <summary>
    /// Niveles de detalle (Mesh LOD) para las mallas pesadas: índices nuevos sobre los mismos vértices, así que
    /// pesos, posturas, formas de mezcla y el nivel 0 no cambian. Cuánto se reducen en pantalla lo decide
    /// <c>QualitySettings.meshLodThreshold</c>.
    /// </summary>
    public static class MeshLodBuilder
    {
        /// <summary>Las mallas más pequeñas se dejan como están.</summary>
        private const int Heavy = 8000;
        /// <summary>No se generan niveles por debajo de esto, más o menos (cada nivel reduce a la mitad).</summary>
        private const int Smallest = 3000;
        private const string Art = "Assets/_Project/Art/";

        [MenuItem("SOMETHING WAITS/Rendimiento/Generar niveles de detalle")]
        public static void Build()
        {
            try
            {
                // Las mallas que usan los prefabs. Los esculpidos viejos de Art/Models ya no salen en el juego y los personajes
                // ya traen sus tres versiones en un LODGroup.
                var assets = CreatureModels.Names.Select(n => $"{Art}Creatures/{n}/{n}.asset").Concat(new[]
                {
                    Art + "Models/ResidentGrowth.asset", Art + "Models/Decoy.asset", Art + "Models/Items.asset", Art + "Models/SupportItems.asset",
                    Art + "Models/Cinta/Cintas.asset", Art + "Models/Candado/Llave.asset",
                });
                foreach (string path in assets) Asset(path);
                Debug.Log("[Mesh LOD] Terminado.");
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                if (Application.isBatchMode) EditorApplication.Exit(1);
            }
        }

        private static Mesh[] Meshes(string path)
        {
            var meshes = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Mesh>().ToArray();
            if (meshes.Length == 0) throw new FileNotFoundException("[Mesh LOD] Sin mallas: " + path);
            return meshes;
        }

        private static void Asset(string path)
        {
            var meshes = Meshes(path);
            long before = new FileInfo(path).Length;
            var made = meshes.Where(Generate).ToArray();
            foreach (var mesh in made)
            {
                EditorUtility.SetDirty(mesh);
                AssetDatabase.SaveAssetIfDirty(mesh);
            }
            foreach (var mesh in meshes.Where(m => m.lodCount > 1)) Report(path, mesh);
            if (made.Length > 0) Debug.Log($"[Mesh LOD] {path}: {before / 1048576f:0.0} MB -> {new FileInfo(path).Length / 1048576f:0.0} MB");
        }

        /// <summary>
        /// Añade los niveles a una malla pesada que aún no los tenga. La usan también los generadores, para no perderlos
        /// al rehacer el arte. Devuelve si la ha cambiado; guardarla es cosa de quien llama.
        /// </summary>
        public static bool Generate(Mesh mesh)
        {
            if (mesh.lodCount > 1) return false;
            long triangles = 0;
            for (int s = 0; s < mesh.subMeshCount; s++)
            {
                if (mesh.GetTopology(s) != MeshTopology.Triangles) return false;
                triangles += mesh.GetIndexCount(s) / 3;
            }
            if (triangles <= Heavy) return false;
            if (!mesh.isReadable) throw new InvalidOperationException($"[Mesh LOD] La malla {mesh.name} no es legible (Read/Write).");

            var original = Level0(mesh);
            MeshLodUtility.GenerateMeshLods(mesh, Mathf.Max(1, Mathf.FloorToInt(Mathf.Log(triangles / (float)Smallest, 2f))));
            if (Level0(mesh) != original) throw new InvalidOperationException($"[Mesh LOD] El nivel 0 de {mesh.name} ha cambiado: no se guarda.");
            if (mesh.lodCount <= 1) Debug.LogWarning($"[Mesh LOD] {mesh.name}: no se ha podido simplificar.");
            return mesh.lodCount > 1;
        }

        private static (int, int, int, Bounds, string) Level0(Mesh mesh) => (mesh.vertexCount, mesh.subMeshCount, mesh.blendShapeCount, mesh.bounds,
            string.Join(",", Enumerable.Range(0, mesh.subMeshCount).Select(s => mesh.GetIndexCount(s))));

        private static void Report(string path, Mesh mesh)
        {
            var levels = Enumerable.Range(0, mesh.lodCount).Select(l =>
                $"LOD{l} " + string.Join("+", Enumerable.Range(0, mesh.subMeshCount).Select(s => mesh.GetIndexCount(s, l) / 3)));
            Debug.Log($"[Mesh LOD] {path} · {mesh.name}: {string.Join(" | ", levels)} triángulos");
        }
    }
}
