using System;
using System.Collections.Generic;
using System.Linq;
using SomethingWaits.Players;
using SomethingWaits.World;
using UnityEditor;
using UnityEngine;

namespace SomethingWaits.DebugTools.Editor
{
    /// <summary>
    /// Brazos en primera persona: el antebrazo y la mano reales de cada personaje, con sus materiales, ya cerrados sobre el mango.
    /// Se hornean aquí en una malla rígida, así que en la partida no cuestan huesos.
    /// </summary>
    internal static partial class CharacterModels
    {
        /// <summary>Margen de sombra propio: con el general, una cara con relieve se hace sombra a sí misma en ojeras y boca.</summary>
        internal static void TorchShadow(Light beam)
        {
            if (!beam.TryGetComponent(out UnityEngine.Rendering.Universal.UniversalAdditionalLightData data)) data = beam.gameObject.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalLightData>();
            data.usePipelineSettings = false;
            beam.shadowBias = 1f;
            beam.shadowNormalBias = 0f;
        }

        private const string HandsFolder = Folder + "/PrimeraPersona";

        /// <summary>El mango cruza el origen y apunta a +Z. Todo para la mano derecha; la izquierda es su reflejo.</summary>
        private static readonly Vector3 HandlePoint = new Vector3(0f, 0f, -0.02f), PalmFaces = new Vector3(-0.45f, 0.90f, 0f), ToElbow = new Vector3(0.42f, -0.27f, -0.87f);
        /// <summary>Cuánto dobla cada articulación, del nudillo a la punta: de cerca, las puntas casi no se doblan.</summary>
        private static readonly float[] FingerBend = { 62f, 72f, 34f };
        /// <summary>Última articulación del pulgar, tumbada encima del mango, y hacia dónde apunta la yema.</summary>
        private static readonly Vector3 ThumbJoint = new Vector3(0.018f, 0.027f, 0.046f), ThumbTip = new Vector3(-0.50f, 0.02f, 0.85f);
        private const float HandAngle = 64f, HandReach = 0.085f, HandDepth = 0.030f;

        private static (Mesh, Material[]) FirstPersonHand(string name, CharacterSkeleton source, int side)
        {
            var copy = UnityEngine.Object.Instantiate(source.gameObject);
            copy.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            copy.SetActive(true);
            try
            {
                var s = copy.GetComponent<CharacterSkeleton>();
                int upper = side == 0 ? (int)CharacterBone.LeftUpperArm : (int)CharacterBone.RightUpperArm;
                Transform a = s.Real[upper], b = s.Real[upper + 1], c = s.Real[upper + 2];
                Vector3 Flip(Vector3 v) => side == 0 ? new Vector3(-v.x, v.y, v.z) : v;

                Vector3 inward = PalmFaces.normalized, across = Vector3.Cross(Vector3.forward, inward);
                float angle = HandAngle * Mathf.Deg2Rad;
                Vector3 along = Vector3.forward * Mathf.Cos(angle) + across * Mathf.Sin(angle);
                Vector3 wrist = Flip(HandlePoint - along * HandReach - inward * HandDepth);
                Quaternion hand = Quaternion.LookRotation(Flip(along), Flip(inward)) * Quaternion.Inverse(Quaternion.LookRotation(s.FingerDirection[side], s.PalmNormal[side]));
                // Brazo recto hacia atrás: el codo y el hombro quedan detrás de la cámara.
                a.rotation = Quaternion.FromToRotation(b.position - a.position, -Flip(ToElbow)) * a.rotation;
                b.rotation = Quaternion.FromToRotation(c.position - b.position, -Flip(ToElbow)) * b.rotation;
                c.rotation = hand;
                s.ForearmRoll = 0.8f; // el codo queda fuera de la vista: casi todo el giro lo lleva el antebrazo
                s.RollForearm((CharacterBone)upper, side);
                foreach (var f in s.Fingers.Where(f => f.Right == (side == 1) && !f.Bone.name.Contains("Thumb")))
                {
                    int joint = f.Bone.name[f.Bone.name.Length - 1] - '1';
                    f.Bone.localRotation = f.Rest * Quaternion.AngleAxis(FingerBend[joint], f.Axis);
                }
                a.position += wrist - c.position;
                Transform Thumb(int j) => s.Fingers.First(f => f.Right == (side == 1) && f.Bone.name.EndsWith("Thumb" + j, StringComparison.Ordinal)).Bone;
                Transform t1 = Thumb(1), t2 = Thumb(2), t3 = Thumb(3);
                Vector3 last = Quaternion.Inverse(t3.rotation) * (t3.position - t2.position).normalized;
                TwoBone.Solve(t1, t2, t3, Flip(ThumbJoint), Flip(new Vector3(0.9f, 0.35f, 0f)), 1f);
                t3.rotation = Quaternion.FromToRotation(t3.rotation * last, Flip(ThumbTip)) * t3.rotation;

                var skin = copy.GetComponentsInChildren<SkinnedMeshRenderer>(true).First(r => r.name == "Body_LOD0");
                var baked = new Mesh();
                skin.BakeMesh(baked, true);
                var result = Cut(baked, skin, a, side == 0, out var used);
                UnityEngine.Object.DestroyImmediate(baked);
                return (Save(result, $"FP_{name}_{(side == 0 ? "Izquierda" : "Derecha")}"), used.Select(i => source.GetComponentsInChildren<SkinnedMeshRenderer>(true).First(r => r.name == "Body_LOD0").sharedMaterials[i]).ToArray());
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(copy);
            }
        }

        /// <summary>Se queda con lo que mueven el brazo y sus hijos. El brazo izquierdo del prefab va reflejado (escala -1): su malla se guarda al revés.</summary>
        private static Mesh Cut(Mesh baked, SkinnedMeshRenderer skin, Transform from, bool mirror, out List<int> used) => Cut(baked, skin, new[] { from }, mirror, out used);

        private static Mesh Cut(Mesh baked, SkinnedMeshRenderer skin, Transform[] from, bool mirror, out List<int> used)
        {
            var own = skin.bones.Select(t => from.Any(t.IsChildOf)).ToArray();
            var weights = skin.sharedMesh.boneWeights;
            float Share(int v)
            {
                var w = weights[v];
                return (own[w.boneIndex0] ? w.weight0 : 0f) + (own[w.boneIndex1] ? w.weight1 : 0f) + (own[w.boneIndex2] ? w.weight2 : 0f) + (own[w.boneIndex3] ? w.weight3 : 0f);
            }
            var to = skin.transform.localToWorldMatrix;
            if (mirror) to = Matrix4x4.Scale(new Vector3(-1f, 1f, 1f)) * to;
            Vector3[] p = baked.vertices, n = baked.normals;
            Vector4[] t = baked.tangents;
            Vector2[] uv = baked.uv;
            var map = new Dictionary<int, int>();
            var points = new List<Vector3>();
            var normals = new List<Vector3>();
            var tangents = new List<Vector4>();
            var uvs = new List<Vector2>();
            var parts = new List<List<int>>();
            used = new List<int>();
            for (int sub = 0; sub < baked.subMeshCount; sub++)
            {
                var tris = baked.GetTriangles(sub);
                var part = new List<int>();
                for (int i = 0; i < tris.Length; i += 3)
                {
                    if (Mathf.Min(Share(tris[i]), Share(tris[i + 1]), Share(tris[i + 2])) < 0.97f) continue; // lo que comparte con el hombro se quedaría estirado delante de la cámara
                    for (int k = 0; k < 3; k++)
                    {
                        int v = tris[i + (mirror ? 2 - k : k)];
                        if (!map.TryGetValue(v, out int at))
                        {
                            map[v] = at = points.Count;
                            points.Add(to.MultiplyPoint3x4(p[v]));
                            normals.Add(to.MultiplyVector(n[v]).normalized);
                            Vector3 d = to.MultiplyVector(t[v]).normalized;
                            tangents.Add(new Vector4(d.x, d.y, d.z, mirror ? -t[v].w : t[v].w));
                            uvs.Add(uv[v]);
                        }
                        part.Add(at);
                    }
                }
                if (part.Count == 0) continue;
                parts.Add(part);
                used.Add(sub);
            }
            for (int i = 0; i < parts.Count; i++)
                if (used[i] < baked.subMeshCount - 1) parts[i] = Smooth(parts[i], points, normals, tangents, uvs);
            // La última parte son las manos: ya vienen con todo su detalle.
            var m = new Mesh();
            m.SetVertices(points);
            m.SetNormals(normals);
            m.SetTangents(tangents);
            m.SetUVs(0, uvs);
            m.subMeshCount = parts.Count;
            for (int i = 0; i < parts.Count; i++) m.SetTriangles(parts[i], i);
            m.RecalculateBounds();
            return m;
        }

        /// <summary>
        /// Parte cada triángulo en cuatro y redondea la forma con las normales (teselación de Phong): de cerca no se ven los cantos.
        /// Dos vértices con la misma posición y normal dan el mismo punto medio, así que no abre grietas en las costuras.
        /// </summary>
        private static List<int> Smooth(List<int> tris, List<Vector3> p, List<Vector3> n, List<Vector4> t, List<Vector2> uv)
        {
            const float round = 0.7f;
            var halves = new Dictionary<(int, int), int>();
            int Half(int a, int b)
            {
                var key = a < b ? (a, b) : (b, a);
                if (halves.TryGetValue(key, out int at)) return at;
                Vector3 mid = (p[a] + p[b]) * 0.5f;
                Vector3 bulge = (mid - n[a] * Vector3.Dot(mid - p[a], n[a]) + mid - n[b] * Vector3.Dot(mid - p[b], n[b])) * 0.5f;
                p.Add(Vector3.Lerp(mid, bulge, round));
                n.Add((n[a] + n[b]).normalized);
                Vector4 d = (t[a] + t[b]) * 0.5f;
                Vector3 dir = new Vector3(d.x, d.y, d.z).normalized;
                t.Add(new Vector4(dir.x, dir.y, dir.z, t[a].w));
                uv.Add((uv[a] + uv[b]) * 0.5f);
                return halves[key] = p.Count - 1;
            }
            var all = new List<int>(tris.Count * 4);
            for (int i = 0; i < tris.Count; i += 3)
            {
                int a = tris[i], b = tris[i + 1], c = tris[i + 2], ab = Half(a, b), bc = Half(b, c), ca = Half(c, a);
                all.AddRange(new[] { a, ab, ca, ab, b, bc, ca, bc, c, ab, bc, ca });
            }
            return all;
        }

        private static Mesh Save(Mesh made, string name)
        {
            if (!AssetDatabase.IsValidFolder(HandsFolder)) AssetDatabase.CreateFolder(Folder, "PrimeraPersona");
            string path = $"{HandsFolder}/{name}.asset";
            made.name = name;
            var old = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (old == null)
            {
                AssetDatabase.CreateAsset(made, path);
                return made;
            }
            old.Clear(); // se rellena la misma malla: conserva el identificador
            old.SetVertices(made.vertices);
            old.SetNormals(made.normals);
            old.SetTangents(made.tangents);
            old.SetUVs(0, made.uv);
            old.subMeshCount = made.subMeshCount;
            for (int i = 0; i < made.subMeshCount; i++) old.SetTriangles(made.GetTriangles(i), i);
            old.RecalculateBounds();
            EditorUtility.SetDirty(old);
            UnityEngine.Object.DestroyImmediate(made);
            return old;
        }

        private static void SetHands(PlayerAppearance appearance, GameObject root, List<(Mesh mesh, Material[] materials)> hands)
        {
            var all = root.GetComponentsInChildren<MeshRenderer>(true);
            var arms = new[] { all.First(r => r.name == "FirstPersonArm"), all.First(r => r.name == "FirstPersonArm_Left") };
            Set(appearance, "arms", arms);
            Set(appearance, "armMeshes", hands.Select(h => h.mesh));
            for (int i = 0; i < 2; i++)
            {
                arms[i].GetComponent<MeshFilter>().sharedMesh = hands[i].mesh;
                arms[i].sharedMaterials = hands[i].materials;
            }
            var so = new SerializedObject(appearance);
            var list = so.FindProperty("armMaterials");
            list.arraySize = hands.Count;
            for (int i = 0; i < hands.Count; i++)
            {
                var one = list.GetArrayElementAtIndex(i).FindPropertyRelative("Materials");
                one.arraySize = hands[i].materials.Length;
                for (int k = 0; k < one.arraySize; k++) one.GetArrayElementAtIndex(k).objectReferenceValue = hands[i].materials[k];
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            Debug.Log("[Personajes] manos: " + string.Join(", ", hands.Select(h => $"{h.mesh.name} {h.mesh.triangles.Length / 3}")));
        }
    }
}
