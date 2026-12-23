using System.Collections.Generic;
using System.Linq;
using SomethingWaits.Players;
using UnityEngine;

namespace SomethingWaits.PrototypeSkeleton
{
    /// <summary>Medidas objetivas de una postura: articulaciones, manos y deformación de la malla.</summary>
    public static class PoseProbe
    {
        /// <summary>Mayor distancia entre una articulación lógica y la real, en metros, y cuál es.</summary>
        public static (float error, CharacterBone bone) Joints(SkeletonAdapter a, bool arms = true)
        {
            float worst = 0f;
            var at = CharacterBone.Hips;
            for (int i = 0; i < a.Real.Length; i++)
            {
                if (!arms && i >= (int)CharacterBone.LeftUpperArm && i <= (int)CharacterBone.RightHand) continue;
                float e = Vector3.Distance(a.Real[i].position, a.Logic[i].position);
                if (e > worst) { worst = e; at = (CharacterBone)i; }
            }
            return (worst, at);
        }

        /// <summary>Mayor cambio de longitud de un hueso respecto a su medida en reposo.</summary>
        public static float Lengths(SkeletonAdapter a)
        {
            float worst = 0f;
            foreach (int u in new[] { 5, 8, 11, 14 })
                for (int i = u; i < u + 2; i++)
                    worst = Mathf.Max(worst, Mathf.Abs(Vector3.Distance(a.Real[i].position, a.Real[i + 1].position) - Vector3.Distance(a.RestPose[i], a.RestPose[i + 1])));
            return worst;
        }

        /// <summary>Distancia del centro del puño al eje de lo que agarra (la linterna).</summary>
        public static float TorchGap(Transform wrist, Vector3 fingersDirection, float reach, Vector3 palm, float palmDepth, HandRig rig)
        {
            Transform torch = rig.Grip.parent;
            Vector3 center = wrist.position + fingersDirection * reach + palm * palmDepth;
            return Vector3.Cross(torch.forward, center - torch.position).magnitude;
        }

        /// <summary>Malla en reposo con la que comparar después.</summary>
        public sealed class Baseline
        {
            public SkinnedMeshRenderer Skin;
            public Vector3[] Rest;
            public (int a, int b, float length)[] Edges;
            public List<(string name, Transform bone, int[] verts, float girth)> Rings = new();
        }

        private static readonly string[] RingBones = { "UpperArm", "LowerArm", "Hand", "UpperLeg", "LowerLeg", "Foot" };

        public static Baseline Capture(SkinnedMeshRenderer skin)
        {
            var b = new Baseline { Skin = skin, Rest = Bake(skin) };
            var seen = new HashSet<(int, int)>();
            var edges = new List<(int, int, float)>();
            var t = skin.sharedMesh.triangles;
            for (int i = 0; i < t.Length; i += 3)
                for (int k = 0; k < 3; k++)
                {
                    int p = t[i + k], q = t[i + (k + 1) % 3];
                    if (!seen.Add(p < q ? (p, q) : (q, p))) continue;
                    float len = Vector3.Distance(b.Rest[p], b.Rest[q]);
                    if (len > 0.004f) edges.Add((p, q, len));
                }
            b.Edges = edges.ToArray();
            // Anillos: vértices repartidos entre un hueso y su padre. Si la articulación se estrangula, se acercan a ella.
            var w = skin.sharedMesh.boneWeights;
            for (int i = 0; i < skin.bones.Length; i++)
            {
                var bone = skin.bones[i];
                string plain = bone.name.Replace("SW_", "");
                if (!RingBones.Any(r => plain == "Left" + r || plain == "Right" + r)) continue;
                int parent = System.Array.IndexOf(skin.bones, bone.parent);
                if (parent < 0) continue;
                float Of(BoneWeight x, int k) => (x.boneIndex0 == k ? x.weight0 : 0f) + (x.boneIndex1 == k ? x.weight1 : 0f) + (x.boneIndex2 == k ? x.weight2 : 0f) + (x.boneIndex3 == k ? x.weight3 : 0f);
                var verts = Enumerable.Range(0, w.Length).Where(v => Of(w[v], i) > 0.25f && Of(w[v], parent) > 0.25f).ToArray();
                if (verts.Length >= 6) b.Rings.Add((plain, bone, verts, Girth(skin, bone, verts, b.Rest)));
            }
            return b;
        }

        private static float Girth(SkinnedMeshRenderer skin, Transform bone, int[] verts, Vector3[] baked)
        {
            Vector3 c = Quaternion.Inverse(skin.transform.rotation) * (bone.position - skin.transform.position);
            return verts.Average(v => Vector3.Distance(baked[v], c));
        }

        private static Vector3[] Bake(SkinnedMeshRenderer skin)
        {
            var m = new Mesh();
            skin.BakeMesh(m, true);
            var v = m.vertices;
            Object.Destroy(m);
            // Con useScale los vértices van en el espacio del objeto: se pasan a metros sin giro.
            Vector3 s = skin.transform.lossyScale;
            for (int i = 0; i < v.Length; i++) v[i] = Vector3.Scale(v[i], s);
            return v;
        }

        /// <summary>Estiramiento (percentil 99,9), parte de aristas a más del doble y la articulación más estrangulada.</summary>
        public static (float stretch, float over2, float girth, string where) Deformation(Baseline b)
        {
            var v = Bake(b.Skin);
            var ratios = new float[b.Edges.Length];
            for (int i = 0; i < ratios.Length; i++) ratios[i] = Vector3.Distance(v[b.Edges[i].a], v[b.Edges[i].b]) / b.Edges[i].length;
            System.Array.Sort(ratios);
            float worst = 9f;
            string where = "";
            foreach (var (name, bone, verts, girth) in b.Rings)
            {
                float g = Girth(b.Skin, bone, verts, v) / girth;
                if (g < worst) { worst = g; where = name; }
            }
            return (ratios[(int)(ratios.Length * 0.999f)], ratios.Count(r => r > 2f) / (float)ratios.Length, worst, where);
        }
    }
}
