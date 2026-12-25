using System.Collections.Generic;
using System.IO;
using System.Linq;
using SomethingWaits.Missions;
using SomethingWaits.World;
using Unity.Netcode;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using M = SomethingWaits.DebugTools.Editor.LabMaterials;

namespace SomethingWaits.DebugTools.Editor
{
    /// <summary>
    /// Segundo mapa (K-02): la estación de investigación forestal. Una sola planta, unos 89 × 75 m, valla alrededor.
    /// El plano (edificios, senderos, lago) sale de Tools/forest-layout.json, el mismo archivo con el que se dibuja el
    /// plano de papel que hay en las paredes: si se mueve algo, se mueve en los dos. Diseño en Docs/design/MAPA_BOSQUE.md.
    /// Aquí: la escena, el terreno y el aire. La vegetación, los edificios y la misión, en los otros archivos Forest.
    /// </summary>
    public static partial class PrototypeAssetBuilder
    {
        public const string ForestScenePath = SceneFolder + "/Forest_01.unity";
        private const string ForestLayoutConfigPath = "Assets/_Project/Data/World/MissionLayoutConfig_Forest.asset";
        private const string ForestBodyZonesPath = "Assets/_Project/Data/World/ForestBodyZones.asset";
        private const string ForestNavPath = "Assets/_Project/Data/World/NavMesh_Forest.asset";
        private const float WaterLevel = -0.30f, LakeInner = 0.74f;

        /// <summary>Verdadero mientras se levanta el bosque: las herramientas comunes toman sus datos en vez de los del laboratorio.</summary>
        private static bool forest;

        [System.Serializable] private sealed class ForestSite { public string name, label; public float x0, x1, z0, z1; public Rect Rect => UnityEngine.Rect.MinMaxRect(x0, z0, x1, z1); }
        [System.Serializable] private sealed class ForestPath { public string name; public float width; public bool slab; public float[] points; }
        [System.Serializable] private sealed class ForestCamp { public float cx, cz, r; }
        [System.Serializable] private sealed class ForestLake { public float cx, cz, rx, rz; }
        [System.Serializable] private sealed class ForestFence { public float x0, x1, z0, z1; }
        [System.Serializable] private sealed class ForestLayout { public ForestSite[] sites; public ForestPath[] paths; public ForestCamp camp; public ForestLake lake; public ForestFence fence; }

        private static ForestLayout plan;
        private static List<(Vector2 a, Vector2 b, float half, bool slab)> planSegments;
        private static Transform forestNature;

        [MenuItem("SOMETHING WAITS/Abrir bosque (Forest_01)", priority = 1)]
        private static void OpenForest()
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) EditorSceneManager.OpenScene(ForestScenePath);
        }

        /// <summary>Solo el bosque, con los prefabs que ya hay.</summary>
        [MenuItem("SOMETHING WAITS/Prototipo/Regenerar solo el bosque")]
        public static void BuildForestOnly()
        {
            LabMaterials.Build();
            LabMaterials.BuildForest();
            catalog = GetOrCreateCatalog();
            SetRef(catalog, "outline", LabMaterials.Asset("ItemOutline", "SOMETHING WAITS/Item Outline"));
            var player = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath);
            var pickup = AssetDatabase.LoadAssetAtPath<GameObject>(PickupPrefabPath);
            if (player == null || pickup == null) throw new System.InvalidOperationException("Faltan los prefabs del jugador o de los objetos.");
            forest = true;
            try { BuildForestScene(player, pickup); }
            finally { forest = false; }
            AssetDatabase.SaveAssets();
            Debug.Log("[PrototypeAssetBuilder] Bosque regenerado.");
        }

        private static void LoadForestPlan()
        {
            plan = JsonUtility.FromJson<ForestLayout>(File.ReadAllText(Path.Combine(Application.dataPath, "../Tools/forest-layout.json")));
            planSegments = new List<(Vector2, Vector2, float, bool)>();
            foreach (var p in plan.paths)
                for (int i = 0; i + 3 < p.points.Length; i += 2)
                    planSegments.Add((new Vector2(p.points[i], p.points[i + 1]), new Vector2(p.points[i + 2], p.points[i + 3]), p.width * 0.5f, p.slab));
        }

        private static ForestSite Site(string name) => plan.sites.First(s => s.name == name);

        private static void BuildForestScene(GameObject playerPrefab, GameObject pickupPrefab)
        {
            LoadForestPlan();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            HorrorProps.ClearReservedBodies();
            labMeshes = MeshContainer("Assets/_Project/Art/Models/Forest.asset");
            SetupForestAtmosphere();
            labStatic = new GameObject("Bosque_Edificios").transform;
            labDynamic = new GameObject("Interactivos").transform;
            forestNature = new GameObject("Bosque").transform;

            BuildForestGround();
            BuildForestShells();
            BuildForestTower();
            Physics.SyncTransforms();
            BuildForestMission(playerPrefab, pickupPrefab, scene);
        }

        // ---------------- Aire y luz ----------------

        private static void SetupForestAtmosphere()
        {
            SetupAtmosphere();
            RenderSettings.ambientSkyColor = new Color(0.400f, 0.490f, 0.610f);
            RenderSettings.ambientEquatorColor = new Color(0.285f, 0.345f, 0.425f);
            RenderSettings.ambientGroundColor = new Color(0.150f, 0.168f, 0.185f);
            RenderSettings.fogColor = LabMaterials.ForestFog;
            RenderSettings.fogDensity = 0.086f; // «como en Silent Hill» y después «un 15 % más» (usuario, 2026-12-24): a 8 m se ve, a 13 m es una sombra y a 18 m, nada
            Object.FindAnyObjectByType<Volume>().sharedProfile = LabPostProcess();

            var moon = new GameObject("Luna").AddComponent<Light>();
            moon.type = LightType.Directional;
            moon.transform.rotation = Quaternion.LookRotation(-LabMaterials.MoonDirection);
            moon.color = new Color(0.58f, 0.72f, 1f);
            moon.intensity = 4.2f; // «un poco más de luz» (usuario, 2026-12-24)
            moon.shadows = LightShadows.Soft;
            moon.shadowStrength = 0.86f;

            // Cúpula del cielo: el sombreador la pega a la cámara, así que su tamaño solo sirve para que no la descarten.
            var dome = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            dome.name = "Cielo";
            Object.DestroyImmediate(dome.GetComponent<Collider>());
            dome.transform.localScale = Vector3.one * 400f;
            var sky = dome.GetComponent<MeshRenderer>();
            sky.sharedMaterial = M.NightSky;
            sky.shadowCastingMode = ShadowCastingMode.Off;
            sky.receiveShadows = false;

            var ambience = new GameObject("Ambiente");
            ambience.AddComponent<AudioSource>().playOnAwake = false;
            ambience.AddComponent<AmbientAudio>();
            new GameObject("Latido").AddComponent<HeartbeatAudio>();
            new GameObject("Musica").AddComponent<TensionMusic>();
            new GameObject("Sombras").AddComponent<LampShadows>();
            BuildAirDust();
            BuildFogBanks();
            BuildRain();
            BuildFalseScares();
        }

        /// <summary>Bancos de niebla que cruzan despacio alrededor de quien mira; dentro de las cabañas no entran.</summary>
        private static void BuildFogBanks()
        {
            var go = new GameObject("Bancos_de_niebla");
            var system = go.AddComponent<ParticleSystem>();
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = system.main;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.loop = main.prewarm = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(11f, 17f);
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(6f, 11f);
            main.startRotation = new ParticleSystem.MinMaxCurve(-0.35f, 0.35f);
            main.startColor = new Color(1f, 1f, 1f, 0.50f);
            main.maxParticles = 46;
            var emission = system.emission;
            emission.rateOverTime = 3.1f;
            var shape = system.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(44f, 2.6f, 44f);
            var wind = system.velocityOverLifetime;
            wind.enabled = true;
            wind.space = ParticleSystemSimulationSpace.World;
            wind.x = new ParticleSystem.MinMaxCurve(0.25f, 0.75f);
            wind.y = new ParticleSystem.MinMaxCurve(-0.02f, 0.05f);
            wind.z = new ParticleSystem.MinMaxCurve(-0.10f, 0.35f);
            Fade(system, 0.3f, 1f, 0.7f);
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.VerticalBillboard;
            renderer.sharedMaterial = M.FogBank;
            renderer.maxParticleSize = 6f;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            var banks = go.AddComponent<FogBanks>();
            SetRooms(banks);
            SetRef(banks, "sea", BuildFogSea());
        }

        /// <summary>Chaparrones: una malla de trazos que el sombreador enrolla alrededor de la cámara.</summary>
        private static void BuildRain()
        {
            const int count = 5200;
            var rng = new System.Random(4242);
            var at = new Vector3[count * 4];
            var seed = new Color[count * 4];
            var uv = new Vector2[count * 4];
            var tri = new int[count * 6];
            for (int i = 0; i < count; i++)
            {
                var c = new Color((float)rng.NextDouble(), (float)rng.NextDouble(), (float)rng.NextDouble(), (i + 0.5f) / count);
                for (int k = 0; k < 4; k++) (seed[i * 4 + k], uv[i * 4 + k]) = (c, new Vector2(k & 1, k >> 1));
                for (int k = 0; k < 6; k++) tri[i * 6 + k] = i * 4 + new[] { 0, 2, 1, 1, 2, 3 }[k];
            }
            var mesh = new Mesh { name = "Lluvia_Trazos", vertices = at, colors = seed, uv = uv, triangles = tri, bounds = new Bounds(Vector3.zero, Vector3.one * 400f) }; // siempre a la vista
            AssetDatabase.AddObjectToAsset(mesh, labMeshes);
            var go = new GameObject("Lluvia");
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var drops = go.AddComponent<MeshRenderer>();
            drops.sharedMaterial = M.RainDrops;
            drops.shadowCastingMode = ShadowCastingMode.Off;
            drops.receiveShadows = false;
            drops.enabled = false;
            var rain = go.AddComponent<ForestRain>();
            SetRef(rain, "drops", drops);
            SetRooms(rain);
        }

        /// <summary>Los edificios donde no entra la niebla ni la lluvia.</summary>
        private static void SetRooms(Object target)
        {
            var so = new SerializedObject(target);
            var rooms = so.FindProperty("rooms");
            rooms.arraySize = plan.sites.Length;
            for (int i = 0; i < plan.sites.Length; i++)
            {
                var s = plan.sites[i];
                rooms.GetArrayElementAtIndex(i).vector4Value = new Vector4(s.x0, s.z0, s.x1, s.z1);
            }
            so.FindProperty("cabin").vector4Value = TowerCabin;
            so.FindProperty("deck").floatValue = TowerDeck;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // ---------------- Terreno ----------------

        private static float Smooth(float a, float b, float v) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(a, b, v));

        /// <summary>Metros desde el borde del sendero más cercano (negativo: dentro).</summary>
        private static float TrailDistance(float x, float z, out bool slab)
        {
            float best = float.MaxValue;
            slab = false;
            var p = new Vector2(x, z);
            foreach (var (a, b, half, hard) in planSegments)
            {
                Vector2 ab = b - a;
                float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
                float d = Vector2.Distance(p, a + ab * t) - half;
                if (d >= best) continue;
                best = d;
                slab = hard;
            }
            return best;
        }

        private static float RectDistance(Rect r, float x, float z)
        {
            float dx = Mathf.Max(r.xMin - x, x - r.xMax), dz = Mathf.Max(r.yMin - z, z - r.yMax);
            return dx > 0f && dz > 0f ? Mathf.Sqrt(dx * dx + dz * dz) : Mathf.Max(dx, dz);
        }

        /// <summary>Distancia al edificio más cercano (negativa: dentro).</summary>
        private static float SiteDistance(float x, float z) => plan.sites.Min(s => RectDistance(s.Rect, x, z));

        /// <summary>1 en la orilla; menos, dentro del agua.</summary>
        private static float LakeRatio(float x, float z)
        {
            float dx = (x - plan.lake.cx) / plan.lake.rx, dz = (z - plan.lake.cz) / plan.lake.rz;
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        /// <summary>Altura del suelo. Cero en edificios, senderos y claros (el reparto y la navegación cuentan con eso); lomas suaves en lo demás.</summary>
        private static float GroundHeight(float x, float z)
        {
            float site = SiteDistance(x, z);
            if (site < 0f) return -0.07f; // debajo de la losa
            float trail = TrailDistance(x, z, out _);
            float lake = LakeRatio(x, z);
            float camp = Vector2.Distance(new Vector2(x, z), new Vector2(plan.camp.cx, plan.camp.cz)) - plan.camp.r;
            float mast = Vector2.Distance(new Vector2(x, z), new Vector2(34f, 9f)) - 3.4f;
            float gate = RectDistance(Rect.MinMaxRect(-6.5f, -47f, 6.5f, -33f), x, z);
            float flat = Mathf.Min(Mathf.Min(site - 0.6f, trail - 0.2f), Mathf.Min(Mathf.Min(camp, TowerDistance(x, z)), Mathf.Min(mast, gate)));

            float hills = Mathf.PerlinNoise(x * 0.055f + 40f, z * 0.055f + 17f) * 2.6f + Mathf.PerlinNoise(x * 0.17f + 5f, z * 0.17f + 71f) * 0.55f - 0.75f;
            float h = Mathf.Max(hills, 0f) * Smooth(0f, 5.5f, flat) * Smooth(1.02f, 1.45f, lake);
            if (lake < 1f) h -= Smooth(0f, 0.34f, 1f - lake) * 1.15f * Smooth(0f, 0.9f, site);

            // Terraplén alrededor del búnker: está medio enterrado.
            float bunker = RectDistance(Site("Bunker").Rect, x, z);
            if (bunker < 3.6f) h = Mathf.Max(h, 2.5f * (1f - Smooth(0f, 3.6f, bunker)) * Smooth(0.2f, 1.6f, trail)) * Smooth(0f, 1.1f, BunkerMouth(x, z));

            // Fuera de la valla el bosque sube: cierra la vista. Por la carretera y tras el teleférico, no.
            var f = plan.fence;
            float outside = Mathf.Max(Mathf.Max(f.x0 - x, x - f.x1), Mathf.Max(f.z0 - z, z - f.z1));
            if (outside > 0f && lake > 1.1f)
            {
                float ravine = Smooth(9f, 5f, Mathf.Abs(x + 21f)) * (z > f.z1 ? 1f : 0f);
                h += outside * 0.42f * Smooth(1.5f, 7f, Mathf.Min(trail, gate)) * (1f - ravine) * Smooth(1.1f, 1.5f, lake);
                h -= ravine * Mathf.Min(outside * 1.4f, 12f);
            }
            return h;
        }

        /// <summary>Metros hasta la boca más cercana del búnker, entre sus dos muretes (0 o menos: dentro).</summary>
        private static float BunkerMouth(float x, float z) =>
            Mathf.Min(RectDistance(Rect.MinMaxRect(35.13f, 20.9f, 37.67f, 24.3f), x, z), RectDistance(Rect.MinMaxRect(22.9f, 28.23f, 26.3f, 30.77f), x, z));

        private static List<float> GridLines(float from, float to, float step, IEnumerable<float> edges)
        {
            // Las caras de los edificios caen siempre en una línea: el terreno no asoma por dentro.
            var fixedLines = edges.SelectMany(e => new[] { e - 0.12f, e + 0.12f }).Where(e => e > from && e < to).OrderBy(e => e).ToList();
            var lines = new List<float>(fixedLines);
            for (float v = from; v <= to + 0.001f; v += step)
                if (!fixedLines.Any(e => Mathf.Abs(e - v) < 0.2f)) lines.Add(v);
            lines.Sort();
            for (int i = lines.Count - 1; i > 0; i--) if (lines[i] - lines[i - 1] < 0.02f) lines.RemoveAt(i);
            return lines;
        }

        private static void BuildForestGround()
        {
            var xs = GridLines(-64f, 63f, 0.8f, plan.sites.SelectMany(s => new[] { s.x0, s.x1 }).Concat(new[] { 35.25f, 37.55f }));
            var zs = GridLines(-60f, 64f, 0.8f, plan.sites.SelectMany(s => new[] { s.z0, s.z1 }).Concat(new[] { 28.35f, 30.65f }));
            var root = new GameObject("Terreno").transform;
            root.SetParent(forestNature, false);
            var height = new float[xs.Count, zs.Count];
            var tint = new Color[xs.Count, zs.Count];
            for (int i = 0; i < xs.Count; i++)
                for (int k = 0; k < zs.Count; k++)
                {
                    float x = xs[i], z = zs[k];
                    height[i, k] = GroundHeight(x, z);
                    float trail = TrailDistance(x, z, out bool slab), lake = LakeRatio(x, z), site = SiteDistance(x, z);
                    float camp = Vector2.Distance(new Vector2(x, z), new Vector2(plan.camp.cx, plan.camp.cz)) - plan.camp.r + 1f;
                    float path = Mathf.Max(1f - Smooth(-0.35f, slab ? 1.2f : 0.75f, trail), Mathf.Max(0.75f * (1f - Smooth(0f, 1.7f, site)), 0.8f * (1f - Smooth(-1f, 1.6f, camp))));
                    float moss = Smooth(0.44f, 0.66f, Mathf.PerlinNoise(x * 0.11f + 9f, z * 0.11f + 33f));
                    float wet = 1f - Smooth(1.0f, 1.16f, lake);
                    tint[i, k] = new Color(Mathf.Max(path, wet * 0.8f), moss, wet, 1f);
                }

            const int size = 26;
            for (int ci = 0; ci < xs.Count - 1; ci += size)
                for (int ck = 0; ck < zs.Count - 1; ck += size)
                {
                    int ni = Mathf.Min(size, xs.Count - 1 - ci), nk = Mathf.Min(size, zs.Count - 1 - ck);
                    var v = new List<Vector3>();
                    var n = new List<Vector3>();
                    var c = new List<Color>();
                    var t = new List<int>();
                    for (int i = 0; i <= ni; i++)
                        for (int k = 0; k <= nk; k++)
                        {
                            int a = ci + i, b = ck + k;
                            v.Add(new Vector3(xs[a], height[a, b], zs[b]));
                            int a0 = Mathf.Max(a - 1, 0), a1 = Mathf.Min(a + 1, xs.Count - 1), b0 = Mathf.Max(b - 1, 0), b1 = Mathf.Min(b + 1, zs.Count - 1);
                            n.Add(new Vector3(-(height[a1, b] - height[a0, b]) / (xs[a1] - xs[a0]), 1f, -(height[a, b1] - height[a, b0]) / (zs[b1] - zs[b0])).normalized);
                            c.Add(tint[a, b]);
                            if (i == ni || k == nk) continue;
                            int q = i * (nk + 1) + k, r = q + nk + 1;
                            t.AddRange(new[] { q, q + 1, r, r, q + 1, r + 1 });
                        }
                    var mesh = new Mesh { name = $"Terreno_{ci / size}_{ck / size}" };
                    mesh.SetVertices(v);
                    mesh.SetNormals(n);
                    mesh.SetColors(c);
                    mesh.SetUVs(0, v.ConvertAll(p => new Vector2(p.x, p.z)));
                    mesh.SetTriangles(t, 0);
                    AssetDatabase.AddObjectToAsset(mesh, labMeshes);
                    var go = new GameObject(mesh.name) { isStatic = true };
                    go.transform.SetParent(root, false);
                    go.AddComponent<MeshFilter>().sharedMesh = mesh;
                    go.AddComponent<MeshRenderer>().sharedMaterial = M.ForestGround;
                    go.AddComponent<MeshCollider>().sharedMesh = mesh;
                    go.AddComponent<LeafLitter>();
                }
            BuildForestLake();
            BuildForestRoad();
            BuildForestFence();
        }

        private static void BuildForestLake()
        {
            var lake = plan.lake;
            var go = new GameObject("Lago");
            go.transform.SetParent(forestNature, false);
            go.transform.position = new Vector3(lake.cx, WaterLevel, lake.cz);
            var verts = new List<Vector3> { Vector3.zero };
            var tris = new List<int>();
            const int n = 72;
            for (int i = 0; i < n; i++)
            {
                float a = i * Mathf.PI * 2f / n;
                verts.Add(new Vector3(Mathf.Cos(a) * lake.rx * 1.02f, 0f, Mathf.Sin(a) * lake.rz * 1.02f));
                tris.AddRange(new[] { 0, 1 + (i + 1) % n, 1 + i });
            }
            var mesh = new Mesh { name = "Lago" };
            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            mesh.SetNormals(Enumerable.Repeat(Vector3.up, verts.Count).ToList());
            mesh.SetUVs(0, verts.ConvertAll(v => new Vector2(v.x, v.z)));
            AssetDatabase.AddObjectToAsset(mesh, labMeshes);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = M.Lake;
            r.shadowCastingMode = ShadowCastingMode.Off;
            SetVector2(go.AddComponent<ScentBreaker>(), "radii", new Vector2(lake.rx * 0.97f, lake.rz * 0.97f)); // vadear la orilla borra el rastro

            // Se puede vadear la orilla; donde ya cubre, no se sigue.
            var stop = new GameObject("Lago_Limite");
            stop.transform.SetParent(forestNature, false);
            var pier = Rect.MinMaxRect(-6.75f, 25.6f, -4.25f, 33.95f);
            const int k = 36;
            for (int i = 0; i < k; i++)
            {
                float a0 = i * Mathf.PI * 2f / k, a1 = (i + 1) * Mathf.PI * 2f / k;
                Vector3 P(float a) => new Vector3(lake.cx + Mathf.Cos(a) * lake.rx * LakeInner, 0f, lake.cz + Mathf.Sin(a) * lake.rz * LakeInner);
                Vector3 p = P(a0), q = P(a1);
                // Por encima del muelle se pasa: ahí el tramo se corta en trocitos y solo queda el que da al agua.
                bool near = pier.Overlaps(Rect.MinMaxRect(Mathf.Min(p.x, q.x) - 0.2f, Mathf.Min(p.z, q.z) - 0.2f, Mathf.Max(p.x, q.x) + 0.2f, Mathf.Max(p.z, q.z) + 0.2f));
                int cuts = near ? 10 : 1;
                for (int c = 0; c < cuts; c++)
                {
                    Vector3 u = Vector3.Lerp(p, q, c / (float)cuts), v = Vector3.Lerp(p, q, (c + 1f) / cuts), mid = (u + v) * 0.5f;
                    if (!near || !pier.Contains(new Vector2(mid.x, mid.z))) Stop(u, v, 0.3f);
                }
            }
            // Y del muelle no se cae nadie donde cubre: sus bordes, solo en la parte que queda dentro.
            var corners = new[] { new Vector3(pier.xMin, 0f, pier.yMin), new Vector3(pier.xMin, 0f, pier.yMax), new Vector3(pier.xMax, 0f, pier.yMax), new Vector3(pier.xMax, 0f, pier.yMin) };
            for (int e = 0; e < 3; e++)
                for (float d = 0f, length = Vector3.Distance(corners[e], corners[e + 1]); d < length; d += 0.4f)
                {
                    Vector3 dir = (corners[e + 1] - corners[e]).normalized, u = corners[e] + dir * d, v = corners[e] + dir * Mathf.Min(length, d + 0.4f), mid = (u + v) * 0.5f;
                    if (LakeRatio(mid.x, mid.z) < LakeInner + 0.05f) Stop(u, v, 0.06f);
                }

            void Stop(Vector3 p, Vector3 q, float thick)
            {
                var side = new GameObject("Tramo").transform;
                side.SetParent(stop.transform, false);
                side.SetPositionAndRotation((p + q) * 0.5f, Quaternion.LookRotation(q - p));
                side.gameObject.layer = 2; // ni la linterna ni la vista de las criaturas chocan con esto
                side.gameObject.AddComponent<BoxCollider>().size = new Vector3(thick, 5f, Vector3.Distance(p, q) + 0.1f);
            }
        }

        /// <summary>Losas de hormigón de la carretera militar: rotas, desniveladas, con hierba entre las juntas (Duga).</summary>
        private static void BuildForestRoad()
        {
            var rng = new System.Random(77);
            float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
            var m = new PropMesh();
            foreach (var p in plan.paths.Where(p => p.slab))
            {
                var q = new List<Vector3>();
                for (int i = 0; i + 1 < p.points.Length; i += 2) q.Add(new Vector3(p.points[i], 0f, p.points[i + 1]));
                float carry = 1.6f;
                for (int i = 0; i + 1 < q.Count; i++)
                {
                    Vector3 dir = (q[i + 1] - q[i]).normalized, side = new Vector3(dir.z, 0f, -dir.x);
                    float length = Vector3.Distance(q[i], q[i + 1]);
                    float d = carry;
                    for (; d < length; d += 3.1f)
                    {
                        Vector3 at = q[i] + dir * d;
                        if (SiteDistance(at.x, at.z) < 1.9f) continue;
                        foreach (float s in new[] { -1f, 1f })
                        {
                            if (R(0f, 1f) < 0.10f) continue; // falta la losa
                            float w = p.width * 0.5f - 0.12f;
                            var rot = Quaternion.LookRotation(dir) * Quaternion.Euler(R(-0.35f, 0.35f), R(-1.6f, 1.6f), R(-0.4f, 0.4f));
                            m.Box(M.FloorConcrete, at + side * (s * (w * 0.5f + 0.05f)) + Vector3.up * R(-0.080f, -0.066f), new Vector3(w, 0.18f, 2.96f), 0.03f, rot);
                        }
                    }
                    carry = d - length;
                }
            }
            m.Build("Carretera_Losas", forestNature, labMeshes);
        }

        // ---------------- Valla ----------------

        private static void BuildForestFence()
        {
            var f = plan.fence;
            // El lago interrumpe la valla del norte; la estación del teleférico y la puerta también son parte de ella.
            float cut = Mathf.Sqrt(Mathf.Max(0f, 1f - Mathf.Pow((f.z1 - plan.lake.cz) / (plan.lake.rz * LakeInner), 2f))) * plan.lake.rx * LakeInner;
            var m = new PropMesh();
            var go = new GameObject("Valla_Limite");
            go.transform.SetParent(forestNature, false);
            Run(new Vector3(f.x0, 0f, f.z0), new Vector3(-7f, 0f, f.z0));
            Run(new Vector3(7f, 0f, f.z0), new Vector3(f.x1, 0f, f.z0));
            Run(new Vector3(f.x0, 0f, f.z0), new Vector3(f.x0, 0f, f.z1));
            Run(new Vector3(f.x1, 0f, f.z0), new Vector3(f.x1, 0f, f.z1));
            Run(new Vector3(f.x0, 0f, f.z1), new Vector3(plan.lake.cx - cut, 0f, f.z1));
            Run(new Vector3(plan.lake.cx + cut, 0f, f.z1), new Vector3(f.x1, 0f, f.z1));
            // Recinto de llegada, a los dos lados de la puerta.
            Run(new Vector3(-7f, 0f, -47.5f), new Vector3(-7f, 0f, f.z0));
            Run(new Vector3(7f, 0f, -47.5f), new Vector3(7f, 0f, f.z0));
            Run(new Vector3(-7f, 0f, -47.5f), new Vector3(7f, 0f, -47.5f), visible: false); // por donde vinieron: el camión tapa el camino
            Run(new Vector3(-7f, 0f, f.z0), new Vector3(-2.1f, 0f, f.z0));
            Run(new Vector3(2.1f, 0f, f.z0), new Vector3(7f, 0f, f.z0));
            m.Build("Valla", forestNature, labMeshes);

            void Run(Vector3 a, Vector3 b, bool visible = true)
            {
                Vector3 dir = (b - a).normalized;
                float length = Vector3.Distance(a, b);
                int posts = Mathf.Max(1, Mathf.RoundToInt(length / 2.8f));
                float step = length / posts;
                var turn = Quaternion.LookRotation(new Vector3(-dir.z, 0f, dir.x));
                for (int i = 0; i <= posts && visible; i++)
                {
                    Vector3 p = a + dir * (i * step);
                    p.y = GroundHeight(p.x, p.z);
                    float lean = Mathf.PerlinNoise(p.x * 0.7f, p.z * 0.7f + 3f) * 5f - 2.5f;
                    var rot = Quaternion.AngleAxis(lean, dir);
                    m.Cylinder(M.MetalRust, p - Vector3.up * 0.3f, p + rot * (Vector3.up * 2.55f), 0.035f, 8, 0f);
                    m.Cylinder(M.MetalRust, p + rot * (Vector3.up * 2.55f), p + rot * (Vector3.up * 2.55f) + turn * new Vector3(0f, 0.28f, 0.22f), 0.022f, 6, 0f);
                    if (i == posts) continue;
                    Vector3 q = a + dir * ((i + 1) * step);
                    q.y = GroundHeight(q.x, q.z);
                    // La tela sigue el suelo: dos triángulos por vano, vistos por las dos caras (el material no descarta ninguna).
                    m.Quad(M.ChainLink, p, p + Vector3.up * 2.4f, q + Vector3.up * 2.4f, q, i * step, (i + 1) * step, 2.4f);
                    foreach (float h in new[] { 0.10f, 2.40f }) m.Cylinder(M.MetalDark, p + Vector3.up * h, q + Vector3.up * h, 0.012f, 6, 0f);
                    for (int w = 0; w < 3; w++) // espino
                    {
                        Vector3 lift = turn * new Vector3(0f, 0.09f * (w + 1), 0.07f * (w + 1)) + Vector3.up * 2.55f;
                        m.Cylinder(M.MetalRust, p + lift, q + lift, 0.007f, 4, 0f);
                    }
                }
                for (int i = 0; i < posts; i++)
                {
                    Vector3 p = a + dir * ((i + 0.5f) * step);
                    var box = new GameObject("Tramo").transform;
                    box.SetParent(go.transform, false);
                    box.SetPositionAndRotation(new Vector3(p.x, GroundHeight(p.x, p.z) + 1.6f, p.z), Quaternion.LookRotation(dir));
                    box.gameObject.layer = 1; // como el cristal: se ve a través
                    box.gameObject.AddComponent<BoxCollider>().size = new Vector3(0.14f, 4.4f, step + 0.02f);
                }
            }
        }
    }
}
