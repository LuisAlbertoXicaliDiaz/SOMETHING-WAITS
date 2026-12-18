using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace SomethingWaits.Inventory
{
    /// <summary>
    /// Contorno de cualquier objeto que se puede recoger del suelo, para que se distinga a oscuras. Solo presentación, en cada equipo:
    /// no marca el objetivo ni se ve a través de paredes o muebles. El grosor, el color y la distancia están en el material.
    /// </summary>
    public static class ItemOutline
    {
        private static readonly Dictionary<Mesh, Mesh> Hulls = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset() => Hulls.Clear();

        public static void Add(GameObject model, Material material)
        {
            if (material == null) return;
            foreach (var filter in model.GetComponentsInChildren<MeshFilter>())
            {
                if (filter.sharedMesh == null || !filter.sharedMesh.isReadable) continue;
                var go = new GameObject("Contorno") { layer = filter.gameObject.layer };
                go.transform.SetParent(filter.transform, false);
                go.AddComponent<MeshFilter>().sharedMesh = HullOf(filter.sharedMesh);
                var r = go.AddComponent<MeshRenderer>();
                r.sharedMaterial = material;
                r.shadowCastingMode = ShadowCastingMode.Off;
                r.receiveShadows = false;
            }
        }

        /// <summary>La misma malla con una sola normal por esquina: con las de cada cara, el contorno saldría roto en los cantos.</summary>
        private static Mesh HullOf(Mesh source)
        {
            if (Hulls.TryGetValue(source, out var hull) && hull != null) return hull;
            var points = source.vertices;
            var normals = source.normals;
            var sums = new Dictionary<Vector3Int, Vector3>();
            var keys = new Vector3Int[points.Length];
            for (int i = 0; i < points.Length; i++)
            {
                keys[i] = Vector3Int.RoundToInt(points[i] * 5000f);
                sums.TryGetValue(keys[i], out var sum);
                sums[keys[i]] = sum + normals[i];
            }
            for (int i = 0; i < normals.Length; i++)
            {
                Vector3 sum = sums[keys[i]];
                if (sum.sqrMagnitude > 1e-6f) normals[i] = sum.normalized;
            }
            hull = new Mesh { name = source.name + "_Contorno", indexFormat = source.indexFormat };
            hull.vertices = points;
            hull.normals = normals;
            hull.triangles = source.triangles;
            hull.bounds = source.bounds;
            Hulls[source] = hull;
            return hull;
        }
    }
}
