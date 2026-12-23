using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace SomethingWaits.DebugTools.Editor
{
    /// <summary>
    /// Vuelve a esculpir los cuerpos anteriores (técnico y técnica) en Character.asset, donde se conservan como respaldo.
    /// El jugador ya no los usa: lleva los seis de <see cref="CharacterModels"/>.
    /// </summary>
    internal static class CharacterRefresh
    {
        private const string TempPath = "Assets/_Project/Art/Models/Character_tmp.asset";
        private static readonly string[] Renderers = { "Body", "Accent", "BodyFemale", "AccentFemale" };

        [MenuItem("SOMETHING WAITS/Prototipo/Regenerar las mallas de los personajes anteriores")]
        public static void Rebuild()
        {
            LabMaterials.Build();
            var temp = new GameObject("Personaje_temporal");
            try
            {
                var character = CharacterFactory.Build(temp.transform, out var bones, out _, out _, TempPath);
                CharacterFactory.BuildFemale(character, bones, out _, out _, TempPath);
                var fresh = new Dictionary<string, SkinnedMeshRenderer>();
                foreach (var r in temp.GetComponentsInChildren<SkinnedMeshRenderer>(true)) fresh[r.name] = r;

                var existing = new Dictionary<string, Mesh>();
                foreach (var sub in AssetDatabase.LoadAllAssetsAtPath(CharacterFactory.MeshPath))
                    if (sub is Mesh m) existing[m.name] = m;
                foreach (string name in Renderers)
                {
                    if (!fresh.TryGetValue(name, out var r) || !existing.TryGetValue(name, out var target))
                        throw new System.InvalidOperationException($"Falta la malla {name}: usa «Regenerar assets».");
                    Copy(r.sharedMesh, target); // misma malla en disco: el prefab la sigue encontrando
                    EditorUtility.SetDirty(target);
                }
                AssetDatabase.SaveAssets();

                Debug.Log("[Personajes] Mallas y materiales actualizados.");
            }
            finally
            {
                Object.DestroyImmediate(temp);
                AssetDatabase.DeleteAsset(TempPath);
                AssetDatabase.SaveAssets();
            }
        }

        /// <summary>
        /// Copia pieza a pieza. <c>EditorUtility.CopySerialized</c> dejaba en la técnica triángulos que unían un brazalete
        /// con el otro (se veía como una aleta de color al mover los brazos).
        /// </summary>
        private static void Copy(Mesh from, Mesh to)
        {
            to.Clear();
            to.indexFormat = from.indexFormat;
            to.SetVertices(from.vertices);
            to.SetNormals(from.normals);
            to.SetTangents(from.tangents);
            to.SetUVs(0, from.uv);
            to.boneWeights = from.boneWeights;
            to.bindposes = from.bindposes;
            to.subMeshCount = from.subMeshCount;
            for (int i = 0; i < from.subMeshCount; i++) to.SetTriangles(from.GetTriangles(i), i);
            to.RecalculateBounds();
        }
    }
}
