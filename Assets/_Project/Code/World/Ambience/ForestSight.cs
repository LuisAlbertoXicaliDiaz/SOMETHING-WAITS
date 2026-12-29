using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace SomethingWaits.World
{
    /// <summary>
    /// No dibuja lo que la niebla del bosque ya tapa, ni calcula sombras más lejos de lo que se ven. Solo presentación local:
    /// apaga MeshRenderer de decorado fijo y nunca toca colliders, NavMesh, NetworkObjects ni lo que perciben las criaturas.
    /// Puertas, generadores, contenedores, notas y objetos se ocultan aparte, con forceRenderingOff: su «enabled» es de otros.
    /// Lo añade <see cref="FogBanks"/> al empezar.
    /// </summary>
    [DefaultExecutionOrder(1000)] // después de quien mueve las cámaras
    public sealed class ForestSight : MonoBehaviour
    {
        private const float CellSize = 12f, Margin = 1.1f, Slack = 2f, Interval = 0.1f, MovedEnough = 0.5f, JumpDistance = 8f;
        private const float LongestShadow = 25f, ShortestShadowDistance = 12f, RestShadowDistance = 50f;
        private const int ChangesPerFrame = 80, ChecksPerFrame = 60;
        private const float ListInterval = 2f;
        private static readonly string[] Roots = { "Bosque", "Bosque_Edificios" };
        private static readonly string[] Unfogged = { "LightGlow", "Watch Light", "Night Sky", "Item Outline", "Character Eyes" };
        private static readonly string[] MovableRoots = { "Interactivos", "Objetos" };

        private struct Cell
        {
            public Bounds Bounds;
            public float Extra;
            public int Start, Count, Hidden;
        }

        private Cell[] cells = System.Array.Empty<Cell>();
        private Renderer[] renderers = System.Array.Empty<Renderer>();
        private Bounds[] bounds;
        private float[] extra; // alcance añadido por su sombra
        private int[] cellOf, toShow, toHide;
        private bool[] hidden, off; // off: apagado por nosotros
        private int showCount, hideCount, showNext, hideNext;

        private readonly List<Renderer> movable = new();
        private readonly Transform[] movableRoots = new Transform[2];
        private int cursor;
        private long listed = -1;
        private float nextList;
        private bool stale; // algún renderer de la lista ya no existe

        private Camera[] cameras = new Camera[8];
        private Vector3[] eyes = new Vector3[8], seen = new Vector3[8];
        private int seenCount = -1;
        private bool seenShort;
        private float seenDensity, nextCheck;

        private UniversalAdditionalLightData moon;
        private SoftShadowQuality moonQuality;
        private float cotangent = 1f;

        /// <summary>Metros a partir de los cuales la niebla exponencial al cuadrado no deja ver nada, con un margen.</summary>
        public static float VisibleRadius(float density) =>
            density < 0.01f ? float.PositiveInfinity : Mathf.Sqrt(-Mathf.Log(0.003f)) / density * Margin;

        /// <summary>Desde dónde se apaga algo: lo que da sombra aguanta más, porque su sombra alargada puede verse.</summary>
        public static float HideDistance(float radius, bool castsShadow, float height, float moonCotangent) =>
            castsShadow ? radius + Mathf.Min(LongestShadow, height * moonCotangent) : radius;

        /// <summary>Metros de sombras de la luna con esa niebla, sin pasar de lo que admite el equipo.</summary>
        public static float ShadowDistance(float density, float max) =>
            Mathf.Min(max, density > 0f ? Mathf.Max(ShortestShadowDistance, Mathf.Sqrt(-Mathf.Log(0.02f)) / density) : float.PositiveInfinity);

        /// <summary>Si algo que puede moverse queda oculto. Lo ya oculto vuelve sin el margen: no parpadea en el borde.</summary>
        public static bool Beyond(float sqrDistance, float radius, float shadowReach, bool hidden)
        {
            float limit = radius + shadowReach + (hidden ? 0f : Slack);
            return sqrDistance > limit * limit;
        }

        /// <summary>
        /// En las cinemáticas la niebla se abre (0,016-0,042) y se dibujaría hasta 165 m. Con efectos bajos se corta donde queda menos de un 5 % de contraste.
        /// </summary>
        private const float FilmShare = 0.66f, PlayShare = 0.8f;
        private static bool ShortFilm => FilmScreen.Playing && EffectsQuality.Level == 0;
        private static float Radius(float density) => VisibleRadius(density) * (EffectsQuality.Level > 0 ? 1f : FilmScreen.Playing ? FilmShare : PlayShare);

        // Con efectos bajos: las plantas menudas no dan sombra y los objetos pequeños dejan de darla de lejos, donde no se distingue. Cada sombra es otro dibujo entero.
        private const float SmallPlant = 0.9f, SmallThing = 0.6f, NearShadow = 8f, SmallShare = 0.6f;
        private readonly List<Renderer> plants = new(); // decorado menudo que da sombra en los demás niveles
        private readonly HashSet<Renderer> muted = new(); // objetos sin sombra por estar lejos

        private static float Density => RenderSettings.fog && RenderSettings.fogMode == FogMode.ExponentialSquared ? RenderSettings.fogDensity : 0f;

        private void Start()
        {
            var light = GameObject.Find("Luna");
            if (light != null && light.TryGetComponent(out Light lamp))
            {
                Vector3 way = lamp.transform.forward;
                cotangent = new Vector2(way.x, way.z).magnitude / Mathf.Max(Mathf.Abs(way.y), 0.01f);
                moon = lamp.GetUniversalAdditionalLightData();
                moonQuality = moon.softShadowQuality;
                ApplyMoon();
            }
            Collect();
            ApplyPlants();
        }

        private void OnEnable()
        {
            seenCount = -1;
            listed = -1;
            nextList = 0f;
            EffectsQuality.Changed += ApplyLevel;
            ApplyLevel();
        }

        private void OnDisable()
        {
            EffectsQuality.Changed -= ApplyLevel;
            foreach (var r in plants) if (r != null) r.shadowCastingMode = ShadowCastingMode.On;
            for (int i = 0; i < renderers.Length; i++) Set(i, false);
            showCount = hideCount = showNext = hideNext = 0;
            Forget();
            if (moon != null) moon.softShadowQuality = moonQuality;
            if (ShadowQuality.Asset != null) ShadowQuality.Asset.shadowDistance = RestShadowDistance;
        }

        private void ApplyLevel()
        {
            ApplyMoon();
            ApplyPlants();
            seenCount = -1; // el alcance cambia con el nivel
        }

        private void ApplyPlants()
        {
            var mode = EffectsQuality.Level == 0 ? ShadowCastingMode.Off : ShadowCastingMode.On;
            foreach (var r in plants) if (r != null) r.shadowCastingMode = mode;
        }

        private void ApplyMoon()
        {
            if (moon == null) return;
            moon.softShadowQuality = EffectsQuality.Level switch { 0 => SoftShadowQuality.Low, 1 => SoftShadowQuality.Medium, _ => moonQuality };
        }

        private void Collect()
        {
            var found = new List<MeshRenderer>();
            var scripts = new List<MonoBehaviour>();
            var materials = new List<Material>();
            foreach (var name in Roots)
            {
                var root = GameObject.Find(name);
                if (root == null) continue;
                foreach (var r in root.GetComponentsInChildren<MeshRenderer>())
                    if (r.enabled && Opaque(r, materials) && Still(r.transform, root.transform, scripts)) found.Add(r);
            }

            // Las versiones de un mismo árbol comparten caja: se apagan y se encienden a la vez.
            var groups = new Dictionary<LODGroup, (Bounds bounds, bool casts)>();
            foreach (var r in found)
            {
                var lod = r.GetComponentInParent<LODGroup>();
                if (lod == null) continue;
                bool casts = r.shadowCastingMode != ShadowCastingMode.Off;
                if (groups.TryGetValue(lod, out var g))
                {
                    g.bounds.Encapsulate(r.bounds);
                    groups[lod] = (g.bounds, g.casts || casts);
                }
                else groups[lod] = (r.bounds, casts);
            }

            var byCell = new Dictionary<Vector2Int, List<(MeshRenderer r, Bounds bounds, float extra)>>();
            foreach (var r in found)
            {
                var lod = r.GetComponentInParent<LODGroup>();
                var (box, casts) = lod != null ? groups[lod] : (r.bounds, r.shadowCastingMode != ShadowCastingMode.Off);
                var key = new Vector2Int(Mathf.FloorToInt(box.center.x / CellSize), Mathf.FloorToInt(box.center.z / CellSize));
                if (!byCell.TryGetValue(key, out var list)) byCell[key] = list = new List<(MeshRenderer, Bounds, float)>();
                list.Add((r, box, HideDistance(0f, casts, box.size.y, cotangent)));
            }

            plants.Clear();
            foreach (var r in found)
            {
                var lod = r.GetComponentInParent<LODGroup>();
                var size = (lod != null ? groups[lod].bounds : r.bounds).size;
                if (r.shadowCastingMode == ShadowCastingMode.On && Mathf.Max(size.x, size.y, size.z) < SmallPlant) plants.Add(r);
            }

            int n = found.Count;
            renderers = new Renderer[n];
            bounds = new Bounds[n];
            extra = new float[n];
            cellOf = new int[n];
            toShow = new int[n];
            toHide = new int[n];
            hidden = new bool[n];
            off = new bool[n];
            cells = new Cell[byCell.Count];
            int i = 0, c = 0;
            foreach (var list in byCell.Values)
            {
                var cell = new Cell { Start = i, Count = list.Count, Bounds = list[0].bounds };
                foreach (var item in list)
                {
                    (renderers[i], bounds[i], extra[i], cellOf[i]) = (item.r, item.bounds, item.extra, c);
                    cell.Bounds.Encapsulate(item.bounds);
                    cell.Extra = Mathf.Max(cell.Extra, item.extra);
                    i++;
                }
                cells[c++] = cell;
            }
        }

        private static bool Opaque(Renderer r, List<Material> materials)
        {
            r.GetSharedMaterials(materials);
            foreach (var m in materials)
            {
                if (m == null || m.renderQueue >= 3000 || m.shader == null) return false;
                foreach (var name in Unfogged) if (m.shader.name.EndsWith(name)) return false;
            }
            return materials.Count > 0;
        }

        /// <summary>Decorado fijo: sin animación, física, red ni componentes que puedan moverlo o apagarlo.</summary>
        private static bool Still(Transform at, Transform root, List<MonoBehaviour> scripts)
        {
            for (; at != null; at = at.parent)
            {
                if (at.TryGetComponent(out Animator _) || at.TryGetComponent(out Rigidbody _)) return false;
                at.GetComponents(scripts);
                foreach (var s in scripts) if (s != null && s is not LeafLitter) return false; // incluye NetworkObject
                if (at == root) break;
            }
            return true;
        }

        private void LateUpdate()
        {
            int count = Eyes();
            bool jumped = count != seenCount, moved = false;
            for (int i = 0; i < count && !jumped; i++)
            {
                float away = (eyes[i] - seen[i]).sqrMagnitude;
                jumped = away > JumpDistance * JumpDistance;
                moved |= away > MovedEnough * MovedEnough;
            }
            bool due = Time.unscaledTime >= nextCheck;
            if (due || jumped)
            {
                nextCheck = Time.unscaledTime + Interval;
                float density = Density;
                if (ShadowQuality.Asset != null)
                {
                    float shadows = ShadowDistance(density, ShadowQuality.MaxDistance);
                    if (!Mathf.Approximately(ShadowQuality.Asset.shadowDistance, shadows)) ShadowQuality.Asset.shadowDistance = shadows;
                }
                if (count > 0 && (jumped || moved || seenShort != ShortFilm || Mathf.Abs(density - seenDensity) > seenDensity * 0.02f))
                {
                    System.Array.Copy(eyes, seen, count);
                    seenCount = count;
                    seenDensity = density;
                    seenShort = ShortFilm;
                    Evaluate(Radius(density), count);
                }
            }
            Apply(jumped ? int.MaxValue : ChangesPerFrame);
            CullMovable(count, jumped);
        }

        private void CullMovable(int count, bool all)
        {
            if (Time.unscaledTime >= nextList)
            {
                nextList = Time.unscaledTime + ListInterval;
                long now = Signature();
                if (now != listed || stale)
                {
                    listed = now;
                    Relist();
                    all = true;
                }
            }
            if (count == 0 || movable.Count == 0) return;
            float radius = Radius(Density);
            for (int left = all ? movable.Count : Mathf.Min(ChecksPerFrame, movable.Count); left > 0; left--)
            {
                if (cursor >= movable.Count) cursor = 0;
                var r = movable[cursor++];
                if (r == null) { stale = true; continue; }
                var box = r.bounds; // pueden moverse
                float shadow = HideDistance(0f, r.shadowCastingMode != ShadowCastingMode.Off, box.size.y, cotangent);
                float away = Nearest(box, eyes, count);
                bool small = EffectsQuality.Level == 0 && Mathf.Max(box.size.x, box.size.y, box.size.z) < SmallThing;
                Mute(r, small && away > NearShadow * NearShadow);
                bool hide = Beyond(away, small ? radius * SmallShare : radius, small ? 0f : shadow, r.forceRenderingOff);
                if (r.forceRenderingOff != hide) r.forceRenderingOff = hide;
            }
        }

        private void Mute(Renderer r, bool mute)
        {
            if (mute)
            {
                if (r.shadowCastingMode == ShadowCastingMode.On && muted.Add(r)) r.shadowCastingMode = ShadowCastingMode.Off;
            }
            else if (muted.Count > 0 && muted.Remove(r)) r.shadowCastingMode = ShadowCastingMode.On;
        }

        /// <summary>Cambia cuando aparece o desaparece algo en las raíces o entre los objetos generados sueltos.</summary>
        private long Signature()
        {
            long sum = 0;
            for (int i = 0; i < MovableRoots.Length; i++)
            {
                if (movableRoots[i] == null)
                {
                    var found = GameObject.Find(MovableRoots[i]);
                    if (found != null) movableRoots[i] = found.transform;
                }
                if (movableRoots[i] != null) sum += movableRoots[i].hierarchyCount;
            }
            var spawned = Spawned();
            if (spawned == null) return sum;
            foreach (var o in spawned)
                if (Loose(o)) sum += (long)(o.NetworkObjectId + 1) * 1009 + o.transform.hierarchyCount;
            return sum;
        }

        private static HashSet<NetworkObject> Spawned()
        {
            var network = NetworkManager.Singleton;
            return network != null && network.SpawnManager != null ? network.SpawnManager.SpawnedObjectsList : null;
        }

        /// <summary>Generado en la raíz de la escena («Pickup(Clone)»): interactuable que no es un personaje.</summary>
        private static bool Loose(NetworkObject o) =>
            o != null && o.transform.parent == null && o.TryGetComponent(out NetworkInteractable _) && !Character(o.transform);

        private static bool Character(Transform at) => at.TryGetComponent(out CharacterController _) || at.TryGetComponent(out NavMeshAgent _);

        private void Relist()
        {
            Forget(); // lo que salga de la lista (en la mano, recogido) queda visible
            var materials = new List<Material>();
            foreach (var root in movableRoots)
                if (root != null) Gather(root, materials);
            var spawned = Spawned();
            if (spawned == null) return;
            foreach (var o in spawned)
                if (Loose(o)) Gather(o.transform, materials);
        }

        private void Gather(Transform root, List<Material> materials)
        {
            foreach (var r in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (!Opaque(r, materials)) continue;
                bool character = false;
                for (var at = r.transform; at != null && !character; at = at.parent) character = Character(at);
                if (!character) movable.Add(r);
            }
        }

        private void Forget()
        {
            foreach (var r in movable) if (r != null) r.forceRenderingOff = false;
            foreach (var r in muted) if (r != null) r.shadowCastingMode = ShadowCastingMode.On;
            muted.Clear();
            movable.Clear();
            cursor = 0;
            stale = false;
        }

        /// <summary>Posiciones de las cámaras encendidas que ven la capa Default.</summary>
        private int Eyes()
        {
            int all = Camera.allCamerasCount;
            if (all > cameras.Length)
            {
                cameras = new Camera[all];
                eyes = new Vector3[all];
                var more = new Vector3[all];
                seen.CopyTo(more, 0);
                seen = more;
            }
            int n = Camera.GetAllCameras(cameras), count = 0;
            for (int i = 0; i < n; i++)
            {
                if ((cameras[i].cullingMask & 1) != 0) eyes[count++] = cameras[i].transform.position;
                cameras[i] = null;
            }
            return count;
        }

        private static float Nearest(in Bounds box, Vector3[] from, int count)
        {
            float best = float.MaxValue;
            for (int i = 0; i < count; i++) best = Mathf.Min(best, box.SqrDistance(from[i]));
            return best;
        }

        private void Evaluate(float radius, int count)
        {
            showCount = hideCount = showNext = hideNext = 0;
            foreach (var cell in cells)
            {
                float reach = radius + cell.Extra + Slack;
                bool far = Nearest(cell.Bounds, seen, count) > reach * reach;
                if (far && cell.Hidden == cell.Count) continue;
                for (int i = cell.Start; i < cell.Start + cell.Count; i++)
                {
                    bool hide = far;
                    if (!far)
                    {
                        float limit = radius + extra[i] + (hidden[i] ? 0f : Slack);
                        hide = Nearest(bounds[i], seen, count) > limit * limit;
                    }
                    if (hide == hidden[i]) continue;
                    if (hide) toHide[hideCount++] = i;
                    else toShow[showCount++] = i;
                }
            }
        }

        private void Apply(int budget)
        {
            for (; budget > 0 && showNext < showCount; budget--) Set(toShow[showNext++], false);
            for (; budget > 0 && hideNext < hideCount; budget--) Set(toHide[hideNext++], true);
        }

        private void Set(int i, bool hide)
        {
            if (hidden[i] == hide) return;
            hidden[i] = hide;
            cells[cellOf[i]].Hidden += hide ? 1 : -1;
            var r = renderers[i];
            if (r == null) return;
            if (hide)
            {
                if (!r.enabled) return; // apagado a propósito: así se queda
                r.enabled = false;
                off[i] = true;
            }
            else if (off[i])
            {
                r.enabled = true;
                off[i] = false;
            }
        }
    }
}
