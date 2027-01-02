using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using SomethingWaits.World;
using UnityEngine;
using UnityEngine.Rendering;
using M = SomethingWaits.DebugTools.Editor.LabMaterials;

namespace SomethingWaits.DebugTools.Editor
{
    /// <summary>
    /// Vegetación del bosque. Los árboles son pocas mallas repetidas, hechas en Blender; la hierba y
    /// los helechos van fundidos por parcelas. Troncos altos y desnudos abajo: se ve entre ellos, y la copa tapa el cielo.
    /// </summary>
    public static partial class PrototypeAssetBuilder
    {
        /// <summary>Malla a mano con varios materiales: los árboles no caben en las cajas y cilindros de <see cref="PropMesh"/>.</summary>
        private sealed class Plant
        {
            private readonly List<Vector3> pos = new(), nor = new();
            private readonly List<Vector2> uv = new();
            private readonly List<(Material mat, List<int> tris)> subs = new();
            private readonly System.Random rng;
            public Plant(int seed) => rng = new System.Random(seed);
            public float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
            public int Vertices => pos.Count;

            private List<int> For(Material mat)
            {
                foreach (var (m, t) in subs) if (m == mat) return t;
                subs.Add((mat, new List<int>()));
                return subs[^1].tris;
            }

            /// <summary>Tronco, rama o tocón: tubo de radio variable a lo largo de unos puntos.</summary>
            public void Tube(Material mat, Vector3[] line, float[] radius, int sides, bool cap = false, Material capMat = null, float rough = 0f, float broken = 0f)
            {
                var t = For(mat);
                float bumps = R(0f, 90f);
                // Punta partida: el borde sube y baja a lo largo del tronco. Se repite al cerrar la vuelta.
                var splinter = new float[sides + 1];
                for (int s = 0; s < sides; s++) splinter[s] = broken > 0f ? R(-1f, 1f) * broken : 0f;
                splinter[sides] = splinter[0];
                float turns = Mathf.Max(1f, Mathf.Round(radius[0] * Mathf.PI * 2f / 1.2f)) * 1.2f, along = 0f;
                int start = pos.Count;
                for (int i = 0; i < line.Length; i++)
                {
                    Vector3 dir = (line[Mathf.Min(i + 1, line.Length - 1)] - line[Mathf.Max(i - 1, 0)]).normalized;
                    Vector3 a = Vector3.Cross(dir, Mathf.Abs(dir.y) > 0.9f ? Vector3.right : Vector3.up).normalized, b = Vector3.Cross(dir, a);
                    if (i > 0) along += Vector3.Distance(line[i], line[i - 1]);
                    for (int s = 0; s <= sides; s++)
                    {
                        float ang = s * Mathf.PI * 2f / sides;
                        Vector3 n = a * Mathf.Cos(ang) + b * Mathf.Sin(ang);
                        float wide = radius[i] * (1f + rough * (Mathf.PerlinNoise(bumps + Mathf.Cos(ang) * 1.3f + i * 0.55f, bumps + Mathf.Sin(ang) * 1.3f) - 0.5f) * 2f);
                        float jag = i == 0 ? splinter[s] : i == line.Length - 1 ? splinter[sides - s] : 0f;
                        pos.Add(line[i] + n * wide + dir * jag);
                        nor.Add(n);
                        uv.Add(new Vector2(turns * s / sides, along));
                    }
                }
                for (int i = 0; i < line.Length - 1; i++)
                    for (int s = 0; s < sides; s++)
                    {
                        int q = start + i * (sides + 1) + s, r = q + sides + 1;
                        t.AddRange(new[] { q, q + 1, r, q + 1, r + 1, r }); // hacia fuera: al revés, el tronco se veía hueco
                    }
                if (!cap) return;
                foreach (int end in new[] { 0, line.Length - 1 })
                {
                    var ct = For(capMat ?? mat);
                    Vector3 n = (line[end] - line[end == 0 ? 1 : end - 1]).normalized;
                    int c = pos.Count;
                    pos.Add(line[end]); nor.Add(n); uv.Add(new Vector2(0.4f, 0.04f)); // la veta de una tabla, enroscada: hace de anillos
                    for (int s = 0; s <= sides; s++)
                    {
                        Vector3 p = pos[start + end * (sides + 1) + s];
                        pos.Add(p); nor.Add(n); uv.Add(new Vector2(0.8f * s / sides, 0.1f));
                    }
                    for (int s = 0; s < sides; s++)
                        if (end == 0) ct.AddRange(new[] { c, c + 2 + s, c + 1 + s });
                        else ct.AddRange(new[] { c, c + 1 + s, c + 2 + s });
                }
            }

            /// <summary>Rama como lámina recortada, doblada hacia abajo en la punta.</summary>
            public void Card(Material mat, Vector3 at, Quaternion turn, float length, float width, float droop, float volume, int cell = 0, int cells = 1)
            {
                var t = For(mat);
                int q = pos.Count;
                Vector3 side = turn * Vector3.right * (width * 0.5f), fwd = turn * Vector3.forward, up = turn * Vector3.up;
                for (int i = 0; i <= 2; i++)
                {
                    float f = i * 0.5f;
                    Vector3 p = at + fwd * (length * f) - Vector3.up * (droop * f * f * length);
                    Vector3 n = Vector3.Slerp(up, (fwd * 0.6f + Vector3.up).normalized, volume).normalized;
                    pos.Add(p - side); pos.Add(p + side);
                    nor.Add(n); nor.Add(n);
                    uv.Add(new Vector2((cell + 0.01f) / cells, f)); uv.Add(new Vector2((cell + 0.99f) / cells, f));
                    if (i < 2) t.AddRange(new[] { q + i * 2, q + i * 2 + 2, q + i * 2 + 1, q + i * 2 + 1, q + i * 2 + 2, q + i * 2 + 3 });
                }
            }

            /// <summary>Lámina de pie (hierba).</summary>
            public void Blade(Material mat, Vector3 at, float yaw, float width, float height, float lean, int cell = 0, int cells = 1)
            {
                var t = For(mat);
                int q = pos.Count;
                var turn = Quaternion.Euler(0f, yaw, 0f);
                Vector3 side = turn * Vector3.right * (width * 0.5f), top = Vector3.up * height + turn * Vector3.forward * lean;
                foreach (var (p, u, v) in new[] { (at - side, 0f, 0f), (at + side, 1f, 0f), (at - side + top, 0f, 1f), (at + side + top, 1f, 1f) })
                {
                    pos.Add(p); nor.Add(Vector3.up); uv.Add(new Vector2((cell + 0.01f + u * 0.98f) / cells, v * 0.98f));
                }
                t.AddRange(new[] { q, q + 2, q + 1, q + 1, q + 2, q + 3 });
            }

            public Mesh Bake(string name, out Material[] materials)
            {
                var mesh = new Mesh { name = name, indexFormat = IndexFormat.UInt32 };
                mesh.SetVertices(pos);
                mesh.SetNormals(nor);
                mesh.SetUVs(0, uv);
                mesh.subMeshCount = subs.Count;
                for (int i = 0; i < subs.Count; i++) mesh.SetTriangles(subs[i].tris, i);
                mesh.RecalculateTangents();
                mesh.RecalculateBounds();
                AssetDatabase.AddObjectToAsset(mesh, labMeshes);
                materials = subs.Select(s => s.mat).ToArray();
                return mesh;
            }
        }

        private readonly struct Species
        {
            public readonly Mesh Mesh, Far;
            public readonly Material[] Materials, FarMaterials;
            /// <summary>Radio y alto del tronco sólido (0: abeto joven, sin tronco a la vista; menos de 0: roca).</summary>
            public readonly float Radius, Height;
            public Species((Mesh mesh, Material[] materials, float radius, float height) near, (Mesh mesh, Material[] materials, float, float) far)
            {
                (Mesh, Materials, Radius, Height) = near;
                (Far, FarMaterials, _, _) = far;
            }
        }

        private const string ForestMeshes = "ArtSource/Forest/salida/Bosque.bin";

        /// <summary>
        /// Árboles, tocones y rocas, modelados en Blender (ArtSource/Forest/bosque.py) con corteza y ramas de fotos: cada uno trae su versión
        /// de lejos. Nombres: Pino_101, Pino_101_lejos…
        /// </summary>
        private static Dictionary<string, Species[]> LoadSpecies(System.Func<string, bool> want = null)
        {
            Material Named(string n) => n switch { "Bark" => M.Bark, "BarkDead" => M.BarkDead, "Pine" => M.Pine, "Rock" => M.Rock, "WoodWorn" => M.WoodWorn, _ => throw new System.ArgumentException(n) };
            using var r = new System.IO.BinaryReader(System.IO.File.OpenRead(ForestMeshes));
            string Text() => System.Text.Encoding.UTF8.GetString(r.ReadBytes(r.ReadInt32()));
            var all = new Dictionary<string, (Mesh, Material[], float, float)>();
            for (int count = r.ReadInt32(); count > 0; count--)
            {
                string name = Text();
                float radius = r.ReadSingle(), height = r.ReadSingle();
                var pos = new List<Vector3>();
                var nor = new List<Vector3>();
                var uv = new List<Vector2>();
                var tris = new int[r.ReadInt32()][];
                var mats = new Material[tris.Length];
                for (int k = 0; k < tris.Length; k++)
                {
                    mats[k] = Named(Text());
                    if (mats[k] == M.Pine && name.StartsWith("Abeto")) mats[k] = M.PineYoung;
                    int n = r.ReadInt32(), t = r.ReadInt32(), start = pos.Count;
                    for (int i = 0; i < n; i++) pos.Add(new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle()));
                    for (int i = 0; i < n; i++) nor.Add(new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle()));
                    for (int i = 0; i < n; i++) uv.Add(new Vector2(r.ReadSingle(), r.ReadSingle()));
                    tris[k] = new int[t * 3];
                    for (int i = 0; i < tris[k].Length; i++) tris[k][i] = r.ReadInt32() + start;
                }
                if (want != null && !want(name)) continue; // el laboratorio solo planta unos pocos
                var mesh = new Mesh { name = name, indexFormat = pos.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
                mesh.SetVertices(pos);
                mesh.SetNormals(nor);
                mesh.SetUVs(0, uv);
                mesh.subMeshCount = tris.Length;
                for (int k = 0; k < tris.Length; k++) mesh.SetTriangles(tris[k], k);
                mesh.RecalculateTangents();
                mesh.RecalculateBounds();
                MeshUtility.Optimize(mesh);
                AssetDatabase.AddObjectToAsset(mesh, labMeshes);
                all[name] = (mesh, mats, radius, height);
            }
            return all.Keys.Where(k => !k.EndsWith("_lejos")).GroupBy(k => k.Split('_')[0])
                .ToDictionary(g => g.Key, g => g.Select(k => new Species(all[k], all[k + "_lejos"])).ToArray());
        }

        private static GameObject Grow(Transform parent, Species s, Vector3 at, float yaw, float scale, bool solid = true)
        {
            // Sin lotes estáticos: fundirían miles de copias en mallas enormes, y repetidas se dibujan mejor.
            const StaticEditorFlags still = StaticEditorFlags.ContributeGI | StaticEditorFlags.OccludeeStatic | StaticEditorFlags.ReflectionProbeStatic;
            var go = new GameObject(s.Mesh.name);
            GameObjectUtility.SetStaticEditorFlags(go, still);
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f));
            go.transform.localScale = Vector3.one * scale;
            go.AddComponent<MeshFilter>().sharedMesh = s.Mesh;
            var near = go.AddComponent<MeshRenderer>();
            near.sharedMaterials = s.Materials;
            var low = new GameObject("Lejos");
            GameObjectUtility.SetStaticEditorFlags(low, still);
            low.transform.SetParent(go.transform, false);
            low.AddComponent<MeshFilter>().sharedMesh = s.Far;
            var far = low.AddComponent<MeshRenderer>();
            far.sharedMaterials = s.FarMaterials;
            var group = go.AddComponent<LODGroup>();
            // Un pino pasa a la versión lejana hacia los 20 m y un abeto hacia los 14, cuando la niebla ya se come el detalle.
            float size = Mathf.Max(s.Mesh.bounds.size.x, Mathf.Max(s.Mesh.bounds.size.y, s.Mesh.bounds.size.z));
            // Una se funde en la otra a lo largo de varios metros: antes cambiaba de golpe y se notaba al acercarse (usuario, 2026-12-24).
            float last = Mathf.Clamp(0.2f + size * 0.05f, 0.2f, 0.95f) * 0.78f, first = Mathf.Min(0.98f, last * 1.4f);
            group.fadeMode = LODFadeMode.CrossFade;
            group.animateCrossFading = false;
            group.SetLODs(new[] { new LOD(last, new Renderer[] { near }) { fadeTransitionWidth = (first - last) / (1f - last) }, new LOD(0.012f, new Renderer[] { far }) { fadeTransitionWidth = 0f } });
            group.RecalculateBounds();
            if (!solid) return go;
            if (s.Radius > 0f)
            {
                var c = go.AddComponent<CapsuleCollider>();
                c.radius = s.Radius;
                c.height = s.Height + s.Radius * 2f;
                c.center = Vector3.up * (s.Height * 0.5f);
            }
            else if (s.Radius == 0f)
            {
                // Abeto joven: no se atraviesa (usuario, 2026-12-24). El grueso de las ramas, no solo el tallo.
                var c = go.AddComponent<CapsuleCollider>();
                c.radius = 0.34f;
                c.height = s.Mesh.bounds.max.y;
                c.center = Vector3.up * (c.height * 0.5f);
            }
            else if (s.Radius < 0f)
            {
                var c = go.AddComponent<MeshCollider>();
                c.sharedMesh = s.Far;
                c.convex = true;
            }
            return go;
        }

        /// <summary>Cuánto sitio libre hay alrededor de un punto: edificios, senderos, claros, lago y recinto de llegada.</summary>
        private static float ClearOf(float x, float z, out float trail)
        {
            trail = TrailDistance(x, z, out _);
            float camp = Vector2.Distance(new Vector2(x, z), new Vector2(plan.camp.cx, plan.camp.cz)) - plan.camp.r;
            float mast = Vector2.Distance(new Vector2(x, z), new Vector2(34f, 9f)) - 3.4f;
            float gate = RectDistance(Rect.MinMaxRect(-6.6f, -48f, 6.6f, -31f), x, z);
            float ravine = RectDistance(Rect.MinMaxRect(-25.5f, 38f, -16.5f, 62f), x, z);
            float shore = (LakeRatio(x, z) - 1f) * 14f;
            float pier = RectDistance(Rect.MinMaxRect(-9f, 25f, -2f, 38f), x, z);
            return Mathf.Min(Mathf.Min(Mathf.Min(SiteDistance(x, z), TowerDistance(x, z)) - 0.9f, Mathf.Min(camp, mast)), Mathf.Min(Mathf.Min(gate, ravine), Mathf.Min(shore, pier)));
        }

        private static Species[] escapePines, escapeYoung, escapeRocks;

        private static void BuildForestNature()
        {
            var species = LoadSpecies();
            var tall = escapePines = species["Pino"];
            Species[] young = species["Abeto"], dead = species["Seco"], stumps = species["Tocon"], rocks = species["Roca"];
            (escapeYoung, escapeRocks) = (young, rocks);
            var rng = new System.Random(20260);
            float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
            var trees = new GameObject("Arboles").transform;
            trees.SetParent(forestNature, false);
            var small = new GameObject("Sotobosque").transform;
            small.SetParent(forestNature, false);
            var f = plan.fence;
            var placed = new List<Vector2>();
            // Rejilla de vecinos para no comparar con todos.
            var cells = new Dictionary<(int, int), List<Vector2>>();
            bool Free(Vector2 p, float d)
            {
                int cx = Mathf.FloorToInt(p.x / 4f), cz = Mathf.FloorToInt(p.y / 4f);
                for (int i = -1; i <= 1; i++)
                    for (int k = -1; k <= 1; k++)
                        if (cells.TryGetValue((cx + i, cz + k), out var near) && near.Any(q => (q - p).sqrMagnitude < d * d)) return false;
                return true;
            }
            void Take(Vector2 p)
            {
                var key = (Mathf.FloorToInt(p.x / 4f), Mathf.FloorToInt(p.y / 4f));
                if (!cells.TryGetValue(key, out var list)) cells[key] = list = new List<Vector2>();
                list.Add(p);
                placed.Add(p);
            }

            // Puertas, planos y muestras de fuera: nada de ramas delante.
            var open = Object.FindObjectsByType<NetworkDoor>().Select(d => d.transform.position + d.transform.right * 0.6f).Select(p => (at: new Vector2(p.x, p.z), r: 4.6f))
                .Concat(ForestSpecimens.Where(s => s.y != null).Select(s => (at: new Vector2(s.x, s.z), r: 3.2f)))
                .Concat(new (Vector2 at, float r)[] { (new Vector2(-19.5f, 27.5f), 5.5f), (new Vector2(38f, 21f), 5.5f), (new Vector2(0f, -12f), 5.5f), (new Vector2(17f, -22f), 5f) })
                .Concat(ErrandSpots().Select(p => (at: p, r: 2.6f)))
                .Concat(ForestGeneratorSpots.Select(s => (at: new Vector2(s.x, s.z), r: 3.0f)))
                .Concat(ForestContainers().Where(c => c.Outside).Select(c => (at: new Vector2(c.Hint.x, c.Hint.z), r: 1.9f)))
                .Concat(new (Vector2 at, float r)[] { (new Vector2(-21.4f, 11.8f), 2.6f), (new Vector2(-25f, 10.6f), 2f), (new Vector2(-28.5f, 9.8f), 2f), (new Vector2(-32f, 9f), 2f) }) // lo que ve la intro en el plano de las cabañas
                .Concat(WestClearings).Concat(DreadSpots()).ToArray();
            bool Opening(float x, float z, float margin) => open.Any(o => (o.at - new Vector2(x, z)).sqrMagnitude < (o.r + margin) * (o.r + margin));

            // Los dos pinos altos del comedor: la referencia para encontrarlo (Camp Wishe).
            foreach (var (x, z) in new[] { (-20.4f, -13.4f), (-20.6f, -6.6f) })
            {
                Grow(trees, tall[0], new Vector3(x, GroundHeight(x, z), z), x * 40f, 1.32f);
                Take(new Vector2(x, z));
            }

            int inside = 0, outer = 0;
            for (int i = 0; i < 33500; i++)
            {
                float x = R(f.x0 - 16f, 60f), z = R(-57f, 61f);
                float over = Mathf.Max(Mathf.Max(f.x0 - x, x - f.x1), Mathf.Max(f.z0 - z, z - f.z1));
                if (Mathf.Abs(over) < 0.7f || over > 16f) continue;
                float clear = ClearOf(x, z, out float trail);
                if (clear < 1.5f || trail < 1.15f || over <= 0f && Opening(x, z, 0f)) continue;
                if ((new Vector2(x, z) - new Vector2(TowerAt.x, TowerAt.z)).sqrMagnitude < 110f) continue; // que las ramas no tapen lo que se ve desde la torre
                // Rodales y claros: la distancia entre troncos cambia por zonas.
                float dense = Mathf.PerlinNoise(x * 0.075f + 3f, z * 0.075f + 51f);
                float gap = over > 0f ? 2.2f : Mathf.Lerp(4.3f, 2.3f, Smooth(0.25f, 0.65f, dense));
                var at = new Vector2(x, z);
                if (!Free(at, gap)) continue;
                Take(at);
                bool snag = over < 0f && R(0f, 1f) < 0.07f;
                var s = snag ? dead[rng.Next(dead.Length)] : tall[rng.Next(tall.Length)];
                var tree = Grow(trees, s, new Vector3(x, GroundHeight(x, z) - 0.05f, z), R(0f, 360f), R(0.82f, 1.18f), solid: over < 2f);
                // Los de fondo, al otro lado de la valla, no gastan sombra: nadie pisa el suelo donde cae.
                if (over > 4f) foreach (var r in tree.GetComponentsInChildren<MeshRenderer>()) r.shadowCastingMode = ShadowCastingMode.Off;
                if (over < 0f) inside++; else outer++;
            }

            int firs = 0;
            for (int i = 0; i < 12000 && firs < 430; i++)
            {
                float x = R(f.x0 + 0.8f, f.x1 - 0.8f), z = R(f.z0 + 0.8f, f.z1 - 0.8f);
                float clear = ClearOf(x, z, out float trail);
                if (clear < 1.5f || trail < 1.3f || Opening(x, z, 0.4f)) continue;
                if (Mathf.PerlinNoise(x * 0.13f + 60f, z * 0.13f + 8f) < 0.46f) continue; // en manchas: tapan la vista a trozos
                var at = new Vector2(x, z);
                if (!Free(at, 1.75f)) continue; // son sólidos: entre uno y otro se tiene que caber
                Take(at);
                Grow(small, young[rng.Next(young.Length)], new Vector3(x, GroundHeight(x, z) - 0.03f, z), R(0f, 360f), R(0.75f, 1.2f));
                firs++;
            }
            for (int i = 0, n = 0; i < 5200 && n < 96; i++)
            {
                float x = R(f.x0 + 1f, f.x1 - 1f), z = R(f.z0 + 1f, f.z1 - 1f);
                float clear = ClearOf(x, z, out float trail);
                bool shore = Mathf.Abs(LakeRatio(x, z) - 1.02f) < 0.05f && SiteDistance(x, z) > 2f && !(x > -9f && x < -2f);
                if (!shore && (clear < 0.8f || trail < 0.8f) || trail < 0.5f || Opening(x, z, 0f)) continue;
                var at = new Vector2(x, z);
                if (!Free(at, 1.5f) || (at - new Vector2(-11.6f, 24.6f)).sqrMagnitude < 6.8f) continue; // la barca volcada, a la vista
                Take(at);
                bool stump = !shore && n % 3 == 0;
                Grow(small, stump ? stumps[rng.Next(stumps.Length)] : rocks[rng.Next(rocks.Length)], new Vector3(x, GroundHeight(x, z) - 0.04f, z), R(0f, 360f), stump ? 1f : R(0.35f, 1.15f));
                n++;
            }
            BuildFallenLogs(small, Free, Take);
            BuildGroundCover();
            Debug.Log($"[PrototypeAssetBuilder] Bosque: {inside} árboles dentro, {outer} fuera de la valla, {firs} abetos jóvenes.");
        }

        /// <summary>Troncos caídos: se rodean o se usan de parapeto. Ninguno corta un sendero.</summary>
        private static void BuildFallenLogs(Transform parent, System.Func<Vector2, float, bool> free, System.Action<Vector2> take)
        {
            var rng = new System.Random(9917);
            float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
            for (int i = 0, n = 0; i < 8000 && n < 26; i++)
            {
                float x = R(plan.fence.x0 + 3f, 41f), z = R(-31f, 39f), yaw = R(0f, 180f), length = R(3.4f, 7f), r = R(0.17f, 0.28f);
                Vector3 dir = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward, mid = new(x, 0f, z);
                bool ok = true;
                for (float t = -0.5f; t <= 0.5f && ok; t += 0.125f)
                {
                    Vector3 p = mid + dir * (length * t);
                    ok = ClearOf(p.x, p.z, out float trail) > 0.9f && trail > 1.1f && free(new Vector2(p.x, p.z), 0.85f);
                }
                if (!ok) continue;
                Vector3 a = mid - dir * length * 0.5f, b = mid + dir * length * 0.5f;
                a.y = GroundHeight(a.x, a.z) + r * 0.7f;
                b.y = GroundHeight(b.x, b.z) + r * 0.6f;
                if (GroundHeight(x, z) > (a.y + b.y) * 0.5f + 0.1f) continue; // quedaría enterrado
                for (float t = 0f; t <= 1f; t += 0.25f) { var p = Vector3.Lerp(a, b, t); take(new Vector2(p.x, p.z)); }
                var plant = new Plant(700 + n);
                Vector3 local = b - a;
                // Algo combado y con el grueso irregular; la base, más ancha, y las dos puntas partidas.
                Vector3 bow = Vector3.Cross(local, Vector3.up).normalized * plant.R(-0.05f, 0.05f) * local.magnitude;
                const int rings = 9;
                var line = new Vector3[rings];
                var thick = new float[rings];
                for (int k = 0; k < rings; k++)
                {
                    float u = k / (rings - 1f);
                    line[k] = local * (u - 0.5f) + bow * (Mathf.Sin(u * Mathf.PI) - 0.5f);
                    thick[k] = r * (Mathf.Lerp(1f, 0.68f, u) + 0.22f * Mathf.Pow(1f - u, 6f));
                }
                plant.Tube(M.Bark, line, thick, 14, cap: true, capMat: M.WoodWorn, rough: 0.13f, broken: 0.07f);
                for (int k = 0; k < 7; k++)
                {
                    float u = plant.R(0.1f, 0.95f);
                    Vector3 at = local * (u - 0.5f) + bow * (Mathf.Sin(u * Mathf.PI) - 0.5f), d = (Quaternion.AngleAxis(plant.R(0f, 360f), local.normalized) * Vector3.Cross(local, Vector3.up).normalized + local.normalized * 0.3f).normalized;
                    if (d.y < -0.1f) continue;
                    plant.Tube(M.BarkDead, new[] { at, at + d * plant.R(0.35f, 0.9f) }, new[] { 0.035f, 0.008f }, 5);
                }
                var mesh = plant.Bake("Tronco_" + n, out var mats);
                var go = new GameObject("Tronco_caido_" + n) { isStatic = true };
                go.transform.SetParent(parent, false);
                go.transform.position = (a + b) * 0.5f;
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                go.AddComponent<MeshRenderer>().sharedMaterials = mats;
                var solid = new GameObject("Collider").transform;
                solid.SetParent(go.transform, false);
                solid.localRotation = Quaternion.LookRotation(local);
                solid.gameObject.AddComponent<BoxCollider>().size = new Vector3(r * 1.8f, r * 1.8f, local.magnitude);
                n++;
            }
        }

        /// <summary>Hierba, helechos y ramitas, fundidos en parcelas de 14 m. Sin sombras propias ni colisión.</summary>
        private static void BuildGroundCover()
        {
            var rng = new System.Random(5151);
            float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
            var parent = new GameObject("Hierba").transform;
            parent.SetParent(forestNature, false);
            const float cell = 14f;
            int total = 0;
            var bare = ForestContainers().Where(c => c.Outside).Select(c => (at: new Vector2(c.Hint.x, c.Hint.z), r: 0.85f)).Concat(SignalFires.Select(s => (at: new Vector2(s.x, s.z), r: 1.15f))).Concat(ForestGeneratorSpots.Select(s => (at: new Vector2(s.x, s.z), r: 1.35f))).ToArray(); // nada de hierba dentro de una hielera
            for (float x0 = -78f; x0 < 50f; x0 += cell)
                for (float z0 = -50f; z0 < 48f; z0 += cell)
                {
                    var p = new Plant((int)(x0 * 31 + z0));
                    for (int i = 0; i < 230; i++)
                    {
                        float x = x0 + R(0f, cell), z = z0 + R(0f, cell);
                        float site = SiteDistance(x, z), trail = TrailDistance(x, z, out bool slab), lake = LakeRatio(x, z);
                        if (site < 0.22f || lake < 0.96f || BunkerMouth(x, z) < 0.1f || trail < (slab ? -1.5f : -0.1f)) continue;
                        if (x > -5f && x < 5f && z < -33f && z > -46f && trail < 1f) continue;
                        if (bare.Any(b => (b.at - new Vector2(x, z)).sqrMagnitude < b.r * b.r)) continue;
                        float patch = Mathf.PerlinNoise(x * 0.16f + 81f, z * 0.16f + 14f);
                        bool reed = lake < 1.10f, edge = trail < 1.3f || site < 1f;
                        if (!reed && patch < (edge ? 0.42f : 0.36f)) continue;
                        var at = new Vector3(x, GroundHeight(x, z) - 0.03f, z);
                        if (!reed && !edge && patch > 0.56f && R(0f, 1f) < 0.55f)
                        {
                            int fronds = rng.Next(7, 11);
                            float size = R(0.5f, 0.95f), spin = R(0f, 360f);
                            for (int k = 0; k < fronds; k++) p.Card(M.ForestFern, at, Quaternion.Euler(R(-62f, -24f), spin + k * 360f / fronds + R(-14f, 14f), R(-14f, 14f)), size * R(0.75f, 1.1f), size * 0.23f, 0.55f, 0.6f, rng.Next(4), 4);
                            continue;
                        }
                        float h = (reed ? R(0.8f, 1.35f) : trail < 0f ? R(0.12f, 0.22f) : R(0.22f, 0.6f)), yaw = R(0f, 180f);
                        for (int k = 0; k < 2; k++) p.Blade(M.Grass, at, yaw + k * 80f, h * R(1.1f, 1.6f), h, R(-0.12f, 0.12f) * h, rng.Next(4), 4);
                    }
                    if (p.Vertices == 0) continue;
                    total += p.Vertices;
                    var mesh = p.Bake($"Hierba_{x0}_{z0}", out var mats);
                    var go = new GameObject(mesh.name) { isStatic = true };
                    go.transform.SetParent(parent, false);
                    go.AddComponent<MeshFilter>().sharedMesh = mesh;
                    var r = go.AddComponent<MeshRenderer>();
                    r.sharedMaterials = mats;
                    r.shadowCastingMode = ShadowCastingMode.Off;
                }
            Debug.Log($"[PrototypeAssetBuilder] Hierba y helechos: {total} vértices.");
        }
    }
}
