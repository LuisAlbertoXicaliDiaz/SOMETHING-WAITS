using System.Collections.Generic;
using System.Linq;
using SomethingWaits.Creatures.Core;
using SomethingWaits.Creatures.Tracker;
using SomethingWaits.Inventory;
using SomethingWaits.World;
using Unity.AI.Navigation;
using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using M = SomethingWaits.DebugTools.Editor.LabMaterials;

namespace SomethingWaits.DebugTools.Editor
{
    /// <summary>Fase 2: prefab del Rastreador, rastros, agua, navegación y aparición en el laboratorio.</summary>
    public static partial class PrototypeAssetBuilder
    {
        public const string TrackerPrefabPath = "Assets/_Project/Prefabs/Creatures/Tracker.prefab";
        private const string TrackerDataPath = "Assets/_Project/Data/Creatures/Tracker.asset";
        private const string TrailDataPath = "Assets/_Project/Data/World/TrailSettings.asset";
        private const string LabNavPath = "Assets/_Project/Data/World/NavMesh_Lab.asset";
        private static NavMeshDataInstance bakedNavigation;
        private const float CreatureRadius = 0.36f, CreatureHeight = 1.4f;
        /// <summary>Altura libre mínima para la navegación: cabe en los conductos (1,25 m por dentro), reptando.</summary>
        private const float CrawlClearance = 1.15f;

        private static GameObject BuildTrackerPrefab()
        {
            EnsureFolder("Assets/_Project/Prefabs/Creatures");
            EnsureFolder("Assets/_Project/Data/Creatures");
            var root = new GameObject("Tracker");
            try
            {
                root.AddComponent<NetworkObject>();
                var nt = root.AddComponent<NetworkTransform>();
                nt.AuthorityMode = NetworkTransform.AuthorityModes.Server;
                nt.SyncRotAngleX = nt.SyncRotAngleZ = false;
                nt.SyncScaleX = nt.SyncScaleY = nt.SyncScaleZ = false;
                nt.Interpolate = true;

                var body = root.AddComponent<CapsuleCollider>();
                body.direction = 2;
                body.radius = 0.30f;
                body.height = 1.5f;
                body.center = new Vector3(0f, 0.85f, 0f);
                var rb = root.AddComponent<Rigidbody>();
                rb.isKinematic = true;
                rb.useGravity = false;

                var nav = root.AddComponent<NavMeshAgent>();
                nav.enabled = false;
                nav.radius = CreatureRadius;
                nav.height = CreatureHeight;
                nav.acceleration = 16f;
                nav.angularSpeed = 300f;
                nav.stoppingDistance = 0.2f;
                nav.autoBraking = true;

                TrackerFactory.Build(root.transform, out var bones, out var skin);
                var sense = new GameObject("Senses").transform;
                sense.SetParent(root.transform, false);
                sense.localPosition = new Vector3(0f, 1.15f, 0.55f);

                var agent = root.AddComponent<CreatureAgent>();
                SetRef(agent, "definition", GetOrCreate<TrackerDefinition>(TrackerDataPath));
                SetRef(agent, "senseOrigin", sense);
                root.AddComponent<ThreatPresence>();

                var animator = root.AddComponent<TrackerAnimator>();
                SetRef(animator, "agent", agent);
                SetRef(animator, "root", root.transform);
                SetArray(animator, "bones", bones);

                var voice = root.AddComponent<TrackerVoice>();
                SetRef(voice, "agent", agent);
                SetRef(voice, "animator", animator);
                SetRef(voice, "loop", CreatureAudio(bones[(int)TrackerBone.Head].gameObject, 9f));
                SetRef(voice, "mouth", CreatureAudio(bones[(int)TrackerBone.Head].gameObject, 26f));
                SetRef(voice, "feet", CreatureAudio(root, 10f));

                var scare = root.AddComponent<TrackerJumpscare>();
                SetRef(scare, "agent", agent);
                SetRef(scare, "animator", animator);
                SetRef(scare, "body", skin);
                CreatureModels.Dress("Tracker", root.transform, true);
                return PrefabUtility.SaveAsPrefabAsset(root, TrackerPrefabPath);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static AudioSource CreatureAudio(GameObject go, float reach)
        {
            var a = AddAudio(go);
            a.minDistance = 1.2f;
            a.maxDistance = reach;
            a.dopplerLevel = 0f;
            return a;
        }

        // ---------------- Laboratorio ----------------

        private static void BuildLabCreature(NetworkConsole entry, Vector3[] vents)
        {
            SetRef(new GameObject("TrailService").AddComponent<TrailService>(), "settings", GetOrCreate<TrailSettings>(TrailDataPath));

            var water = new GameObject("Agua").transform;
            if (forest) BuildForestPuddles(water);
            else {
            Puddle(water, "Charco_Pasillo", new Vector3(-0.35f, 0f, -11.4f), new Vector2(1.35f, 1.0f), 3);
            Puddle(water, "Charco_Laboratorio", new Vector3(-10.2f, 0f, 3.4f), new Vector2(1.2f, 1.6f), 7);
            Puddle(water, "Charco_Generador", new Vector3(5.2f, 0f, 5.2f), new Vector2(1.5f, 1.1f), 11);
            Puddle(water, "Charco_Contencion", new Vector3(1.6f, 0f, 20.4f), new Vector2(1.7f, 1.2f), 17);
            Puddle(water, "Charco_Duchas", new Vector3(-17.4f, 0f, -17.0f), new Vector2(1.7f, 1.1f), 23);
            Puddle(water, "Charco_Bombas", new Vector3(24.6f, 0f, -7.8f), new Vector2(1.6f, 1.1f), 29);
            Puddle(water, "Charco_Invernadero", new Vector3(24.8f, 0f, 12.2f), new Vector2(1.8f, 1.0f), 37);
            Puddle(water, "Charco_Muelle", new Vector3(53.4f, 0f, -28.6f), new Vector2(2.2f, 1.4f), 47);
            Puddle(water, "Charco_Deposito", U(12.8f, -10.6f), new Vector2(1.6f, 0.9f), 41);
            Puddle(water, "Charco_Terapia", U(-14.4f, -20.9f), new Vector2(1.5f, 1.2f), 53);
            Puddle(water, "Charco_Celdas", U(-12.4f, -3.0f), new Vector2(1.4f, 0.9f), 59);
            Puddle(water, "Charco_Observacion", U(11.2f, 2.0f), new Vector2(1.3f, 1.1f), 43);
            }

            var go = new GameObject("Criatura");
            var spawner = go.AddComponent<CreatureSpawner>();
            SetRef(spawner, "difficulty", GetOrCreate<MatchDifficultySettings>("Assets/_Project/Data/World/MatchDifficulty.asset"));
            SetRef(spawner, "historySettings", GetOrCreate<CreatureHistorySettings>("Assets/_Project/Data/Creatures/CreatureHistorySettings.asset"));
            SetRef(spawner, "roster", AssetDatabase.LoadAssetAtPath<CreatureRoster>(RosterPath)); // al crear la escena Unity descarga la copia en memoria
            SetRef(spawner, "trigger", entry);
            SetFloat(spawner, "delaySeconds", 25f);
            SetArray(spawner, "spawnPoints", forest ? Points(go.transform, "Aparicion", ForestSpawns) : Points(go.transform, "Aparicion", new Vector3(-17.2f, 0f, -3.4f), new Vector3(13.0f, 0f, -11.6f), new Vector3(12.4f, 0f, 0.4f), new Vector3(27.6f, 0f, -11.6f), new Vector3(-15f, 0f, -11.4f), new Vector3(24.0f, 0f, 6.4f), U(16.0f, -18.5f), U(25.4f, -9.2f), U(12.0f, -8.0f), U(-10.0f, -15.8f), new Vector3(60f, 0f, 15f), new Vector3(39f, 0f, -20f)));
            SetArray(spawner, "ducts", Points(go.transform, "Rejilla", vents));
            SetArray(spawner, "territory", forest ? Points(go.transform, "Ronda", ForestTerritory()) : Points(go.transform, "Ronda",
                new Vector3(0f, 0f, -18.6f), new Vector3(0f, 0f, -8f), new Vector3(0f, 0f, 1.5f), new Vector3(0f, 0f, 10.5f),
                new Vector3(-5f, 0f, -2.6f), new Vector3(-15.6f, 0f, -2.6f), new Vector3(-9.8f, 0f, 7.6f), new Vector3(-16f, 0f, 3.2f), new Vector3(-16f, 0f, 8.0f),
                new Vector3(5.6f, 0f, -5.4f), new Vector3(12.6f, 0f, -9.8f), new Vector3(6.4f, 0f, 2.2f), new Vector3(11.6f, 0f, 4.6f),
                new Vector3(0f, 0f, 17.2f), new Vector3(-7.4f, 0f, 20.6f), new Vector3(9.4f, 0f, 19.6f), new Vector3(13f, 0f, 22.4f),
                new Vector3(-8.2f, 0f, -21.6f), new Vector3(-17.6f, 0f, -21.4f), new Vector3(-9.2f, 0f, -11.6f), new Vector3(-16.4f, 0f, -11.6f),
                new Vector3(18.4f, 0f, -8.6f), new Vector3(27.4f, 0f, -5.0f), new Vector3(18.4f, 0f, 6.4f), new Vector3(26.4f, 0f, 6.8f),
                new Vector3(14.6f, 0f, -19.4f), new Vector3(19.4f, 0f, -17.2f),
                new Vector3(19.0f, 0f, 12.2f), new Vector3(27.8f, 0f, 21.0f), new Vector3(-16.4f, 0f, 14.2f), new Vector3(-15.2f, 0f, 21.0f),
                U(14.6f, -21.4f), U(17.6f, -15.8f), U(22.4f, -21.0f), U(26.8f, -17.0f), U(20.2f, -10.4f), U(20f, -2.0f), U(19.8f, 4.4f), U(16.4f, -10.2f), U(10.6f, -5.8f),
                U(12.4f, 4.2f), U(8.4f, 2.0f), U(25.6f, -5.4f), U(24.4f, -8.8f), U(25.4f, 1.0f), U(28.8f, 1.4f), U(0.5f, 12.6f), U(0.5f, 4.0f), U(-12f, 13.5f),
                // Ala oeste: enlace, pasillo, celdas, terapia y archivo médico.
                U(3.4f, -6.6f), U(-2.4f, -1.0f), U(-2.4f, -11.4f), U(-2.6f, -20.4f), U(-12.6f, -3.6f), U(-6.4f, -4.2f), U(-17.4f, -3.4f), U(-9.6f, -16.0f), U(-14.6f, -20.6f), U(-6.0f, -16.8f), U(-16.6f, -15.4f), U(1.2f, -12.8f), U(1.0f, -19.6f),
                // Muelle y sus dos pasillos.
                new Vector3(33f, 0f, DockPumpsDoorZ), new Vector3(WorkshopSouthDoorX, 0f, -24.5f), new Vector3(28f, 0f, DockWorkshopDoorZ),
                new Vector3(39f, 0f, -12f), new Vector3(45f, 0f, -13f), new Vector3(51f, 0f, -5f), new Vector3(57f, 0f, -13f), new Vector3(63f, 0f, -5f),
                new Vector3(45f, 0f, 3f), new Vector3(57f, 0f, 3f), new Vector3(50f, 0f, -25f), new Vector3(61f, 0f, -27f), new Vector3(50f, 0f, 16f), new Vector3(47f, 0f, 19f),
                // Planta alta ampliada: Muestras y la entreplanta del Muelle.
                U(32.6f, -3.0f), U(32.4f, -10.6f), U(38.8f, 1.0f), U(40.2f, 10.4f), U(37.8f, 9.6f),
                // Bioterio (7 salas y accesos).
                new Vector3(-8f, 0f, 39f), new Vector3(4f, 0f, 39f), new Vector3(14f, 0f, 39f), new Vector3(10f, 0f, 34f), new Vector3(10f, 0f, 44f),
                new Vector3(29f, 0f, 39f), new Vector3(-10f, 0f, 54f), new Vector3(-1f, 0f, 54f),
                new Vector3(10f, 0f, 54f), new Vector3(18f, 0f, 54f), new Vector3(30f, 0f, 50f), new Vector3(30f, 0f, 58f),
                new Vector3(47.5f, 0f, 28f), new Vector3(42f, 0f, 37f),
                // Sótano inundado (planta -1, 6 salas).
                B(-12f, -16f), B(-12f, 2f), B(5f, -15f), B(5f, 3f), B(22f, 0.3f, -17f), B(20f, 4f)));

            foreach (var door in Object.FindObjectsByType<NetworkDoor>())
            {
                var blocker = door.gameObject.AddComponent<DoorNavBlocker>();
                door.GetComponent<NavMeshObstacle>().enabled = false;
                var leaf = door.transform.Find("Hinge/Leaf");
                if (leaf == null) continue;
                var o = leaf.gameObject.AddComponent<NavMeshObstacle>();
                var bounds = leaf.GetComponent<MeshFilter>().sharedMesh.bounds;
                o.shape = NavMeshObstacleShape.Box;
                o.center = new Vector3(bounds.center.x + 0.06f, 1f, 0f);
                o.size = new Vector3(bounds.size.x - 0.12f, 2f, 0.04f);
                o.carving = true;
                o.carveOnlyStationary = true;
                o.carvingTimeToStationary = 0.2f;
                o.enabled = false;
                SetArray(blocker, "openLeaves", new Object[] { o });
            }
            foreach (string leaf in forest ? System.Array.Empty<string>() : new[] { "LeftLeaf", "RightLeaf" }) // el bosque no tiene cabina
            {
                var o = GameObject.Find("Ascensor").transform.Find(leaf).gameObject.AddComponent<NavMeshObstacle>();
                o.shape = NavMeshObstacleShape.Box;
                o.center = new Vector3(0f, 1.15f, 0f);
                o.size = new Vector3(0.95f, 2.3f, 0.1f);
                o.carving = true;
                o.carvingTimeToStationary = 0.2f;
            }
            if (forest) BakeForestNavigation();
            else BakeLabNavigation();
        }

        private static Object[] Points(Transform parent, string name, params Vector3[] positions)
        {
            var result = new Object[positions.Length];
            for (int i = 0; i < positions.Length; i++)
            {
                var t = new GameObject($"{name}_{i + 1}").transform;
                t.SetParent(parent, false);
                t.position = positions[i];
                result[i] = t;
            }
            return result;
        }

        /// <summary>Charco irregular con gotera. Borra el rastro de quien lo pisa.</summary>
        private static void Puddle(Transform parent, string name, Vector3 position, Vector2 radii, int seed)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            const int n = 48;
            var verts = new List<Vector3> { new(0f, 0.007f, 0f) };
            var tris = new List<int>();
            for (int i = 0; i < n; i++)
            {
                float a = i * Mathf.PI * 2f / n;
                float r = 1.02f + 0.16f * Mathf.Sin(a * 3f + seed) + 0.09f * Mathf.Sin(a * 5f + seed * 2.3f) + 0.05f * Mathf.Sin(a * 9f + seed);
                verts.Add(new Vector3(Mathf.Cos(a) * radii.x * r, 0.007f, Mathf.Sin(a) * radii.y * r));
                tris.AddRange(new[] { 0, 1 + (i + 1) % n, 1 + i });
            }
            var mesh = new Mesh { name = name };
            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            mesh.SetNormals(Enumerable.Repeat(Vector3.up, verts.Count).ToList());
            mesh.SetUVs(0, verts.ConvertAll(v => new Vector2(v.x, v.z)));
            AssetDatabase.AddObjectToAsset(mesh, labMeshes);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r2 = go.AddComponent<MeshRenderer>();
            r2.sharedMaterial = M.Water;
            r2.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            SetVector2(go.AddComponent<ScentBreaker>(), "radii", radii);
            var audio = AddAudio(go);
            audio.maxDistance = 9f;
            audio.volume = 0.5f;
            var drip = go.AddComponent<DripAudio>();

            // Gotera: mancha de óxido en el techo, gota que cae y onda al tocar el agua.
            Vector3 under = new Vector3(radii.x * 0.22f, 0f, radii.y * -0.15f);
            var leak = new PropMesh();
            leak.Cylinder(M.Copper, under + Vector3.up * 3.2f, under + Vector3.up * 3.14f, 0.05f, 14);
            leak.Cylinder(M.Copper, under + Vector3.up * 3.14f, under + Vector3.up * 3.09f, 0.022f, 10);
            leak.Build("Fuga", go.transform, labMeshes);
            var bead = new PropMesh();
            bead.Sphere(M.Glass, Vector3.zero, 0.014f, 10);
            var drop = bead.Build("Gota", go.transform, labMeshes, under + Vector3.up * 3.07f, isStatic: false);
            drop.transform.localScale = new Vector3(1f, 2.4f, 1f);
            var ring = new PropMesh();
            ring.Lathe(M.Glass, Vector3.zero, Vector3.up, new[] { new Vector2(1f, 0f), new Vector2(0.94f, 0.02f), new Vector2(0.86f, 0f) }, 40);
            var ripple = ring.Build("Onda", go.transform, labMeshes, under + Vector3.up * 0.010f, isStatic: false);
            foreach (var part in new[] { drop, ripple }) part.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            SetRef(drip, "drop", drop.transform);
            SetRef(drip, "ripple", ripple.transform);
        }

        /// <summary>
        /// Navegación de la criatura a partir de las colisiones. Las puertas no cuentan (se abren o se recortan en juego)
        /// Los conductos agachados entran (usuario, 2026-12-15): la altura libre baja a la de dentro y su interior es la zona «gatear».
        /// </summary>
        private static void BakeLabNavigation()
        {
            Physics.SyncTransforms();
            var ignored = new List<NavMeshBuildMarkup>();
            foreach (var t in Object.FindObjectsByType<NetworkDoor>().Select(d => d.transform)
                .Concat(Object.FindObjectsByType<NetworkPickup>().Select(p => p.transform)).Append(GameObject.Find("Ascensor").transform))
                ignored.Add(new NavMeshBuildMarkup { root = t, ignoreFromBuild = true });
            var sources = new List<NavMeshBuildSource>();
            UnityEngine.AI.NavMeshBuilder.CollectSources(null, ~0, NavMeshCollectGeometry.PhysicsColliders, 0, ignored, sources);
            sources.RemoveAll(s => s.component is Collider c && c.isTrigger);

            var settings = NavMesh.GetSettingsByID(0);
            settings.agentRadius = CreatureRadius;
            settings.agentHeight = CrawlClearance;
            settings.agentClimb = 0.12f;
            settings.agentSlope = 40f;
            settings.overrideVoxelSize = true;
            settings.voxelSize = 0.06f;
            settings.minRegionArea = 0.5f;
            // Los tejados de la planta baja no son suelo.
            foreach (var (x0, x1, z0, z1) in new[] { (-19.9f, 5.9f, -34f, 31f), (5.9f, 12.1f, -13.9f, 31f), (12.1f, 29.9f, -34f, 31f), (29.9f, 38f, -34f, -0.1f), (29.9f, 38f, 10.1f, 31f) })
                sources.Add(new NavMeshBuildSource
                {
                    shape = NavMeshBuildSourceShape.ModifierBox, area = 1, size = new Vector3(x1 - x0, 0.6f, z1 - z0),
                    transform = Matrix4x4.Translate(new Vector3((x0 + x1) * 0.5f, 3.4f, (z0 + z1) * 0.5f)),
                });
            // Muelle: lo que hay por encima de la cabeza (estanterías, grúa, techo de la oficina) no es suelo.
            // La entreplanta y su escalera (x 36…41,4, z -10…13,5) quedan fuera: allí sí se anda por arriba.
            foreach (var (x0, x1, z0, z1, y0, y1) in new[] { (MezzX1 + 0.2f, DockX1, DockZ0, DockZ1, 1.0f, DockHeight + 0.5f),
                // El conducto alto cruza la franja oeste: debajo y al lado no se anda; dentro, sí.
                (DockX0, MezzX1 + 0.2f, DockZ0, DuctSurgeryZ - DuctOuter - 0.1f, 1.0f, DockHeight + 0.5f), (DuctDockX + DuctOuter + 0.1f, MezzX1 + 0.2f, DuctSurgeryZ - DuctOuter - 0.1f, MezzStairZ0 - 0.6f, 1.0f, DockHeight + 0.5f),
                (DockX0, DuctDockX + DuctOuter + 0.1f, DuctSurgeryZ - DuctOuter - 0.1f, MezzStairZ0 - 0.6f, 1.0f, Upper - 0.35f), (DockX0, MezzX1 + 0.2f, MezzZ1 + 0.5f, DockZ1, 1.0f, DockHeight + 0.5f),
                (DockX0, MezzX1 + 0.2f, MezzZ0 - 0.1f, MezzZ1 + 0.5f, Upper + 1.2f, DockHeight + 0.5f), (29.9f, DockX0, DockPumpsDoorZ - 1.2f, DockPumpsDoorZ + 1.2f, 3.0f, 3.8f), (18.8f, DockX0, DockWorkshopDoorZ - 1.2f, -21.8f, 3.0f, 3.8f) })
                sources.Add(new NavMeshBuildSource
                {
                    shape = NavMeshBuildSourceShape.ModifierBox, area = 1, size = new Vector3(x1 - x0, y1 - y0, z1 - z0),
                    transform = Matrix4x4.Translate(new Vector3((x0 + x1) * 0.5f, (y0 + y1) * 0.5f, (z0 + z1) * 0.5f)),
                });
            // Bioterio: techos y partes superiores de las jaulas/pasillos no son pisables.
            foreach (var (x0, x1, z0, z1, y0, y1) in new[] {
                (VivX0 - 0.5f, VivX1 + 0.5f, VivZ0 - 0.5f, VivZ1 + 0.5f, 2.0f, WallHeight + 0.8f),
                (VivCryoDoorX - 1.2f, VivCryoDoorX + 1.2f, 25.8f, VivZ0 + 0.2f, 2.6f, WallHeight + 0.8f),
                (VivGreenDoorX - 1.2f, VivGreenDoorX + 1.2f, 23.8f, VivZ0 + 0.2f, 2.6f, WallHeight + 0.8f),
                (VivX1 - 0.2f, VivDockDoorX + 1.2f, DockZ1 - 0.2f, VivEastDoorZ + 1.2f, 2.6f, WallHeight + 0.8f),
            })
                sources.Add(new NavMeshBuildSource
                {
                    shape = NavMeshBuildSourceShape.ModifierBox, area = 1, size = new Vector3(x1 - x0, y1 - y0, z1 - z0),
                    transform = Matrix4x4.Translate(new Vector3((x0 + x1) * 0.5f, (y0 + y1) * 0.5f, (z0 + z1) * 0.5f)),
                });
            foreach (var crawl in Object.FindObjectsByType<MetalCrawlway>())
            {
                var b = crawl.WorldBounds;
                sources.Add(new NavMeshBuildSource
                {
                    shape = NavMeshBuildSourceShape.ModifierBox, area = MetalCrawlway.NavArea, size = b.size + new Vector3(0f, 0.6f, 0f),
                    transform = Matrix4x4.Translate(b.center),
                });
                // Encima de la chapa no se anda.
                if (b.center.y > Upper)
                    sources.Add(new NavMeshBuildSource
                    {
                        shape = NavMeshBuildSourceShape.ModifierBox, area = 1, size = new Vector3(b.size.x + 0.4f, 0.4f, b.size.z + 0.4f),
                        transform = Matrix4x4.Translate(new Vector3(b.center.x, b.max.y + 0.3f, b.center.z)),
                    });
            }
            var bounds = new Bounds(new Vector3(20f, 1.5f, 15f), new Vector3(96f, 14f, 102f)); // x -28…68, y -5,5…8,5, z -36…66: incluye Sótano, Muelle y Bioterio
            var data = UnityEngine.AI.NavMeshBuilder.BuildNavMeshData(settings, sources, bounds, Vector3.zero, Quaternion.identity);
            data.name = "NavMesh_Lab";
            AssetDatabase.DeleteAsset(LabNavPath);
            AssetDatabase.CreateAsset(data, LabNavPath);
            var surface = new GameObject("Navegacion").AddComponent<NavMeshSurface>();
            surface.navMeshData = data;
            EditorUtility.SetDirty(surface);
            // Fuera del modo de juego la superficie no está activa: se registra a mano mientras se coloca lo demás.
            bakedNavigation = NavMesh.AddNavMeshData(data);
            Debug.Log($"[PrototypeAssetBuilder] Navegación: {sources.Count} obstáculos.");
        }

        /// <summary>Derribo, reanimación, rastro y latido del jugador.</summary>
        private static void AddVitals(GameObject root, Transform eyes, MonoBehaviour animator)
        {
            var vitals = root.AddComponent<Players.PlayerVitals>();
            var rules = GetOrCreate<Players.VitalsSettings>(DataFolder + "/VitalsSettings.asset");
            if (Mathf.Approximately(rules.ProtectedSeconds, 5f)) rules.ProtectedSeconds = 1.5f; // valor de la Fase 2, sin tocar a mano
            EditorUtility.SetDirty(rules);
            SetRef(vitals, "settings", rules);
            SetRef(vitals, "eyes", eyes);
            SetRef(animator, "vitals", vitals);
            var spectator = root.AddComponent<Players.PlayerSpectator>();
            SetRef(spectator, "vitals", vitals);
            SetRef(spectator, "rig", root.GetComponent<Players.PlayerCameraRig>());

            var zone = new GameObject("ReviveZone").AddComponent<BoxCollider>();
            zone.transform.SetParent(root.transform, false);
            zone.isTrigger = true;
            zone.center = new Vector3(0f, 0.35f, -0.25f);
            zone.size = new Vector3(0.9f, 0.7f, 1.9f);
            zone.enabled = false;
            SetRef(root.AddComponent<Players.PlayerRevive>(), "zone", zone);
            root.AddComponent<TrailEmitter>();
            root.AddComponent<Players.PlayerHiding>();
        }
    }
}
