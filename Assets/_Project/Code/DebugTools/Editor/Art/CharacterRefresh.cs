using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace SomethingWaits.DebugTools.Editor
{
    /// <summary>
    /// Vuelve a esculpir el técnico y la técnica y actualiza sus mallas y materiales en su sitio: mismo asset, mismo prefab
    /// del jugador. No toca criaturas, escenas ni el resto del prefab (para eso está «Regenerar assets»).
    /// </summary>
    internal static class CharacterRefresh
    {
        private const string TempPath = "Assets/_Project/Art/Models/Character_tmp.asset";
        private static readonly string[] Renderers = { "Body", "Accent", "BodyFemale", "AccentFemale" };

        [MenuItem("SOMETHING WAITS/Prototipo/Regenerar solo los personajes")]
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

                var prefab = PrefabUtility.LoadPrefabContents(PrototypeAssetBuilder.PlayerPrefabPath);
                try
                {
                    int updated = 0;
                    foreach (var r in prefab.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                    {
                        if (!fresh.TryGetValue(r.name, out var source) || System.Array.IndexOf(Renderers, r.name) < 0) continue;
                        r.sharedMaterials = source.sharedMaterials;
                        updated++;
                    }
                    if (updated != Renderers.Length) throw new System.InvalidOperationException($"El prefab del jugador tiene {updated} de {Renderers.Length} cuerpos.");
                    // La pose de reposo de cada cuerpo va con sus mallas: si cambian las medidas, cambia también.
                    var appearance = prefab.GetComponent<SomethingWaits.Players.PlayerAppearance>();
                    var looks = new SerializedObject(appearance);
                    foreach (var (field, pose) in new[] { ("maleRest", CharacterFactory.RestPose(false)), ("femaleRest", CharacterFactory.RestPose(true)) })
                    {
                        var list = looks.FindProperty(field);
                        list.arraySize = pose.Length;
                        for (int i = 0; i < pose.Length; i++) list.GetArrayElementAtIndex(i).vector3Value = pose[i];
                    }
                    looks.ApplyModifiedPropertiesWithoutUndo();
                    PrefabUtility.SaveAsPrefabAsset(prefab, PrototypeAssetBuilder.PlayerPrefabPath);
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(prefab);
                }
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
