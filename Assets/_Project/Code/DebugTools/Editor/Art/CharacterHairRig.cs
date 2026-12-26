using System.Collections.Generic;
using System.Linq;
using SomethingWaits.Players;
using UnityEditor;
using UnityEngine;

namespace SomethingWaits.DebugTools.Editor
{
    /// <summary>
    /// Pone huesos a una melena suelta. El modelo de Blender la trae pegada a la cabeza, el cuello y el pecho; aquí se copian sus mallas,
    /// se añaden cadenas repartidas alrededor de la nuca y se reparten los pesos del pelo entre ellas. Lo mueve <see cref="HairSwing"/>.
    /// </summary>
    internal static class CharacterHairRig
    {
        private const int Chains = 7;
        /// <summary>Hasta aquí, medido desde lo más alto del pelo, va pegado al cráneo.</summary>
        private const float Skull = 0.135f;

        public static void Build(string name, Transform root, CharacterSkeleton s, IReadOnlyList<SkinnedMeshRenderer> skins, string path)
        {
            Transform Bone(CharacterBone b) => s.Real[(int)b];
            var head = Bone(CharacterBone.Head);
            var body = skins.Where(r => r.name.StartsWith("Body_LOD")).ToArray();

            // Vértices del pelo de una malla y dónde quedan en el modelo en reposo.
            (int[] index, Vector3[] at) Hair(SkinnedMeshRenderer r)
            {
                int sub = System.Array.FindIndex(r.sharedMaterials, m => m.name.EndsWith("_Pelo"));
                var mesh = r.sharedMesh;
                var index = mesh.GetIndices(sub).Distinct().ToArray();
                var p = mesh.vertices;
                Matrix4x4 to = root.worldToLocalMatrix * head.localToWorldMatrix * mesh.bindposes[System.Array.IndexOf(r.bones, head)];
                return (index, index.Select(i => to.MultiplyPoint3x4(p[i])).ToArray());
            }

            var full = Hair(body[0]).at;
            float top = full.Max(p => p.y), low = full.Min(p => p.y), start = top - Skull;
            var skull = full.Where(p => p.y > start).ToArray();
            float middle = (skull.Min(p => p.z) + skull.Max(p => p.z)) * 0.5f;
            float Around(Vector3 p) => Mathf.Atan2(p.x, middle - p.z) * Mathf.Rad2Deg; // 0 = nuca, + = derecha
            var loose = full.Where(p => p.y < start).ToArray();
            var angles = loose.Select(Around).OrderBy(a => a).ToArray();
            float first = angles[angles.Length / 50], last = angles[angles.Length - 1 - angles.Length / 50], wide = (last - first) / Chains;
            float drop = (start - low) / HairSwing.Joints;

            // Cada cadena sigue la capa de pelo que le toca.
            Vector3 Sample(int c, float y)
            {
                float a = first + (c + 0.5f) * wide;
                var near = full.OrderBy(p => Mathf.Abs(Mathf.DeltaAngle(Around(p), a)) / wide + Mathf.Abs(p.y - y) / 0.03f).Take(24).ToArray();
                Vector3 mean = near.Aggregate(Vector3.zero, (x, p) => x + p) / near.Length;
                float reach = new Vector2(mean.x, mean.z - middle).magnitude;
                return new Vector3(Mathf.Sin(a * Mathf.Deg2Rad) * reach, y, middle - Mathf.Cos(a * Mathf.Deg2Rad) * reach);
            }

            var bones = new List<Transform>();
            var tips = new List<Vector3>();
            var turns = new List<Quaternion>();
            var headDirs = new List<Vector3>();
            var bodyDirs = new List<Vector3>();
            for (int c = 0; c < Chains; c++)
            {
                var points = Enumerable.Range(0, HairSwing.Joints + 1).Select(j => Sample(c, start - drop * j)).ToArray();
                Transform parent = head;
                for (int j = 0; j < HairSwing.Joints; j++)
                {
                    var b = new GameObject($"Pelo_{c + 1}_{j + 1}").transform;
                    b.SetParent(parent, false);
                    Vector3 dir = (points[j + 1] - points[j]).normalized;
                    b.SetPositionAndRotation(root.TransformPoint(points[j]), root.rotation * Quaternion.FromToRotation(Vector3.down, dir));
                    bones.Add(b);
                    turns.Add(Quaternion.Inverse(head.rotation) * b.rotation);
                    headDirs.Add(Quaternion.Inverse(head.rotation) * (root.rotation * dir));
                    bodyDirs.Add(dir);
                    parent = b;
                }
                tips.Add(parent.InverseTransformPoint(root.TransformPoint(points[^1])));
            }

            AssetDatabase.DeleteAsset(path);
            var container = PrototypeAssetBuilder.MeshContainer(path); // aparte: el archivo le cambiaría el nombre a la primera malla
            foreach (var r in body)
            {
                var (index, at) = Hair(r);
                var mesh = Object.Instantiate(r.sharedMesh);
                mesh.name = r.sharedMesh.name;
                var all = r.bones.ToList();
                int skullBone = all.IndexOf(head), firstBone = all.Count;
                var binds = mesh.bindposes.ToList();
                Matrix4x4 toHead = binds[skullBone];
                foreach (var b in bones)
                {
                    all.Add(b);
                    binds.Add(b.worldToLocalMatrix * head.localToWorldMatrix * toHead);
                }
                var weights = mesh.boneWeights;
                for (int k = 0; k < index.Length; k++) weights[index[k]] = Weigh(at[k]);
                mesh.bindposes = binds.ToArray();
                mesh.boneWeights = weights;
                r.bones = all.ToArray();
                r.sharedMesh = mesh;
                AssetDatabase.AddObjectToAsset(mesh, container);

                BoneWeight Weigh(Vector3 p)
                {
                    float down = (start - p.y) / drop; // en tramos: 0 donde se despega del cráneo
                    float side = Mathf.Clamp((Around(p) - first) / wide - 0.5f, 0f, Chains - 1f);
                    if (Mathf.Abs(Around(p)) > 165f) down = Mathf.Min(down, 0f); // flequillo
                    int c0 = Mathf.Min((int)side, Chains - 2);
                    float right = Mathf.SmoothStep(0f, 1f, side - c0);
                    // Dos tramos seguidos, con el cambio suave alrededor de cada articulación.
                    int j = Mathf.Clamp(Mathf.FloorToInt(down + 0.5f), 0, HairSwing.Joints); // articulación más cercana
                    float after = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((down - j + 0.5f)));
                    int above = j - 1, below = Mathf.Min(j, HairSwing.Joints - 1);
                    var parts = new Dictionary<int, float>();
                    void Add(int bone, float w) { if (w > 0f) parts[bone] = parts.TryGetValue(bone, out float old) ? old + w : w; }
                    foreach (var (c, w) in new[] { (c0, 1f - right), (c0 + 1, right) })
                    {
                        Add(above < 0 ? skullBone : firstBone + c * HairSwing.Joints + above, w * (1f - after));
                        Add(firstBone + c * HairSwing.Joints + below, w * after);
                    }
                    var o = parts.OrderByDescending(e => e.Value).ToArray();
                    float sum = o.Sum(e => e.Value);
                    var bw = new BoneWeight { boneIndex0 = o[0].Key, weight0 = o[0].Value / sum };
                    if (o.Length > 1) { bw.boneIndex1 = o[1].Key; bw.weight1 = o[1].Value / sum; }
                    if (o.Length > 2) { bw.boneIndex2 = o[2].Key; bw.weight2 = o[2].Value / sum; }
                    if (o.Length > 3) { bw.boneIndex3 = o[3].Key; bw.weight3 = o[3].Value / sum; }
                    return bw;
                }
            }

            var swing = root.gameObject.AddComponent<HairSwing>();
            swing.Bones = bones.ToArray();
            swing.Tips = tips.ToArray();
            swing.RestTurn = turns.ToArray();
            swing.RestHeadDir = headDirs.ToArray();
            swing.RestBodyDir = bodyDirs.ToArray();
            swing.Head = head;
            swing.Neck = Bone(CharacterBone.Neck);
            swing.Spine = Bone(CharacterBone.Spine);
            swing.LeftShoulder = Bone(CharacterBone.LeftUpperArm);
            swing.RightShoulder = Bone(CharacterBone.RightUpperArm);
            swing.Body = root;
            Debug.Log($"[Pelo] {name}: de {top:0.000} a {low:0.000}, suelto desde {start:0.000}, {Chains} cadenas de {first:0} a {last:0} grados, eje z {middle:0.000}, cabeza {root.InverseTransformPoint(head.position).ToString("0.000")}, " +
                      string.Join(" ", Enumerable.Range(0, Chains).Select(c => root.InverseTransformPoint(bones[c * HairSwing.Joints + 1].position).ToString("0.000"))));
        }
    }
}
