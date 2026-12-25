using SomethingWaits.Roles;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using M = SomethingWaits.DebugTools.Editor.LabMaterials;

namespace SomethingWaits.DebugTools.Editor
{
    /// <summary>Farol de mano: el que deja el Guardabosques y los tres del encargo del lago.</summary>
    public static partial class PrototypeAssetBuilder
    {
        private const string LanternPrefabPath = "Assets/_Project/Prefabs/Items/Farol.prefab", LanternMeshPath = "Assets/_Project/Art/Models/Farol.asset";
        private static readonly Color LanternLight = new(1f, 0.64f, 0.30f);

        /// <summary>Farol de petróleo de 34 cm, apoyado en y = 0.</summary>
        private static void LanternBody(PropMesh m, Vector3 at, bool lit)
        {
            m.Lathe(M.MetalRed, at, Vector3.up, new[] { new Vector2(0f, 0f), new Vector2(0.074f, 0f), new Vector2(0.080f, 0.012f), new Vector2(0.080f, 0.050f), new Vector2(0.060f, 0.068f), new Vector2(0.040f, 0.074f), new Vector2(0f, 0.074f) }, 24, smooth: true);
            m.Lathe(M.MetalBare, at + Vector3.up * 0.074f, Vector3.up, new[] { new Vector2(0.034f, 0f), new Vector2(0.044f, 0.006f), new Vector2(0.044f, 0.020f), new Vector2(0.030f, 0.026f) }, 20, smooth: true);
            m.Lathe(M.Glass, at + Vector3.up * 0.098f, Vector3.up, new[] { new Vector2(0.034f, 0f), new Vector2(0.052f, 0.034f), new Vector2(0.050f, 0.070f), new Vector2(0.034f, 0.112f) }, 24, smooth: true);
            m.Lathe(M.MetalRed, at + Vector3.up * 0.208f, Vector3.up, new[] { new Vector2(0.036f, 0f), new Vector2(0.056f, 0.004f), new Vector2(0.056f, 0.012f), new Vector2(0.036f, 0.030f), new Vector2(0.030f, 0.052f), new Vector2(0.040f, 0.056f), new Vector2(0.036f, 0.066f), new Vector2(0f, 0.070f) }, 24, smooth: true);
            foreach (float s in new[] { -1f, 1f })
                m.Pipe(M.MetalRed, 0.0055f, at + V(s * 0.066f, 0.05f, 0f), at + V(s * 0.082f, 0.10f, 0f), at + V(s * 0.082f, 0.20f, 0f), at + V(s * 0.050f, 0.246f, 0f));
            m.Pipe(M.MetalBare, 0.0030f, at + V(-0.082f, 0.19f, 0f), at + V(-0.075f, 0.29f, 0f), at + V(-0.03f, 0.335f, 0f), at + V(0.03f, 0.335f, 0f), at + V(0.075f, 0.29f, 0f), at + V(0.082f, 0.19f, 0f));
            m.Cylinder(M.Paper, at + Vector3.up * 0.096f, at + Vector3.up * 0.112f, 0.008f, 8);
            if (lit) m.Lathe(M.WindowGlow, at + Vector3.up * 0.110f, Vector3.up, new[] { new Vector2(0f, 0f), new Vector2(0.013f, 0.012f), new Vector2(0.011f, 0.028f), new Vector2(0f, 0.058f) }, 12, smooth: true);
        }

        /// <summary>Luz y resplandor de la llama. El resplandor crece con la distancia (<see cref="TrailLantern"/>).</summary>
        private static void LanternFlame(GameObject root, Vector3 at, float intensity, float range)
        {
            var light = PointLight(root.transform, at + Vector3.up * 0.16f, LanternLight, intensity, range);
            light.name = "Llama";
            var halo = VisualPart(PrimitiveType.Quad, "Resplandor", root.transform, at + Vector3.up * 0.14f, Vector3.one);
            var r = halo.GetComponent<Renderer>();
            r.sharedMaterial = GlowMaterial("Farol_Resplandor", "SomethingWaits/LightGlow", "_Color", new Color(0.62f, 0.34f, 0.12f), 0f);
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            var flame = root.AddComponent<TrailLantern>();
            SetRef(flame, "flame", light);
            SetRef(flame, "halo", halo.transform);
        }

        private static GameObject LanternPrefab()
        {
            if (M.WindowGlow == null) M.BuildForest();
            var meshes = MeshContainer(LanternMeshPath);
            var root = new GameObject("Farol");
            try
            {
                var m = new PropMesh();
                LanternBody(m, Vector3.zero, lit: true);
                m.Build("Farol_Malla", root.transform, meshes, isStatic: false);
                LanternFlame(root, Vector3.zero, 3.2f, 8f);
                AssetDatabase.SaveAssetIfDirty(meshes);
                EnsureFolder("Assets/_Project/Prefabs/Items");
                return PrefabUtility.SaveAsPrefabAsset(root, LanternPrefabPath);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }
    }
}
