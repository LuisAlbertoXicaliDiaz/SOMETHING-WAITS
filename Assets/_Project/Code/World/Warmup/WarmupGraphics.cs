using System;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace SomethingWaits.World
{
    /// <summary>
    /// Dibuja una vez, sin que se vea, las mallas de los prefabs de red con sus materiales, para que sombreadores, mallas y texturas
    /// estén ya en la gráfica. No instancia los prefabs. La cámara va apagada (se dibuja a mano), la luz solo se enciende durante
    /// ese dibujo y las mallas de muestra se crean y se borran en el mismo paso: nada más llega a verlas.
    /// </summary>
    internal sealed class WarmupGraphics : IDisposable
    {
        private const int Layer = 29; // libre: 30 es la cara del susto y 31 las sondas del generador
        private const int PerDraw = 4, Size = 128;
        private static readonly Vector3 Origin = new(0f, -500f, 0f);

        private readonly List<(Mesh Mesh, Material[] Materials)> meshes = new();
        private readonly GameObject rig;
        private readonly Camera camera;
        private readonly Light light;
        private RenderTexture target;
        private int next;

        public int Count => meshes.Count;
        public int Remaining => meshes.Count - next;

        public WarmupGraphics(NetworkManager network, Transform parent)
        {
            Collect(network);

            rig = new GameObject("CalentamientoGrafico");
            rig.transform.SetParent(parent, false);
            rig.transform.position = Origin;

            target = new RenderTexture(Size, Size, 24) { hideFlags = HideFlags.HideAndDontSave };
            camera = new GameObject("CalentamientoCamara").AddComponent<Camera>();
            camera.enabled = false;
            camera.transform.SetParent(rig.transform, false);
            camera.transform.localPosition = new Vector3(0f, 0f, -3f);
            camera.orthographic = true;
            camera.orthographicSize = 1f;
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 8f;
            camera.cullingMask = 1 << Layer;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.black;
            camera.targetTexture = target;
            var data = camera.GetUniversalAdditionalCameraData();
            data.renderShadows = true;
            data.renderPostProcessing = false;

            light = new GameObject("CalentamientoLuz").AddComponent<Light>();
            light.enabled = false;
            light.transform.SetParent(rig.transform, false);
            light.transform.localPosition = new Vector3(0.6f, 0.8f, -2.5f);
            light.transform.localRotation = Quaternion.LookRotation(-light.transform.localPosition);
            light.type = LightType.Spot;
            light.range = 10f;
            light.spotAngle = 90f;
            light.intensity = 4f;
            // La misma variante que usará la partida: con efectos bajos solo la luna del bosque da sombra suave.
            light.shadows = EffectsQuality.Level == 0 && MatchMaps.Current != MatchMap.Bosque ? LightShadows.Hard : LightShadows.Soft;
            light.cullingMask = 1 << Layer;
        }

        private void Collect(NetworkManager network)
        {
            var config = network.NetworkConfig;
            var prefabs = new List<GameObject> { config.PlayerPrefab };
            foreach (var list in config.Prefabs.NetworkPrefabsLists)
                if (list != null)
                    foreach (var p in list.PrefabList) prefabs.Add(p.Prefab);
            foreach (var p in config.Prefabs.Prefabs) prefabs.Add(p.Prefab);

            var seen = new HashSet<(Mesh, Material, int)>();
            var visited = new HashSet<GameObject>();
            foreach (var prefab in prefabs)
            {
                if (prefab == null || !visited.Add(prefab)) continue;
                foreach (var renderer in prefab.GetComponentsInChildren<Renderer>(true))
                {
                    Mesh mesh = renderer switch
                    {
                        SkinnedMeshRenderer skinned => skinned.sharedMesh,
                        MeshRenderer _ => renderer.TryGetComponent(out MeshFilter filter) ? filter.sharedMesh : null,
                        _ => null,
                    };
                    var materials = renderer.sharedMaterials;
                    if (mesh == null || materials.Length == 0 || materials[0] == null) continue;
                    if (seen.Add((mesh, materials[0], materials.Length))) meshes.Add((mesh, materials));
                }
            }
        }

        /// <summary>Dibuja unas pocas. Devuelve cuántas; <paramref name="names"/>, cuáles (para el resumen).</summary>
        public int DrawNext(out string names)
        {
            names = null;
            int count = Mathf.Min(PerDraw, Remaining);
            var shown = new GameObject[count];
            var block = new MaterialPropertyBlock();
            block.SetFloat("_Calentamiento", 0f); // cualquiera: así queda fuera del GPU Resident Drawer
            for (int i = 0; i < count; i++)
            {
                var (mesh, materials) = meshes[next++];
                names = names == null ? mesh.name : names + ", " + mesh.name;
                var go = shown[i] = new GameObject("CalentamientoMalla") { layer = Layer };
                go.transform.SetParent(rig.transform, false);
                var bounds = mesh.bounds;
                float scale = 0.8f / Mathf.Max(0.001f, Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z));
                var slot = new Vector3(i % 2 - 0.5f, i / 2 - 0.5f, 0f);
                go.transform.localScale = Vector3.one * scale;
                go.transform.localPosition = slot - bounds.center * scale;
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var renderer = go.AddComponent<MeshRenderer>();
                renderer.sharedMaterials = materials;
                renderer.shadowCastingMode = ShadowCastingMode.On;
                renderer.SetPropertyBlock(block);
            }
            light.enabled = true;
            camera.Render();
            light.enabled = false;
            foreach (var go in shown) Object.DestroyImmediate(go);
            return count;
        }

        public void Dispose()
        {
            if (rig != null) Object.Destroy(rig);
            if (target == null) return;
            if (camera != null) camera.targetTexture = null;
            target.Release();
            Object.Destroy(target);
            target = null;
        }
    }
}
