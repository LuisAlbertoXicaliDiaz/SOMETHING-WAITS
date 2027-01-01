using System.Collections.Generic;
using SomethingWaits.World;
using UnityEngine;
using UnityEngine.Rendering;

namespace SomethingWaits.Inventory
{
    /// <summary>
    /// Contorno de cualquier objeto que se puede recoger del suelo, para que se distinga a oscuras. Solo presentación, en cada equipo:
    /// no marca el objetivo ni se ve a través de paredes o muebles. El grosor, el color y la distancia están en el material.
    /// El contorno solo se enciende de cerca, y el modelo entero se deja de dibujar cuando apenas se ve.
    /// </summary>
    public static class ItemOutline
    {
        /// <summary>Parte de la altura de la pantalla por debajo de la cual el modelo no se dibuja.</summary>
        private const float SmallestOnScreen = 0.012f;
        /// <summary>Una llave de pocos centímetros se sigue viendo hasta unos 16 m: perderla de vista antes perjudicaría al jugar.</summary>
        private const float AlwaysWithin = 16f;
        /// <summary>Metros de más sobre la distancia a la que el material desvanece el contorno.</summary>
        private const float ExtraReach = 1f;

        private struct Entry
        {
            public MeshRenderer Outline;
            public float Reach;
            public bool Lit;
            public System.Func<bool> Wanted;
        }

        private static readonly Dictionary<Mesh, Mesh> Hulls = new();
        private static readonly List<Entry> Entries = new();
        private static ItemOutlineDriver driver;
        private static Material shared;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset()
        {
            Hulls.Clear();
            Entries.Clear();
            driver = null;
            shared = null;
        }

        public static void Add(GameObject model, Material material, System.Func<bool> wanted = null)
        {
            CullWhenTiny(model); // antes de crear los contornos: no entran en el grupo
            if (material == null) return;
            shared = material;
            float reach = (material.HasProperty("_FadeTo") ? material.GetFloat("_FadeTo") : 4f) + ExtraReach;
            foreach (var filter in model.GetComponentsInChildren<MeshFilter>())
            {
                if (filter.sharedMesh == null || !filter.sharedMesh.isReadable) continue;
                var go = new GameObject("Contorno") { layer = filter.gameObject.layer };
                go.transform.SetParent(filter.transform, false);
                go.AddComponent<MeshFilter>().sharedMesh = HullOf(filter.sharedMesh); // al cargar: al acercarse daría un tirón
                var r = go.AddComponent<MeshRenderer>();
                r.sharedMaterial = material;
                r.shadowCastingMode = ShadowCastingMode.Off;
                r.receiveShadows = false;
                r.enabled = false;
                Entries.Add(new Entry { Outline = r, Reach = reach, Wanted = wanted });
            }
            if (driver == null && Entries.Count > 0 && Application.isPlaying)
            {
                var host = new GameObject("Contornos");
                Object.DontDestroyOnLoad(host);
                driver = host.AddComponent<ItemOutlineDriver>();
            }
        }

        /// <summary>
        /// Enciende los contornos cercanos a la cámara y apaga los demás. Solo actúa al cruzar la distancia,
        /// para no deshacer lo que otro haya apagado (la introducción).
        /// </summary>
        internal static void Refresh()
        {
            if (IntroCamera.IsActive) return;
            AddRequested();
            var camera = ActiveCameraCache.Get();
            if (camera == null) return;
            Vector3 eye = camera.transform.position;
            for (int i = Entries.Count - 1; i >= 0; i--)
            {
                var e = Entries[i];
                if (e.Outline == null)
                {
                    Entries[i] = Entries[Entries.Count - 1];
                    Entries.RemoveAt(Entries.Count - 1);
                    continue;
                }
                bool near = (e.Outline.transform.position - eye).sqrMagnitude < e.Reach * e.Reach && (e.Wanted == null || e.Wanted());
                if (near == e.Lit) continue;
                e.Outline.enabled = near;
                e.Lit = near;
                Entries[i] = e;
            }
        }

        /// <summary>Las piezas y la cápsula de la misión sorpresa. Las que aún no se ven esperan.</summary>
        private static void AddRequested()
        {
            var pending = OutlineRequests.Pending;
            for (int i = pending.Count - 1; i >= 0; i--)
            {
                var ask = pending[i];
                if (ask.Model != null && (shared == null || !ask.Model.activeInHierarchy)) continue;
                pending.RemoveAt(i);
                if (ask.Model != null) Add(ask.Model, shared, ask.Wanted);
            }
        }

        /// <summary>Son objetos de pocos centímetros con decenas de miles de triángulos: de lejos no se dibujan.</summary>
        private static void CullWhenTiny(GameObject model)
        {
            if (model.GetComponentInChildren<LODGroup>(true) != null) return;
            var renderers = model.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0) return;
            var group = model.AddComponent<LODGroup>();
            group.SetLODs(new[] { new LOD(SmallestOnScreen, renderers) });
            group.RecalculateBounds();
            Vector3 scale = model.transform.lossyScale;
            float size = group.size * Mathf.Max(Mathf.Abs(scale.x), Mathf.Max(Mathf.Abs(scale.y), Mathf.Abs(scale.z)));
            float small = Mathf.Min(SmallestOnScreen, size / AlwaysWithin);
            if (small < SmallestOnScreen) group.SetLODs(new[] { new LOD(Mathf.Max(small, 1e-4f), renderers) });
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
