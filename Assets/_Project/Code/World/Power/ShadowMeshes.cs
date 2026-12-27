using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace SomethingWaits.World
{
    /// <summary>
    /// Mallas de sombra del decorado fijo (las genera ShadowMeshBuilder): al cargar la escena proyectan la sombra
    /// copias reducidas y unidas por celdas, y los originales dejan de proyectarla. Solo presentación.
    /// Si el mapa cambió y no se regeneraron, no se sustituye nada: mejor lento que con sombras equivocadas.
    /// </summary>
    public sealed class ShadowMeshes : MonoBehaviour
    {
        private const float Tolerance = 0.01f;

        [Serializable]
        public struct Original
        {
            public string path; // ruta en la jerarquía, con el nombre
            public Bounds bounds;
            [Tooltip("Los límites justos de la malla ya colocada: los que da Unity en la partida a lo que combina, si está girado.")]
            public Bounds tight;
            public int triangles;
            public bool reduced;
        }

        [Serializable]
        public struct Cell
        {
            public MeshRenderer renderer;
            public string wing; // ruta del WingVisibility que la apaga, o vacío
        }

        [SerializeField] private Original[] originals = Array.Empty<Original>();
        [SerializeField] private Cell[] cells = Array.Empty<Cell>();
        [SerializeField] private GameObject container;

        private readonly List<MeshRenderer> replaced = new();
        private ShadowCastingMode[] before;

        private static readonly List<ShadowMeshes> Live = new();
        private static bool enabledNow = true;

        /// <summary>Apagado, vuelven a proyectar sombra los originales (para comparar en las mediciones).</summary>
        public static bool Enabled
        {
            get => enabledNow;
            set
            {
                if (enabledNow == value) return;
                enabledNow = value;
                foreach (var live in Live) live.Apply();
            }
        }

        public IReadOnlyList<Original> Originals => originals;
        public IReadOnlyList<Cell> Cells => cells;
        /// <summary>Los renderers de la escena sustituidos.</summary>
        public IReadOnlyList<MeshRenderer> Replaced => replaced;

        public void Set(Original[] sources, Cell[] made, GameObject holder) => (originals, cells, container) = (sources, made, holder);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Live.Clear();
            enabledNow = true;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Listen()
        {
            SceneManager.sceneLoaded -= Loaded;
            SceneManager.sceneLoaded += Loaded;
        }

        private static void Loaded(Scene scene, LoadSceneMode mode)
        {
            var prefab = Resources.Load<GameObject>("Sombras/" + scene.name);
            if (prefab == null) return;
            var made = Instantiate(prefab);
            made.name = "MallasDeSombra";
            SceneManager.MoveGameObjectToScene(made, scene);
            if (!made.TryGetComponent(out ShadowMeshes shadows) || !shadows.Bind(scene))
            {
                made.SetActive(false);
                Destroy(made);
            }
        }

        private bool Bind(Scene scene)
        {
            string missing = Match(scene, originals, replaced);
            if (missing != null)
            {
                replaced.Clear();
                Debug.LogWarning($"[Sombras] {scene.name}: el mapa no coincide con sus mallas de sombra ({missing}). " +
                                 "Regenera con «SOMETHING WAITS/Rendimiento/Generar mallas de sombra».");
                return false;
            }
            before = new ShadowCastingMode[replaced.Count];
            for (int i = 0; i < replaced.Count; i++) before[i] = replaced[i].shadowCastingMode;

            // Las celdas de un ala se apagan con ella, como sus originales: sus lámparas con sombra no se apagan solas.
            foreach (var cell in cells)
            {
                if (string.IsNullOrEmpty(cell.wing) || cell.renderer == null) continue;
                var wing = Find(scene, cell.wing);
                if (wing != null && wing.TryGetComponent(out WingVisibility visibility)) visibility.Follow(cell.renderer);
            }
            Live.Add(this);
            Apply();
            return true;
        }

        private void Apply()
        {
            if (container != null) container.SetActive(enabledNow);
            for (int i = 0; i < replaced.Count; i++)
                if (replaced[i] != null) replaced[i].shadowCastingMode = enabledNow ? ShadowCastingMode.Off : before[i];
        }

        private void OnDestroy()
        {
            if (!Live.Remove(this)) return;
            for (int i = 0; i < replaced.Count; i++)
                if (replaced[i] != null) replaced[i].shadowCastingMode = before[i];
        }

        /// <summary>
        /// Busca cada original por ruta y límites (no por malla: en la partida pueden venir combinadas).
        /// Devuelve null si están todos, o la ruta del primero que falta.
        /// </summary>
        public static string Match(Scene scene, IReadOnlyList<Original> wanted, List<MeshRenderer> found)
        {
            found.Clear();
            if (wanted.Count == 0) return "lista vacía";
            var byPath = new Dictionary<string, List<MeshRenderer>>();
            foreach (var root in scene.GetRootGameObjects())
                foreach (var r in root.GetComponentsInChildren<MeshRenderer>(true))
                {
                    string path = PathOf(r.transform);
                    if (!byPath.TryGetValue(path, out var list)) byPath[path] = list = new List<MeshRenderer>();
                    list.Add(r);
                }
            foreach (var original in wanted)
            {
                if (!byPath.TryGetValue(original.path, out var list)) return original.path;
                int at = list.FindIndex(r => Same(r.bounds, original.bounds) || Same(r.bounds, original.tight));
                if (at < 0) return original.path;
                found.Add(list[at]);
                list.RemoveAt(at);
            }
            return null;
        }

        public static string PathOf(Transform at)
        {
            string path = at.name;
            for (var up = at.parent; up != null; up = up.parent) path = up.name + "/" + path;
            return path;
        }

        private static bool Same(Bounds a, Bounds b) =>
            (a.min - b.min).sqrMagnitude <= Tolerance * Tolerance && (a.max - b.max).sqrMagnitude <= Tolerance * Tolerance;

        private static Transform Find(Scene scene, string path)
        {
            int slash = path.IndexOf('/');
            string first = slash < 0 ? path : path.Substring(0, slash);
            foreach (var root in scene.GetRootGameObjects())
                if (root.name == first) return slash < 0 ? root.transform : root.transform.Find(path.Substring(slash + 1));
            return null;
        }
    }
}
