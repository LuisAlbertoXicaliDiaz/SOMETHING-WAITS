using System.Linq;
using System.Collections.Generic;
using SomethingWaits.Inventory;
using SomethingWaits.Missions;
using SomethingWaits.Net;
using SomethingWaits.UI;
using SomethingWaits.World;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using M = SomethingWaits.DebugTools.Editor.LabMaterials;
using P = SomethingWaits.DebugTools.Editor.LabProps;

namespace SomethingWaits.DebugTools.Editor
{
    /// <summary>
    /// Laboratorio (handoff 003 §1.6, zonas A–G; ampliado en la Fase 2 con las alas H–K). Metros; x = este, z = norte.
    /// Entrada → Pasillo → Laboratorio → Generador → Contención → Extracción, con rutas alternativas:
    /// almacén (A↔D↔B), atajo con llave (D↔E) y conducto agachado (A↔C).
    /// </summary>
    public static partial class PrototypeAssetBuilder
    {
        public const string LabScenePath = SceneFolder + "/Lab_01.unity";
        private const float WallHeight = 3.2f;
        private const float WallThickness = 0.3f;
        private const float DoorHeight = 2.2f;
        /// <summary>Hasta dónde suben los muros que se construyen ahora mismo (más en los huecos de escalera).</summary>
        private static float wallTop = WallHeight;

        private static Transform labStatic, labDynamic;
        private static Object labMeshes;

        private readonly struct Opening
        {
            public readonly float Center, Width, Height;
            public readonly bool Frame;
            /// <summary>Alto del antepecho: 0 en puertas; más, en huecos a media pared.</summary>
            public readonly float Sill;
            public Opening(float center, float width, float height = DoorHeight, bool frame = true, float sill = 0f)
            {
                Center = center;
                Width = width;
                Height = height;
                Frame = frame;
                Sill = sill;
            }
        }

        [MenuItem("SOMETHING WAITS/Abrir laboratorio (Lab_01)", priority = 0)]
        private static void OpenLab()
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) EditorSceneManager.OpenScene(LabScenePath);
        }

        /// <summary>Solo el laboratorio, con los prefabs que ya hay: no toca jugadores, criaturas ni las otras escenas.</summary>
        [MenuItem("SOMETHING WAITS/Prototipo/Regenerar solo el laboratorio")]
        public static void BuildLabOnly()
        {
            LabMaterials.Build();
            catalog = GetOrCreateCatalog();
            SetRef(catalog, "outline", LabMaterials.Asset("ItemOutline", "SOMETHING WAITS/Item Outline"));
            var player = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath);
            var pickup = AssetDatabase.LoadAssetAtPath<GameObject>(PickupPrefabPath);
            if (player == null || pickup == null) throw new System.InvalidOperationException("Faltan los prefabs del jugador o de los objetos.");
            BuildLabScene(player, pickup);
            AssetDatabase.SaveAssets();
            Debug.Log("[PrototypeAssetBuilder] Laboratorio regenerado.");
        }

        private static void BuildLabScene(GameObject playerPrefab, GameObject pickupPrefab)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            HorrorProps.ClearReservedBodies();
            labMeshes = MeshContainer("Assets/_Project/Art/Models/Lab.asset");
            SetupLabAtmosphere();
            labStatic = new GameObject("Laboratorio").transform;
            labDynamic = new GameObject("Interactivos").transform;

            BuildShell();

            // ---- Sistemas de los que dependen luces y puertas ----
            var missionGo = new GameObject("Mision");
            missionGo.AddComponent<NetworkObject>();
            var mission = missionGo.AddComponent<LabMission>();
            BuildIncidentReport(missionGo);
            var introAudio = AddAudio(missionGo);
            introAudio.spatialBlend = 0f;
            var introCamera = missionGo.AddComponent<IntroCamera>();
            SetRef(missionGo.AddComponent<IntroSequence>(), "audioSource", introAudio);
            BuildIntroGlimpse(missionGo, introCamera);
            missionGo.AddComponent<EscapeSequence>();
            BuildEscapeSet(missionGo); // D-20: cinemática final

            var generator = BuildLabGenerator(new Vector3(10.5f, 0f, 8.3f));
            var entry = BuildConsole("Consola_Entrada", new Vector3(2.5f, 0f, -24.75f), 0f, "screen_access", "Autorizar entrada", "Entrada autorizada", null);
            var extraction = BuildConsole("Consola_Extraccion", new Vector3(14.0f, 0f, 25.3f), 0f, "screen_lift", "Llamar al ascensor", "Ascensor en camino", null);
            SetString(extraction, "unpoweredPrompt", "Sin respuesta: activa los 3 generadores y analiza la muestra");
            var elevator = BuildElevator(new Vector3(11f, 0f, 26f));

            // ---- Puertas ----
            var gate = SlidingDoor("Puerta_Acceso", new Vector3(-1.2f, 0f, -24f), 0f, 2.4f, 2.4f, null, remote: true);
            LabDoor("Puerta_A-B", new Vector3(-0.7f, 0f, -14f), 0f, 1.4f, -100f);
            LabDoor("Puerta_A-D", new Vector3(3.6f, 0f, -14f), 0f, 1.2f, -100f);
            LabDoor("Puerta_B-C_Sur", new Vector3(-2f, 0f, -2.6f), -90f, 1.2f, -100f);
            LabDoor("Puerta_B-C_Norte", new Vector3(-2f, 0f, 7.4f), -90f, 1.2f, -100f);
            LabDoor("Puerta_B-D", new Vector3(2f, 0f, -6.6f), -90f, 1.2f, 100f);
            LabDoor("Puerta_B-E", new Vector3(2f, 0f, 5.3f), -90f, 1.4f, 100f);
            var shortcut = LabDoor("Puerta_D-E_Llave", new Vector3(8.4f, 0f, -2f), 0f, 1.2f, -100f, locked: true);
            WithKey(shortcut);
            var officeDoor = LabDoor("Puerta_Despacho", new Vector3(-16.1f, 0f, 5f), 0f, 1.2f, -100f, locked: true);
            WithLock(officeDoor, crowbarItem, consume: false);
            SlidingDoor("Puerta_Contencion", new Vector3(-1.2f, 0f, 14f), 0f, 2.4f, 2.5f, mission, remote: false);
            LabDoor("Puerta_F-G", new Vector3(6f, 0f, 19.3f), -90f, 1.4f, 100f);

            SetRef(GameObject.Find("Ambiente").AddComponent<PoweredAmbient>(), "source", mission);
            BuildZoneA();
            BuildZoneB(mission);
            BuildZoneC(mission);
            BuildZoneD(mission);
            BuildZoneE(mission);
            BuildZoneF(mission);
            BuildZoneG(mission, extraction);
            var systems = BuildWings(mission);
            BuildHidingSpots();
            BuildUpperFloor(mission);
            BuildUpperDucts();
            BuildTraces();
            BuildDebris();
            BuildWorkshop(mission);
            BuildSubstation(mission);
            BuildWestWing(mission);
            BuildDock(mission);
            BuildVivarium(mission);
            BuildBasement(mission);
            AttachBilgePanelSparks();
            BuildIdeas010Devices();
            BuildD20Doors();
            BuildNotes();
            BuildPlans();
            var vents = BuildVents();

            // ---- Consolas de generador: el host elige tres por semilla ----
            var candidates = BuildGeneratorCandidates();

            // ---- D-20: muebles que se abren y escáner del vial ----
            SaveDecorativeBodyZones();
            BuildContainers(vents);
            var scanner = BuildScanner(mission);

            // ---- Objetos de la misión variable ----
            var pickups = new GameObject("Objetos").transform;
            var items = new[]
            {
                Pickup(pickups, pickupPrefab, "Fusible", fuseItem, U(25.2f, 0.765f, 6.2f)),
                Pickup(pickups, pickupPrefab, "Llave", keyItem, new Vector3(-6.6f, 0.925f, 3.0f)),
                Pickup(pickups, pickupPrefab, "Desarmador", screwdriverItem, new Vector3(10.8f, 0.925f, -9.0f)),
                Pickup(pickups, pickupPrefab, "Palanca", crowbarItem, new Vector3(-13.4f, 0.925f, -9.8f)),
                Pickup(pickups, pickupPrefab, "TarjetaNegra", blackKeyItem, new Vector3(-15.0f, 0.925f, 19.6f)),
                Pickup(pickups, pickupPrefab, "Credencial", credentialItem, HoundCredentialAt),
                Pickup(pickups, pickupPrefab, "Bateria_Laboratorio", batteryItem, new Vector3(-13.6f, 0.925f, -5.35f)),
                Pickup(pickups, pickupPrefab, "Bateria_Archivo", batteryItem, new Vector3(27.4f, 0.765f, 2.2f)),
                Pickup(pickups, pickupPrefab, "Bateria_Recepcion", batteryItem, U(16.9f, 0.765f, -18.4f)),
                // D-20: el reparto los mete en muebles (las tarjetas de color, el vial, el segundo fusible).
                Pickup(pickups, pickupPrefab, "Fusible_2", fuseItem, new Vector3(10.2f, 0.925f, -9.0f)),
                Pickup(pickups, pickupPrefab, "TarjetaAzul", blueKeyItem, new Vector3(-6.2f, 0.925f, 3.0f)),
                Pickup(pickups, pickupPrefab, "TarjetaVerde", greenKeyItem, new Vector3(-13.0f, 0.925f, -9.8f)),
                Pickup(pickups, pickupPrefab, "TarjetaAmarilla", yellowKeyItem, new Vector3(11.4f, 0.925f, -9.0f)),
                Pickup(pickups, pickupPrefab, "Cizalla", boltCutterItem, new Vector3(-14.0f, 0.925f, -5.35f)),
                Pickup(pickups, pickupPrefab, "Vial", vialItem, new Vector3(-15.4f, 0.925f, 19.6f)),
                Pickup(pickups, pickupPrefab, "Manivela", crankItem, new Vector3(27.0f, 0.765f, 2.2f)),
                Pickup(pickups, pickupPrefab, "NotaCodigo", codeNoteItem, U(16.5f, 0.765f, -18.4f)),
                Pickup(pickups, pickupPrefab, "LlaveCelda", cellKeyItem, new Vector3(-8.0f, 0.925f, -0.4f)),
                Pickup(pickups, pickupPrefab, "Bateria_4", batteryItem, new Vector3(-7.8f, 0.925f, 3.0f)),
                Pickup(pickups, pickupPrefab, "Bateria_5", batteryItem, new Vector3(-12.0f, 0.925f, -0.4f)),
                Pickup(pickups, pickupPrefab, "Bateria_6", batteryItem, new Vector3(-7.4f, 0.925f, 11.4f)),
            };

            SetRef(GameObject.Find("Candado_CeldaDogdi").GetComponent<CellPadlock>(), "guarded", items.First(i => i.InitialRole == MissionItemRole.Credential));

            // ---- Misión ----
            SetRef(mission, "entryConsole", entry);
            SetRef(mission, "entryGate", gate);
            SetRef(mission, "generator", generator);
            SetRef(mission, "extractionConsole", extraction);
            SetArray(mission, "systems", systems);
            SetArray(mission, "generatorCandidates", candidates);
            SetInt(mission, "requiredGenerators", 3);
            SetRef(extraction, "requiredPower", scanner); // la misión y, además, la muestra analizada
            SetRef(mission, "scanner", scanner);
            SetRef(mission, "elevator", elevator);

            BuildLabCreature(entry, vents);
            SetArray(mission, "surprises", BuildLabSurprises()); // antes del reparto: ningún objeto cae encima
            BuildItemScatter(items);
            BuildHoundHome(entry);
            BuildMatchVariations(missionGo);
            // Lanzadardos (fuera del reparto de la misión): en la estantería de Seguridad, donde se empieza.
            Pickup(pickups, pickupPrefab, "Lanzadardos", dartGunItem, new Vector3(-2.63f, 1.08f, -19.72f));
            BuildGuaranteedLoot(pickups, pickupPrefab);
            BuildDecoyScatter(pickupPrefab);
            BuildSupportItemScatter(pickupPrefab);
            BuildLoreNotes();
            bakedNavigation.Remove();
            BuildLabSession(playerPrefab);
            ConfigureStaticOcclusionFlags();

            EditorSceneManager.SaveScene(scene, LabScenePath);
            AssignInSceneNetworkIds(scene);
            EditorSceneManager.SaveScene(scene, LabScenePath);
            BakeStaticOcclusion();
            EditorSceneManager.SaveScene(scene, LabScenePath);
            ShadowMeshBuilder.BuildFor(scene);
            AddSceneToBuildSettings(LabScenePath, first: true);
            AddSceneToBuildSettings(NetworkTestScenePath, first: false);
        }

        private static readonly HashSet<string> StructuralOccluders = new()
        {
            "Muros_Sur", "Muros_Pasillo", "Muros_Laboratorio", "Muros_Este", "Muros_Norte", "Suelos_y_Techos",
            "Muros_Ala_Oeste", "Muros_Ala_Este", "Muros_Criogenia", "Suelos_y_Techos_Alas",
            "Muros_Taller",
            "Muros_Alta_1", "Muros_Alta_2", "Suelos_y_Techos_Alta", "Muros_Subestacion", "Muros_Alta_Oeste", "Suelos_y_Techos_Alta_Oeste",
            "Muros_Muelle", "Pasillos_Muelle",
            "Muros_Bioterio", "Pasillos_Bioterio",
            "Muros_Sotano",
            "Bosque_Muros_Estacion", "Bosque_Muros_Comedor", "Bosque_Muros_Garaje", "Bosque_Muros_Bunker", "Bosque_Muros_Cabanas", "Bosque_Muros_Norte",
        };

        /// <summary>
        /// Solo muros, suelos y techos opacos actúan como oclusores (OccluderStatic); mobiliario, cristales,
        /// rejillas, escaleras y detalles quedan únicamente como OccludeeStatic para no ocultar jamás a través
        /// de cristales, puertas abiertas, huecos ni escondites.
        /// </summary>
        private static void ConfigureStaticOcclusionFlags()
        {
            if (labStatic == null) return;
            foreach (var t in labStatic.GetComponentsInChildren<Transform>(true))
            {
                var go = t.gameObject;
                var flags = GameObjectUtility.GetStaticEditorFlags(go);
                if (flags == 0) continue;
                if (StructuralOccluders.Contains(go.name))
                    flags |= StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic;
                else
                    flags = (flags & ~StaticEditorFlags.OccluderStatic) | StaticEditorFlags.OccludeeStatic;
                GameObjectUtility.SetStaticEditorFlags(go, flags);
            }
        }

        private static void BakeStaticOcclusion()
        {
            StaticOcclusionCulling.Clear();
            StaticOcclusionCulling.smallestOccluder = 2.0f;
            StaticOcclusionCulling.smallestHole = 0.25f;
            StaticOcclusionCulling.backfaceThreshold = 100f;
            if (!StaticOcclusionCulling.Compute())
                Debug.LogWarning("[PrototypeAssetBuilder] No se pudo calcular la oclusión estática (Umbra).");
        }

        private const string BodyZonesAssetPath = "Assets/_Project/Data/World/LabBodyZones.asset";

        private static void SaveDecorativeBodyZones()
        {
            string path = forest ? ForestBodyZonesPath : BodyZonesAssetPath;
            var zones = AssetDatabase.LoadAssetAtPath<DecorativeBodyZones>(path);
            if (zones == null)
            {
                zones = ScriptableObject.CreateInstance<DecorativeBodyZones>();
                AssetDatabase.CreateAsset(zones, path);
            }
            zones.SetBodies(HorrorProps.ReservedBodies);
            EditorUtility.SetDirty(zones);
        }

        // ---------------- Estructura ----------------

        private static void BuildShell()
        {
            var lab = M.WallLab;
            var con = M.WallConcrete;

            var m = new PropMesh();
            Wall(m, true, -32f, -4f, 4f, con, con);
            Wall(m, false, -4f, -32f, -24f, con, con);
            Wall(m, false, 4f, -32f, -24f, con, con);
            Wall(m, true, -24f, -6f, 6f, con, lab, new Opening(0f, 2.4f, 2.4f));
            Wall(m, false, -6f, -24f, -14f, lab, lab, new Opening(-22.4f, 1.2f));
            wallTop = Upper;
            Wall(m, false, 6f, -24f, -14f, lab, con, new Opening(-22.7f, 1.2f));
            wallTop = WallHeight;
            Wall(m, true, -14f, -6f, 6f, lab, lab, new Opening(-4f, 1.4f, 1.25f), new Opening(0f, 1.4f), new Opening(4.2f, 1.2f));
            wallTop = Upper;
            Wall(m, true, -14f, 6f, 16f, con, con, new Opening(13.7f, 1.2f));
            wallTop = WallHeight;
            m.Build("Muros_Sur", labStatic, labMeshes);

            m = new PropMesh();
            Wall(m, false, -2f, -14f, 14f, lab, lab, new Opening(-2f, 1.2f), new Opening(8f, 1.2f));
            Wall(m, false, 2f, -14f, 14f, lab, con, new Opening(-6f, 1.2f), new Opening(6f, 1.4f));
            m.Build("Muros_Pasillo", labStatic, labMeshes);

            m = new PropMesh();
            Wall(m, true, -6f, -20f, -2f, lab, lab, new Opening(-10.75f, 1.2f), new Opening(-4f, 1.4f, 1.25f));
            Wall(m, true, 12f, -20f, -2f, lab, con, new Opening(-16.9f, 1.2f));
            Wall(m, false, -20f, -6f, 12f, con, lab);
            m.Build("Muros_Laboratorio", labStatic, labMeshes);

            m = new PropMesh();
            Wall(m, true, -2f, 2f, 16f, con, con, new Opening(9f, 1.2f));
            Wall(m, true, 10f, 2f, 16f, con, con);
            Wall(m, false, 16f, -14f, 10f, con, con, new Opening(-8.95f, 1.2f), new Opening(6.5f, 1.4f));
            m.Build("Muros_Este", labStatic, labMeshes);

            m = new PropMesh();
            Wall(m, true, 14f, -12f, 16f, con, con, new Opening(0f, 2.4f, 2.5f));
            Wall(m, true, 26f, -12f, 16f, con, con, new Opening(11f, 1.9f, 2.3f));
            Wall(m, false, -12f, 14f, 26f, con, con, new Opening(20f, 2.0f, 2.3f));
            Wall(m, false, 6f, 14f, 26f, con, con, new Opening(20f, 1.4f));
            Wall(m, false, 16f, 14f, 26f, con, con, new Opening(20f, 2.0f, 2.3f));
            m.Build("Muros_Norte", labStatic, labMeshes);

            BuildWingShell();
            BuildUpperShell();
            BuildWorkshopShell();
            BuildDockShell();
            BuildVivariumShell();
            BuildBasementShell();
            BuildSubstationShell();

            // Conducto de mantenimiento (agachado): A ↔ C.
            m = new PropMesh();
            m.Solid(M.MetalBare, new Vector3(-4.76f, 0.63f, -10f), new Vector3(0.12f, 1.26f, 8f), 0f);
            m.Solid(M.MetalBare, new Vector3(-3.24f, 0.63f, -10f), new Vector3(0.12f, 1.26f, 8f), 0f);
            m.Solid(M.MetalBare, new Vector3(-4f, 1.31f, -10f), new Vector3(1.64f, 0.12f, 8f), 0f);
            for (float z = -13.4f; z < -6f; z += 1.2f)
            {
                foreach (float x in new[] { -4.69f, -3.31f }) m.Box(M.MetalGrey, new Vector3(x, 0.62f, z), new Vector3(0.03f, 1.24f, 0.08f), 0.005f);
                m.Box(M.MetalGrey, new Vector3(-4f, 1.235f, z), new Vector3(1.4f, 0.03f, 0.08f), 0.005f);
            }
            m.Cylinder(M.Rubber, new Vector3(-4.62f, 1.1f, -14f), new Vector3(-4.62f, 1.1f, -6f), 0.03f, 10, 0f);
            m.Cylinder(M.Copper, new Vector3(-4.62f, 1.0f, -14f), new Vector3(-4.62f, 1.0f, -6f), 0.022f, 10, 0f);
            m.Build("Conducto", labStatic, labMeshes);

            // Suelos y techos.
            m = new PropMesh();
            Slab(m, -4f, 4f, -32f, -24f, M.FloorConcrete, M.WallConcrete);
            Slab(m, -6f, 6f, -24f, -14f, M.FloorTile, M.Ceiling);
            Slab(m, -2f, 2f, -14f, 14f, M.FloorTile, M.Ceiling);
            Slab(m, -20f, -2f, -6f, 12f, M.FloorTile, M.Ceiling);
            Slab(m, 2f, 16f, -14f, -2f, M.FloorConcrete, M.WallConcrete);
            Slab(m, 2f, 16f, -2f, 10f, M.FloorConcrete, M.WallConcrete);
            Slab(m, -12f, 6f, 14f, 26f, M.FloorConcrete, M.WallConcrete);
            Slab(m, 6f, 16f, 14f, 26f, M.FloorConcrete, M.WallConcrete);
            m.Solid(M.Grate, new Vector3(-4f, -0.1f, -10f), new Vector3(1.6f, 0.2f, 8f), 0f);
            m.Build("Suelos_y_Techos", labStatic, labMeshes);
        }

        private static void Slab(PropMesh m, float x0, float x1, float z0, float z1, Material floor, Material ceiling)
        {
            var size = new Vector3(x1 - x0, 0.2f, z1 - z0);
            float x = (x0 + x1) * 0.5f, z = (z0 + z1) * 0.5f;
            m.Solid(floor, new Vector3(x, -0.1f, z), size, 0f);
            m.Solid(ceiling, new Vector3(x, WallHeight + 0.1f, z), size, 0f);
        }

        /// <summary>Muro con huecos. Cada cara tiene su material: <paramref name="neg"/> mira a -Z/-X y <paramref name="pos"/> a +Z/+X.</summary>
        private static void Wall(PropMesh m, bool alongX, float at, float from, float to, Material neg, Material pos, params Opening[] openings)
        {
            float start = from;
            foreach (var o in openings)
            {
                float a = o.Center - o.Width * 0.5f, b = o.Center + o.Width * 0.5f;
                Piece(start, a, 0f, wallTop);
                Piece(a, b, 0f, o.Sill);
                Piece(a, b, o.Height, wallTop);
                if (o.Frame)
                {
                    const float f = 0.07f;
                    Frame(a + f * 0.5f - 0.02f, o.Height * 0.5f, f, o.Height);
                    Frame(b - f * 0.5f + 0.02f, o.Height * 0.5f, f, o.Height);
                    Frame(o.Center, o.Height + f * 0.5f - 0.03f, o.Width + 0.10f, f);
                }
                start = b;
            }
            Piece(start, to, 0f, wallTop);

            void Piece(float a, float b, float y0, float y1)
            {
                if (b - a < 0.01f || y1 - y0 < 0.01f) return;
                float c = (a + b) * 0.5f, y = (y0 + y1) * 0.5f, q = WallThickness * 0.25f, h = WallThickness * 0.5f;
                m.Box(neg, alongX ? new Vector3(c, y, at - q) : new Vector3(at - q, y, c), alongX ? new Vector3(b - a, y1 - y0, h) : new Vector3(h, y1 - y0, b - a), 0f);
                m.Box(pos, alongX ? new Vector3(c, y, at + q) : new Vector3(at + q, y, c), alongX ? new Vector3(b - a, y1 - y0, h) : new Vector3(h, y1 - y0, b - a), 0f);
                m.Collider(alongX ? new Vector3(c, y, at) : new Vector3(at, y, c), alongX ? new Vector3(b - a, y1 - y0, WallThickness) : new Vector3(WallThickness, y1 - y0, b - a));
            }

            void Frame(float c, float y, float w, float h) =>
                m.Box(M.MetalDark, alongX ? new Vector3(c, y, at) : new Vector3(at, y, c), alongX ? new Vector3(w, h, WallThickness + 0.06f) : new Vector3(WallThickness + 0.06f, h, w), 0.012f);
        }

        // ---------------- Zonas ----------------

        private static void BuildZoneA()
        {
            // Esclusa de aparición.
            var m = new PropMesh();
            P.Locker(m.At(new Vector3(-3.55f, 0f, -28.6f), -90f), 4);
            m.At(new Vector3(3.45f, 0f, -29.6f), 90f);
            m.Solid(M.MetalBare, new Vector3(0f, 0.45f, 0f), new Vector3(1.9f, 0.05f, 0.42f), 0.01f);
            foreach (float x in new[] { -0.8f, 0.8f }) m.Box(M.MetalDark, new Vector3(x, 0.22f, 0f), new Vector3(0.05f, 0.44f, 0.36f), 0.006f);
            m.At(Vector3.zero);
            P.Extinguisher(m.At(new Vector3(-2.2f, 0f, -24.15f)));
            m.At(Vector3.zero);
            FloorStripe(m, 0f, -24.5f, 2.4f, 0.3f);
            m.Pipe(M.MetalGrey, 0.06f, new Vector3(-3.7f, 2.95f, -31.8f), new Vector3(-3.7f, 2.95f, -24.2f));
            m.Pipe(M.MetalRed, 0.04f, new Vector3(-3.5f, 2.98f, -31.8f), new Vector3(-3.5f, 2.98f, -24.2f));
            P.Duct(m, new Vector3(2.9f, 2.92f, -31.8f), new Vector3(2.9f, 2.92f, -24.2f));
            Poster(m, "poster_ruido", new Vector3(3.84f, 1.65f, -26.6f), Vector3.left);
            Poster(m, "poster_rastro", new Vector3(3.84f, 1.65f, -25.8f), Vector3.left);
            Sign(m, "entrada", new Vector3(0f, 2.80f, -24.17f), Vector3.back);

            // Seguridad.
            P.Desk(m.At(new Vector3(-3.2f, 0f, -19.4f), 0f), 2.6f);
            P.Monitor(m.At(new Vector3(-3.75f, 0f, -19.15f), 180f), 0.765f, "screen_log");
            P.Papers(m.At(new Vector3(-2.5f, 0f, -19.2f)), 0.765f, 3);
            P.Chair(m.At(new Vector3(-3.4f, 0f, -18.2f), 200f));
            P.Locker(m.At(new Vector3(-5.55f, 0f, -16.2f), -90f), 3);
            P.Extinguisher(m.At(new Vector3(5.85f, 0f, -16.2f), 90f));
            // Arco de control.
            m.At(Vector3.zero);
            foreach (float x in new[] { -0.75f, 0.75f }) m.Solid(M.MetalGrey, new Vector3(x, 1.12f, -21.4f), new Vector3(0.16f, 2.24f, 0.62f), 0.03f);
            m.Solid(M.MetalGrey, new Vector3(0f, 2.33f, -21.4f), new Vector3(1.66f, 0.22f, 0.62f), 0.03f);
            m.Box(M.GlowAmber, new Vector3(0f, 2.33f, -21.72f), new Vector3(0.5f, 0.03f, 0.01f), 0f);
            FloorStripe(m, 0f, -21.4f, 1.3f, 0.62f);
            foreach (float x in new[] { 1.3f, 2.5f, 3.7f }) m.Solid(M.MetalBare, new Vector3(x, 0.5f, -21.4f), new Vector3(0.05f, 1.0f, 0.05f), 0.01f);
            m.Cylinder(M.MetalBare, new Vector3(0.83f, 0.98f, -21.4f), new Vector3(5.8f, 0.98f, -21.4f), 0.022f, 12);
            m.Cylinder(M.MetalBare, new Vector3(0.83f, 0.55f, -21.4f), new Vector3(5.8f, 0.55f, -21.4f), 0.018f, 12);
            m.Collider(new Vector3(3.3f, 0.5f, -21.4f), new Vector3(5.1f, 1.0f, 0.08f));
            P.Gurney(m.At(new Vector3(4.9f, 0f, -18.6f), 82f));
            // Rejilla del conducto, arrancada.
            m.At(Vector3.zero);
            m.Box(M.MetalDark, new Vector3(-4.35f, 0.03f, -15.2f), new Vector3(1.3f, 0.03f, 1.1f), 0.006f, Quaternion.Euler(0f, 24f, 2f));
            for (int i = 0; i < 9; i++) m.Box(M.MetalBare, new Vector3(-4.35f, 0.05f, -15.2f) + Quaternion.Euler(0f, 24f, 0f) * new Vector3(0f, 0f, -0.44f + i * 0.11f), new Vector3(1.2f, 0.02f, 0.03f), 0.002f, Quaternion.Euler(0f, 24f, 2f));
            Sign(m, "pasillo", new Vector3(0f, 2.62f, -14.17f), Vector3.back);
            Sign(m, "almacen", new Vector3(4.2f, 2.62f, -14.17f), Vector3.back);
            Sign(m, "entrada", new Vector3(0f, 2.80f, -23.83f), Vector3.forward);
            Poster(m, "poster_contencion", new Vector3(2.15f, 1.65f, -14.16f), Vector3.back);
            Poster(m, "poster_rastro", new Vector3(-2.0f, 1.65f, -14.16f), Vector3.back);
            P.CableTray(m, new Vector3(-4.8f, 2.95f, -23.8f), new Vector3(-4.8f, 2.95f, -14.2f));
            m.Build("Zona_A", labStatic, labMeshes);

            BuildMirror(labStatic);
            var cold = new Color(0.82f, 0.92f, 1f);
            CeilingLamp("Luz_Esclusa_1", new Vector3(0f, WallHeight, -29.6f), 90f, null, cold, 7f, shadows: false);
            CeilingLamp("Luz_Esclusa_2", new Vector3(0f, WallHeight, -26.2f), 90f, null, cold, 7f, shadows: true);
            CeilingLamp("Luz_A_1", new Vector3(-2.6f, WallHeight, -19.6f), 90f, null, cold, 6f, shadows: true, flicker: 0.42f);
            EmergencyLight("Emergencia_A", new Vector3(5.82f, 2.5f, -20.2f), Vector3.left, null);
        }

        private static void BuildZoneB(MonoBehaviour generator)
        {
            var m = new PropMesh();
            P.Gurney(m.At(new Vector3(1.35f, 0f, -10.4f), 88f));
            P.Extinguisher(m.At(new Vector3(-1.85f, 0f, -8.2f), -90f));
            P.Locker(m.At(new Vector3(1.58f, 0f, 0.8f), 90f), 3);
            m.At(new Vector3(-1.58f, 0f, 3.2f), -90f);
            m.Solid(M.MetalBare, new Vector3(0f, 0.45f, 0f), new Vector3(1.7f, 0.05f, 0.42f), 0.01f);
            foreach (float x in new[] { -0.7f, 0.7f }) m.Box(M.MetalDark, new Vector3(x, 0.22f, 0f), new Vector3(0.05f, 0.44f, 0.36f), 0.006f);
            P.Papers(m.At(new Vector3(-0.6f, 0f, -4.6f)), 0f, 11, 0.7f);
            P.Papers(m.At(new Vector3(0.5f, 0f, 10.4f)), 0f, 12, 0.6f);
            P.Barrel(m.At(new Vector3(1.5f, 0f, 12.6f)), M.MetalYellow);
            P.Barrel(m.At(new Vector3(-1.5f, 0f, 12.9f)), M.MetalRed);
            m.At(Vector3.zero);
            P.CableTray(m, new Vector3(1.35f, 2.95f, -13.8f), new Vector3(1.35f, 2.95f, 13.8f));
            P.Duct(m, new Vector3(-1.45f, 2.92f, -13.8f), new Vector3(-1.45f, 2.92f, 13.8f));
            m.Pipe(M.MetalRed, 0.04f, new Vector3(0.95f, 3.0f, -13.8f), new Vector3(0.95f, 3.0f, 13.8f));
            Sign(m, "laboratorio", new Vector3(-1.83f, 2.55f, -2f), Vector3.right);
            Sign(m, "laboratorio", new Vector3(-1.83f, 2.55f, 8f), Vector3.right);
            Sign(m, "almacen", new Vector3(1.83f, 2.55f, -6f), Vector3.left);
            Sign(m, "generador", new Vector3(1.83f, 2.55f, 6f), Vector3.left);
            Sign(m, "contencion", new Vector3(0f, 2.82f, 13.83f), Vector3.back);
            Poster(m, "poster_ruido", new Vector3(-1.84f, 1.65f, -5.4f), Vector3.right);
            Poster(m, "poster_contencion", new Vector3(1.84f, 1.65f, 9.8f), Vector3.left);
            FloorStripe(m, 0f, 13.5f, 2.4f, 0.4f);
            m.Build("Zona_B", labStatic, labMeshes);

            var cold = new Color(0.80f, 0.92f, 1f);
            for (int i = 0; i < 5; i++)
                CeilingLamp($"Luz_B_{i + 1}", new Vector3(0f, WallHeight, -11.4f + i * 5.6f), 0f, generator, cold, 6f, shadows: i % 2 == 0, flicker: i == 1 ? 0.45f : 0f, angle: 125f);
            EmergencyLight("Emergencia_B_1", new Vector3(1.82f, 2.35f, -9f), Vector3.left, generator);
            EmergencyLight("Emergencia_B_2", new Vector3(-1.82f, 2.35f, 1.2f), Vector3.right, generator);
            EmergencyLight("Emergencia_B_3", new Vector3(1.82f, 2.35f, 11.6f), Vector3.left, generator);
            StatusLight("Estado_Contencion", new Vector3(1.45f, 1.5f, 13.82f), generator);
        }

        private static void BuildZoneC(MonoBehaviour generator)
        {
            var m = new PropMesh();
            // Islas centrales.
            P.Bench(m.At(new Vector3(-7.0f, 0f, 2.6f), 0f), 3.0f, sink: true);
            P.Bench(m.At(new Vector3(-7.0f, 0f, 3.36f), 180f), 3.0f);
            P.Microscope(m.At(new Vector3(-7.9f, 0f, 2.6f)), 0.925f);
            P.Glassware(m.At(new Vector3(-7.1f, 0f, 3.4f), 180f), 0.925f, 5);
            P.TubeRack(m.At(new Vector3(-8.1f, 0f, 3.4f), 12f), 0.925f);
            P.Bench(m.At(new Vector3(-12.6f, 0f, -0.4f), 0f), 3.0f);
            P.Bench(m.At(new Vector3(-12.6f, 0f, 0.36f), 180f), 3.0f, sink: true);
            P.Monitor(m.At(new Vector3(-12.2f, 0f, -0.4f)), 0.925f, "screen_wave");
            P.Glassware(m.At(new Vector3(-13.4f, 0f, 0.4f), 180f), 0.925f, 9);
            P.Papers(m.At(new Vector3(-13.6f, 0f, -0.4f)), 0.925f, 21);
            P.Stool(m.At(new Vector3(-7.8f, 0f, 1.75f)));
            P.Stool(m.At(new Vector3(-12.3f, 0f, -1.4f)));
            P.Stool(m.At(new Vector3(-5.9f, 0f, 4.4f)));
            // Pared sur.
            P.FumeHood(m.At(new Vector3(-17.6f, 0f, -5.45f), 180f));
            P.Bench(m.At(new Vector3(-13.6f, 0f, -5.45f), 180f), 4.2f, sink: true);
            P.TubeRack(m.At(new Vector3(-12.4f, 0f, -5.4f), 180f), 0.925f);
            P.Microscope(m.At(new Vector3(-14.8f, 0f, -5.4f), 170f), 0.925f);
            P.Bench(m.At(new Vector3(-8.3f, 0f, -5.45f), 180f), 3.4f);
            P.Monitor(m.At(new Vector3(-8.3f, 0f, -5.45f), 180f), 0.925f, "screen_log");
            P.Glassware(m.At(new Vector3(-9.3f, 0f, -5.4f), 180f), 0.925f, 14);
            // Pared oeste: tanques de especímenes.
            P.SpecimenTank(m.At(new Vector3(-18.9f, 0f, -2.4f), 0f), broken: false);
            P.SpecimenTank(m.At(new Vector3(-18.9f, 0f, 0.2f), 40f), broken: true);
            P.SpecimenTank(m.At(new Vector3(-18.9f, 0f, 2.8f), -30f), broken: false, hair: true);
            // Pared norte, junto al despacho.
            P.Shelf(m.At(new Vector3(-10.9f, 0f, 11.5f)), 2.6f, 31);
            P.Bench(m.At(new Vector3(-7.4f, 0f, 11.4f)), 3.4f);
            P.Monitor(m.At(new Vector3(-7.9f, 0f, 11.4f)), 0.925f, "screen_wave");
            P.Papers(m.At(new Vector3(-6.6f, 0f, 11.3f)), 0.925f, 41);
            P.Locker(m.At(new Vector3(-3.6f, 0f, 11.55f)), 4);
            P.Gurney(m.At(new Vector3(-4.6f, 0f, 1.0f), 100f));

            // Despacho acristalado (x -20…-13, z 5…12): guarda el fusible.
            m.At(Vector3.zero);
            GlassWall(m, true, 5f, -20f, -13f, new Opening(-15.5f, 1.2f));
            GlassWall(m, false, -13f, 5f, 12f);
            P.Desk(m.At(new Vector3(-18.4f, 0f, 10.1f), 180f), 2.4f);
            P.Monitor(m.At(new Vector3(-17.8f, 0f, 9.95f), 0f), 0.765f, "screen_log");
            P.Chair(m.At(new Vector3(-18.1f, 0f, 8.9f), 10f));
            P.Papers(m.At(new Vector3(-18.6f, 0f, 9.4f)), 0f, 52, 0.5f);
            P.Shelf(m.At(new Vector3(-14.6f, 0f, 11.5f)), 2.4f, 62);
            P.Locker(m.At(new Vector3(-19.55f, 0f, 6.5f), -90f), 2);

            m.At(Vector3.zero);
            P.Duct(m, new Vector3(-19.7f, 2.92f, 4.2f), new Vector3(-2.3f, 2.92f, 4.2f), 0.6f, 0.4f);
            P.CableTray(m, new Vector3(-10f, 2.95f, -5.8f), new Vector3(-10f, 2.95f, 11.8f));
            Sign(m, "pasillo", new Vector3(-2.17f, 2.55f, -2f), Vector3.left);
            Sign(m, "pasillo", new Vector3(-2.17f, 2.55f, 8f), Vector3.left);
            Poster(m, "poster_contencion", new Vector3(-2.16f, 1.65f, 4.6f), Vector3.left);
            Poster(m, "poster_rastro", new Vector3(-19.84f, 1.8f, 4.3f), Vector3.right);
            P.Vent(m, new Vector3(-15f, 3.185f, -2f), Vector3.down, 0.6f, 0.6f);
            P.Vent(m, new Vector3(-5f, 3.185f, 8.6f), Vector3.down, 0.6f, 0.6f);
            m.Build("Zona_C", labStatic, labMeshes);

            var cold = new Color(0.80f, 0.94f, 1f);
            var spots = new[] { new Vector3(-5.6f, 0f, -2.6f), new Vector3(-12.6f, 0f, -2.8f), new Vector3(-6.8f, 0f, 6.0f), new Vector3(-12.2f, 0f, 2.2f), new Vector3(-17.4f, 0f, 1.6f) };
            for (int i = 0; i < spots.Length; i++)
                CeilingLamp($"Luz_C_{i + 1}", spots[i] + Vector3.up * WallHeight, 90f, generator, cold, 7.5f, shadows: i is 0 or 2 or 3, flicker: i == 1 ? 0.35f : 0f);
            CeilingLamp("Luz_Despacho", new Vector3(-16.6f, WallHeight, 8.8f), 90f, generator, new Color(1f, 0.86f, 0.66f), 7f, shadows: true);
            EmergencyLight("Emergencia_C_1", new Vector3(-2.18f, 2.45f, 0.4f), Vector3.left, generator);
            EmergencyLight("Emergencia_C_2", new Vector3(-11.9f, 2.45f, 11.82f), Vector3.back, generator);
            // Los tanques tienen batería propia: brillan siempre.
            PointGlow("Brillo_Tanque_1", new Vector3(-18.9f, 1.4f, -2.4f), new Color(0.25f, 1f, 0.55f), 2.6f, 5f);
            PointGlow("Brillo_Tanque_2", new Vector3(-18.9f, 1.4f, 2.8f), new Color(0.25f, 1f, 0.55f), 2.6f, 5f);
            // Una lámpara de mesa encendida señala el despacho.
            PointGlow("Brillo_Despacho", new Vector3(-18.9f, 1.35f, 9.8f), new Color(0.45f, 0.95f, 1f), 1.5f, 4f);
            PointGlow("Brillo_Pantalla_C", new Vector3(-12.2f, 1.3f, -0.9f), new Color(0.35f, 1f, 0.6f), 0.9f, 3f);
        }

        private static void BuildZoneD(MonoBehaviour generator)
        {
            var m = new PropMesh();
            P.Shelf(m.At(new Vector3(8.2f, 0f, -11.9f), 90f), 3.2f, 101);
            P.Shelf(m.At(new Vector3(8.8f, 0f, -11.9f), -90f), 3.2f, 102);
            P.Shelf(m.At(new Vector3(11.9f, 0f, -11.9f), 90f), 3.2f, 103);
            P.Shelf(m.At(new Vector3(15.5f, 0f, -11.6f), 90f), 3.6f, 104);
            P.Shelf(m.At(new Vector3(12.6f, 0f, -2.5f)), 3.2f, 105);
            P.Crate(m.At(new Vector3(13.2f, 0f, -8.0f), 8f), 0.9f);
            P.Crate(m.At(new Vector3(14.6f, 0f, -7.5f), -14f), 1.1f);
            P.Crate(m.At(new Vector3(14.5f, 0f, -7.5f), 6f), 0.7f, 1.1f);
            P.Crate(m.At(new Vector3(14.9f, 0f, -5.4f), 20f), 0.9f);
            P.Crate(m.At(new Vector3(2.9f, 0f, -3.0f), 4f), 1.1f);
            P.Crate(m.At(new Vector3(4.1f, 0f, -2.8f), -6f), 0.8f);
            P.Crate(m.At(new Vector3(2.9f, 0f, -3.0f), 25f), 0.7f, 1.1f);
            foreach (var (x, z, k) in new[] { (6.9f, -5.1f, 0), (7.5f, -5.5f, 1), (7.1f, -5.8f, 2) })
                P.Barrel(m.At(new Vector3(x, 0f, z), k * 40f), k == 0 ? M.MetalYellow : k == 1 ? M.MetalTeal : M.MetalRed);
            m.At(Vector3.zero);
            P.Duct(m, new Vector3(3.2f, 2.9f, -13.8f), new Vector3(3.2f, 2.9f, -2.2f));
            m.Pipe(M.MetalGrey, 0.07f, new Vector3(2.4f, 2.8f, -8.4f), new Vector3(15.7f, 2.8f, -8.4f));
            m.Pipe(M.Copper, 0.035f, new Vector3(2.4f, 2.95f, -8.15f), new Vector3(15.7f, 2.95f, -8.15f));
            Sign(m, "pasillo", new Vector3(2.17f, 2.55f, -6f), Vector3.right);
            Sign(m, "entrada", new Vector3(4.2f, 2.62f, -13.83f), Vector3.forward);
            Sign(m, "generador", new Vector3(9f, 2.62f, -2.17f), Vector3.back);
            m.Build("Zona_D", labStatic, labMeshes);

            BuildNoisePanel(labDynamic, new Vector3(15.8f, 1.4f, -4.0f));
            var panel = GameObject.Find("Panel_Metalico").transform;
            panel.rotation = Quaternion.Euler(0f, 90f, 0f);
            panel.Find("Plate").GetComponent<Renderer>().sharedMaterial = M.MetalGrey;

            var sw = BuildLabSwitch("Interruptor_Almacen", new Vector3(2.16f, 1.35f, -7.2f), -90f, generator);
            var warm = new Color(1f, 0.84f, 0.62f);
            CeilingLamp("Luz_D_1", new Vector3(5.4f, WallHeight, -9.6f), 90f, sw, warm, 7f, shadows: true);
            CeilingLamp("Luz_D_2", new Vector3(10.2f, WallHeight, -5.2f), 90f, sw, warm, 7f, shadows: false);
            CeilingLamp("Luz_D_3", new Vector3(13.6f, WallHeight, -11.2f), 0f, sw, warm, 6f, shadows: false, flicker: 0.4f);
            EmergencyLight("Emergencia_D", new Vector3(8.0f, 2.6f, -2.18f), Vector3.back, generator);
        }

        private static void BuildZoneE(MonoBehaviour generator)
        {
            var m = new PropMesh();
            P.ElectricalPanel(m.At(new Vector3(4.2f, 0f, 9.85f)), 1.45f);
            P.ElectricalPanel(m.At(new Vector3(5.2f, 0f, 9.85f)), 1.45f);
            P.ElectricalPanel(m.At(new Vector3(15.85f, 0f, 4.6f), 90f), 1.45f);
            P.Barrel(m.At(new Vector3(14.9f, 0f, 8.9f)), M.MetalRed);
            P.Barrel(m.At(new Vector3(14.3f, 0f, 9.3f), 30f), M.MetalRed);
            P.Barrel(m.At(new Vector3(15.3f, 0f, 8.2f), 70f), M.MetalYellow);
            P.Crate(m.At(new Vector3(14.9f, 0f, -0.9f), 9f), 1.0f);
            P.Crate(m.At(new Vector3(13.7f, 0f, -1.1f), -5f), 0.8f);
            P.Bench(m.At(new Vector3(5.0f, 0f, -1.4f), 180f), 2.6f);
            P.Papers(m.At(new Vector3(4.6f, 0f, -1.4f)), 0.925f, 71);
            m.At(Vector3.zero);
            // Depósito de combustible y tuberías.
            m.Cylinder(M.MetalGrey, new Vector3(13.0f, 1.0f, 2.2f), new Vector3(15.4f, 1.0f, 2.2f), 0.62f, 34, 0.12f);
            foreach (float x in new[] { 13.5f, 14.9f }) m.Box(M.MetalDark, new Vector3(x, 0.25f, 2.2f), new Vector3(0.14f, 0.5f, 1.1f), 0.02f);
            m.Collider(new Vector3(14.2f, 0.8f, 2.2f), new Vector3(2.4f, 1.6f, 1.24f));
            m.Pipe(M.Copper, 0.04f, new Vector3(14.2f, 1.6f, 2.2f), new Vector3(14.2f, 2.7f, 2.2f), new Vector3(14.2f, 2.7f, 8.3f), new Vector3(12.2f, 2.7f, 8.3f), new Vector3(12.2f, 1.3f, 8.3f));
            m.Pipe(M.MetalGrey, 0.09f, new Vector3(2.4f, 2.75f, 1.8f), new Vector3(15.7f, 2.75f, 1.8f));
            m.Pipe(M.MetalRed, 0.05f, new Vector3(2.4f, 2.95f, 2.1f), new Vector3(15.7f, 2.95f, 2.1f));
            P.CableTray(m, new Vector3(4.7f, 2.95f, -1.8f), new Vector3(4.7f, 2.95f, 9.8f));
            // Zona de seguridad pintada alrededor del generador.
            FloorStripe(m, 10.5f, 6.75f, 3.6f, 0.16f);
            FloorStripe(m, 8.62f, 8.2f, 0.16f, 2.9f);
            FloorStripe(m, 12.38f, 8.2f, 0.16f, 2.9f);
            Sign(m, "pasillo", new Vector3(2.17f, 2.55f, 6f), Vector3.right);
            Sign(m, "almacen", new Vector3(9f, 2.62f, -1.83f), Vector3.forward);
            Sign(m, "generador", new Vector3(10.5f, 2.55f, 9.83f), Vector3.back);
            Poster(m, "poster_tension", new Vector3(7.4f, 1.7f, 9.84f), Vector3.back);
            m.Build("Zona_E", labStatic, labMeshes);

            var warm = new Color(1f, 0.82f, 0.58f);
            CeilingLamp("Luz_E_1", new Vector3(7.0f, WallHeight, 5.2f), 90f, generator, warm, 8f, shadows: true);
            CeilingLamp("Luz_E_2", new Vector3(12.2f, WallHeight, 5.4f), 90f, generator, warm, 8f, shadows: true);
            CeilingLamp("Luz_E_3", new Vector3(8.2f, WallHeight, 0.2f), 90f, generator, warm, 6f, shadows: false);
            EmergencyLight("Emergencia_E", new Vector3(9.4f, 2.4f, 9.82f), Vector3.back, generator);
            EmergencyLight("Emergencia_E_2", new Vector3(2.18f, 2.45f, 3.6f), Vector3.right, generator);
        }

        private static void BuildZoneF(MonoBehaviour generator)
        {
            var m = new PropMesh();
            P.Cell(m.At(new Vector3(-9.9f, 0f, 24.45f)), 3.4f, 2.7f, open: false);
            P.Cell(m.At(new Vector3(-6.0f, 0f, 24.45f)), 3.4f, 2.7f, open: true);
            P.Cell(m.At(new Vector3(-2.1f, 0f, 24.45f)), 3.4f, 2.7f, open: false);
            P.SpecimenTank(m.At(new Vector3(-10.6f, 0f, 15.6f), 20f), broken: true);
            P.SpecimenTank(m.At(new Vector3(-8.6f, 0f, 15.4f), 160f), broken: false, hair: true);
            P.Desk(m.At(new Vector3(-4.6f, 0f, 18.6f), 180f), 2.6f);
            P.Monitor(m.At(new Vector3(-5.1f, 0f, 18.45f), 0f), 0.765f, "screen_wave");
            P.Monitor(m.At(new Vector3(-4.2f, 0f, 18.45f), 0f), 0.765f, "screen_log");
            P.Chair(m.At(new Vector3(-4.0f, 0f, 17.0f), -120f));
            P.Gurney(m.At(new Vector3(2.9f, 0f, 24.6f), 12f));
            P.Locker(m.At(new Vector3(4.6f, 0f, 14.45f), 180f), 4);
            P.Papers(m.At(new Vector3(-6f, 0f, 22.0f)), 0f, 81, 0.8f);
            m.At(Vector3.zero);
            // Arañazos: cristales y restos junto a la celda abierta.
            for (int i = 0; i < 10; i++)
                m.Box(M.Glass, new Vector3(-6.6f + i * 37 % 11 * 0.13f, 0.008f, 22.3f + i * 53 % 7 * 0.11f), new Vector3(0.14f, 0.008f, 0.09f), 0f, Quaternion.Euler(0f, i * 41f, 0f));
            P.Duct(m, new Vector3(-11.8f, 2.9f, 20.2f), new Vector3(5.8f, 2.9f, 20.2f), 0.6f, 0.4f);
            m.Pipe(M.MetalRed, 0.05f, new Vector3(-11.8f, 2.95f, 21.0f), new Vector3(5.8f, 2.95f, 21.0f));
            P.CableTray(m, new Vector3(-11.8f, 2.95f, 17.0f), new Vector3(5.8f, 2.95f, 17.0f));
            FloorStripe(m, 0f, 14.5f, 2.4f, 0.4f);
            FloorStripe(m, -6f, 22.7f, 11.4f, 0.16f);
            FloorStripe(m, 5.5f, 20f, 0.4f, 1.4f);
            Sign(m, "extraccion", new Vector3(5.83f, 2.55f, 20f), Vector3.left);
            Sign(m, "pasillo", new Vector3(0f, 2.82f, 14.17f), Vector3.forward);
            Poster(m, "poster_contencion", new Vector3(5.84f, 1.7f, 17.8f), Vector3.left);
            Poster(m, "poster_contencion", new Vector3(-2.2f, 1.7f, 14.16f), Vector3.forward);
            m.Build("Zona_F", labStatic, labMeshes);

            var sick = new Color(0.72f, 1f, 0.86f);
            CeilingLamp("Luz_F_1", new Vector3(0.6f, WallHeight, 17.6f), 90f, generator, sick, 6f, shadows: true);
            CeilingLamp("Luz_F_2", new Vector3(-6.0f, WallHeight, 18.4f), 90f, generator, sick, 5f, shadows: true, flicker: 0.5f);
            CeilingLamp("Luz_F_3", new Vector3(2.8f, WallHeight, 22.6f), 0f, generator, sick, 5f, shadows: false);
            foreach (float x in new[] { -9.9f, -6.0f, -2.1f }) PointGlow($"Brillo_Celda_{x:0}", new Vector3(x, 2.35f, 23.9f), new Color(1f, 0.22f, 0.12f), 2.4f, 4.5f);
            PointGlow("Brillo_Tanque_F", new Vector3(-8.6f, 1.4f, 15.4f), new Color(0.25f, 1f, 0.55f), 2.4f, 4.5f);
            EmergencyLight("Emergencia_F", new Vector3(-11.82f, 2.5f, 17.9f), Vector3.right, null);
        }

        private static void BuildZoneG(MonoBehaviour generator, NetworkConsole extraction)
        {
            var m = new PropMesh();
            P.Crate(m.At(new Vector3(7.2f, 0f, 24.9f), 5f), 1.1f);
            P.Crate(m.At(new Vector3(7.3f, 0f, 24.9f), -12f), 0.8f, 1.1f);
            P.Crate(m.At(new Vector3(7.0f, 0f, 23.5f), 17f), 0.9f);
            P.Crate(m.At(new Vector3(15.1f, 0f, 15.0f), -9f), 1.1f);
            P.Crate(m.At(new Vector3(13.8f, 0f, 14.9f), 4f), 0.9f);
            P.Barrel(m.At(new Vector3(15.3f, 0f, 16.6f)), M.MetalYellow);
            P.Barrel(m.At(new Vector3(15.4f, 0f, 17.3f), 50f), M.MetalTeal);
            P.Locker(m.At(new Vector3(9.4f, 0f, 14.45f), 180f), 3);
            P.Extinguisher(m.At(new Vector3(15.85f, 0f, 22.0f), 90f));
            m.At(Vector3.zero);
            // Barandillas que guían al ascensor.
            foreach (float x in new[] { 9.3f, 12.7f })
            {
                foreach (float z in new[] { 22.2f, 23.6f, 25.0f }) m.Box(M.MetalYellow, new Vector3(x, 0.5f, z), new Vector3(0.06f, 1.0f, 0.06f), 0.01f);
                m.Cylinder(M.MetalYellow, new Vector3(x, 0.98f, 22.2f), new Vector3(x, 0.98f, 25.0f), 0.026f, 12);
                m.Cylinder(M.MetalYellow, new Vector3(x, 0.55f, 22.2f), new Vector3(x, 0.55f, 25.0f), 0.022f, 12);
                m.Collider(new Vector3(x, 0.5f, 23.6f), new Vector3(0.08f, 1.02f, 2.9f));
            }
            m.Box(M.Grate, new Vector3(11f, 0.004f, 24.0f), new Vector3(3.2f, 0.008f, 3.6f), 0f);
            FloorStripe(m, 11f, 25.65f, 2.2f, 0.3f);
            P.Duct(m, new Vector3(6.3f, 2.9f, 16.4f), new Vector3(15.7f, 2.9f, 16.4f), 0.6f, 0.4f);
            m.Pipe(M.MetalGrey, 0.09f, new Vector3(15.6f, 0.1f, 18.6f), new Vector3(15.6f, 2.8f, 18.6f), new Vector3(6.3f, 2.8f, 18.6f));
            P.CableTray(m, new Vector3(14.9f, 2.95f, 14.2f), new Vector3(14.9f, 2.95f, 25.8f));
            Sign(m, "extraccion", new Vector3(11f, 2.72f, 25.83f), Vector3.back);
            Sign(m, "contencion", new Vector3(6.17f, 2.55f, 20f), Vector3.right);
            Poster(m, "poster_ruido", new Vector3(8.3f, 1.7f, 25.84f), Vector3.back);
            m.Build("Zona_G", labStatic, labMeshes);

            var cold = new Color(0.84f, 0.93f, 1f);
            CeilingLamp("Luz_G_1", new Vector3(8.6f, WallHeight, 20.2f), 0f, generator, cold, 7f, shadows: true);
            CeilingLamp("Luz_G_2", new Vector3(11f, WallHeight, 22.6f), 90f, generator, cold, 7f, shadows: true);
            CeilingLamp("Luz_G_3", new Vector3(13.2f, WallHeight, 17.6f), 90f, generator, cold, 5f, shadows: false, flicker: 0.4f);
            EmergencyLight("Emergencia_G", new Vector3(15.82f, 2.5f, 24.2f), Vector3.left, null);
            StatusLight("Estado_Ascensor", new Vector3(12.35f, 2.0f, 25.82f), extraction);
        }

        // ---------------- Piezas pequeñas ----------------

        private static void FloorStripe(PropMesh m, float x, float z, float w, float d) => m.Box(M.Hazard, new Vector3(x, 0.003f, z), new Vector3(w, 0.006f, d), 0f);

        private static void Sign(PropMesh m, string name, Vector3 position, Vector3 normal)
        {
            m.At(Vector3.zero);
            m.Box(M.MetalDark, position, Mathf.Abs(normal.x) > 0.5f ? new Vector3(0.03f, 0.29f, 1.08f) : new Vector3(1.08f, 0.29f, 0.03f), 0.006f);
            m.Panel(M.Image("sign_" + name), position + normal * 0.017f, normal, new Vector2(1.02f, 0.255f));
        }

        private static void Poster(PropMesh m, string name, Vector3 position, Vector3 normal) => m.Panel(M.Image(name), position, normal, new Vector2(0.48f, 0.60f));

        /// <summary>Tabique bajo con cristal encima.</summary>
        private static void GlassWall(PropMesh m, bool alongX, float at, float from, float to, params Opening[] openings)
        {
            float start = from;
            foreach (var o in openings)
            {
                Segment(start, o.Center - o.Width * 0.5f);
                // Dintel acristalado y marco.
                Bar((o.Center - o.Width * 0.5f + o.Center + o.Width * 0.5f) * 0.5f, (o.Height + WallHeight) * 0.5f, o.Width, WallHeight - o.Height, 0.04f, M.MetalGrey, true);
                Bar(o.Center - o.Width * 0.5f - 0.03f, 1.6f, 0.08f, WallHeight, 0.14f, M.MetalDark, true);
                Bar(o.Center + o.Width * 0.5f + 0.03f, 1.6f, 0.08f, WallHeight, 0.14f, M.MetalDark, true);
                start = o.Center + o.Width * 0.5f;
            }
            Segment(start, to);

            void Segment(float a, float b)
            {
                float c = (a + b) * 0.5f, w = b - a;
                Bar(c, 0.5f, w, 1.0f, 0.12f, M.MetalGrey, false);
                Bar(c, 1.02f, w, 0.06f, 0.18f, M.MetalDark, false);
                Bar(c, 2.06f, w, 2.0f, 0.025f, M.Glass, false);
                Bar(c, 3.12f, w, 0.16f, 0.14f, M.MetalDark, false);
                int n = Mathf.Max(1, Mathf.RoundToInt(w / 1.75f));
                for (int i = 0; i <= n; i++) Bar(a + w * i / n, 2.06f, 0.06f, 2.0f, 0.10f, M.MetalDark, false);
                // Antepecho opaco y cristal por separado: la vista pasa solo por el cristal.
                m.Collider(alongX ? new Vector3(c, 0.5f, at) : new Vector3(at, 0.5f, c), alongX ? new Vector3(w, 1.0f, 0.12f) : new Vector3(0.12f, 1.0f, w));
                float top = WallHeight - 1.0f;
                m.GlassCollider(alongX ? new Vector3(c, 1.0f + top * 0.5f, at) : new Vector3(at, 1.0f + top * 0.5f, c), alongX ? new Vector3(w, top, 0.12f) : new Vector3(0.12f, top, w));
            }

            void Bar(float c, float y, float w, float h, float d, Material mat, bool solid)
            {
                var center = alongX ? new Vector3(c, y, at) : new Vector3(at, y, c);
                var size = alongX ? new Vector3(w, h, d) : new Vector3(d, h, w);
                m.Box(mat, center, size, 0.008f);
                if (solid) m.Collider(center, size);
            }
        }

        private static NetworkPickup Pickup(Transform parent, GameObject prefab, string name, ItemDefinition item, Vector3 position)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            go.name = "Objeto_" + name;
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            SetRef(go.GetComponent<NetworkPickup>(), "initialItem", item);
            return go.GetComponent<NetworkPickup>();
        }

        // ---------------- Luces ----------------

        /// <summary>Luminaria de techo con dos tubos. Sin fuente: encendida siempre.</summary>
        private static void CeilingLamp(string name, Vector3 ceiling, float yaw, MonoBehaviour source, Color color, float intensity, bool shadows, float flicker = 0f, float angle = 146f, float range = 8f)
        {
            var m = new PropMesh();
            m.Box(M.MetalWhite, new Vector3(0f, -0.04f, 0f), new Vector3(1.30f, 0.08f, 0.30f), 0.012f);
            m.Box(M.MetalDark, new Vector3(0f, -0.085f, 0f), new Vector3(1.24f, 0.012f, 0.24f), 0.002f);
            foreach (float x in new[] { -0.63f, 0.63f }) m.Box(M.MetalWhite, new Vector3(x, -0.095f, 0f), new Vector3(0.03f, 0.05f, 0.28f), 0.004f);
            var root = m.Build(name, labStatic, labMeshes, ceiling, yaw);

            var tubes = new PropMesh();
            foreach (float z in new[] { -0.06f, 0.06f }) tubes.Cylinder(M.TubeOn, new Vector3(-0.60f, -0.108f, z), new Vector3(0.60f, -0.108f, z), 0.016f, 12, 0f);
            var tube = tubes.Build("Tubos", root.transform, labMeshes, isStatic: false);
            var renderer = tube.GetComponent<Renderer>();
            renderer.shadowCastingMode = ShadowCastingMode.Off;

            var light = new GameObject("Foco").AddComponent<Light>();
            light.transform.SetParent(root.transform, false);
            light.transform.localPosition = new Vector3(0f, -0.16f, 0f);
            light.transform.rotation = Quaternion.LookRotation(Vector3.down, Vector3.forward);
            light.type = LightType.Spot;
            light.spotAngle = angle;
            light.innerSpotAngle = angle * 0.55f;
            light.range = range;
            light.intensity = intensity * (forest ? 1.3f : 2.4f); // en el bosque, lámparas flojas: la linterna sigue haciendo falta (usuario, 2026-12-24)
            light.color = color;
            light.shadows = shadows ? LightShadows.Soft : LightShadows.None;
            light.shadowStrength = 0.92f;

            var tubeColor = new Color(color.r * 2.8f, color.g * 2.8f, color.b * 2.8f);
            if (source != null)
            {
                light.enabled = false;
                var powered = root.AddComponent<PoweredLights>();
                SetRef(powered, "source", source);
                SetArray(powered, "lights", new Object[] { light });
                SetArray(powered, "indicators", flicker > 0f ? new Object[0] : new Object[] { renderer });
                SetColor(powered, "onColor", tubeColor);
                SetColor(powered, "offColor", new Color(0.10f, 0.105f, 0.10f));
            }
            if (flicker > 0f || source == null) // las que no dependen de la energía también ceden ante lo que haya cerca
            {
                var f = root.AddComponent<FlickerLight>();
                SetRef(f, "target", light);
                SetRef(f, "tube", renderer);
                SetColor(f, "tubeColor", tubeColor);
                SetFloat(f, "instability", flicker);
                if (flicker > 0f) SetRef(f, "sparks", BuildSparks(root.transform));
            }
        }

        /// <summary>Chispas que caen del tubo: solo se emiten a ráfagas desde <see cref="FlickerLight"/>.</summary>
        private static ParticleSystem BuildSparks(Transform lamp)
        {
            var go = new GameObject("Chispas");
            go.transform.SetParent(lamp, false);
            go.transform.localPosition = new Vector3(0f, -0.12f, 0f);
            var system = go.AddComponent<ParticleSystem>();
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = system.main;
            main.playOnAwake = false;
            main.loop = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.9f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.6f, 2.4f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.012f, 0.03f);
            main.gravityModifier = 1.1f;
            main.maxParticles = 80;
            var emission = system.emission;
            emission.enabled = false;
            var shape = system.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(1.1f, 0.02f, 0.12f);
            shape.randomDirectionAmount = 1f;
            var collision = system.collision;
            collision.enabled = true;
            collision.type = ParticleSystemCollisionType.World;
            collision.bounce = 0.35f;
            collision.lifetimeLoss = 0.35f;
            collision.collidesWith = 1; // solo la capa por defecto: suelo y paredes
            var fade = system.colorOverLifetime;
            fade.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(1f, 0.45f, 0.15f), 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.8f, 0.6f), new GradientAlphaKey(0f, 1f) });
            fade.color = gradient;
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = M.Spark;
            renderer.renderMode = ParticleSystemRenderMode.Stretch;
            renderer.velocityScale = 0.04f;
            renderer.lengthScale = 1.5f;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return system;
        }

        /// <summary>Piloto de emergencia rojo. Con fuente: se apaga al volver la energía.</summary>
        private static void EmergencyLight(string name, Vector3 position, Vector3 normal, MonoBehaviour offWhenPowered, float intensity = 2.2f, float range = 6.5f, Transform parent = null)
        {
            var m = new PropMesh();
            var rot = Quaternion.LookRotation(normal);
            m.Box(M.MetalDark, Vector3.zero, new Vector3(0.26f, 0.16f, 0.06f), 0.015f, rot);
            var root = m.Build(name, parent != null ? parent : labStatic, labMeshes, position);
            var bulb = new PropMesh();
            bulb.Box(M.GlowRed, normal * 0.045f, new Vector3(0.20f, 0.10f, 0.05f), 0.02f, rot);
            var lens = bulb.Build("Piloto", root.transform, labMeshes, isStatic: false).GetComponent<Renderer>();
            lens.shadowCastingMode = ShadowCastingMode.Off;
            var light = PointLight(root.transform, normal * 0.35f, new Color(1f, 0.16f, 0.08f), intensity * (forest ? 0.45f : 1f), range * (forest ? 0.68f : 1f));
            if (offWhenPowered == null) return;
            var powered = root.AddComponent<PoweredLights>();
            SetRef(powered, "source", offWhenPowered);
            SetBool(powered, "invert", true);
            SetArray(powered, "lights", new Object[] { light });
            SetArray(powered, "indicators", new Object[] { lens });
            SetColor(powered, "onColor", new Color(4.5f, 0.35f, 0.2f));
            SetColor(powered, "offColor", new Color(0.14f, 0.02f, 0.02f));
        }

        /// <summary>Testigo rojo/verde junto a una puerta o un ascensor.</summary>
        private static void StatusLight(string name, Vector3 position, MonoBehaviour source, float yaw = 0f)
        {
            var m = new PropMesh();
            m.Box(M.MetalDark, Vector3.zero, new Vector3(0.14f, 0.24f, 0.05f), 0.01f);
            var root = m.Build(name, labStatic, labMeshes, position, yaw);
            var lamp = new PropMesh();
            lamp.Cylinder(M.GlowRed, new Vector3(0f, 0.03f, -0.02f), new Vector3(0f, 0.03f, -0.045f), 0.04f, 20, 0.008f);
            var lens = lamp.Build("Testigo", root.transform, labMeshes, isStatic: false).GetComponent<Renderer>();
            lens.shadowCastingMode = ShadowCastingMode.Off;
            var powered = root.AddComponent<PoweredLights>();
            SetRef(powered, "source", source);
            SetArray(powered, "lights", new Object[0]);
            SetArray(powered, "indicators", new Object[] { lens });
            SetColor(powered, "onColor", new Color(0.3f, 3.6f, 1.1f));
            SetColor(powered, "offColor", new Color(4.5f, 0.35f, 0.2f));
        }

        private static void PointGlow(string name, Vector3 position, Color color, float intensity, float range, Transform parent = null)
        {
            var light = PointLight(parent != null ? parent : labStatic, position, color, intensity, range);
            light.name = name;
        }

        private static Light PointLight(Transform parent, Vector3 position, Color color, float intensity, float range)
        {
            var light = new GameObject("Luz").AddComponent<Light>();
            light.transform.SetParent(parent, false);
            light.transform.localPosition = position;
            light.type = LightType.Point;
            light.color = color;
            light.intensity = intensity;
            light.range = range;
            light.shadows = LightShadows.None;
            return light;
        }

        // ---------------- Interactivos ----------------

        private static GameObject Interactive(string name, Vector3 position, float yaw, out AudioSource audio)
        {
            var root = new GameObject(name);
            root.transform.SetParent(labDynamic, false);
            root.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            root.AddComponent<NetworkObject>();
            audio = AddAudio(root);
            return root;
        }

        private static NetworkDoor LabDoor(string name, Vector3 hingePos, float yaw, float width, float openAngle, bool locked = false, Material paint = null, Material light = null)
        {
            var root = Interactive(name, hingePos, yaw, out var audio);
            var hinge = new GameObject("Hinge").transform;
            hinge.SetParent(root.transform, false);
            hinge.localPosition = new Vector3(0.05f, 0f, 0f);
            float w = width - 0.10f, h = DoorHeight - 0.05f;
            paint ??= locked ? M.MetalRed : M.MetalTeal;
            light ??= M.GlowRed;

            var m = new PropMesh();
            m.Solid(paint, new Vector3(w * 0.5f, h * 0.5f + 0.01f, 0f), new Vector3(w, h, 0.055f), 0.01f);
            foreach (float s in new[] { -1f, 1f })
            {
                float z = s * 0.030f;
                m.Box(M.MetalBare, new Vector3(w * 0.5f, 0.16f, z), new Vector3(w - 0.08f, 0.24f, 0.008f), 0.002f);
                m.Box(M.MetalDark, new Vector3(w * 0.5f, 1.58f, z), new Vector3(w * 0.46f, 0.62f, 0.012f), 0.004f);
                m.Box(M.Visor, new Vector3(w * 0.5f, 1.58f, z + s * 0.004f), new Vector3(w * 0.38f, 0.54f, 0.010f), 0.002f);
                m.Box(M.MetalDark, new Vector3(w - 0.12f, 1.02f, z), new Vector3(0.07f, 0.22f, 0.014f), 0.004f);
                m.Cylinder(M.MetalBare, new Vector3(w - 0.12f, 1.04f, z), new Vector3(w - 0.12f, 1.04f, z + s * 0.055f), 0.012f, 12);
                m.Box(M.MetalBare, new Vector3(w - 0.17f, 1.04f, z + s * 0.055f), new Vector3(0.14f, 0.022f, 0.020f), 0.007f);
                if (locked) m.Box(light, new Vector3(w - 0.12f, 0.95f, z + s * 0.008f), new Vector3(0.03f, 0.015f, 0.004f), 0f);
            }
            foreach (float y in new[] { 0.3f, 1.1f, 1.95f }) m.Cylinder(M.MetalBare, new Vector3(0f, y - 0.06f, 0f), new Vector3(0f, y + 0.06f, 0f), 0.036f, 12);
            var leaf = new GameObject("Leaf");
            leaf.transform.SetParent(hinge, false);
            m.Fill(leaf, labMeshes);

            var door = root.AddComponent<NetworkDoor>();
            SetRef(door, "hinge", hinge);
            SetRef(door, "audioSource", audio);
            SetBool(door, "startLocked", locked);
            SetFloat(door, "openAngle", openAngle);
            SetVector2(door, "doorSize", new Vector2(width, DoorHeight));
            return door;
        }

        private static NetworkDoor SlidingDoor(string name, Vector3 corner, float yaw, float width, float height, MonoBehaviour power, bool remote)
        {
            var root = Interactive(name, corner, yaw, out var audio);
            float half = width * 0.5f;
            Transform Leaf(string id, float x, float inner)
            {
                var m = new PropMesh();
                m.Solid(M.MetalGrey, new Vector3(half * 0.5f, height * 0.5f, 0f), new Vector3(half, height - 0.01f, 0.12f), 0.012f);
                foreach (float s in new[] { -1f, 1f })
                {
                    m.Box(M.MetalDark, new Vector3(half * 0.5f, height * 0.68f, s * 0.062f), new Vector3(half - 0.22f, height * 0.44f, 0.02f), 0.01f);
                    m.Box(M.MetalDark, new Vector3(half * 0.5f, height * 0.22f, s * 0.062f), new Vector3(half - 0.22f, height * 0.28f, 0.02f), 0.01f);
                    m.Box(M.Hazard, new Vector3(half * 0.5f, height * 0.41f, s * 0.062f), new Vector3(half - 0.02f, 0.16f, 0.012f), 0.003f);
                    m.Box(M.Visor, new Vector3(half * 0.5f, height * 0.70f, s * 0.072f), new Vector3(0.22f, 0.50f, 0.012f), 0.004f);
                }
                m.Box(M.Rubber, new Vector3(inner, height * 0.5f, 0f), new Vector3(0.025f, height - 0.02f, 0.10f), 0.004f);
                var leaf = new GameObject(id);
                leaf.transform.SetParent(root.transform, false);
                leaf.transform.localPosition = new Vector3(x, 0f, 0f);
                m.Fill(leaf, labMeshes);
                return leaf.transform;
            }
            var left = Leaf("LeftLeaf", 0f, half - 0.008f);
            var right = Leaf("RightLeaf", half, 0.008f);

            var door = root.AddComponent<NetworkDoor>();
            SetRef(door, "hinge", left);
            SetRef(door, "secondLeaf", right);
            SetRef(door, "audioSource", audio);
            SetFloat(door, "slideDistance", half - 0.04f);
            SetFloat(door, "swingSeconds", 1.1f);
            SetFloat(door, "slowSwingSeconds", 2.2f);
            SetVector2(door, "doorSize", new Vector2(width, height));
            SetBool(door, "remoteControlled", remote);
            if (power != null) SetRef(door, "requiredPower", power);
            return door;
        }

        private static NetworkConsole BuildConsole(string name, Vector3 position, float yaw, string screen, string prompt, string activated, MonoBehaviour power)
        {
            var root = Interactive(name, position, yaw, out var audio);
            var m = new PropMesh();
            P.Console(m, screen);
            m.Fill(root, labMeshes);
            PointLight(root.transform, new Vector3(0f, 1.55f, -0.45f), screen is "screen_lift" or "screen_barrier" ? new Color(1f, 0.45f, 0.3f) : new Color(0.4f, 0.8f, 1f), 1.3f, 3.5f);
            var console = root.AddComponent<NetworkConsole>();
            SetRef(console, "audioSource", audio);
            SetString(console, "prompt", prompt);
            SetString(console, "activatedPrompt", activated);
            if (power != null) SetRef(console, "requiredPower", power);
            return console;
        }

        private static NetworkSwitch BuildLabSwitch(string name, Vector3 position, float yaw, MonoBehaviour power)
        {
            var root = Interactive(name, position, yaw, out var audio);
            var m = new PropMesh();
            m.Solid(M.MetalGrey, Vector3.zero, new Vector3(0.20f, 0.30f, 0.06f), 0.01f);
            m.Box(M.MetalYellow, new Vector3(0f, 0f, -0.032f), new Vector3(0.12f, 0.20f, 0.01f), 0.003f);
            m.Fill(root, labMeshes);
            var lever = new GameObject("Lever").transform;
            lever.SetParent(root.transform, false);
            lever.localPosition = new Vector3(0f, 0f, -0.035f);
            var handle = new PropMesh();
            handle.Box(M.Rubber, new Vector3(0f, 0.05f, -0.01f), new Vector3(0.03f, 0.11f, 0.03f), 0.008f);
            handle.Build("Handle", lever, labMeshes, isStatic: false);
            var sw = root.AddComponent<NetworkSwitch>();
            SetRef(sw, "lever", lever);
            SetRef(sw, "audioSource", audio);
            SetBool(sw, "startOn", true);
            SetRef(sw, "requiredPower", power);
            return sw;
        }

        private static NetworkGenerator BuildLabGenerator(Vector3 position)
        {
            var root = Interactive("Generador", position, 0f, out var audio);
            var hum = AddAudio(root);
            hum.loop = true;
            hum.volume = 0.55f;
            hum.maxDistance = 30f;
            var m = new PropMesh();
            P.Generator(m);
            m.Fill(root, labMeshes);

            var fuse = new PropMesh();
            Fuse(fuse, new Vector3(-0.10f, 0.905f, -0.735f));
            var fuseVisual = fuse.Build("FusibleInstalado", root.transform, labMeshes, isStatic: false);
            fuseVisual.SetActive(false);

            var generator = root.AddComponent<NetworkGenerator>();
            SetRef(generator, "audioSource", audio);
            SetRef(generator, "humSource", hum);
            SetBool(generator, "requiresFuse", true);
            SetBool(generator, "canTurnOff", false);
            SetRef(generator, "fuseVisual", fuseVisual);
            var socket = root.AddComponent<FuseSocket>();
            SetRef(socket, "catalog", catalog);
            SetRef(socket, "fuse", fuseItem);

            var lamp = new PropMesh();
            lamp.Cylinder(M.GlowRed, new Vector3(0.50f, 1.02f, -0.67f), new Vector3(0.50f, 1.02f, -0.70f), 0.03f, 18, 0.006f);
            var lens = lamp.Build("Testigo", root.transform, labMeshes, isStatic: false);
            var glow = PointLight(root.transform, new Vector3(0.1f, 1.6f, -1.1f), new Color(0.4f, 1f, 0.6f), 1.2f, 3.5f);
            glow.enabled = false;
            var powered = lens.AddComponent<PoweredLights>();
            SetRef(powered, "source", generator);
            SetArray(powered, "lights", new Object[] { glow });
            SetArray(powered, "indicators", new Object[] { lens.GetComponent<Renderer>() });
            SetColor(powered, "onColor", new Color(0.3f, 3.6f, 1.1f));
            SetColor(powered, "offColor", new Color(4.5f, 0.35f, 0.2f));
            return generator;
        }

        private static NetworkGenerator BuildCandidateGenerator(string name, Vector3 position, float yaw, string zone, int floor, MissionAccessFlags requiredAccess)
        {
            var root = Interactive(name, position, yaw, out var audio);
            var hum = AddAudio(root);
            hum.loop = true;
            hum.volume = 0.45f;
            hum.maxDistance = 26f;

            var m = new PropMesh();
            P.Console(m, "screen_wave");
            m.Fill(root, labMeshes);

            var generator = root.AddComponent<NetworkGenerator>();
            SetRef(generator, "audioSource", audio);
            SetRef(generator, "humSource", hum);
            SetBool(generator, "requiresFuse", true);
            SetBool(generator, "canTurnOff", false);
            SetString(generator, "zoneName", zone);
            SetInt(generator, "floorIndex", floor);
            SetProperty(generator, "requiredAccess", p => p.intValue = (int)requiredAccess);

            var lamp = new PropMesh();
            lamp.Cylinder(M.GlowAmber, new Vector3(0.28f, 1.34f, 0.08f), new Vector3(0.28f, 1.43f, 0.08f), 0.036f, 16, 0.005f);
            var lens = lamp.Build("Testigo", root.transform, labMeshes, isStatic: false);
            var glow = PointLight(root.transform, new Vector3(0f, 1.55f, -0.45f), new Color(1f, 0.62f, 0.18f), 1.4f, 4.5f);
            glow.enabled = false;
            SetRef(generator, "indicatorRenderer", lens.GetComponent<Renderer>());
            SetRef(generator, "statusLight", glow);
            return generator;
        }

        private static NetworkElevator BuildElevator(Vector3 position)
        {
            // Cabina fija (x 9…13, z 26…29).
            var m = new PropMesh();
            m.Solid(M.Grate, new Vector3(0f, -0.1f, 1.55f), new Vector3(4.0f, 0.2f, 3.2f), 0f);
            m.Solid(M.MetalGrey, new Vector3(0f, 2.75f, 1.6f), new Vector3(4.0f, 0.2f, 3.2f), 0f);
            m.Solid(M.MetalBare, new Vector3(-1.95f, 1.35f, 1.6f), new Vector3(0.12f, 2.7f, 3.0f), 0f);
            m.Solid(M.MetalBare, new Vector3(1.95f, 1.35f, 1.6f), new Vector3(0.12f, 2.7f, 3.0f), 0f);
            m.Solid(M.MetalBare, new Vector3(0f, 1.35f, 3.1f), new Vector3(4.0f, 2.7f, 0.12f), 0f);
            for (int i = 0; i < 5; i++)
            {
                float z = 0.45f + i * 0.6f;
                foreach (float x in new[] { -1.88f, 1.88f }) m.Box(M.MetalDark, new Vector3(x, 1.35f, z), new Vector3(0.03f, 2.6f, 0.06f), 0.008f);
                m.Box(M.MetalDark, new Vector3(-1.4f + i * 0.7f, 1.35f, 3.03f), new Vector3(0.06f, 2.6f, 0.03f), 0.008f);
            }
            m.Cylinder(M.MetalBare, new Vector3(-1.82f, 1.0f, 0.4f), new Vector3(-1.82f, 1.0f, 2.95f), 0.025f, 12);
            m.Cylinder(M.MetalBare, new Vector3(1.82f, 1.0f, 0.4f), new Vector3(1.82f, 1.0f, 2.95f), 0.025f, 12);
            m.Cylinder(M.MetalBare, new Vector3(-1.75f, 1.0f, 2.97f), new Vector3(1.75f, 1.0f, 2.97f), 0.025f, 12);
            m.Box(M.TubeOn, new Vector3(0f, 2.64f, 1.6f), new Vector3(1.6f, 0.02f, 0.22f), 0f);
            P.Extinguisher(m.At(new Vector3(1.4f, 0f, 3.04f)));
            m.At(Vector3.zero);
            m.Panel(M.Image("poster_ruido"), new Vector3(-1.2f, 1.7f, 3.035f), Vector3.back, new Vector2(0.44f, 0.55f));
            m.Build("Cabina", labStatic, labMeshes, position);
            PointLight(labStatic, position + new Vector3(0f, 2.3f, 1.6f), new Color(1f, 0.90f, 0.74f), 3f, 4.5f).name = "Luz_Cabina";

            var root = Interactive("Ascensor", position, 0f, out var audio);
            audio.maxDistance = 30f;
            Transform Leaf(string id, float x)
            {
                var leafMesh = new PropMesh();
                leafMesh.Solid(M.MetalBare, new Vector3(0f, 1.15f, 0f), new Vector3(0.95f, 2.3f, 0.07f), 0.008f);
                foreach (float s in new[] { -1f, 1f })
                    for (int i = 0; i < 3; i++) leafMesh.Box(M.MetalBare, new Vector3(0f, 0.42f + i * 0.73f, s * 0.037f), new Vector3(0.78f, 0.62f, 0.014f), 0.006f);
                var leaf = new GameObject(id);
                leaf.transform.SetParent(root.transform, false);
                leaf.transform.localPosition = new Vector3(x, 0f, 0f);
                leafMesh.Fill(leaf, labMeshes);
                return leaf.transform;
            }
            var left = Leaf("LeftLeaf", -0.475f);
            var right = Leaf("RightLeaf", 0.475f);
            var elevator = root.AddComponent<NetworkElevator>();
            SetRef(elevator, "leftLeaf", left);
            SetRef(elevator, "rightLeaf", right);
            SetRef(elevator, "audioSource", audio);
            BuildElevatorAlarm(root.transform, elevator);
            SetFloat(elevator, "arrivalSeconds", 20f); // prototipo: los últimos segundos hay que aguantarlos
            return elevator;
        }

        /// <summary>Sirena y dos balizas ámbar sobre la puerta: avisan de que el ascensor viene y hay que correr.</summary>
        private static void BuildElevatorAlarm(Transform root, NetworkElevator elevator)
        {
            var beacons = new List<Object>();
            foreach (float x in new[] { -1.7f, 1.7f })
            {
                var mount = new PropMesh();
                mount.Box(M.MetalDark, Vector3.zero, new Vector3(0.20f, 0.20f, 0.05f), 0.01f);
                mount.Build("Soporte_Baliza", root, labMeshes, new Vector3(x, 2.55f, -0.175f), isStatic: false);
                var light = PointLight(root, new Vector3(x, 2.55f, -0.30f), new Color(1f, 0.55f, 0.12f), 6f, 8f);
                light.name = "Baliza";
                var lens = new PropMesh();
                lens.Sphere(M.GlowAmber, Vector3.zero, 0.075f, 14);
                lens.Build("Lente", light.transform, labMeshes, new Vector3(0f, 0f, 0.07f), isStatic: false).GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
                light.gameObject.SetActive(false);
                beacons.Add(light);
            }
            var speaker = new GameObject("Sirena").transform;
            speaker.SetParent(root, false);
            speaker.localPosition = new Vector3(0f, 2.9f, -0.4f);
            var siren = AddAudio(speaker.gameObject);
            siren.loop = true;
            siren.volume = 0.34f;
            siren.minDistance = 3f;
            siren.maxDistance = 45f;
            SetArray(elevator, "beacons", beacons.ToArray());
            SetRef(elevator, "siren", siren);
        }

        // ---------------- Ambiente y sesión ----------------

        private static void SetupLabAtmosphere()
        {
            SetupAtmosphere();
            RenderSettings.ambientSkyColor = new Color(0.052f, 0.063f, 0.074f);
            RenderSettings.ambientEquatorColor = new Color(0.041f, 0.050f, 0.058f);
            RenderSettings.ambientGroundColor = new Color(0.024f, 0.028f, 0.032f);
            RenderSettings.fogColor = new Color(0.016f, 0.022f, 0.023f);
            RenderSettings.fogDensity = 0.039f; // «un 15 % más de niebla» (usuario, 2026-12-24)
            Object.FindAnyObjectByType<Volume>().sharedProfile = LabPostProcess();
            // Cada sala con su propio aire: frío en Criogenia, enfermizo en Contención, rojo de alarma en Seguridad.
            ZoneGradeVolume("Ambiente_Criogenia", new Vector3(-16f, 1.6f, 19f), new Vector3(8f, 3.2f, 14f), new Color(0.80f, 0.94f, 1.12f), -8f, 4f, new Vector4(0.86f, 0.97f, 1.10f, 0f));
            ZoneGradeVolume("Ambiente_Contencion", new Vector3(-3f, 1.6f, 20f), new Vector3(18f, 3.2f, 12f), new Color(0.96f, 1.06f, 0.86f), -6f, 6f, new Vector4(0.94f, 1.06f, 0.92f, 0f));
            ZoneGradeVolume("Ambiente_Seguridad", new Vector3(0f, 1.6f, -19f), new Vector3(12f, 3.2f, 10f), new Color(1.10f, 0.90f, 0.88f), 4f, 6f, new Vector4(1.08f, 0.92f, 0.92f, 0f));

            var ambience = new GameObject("Ambiente");
            ambience.AddComponent<AudioSource>().playOnAwake = false;
            ambience.AddComponent<AmbientAudio>();
            new GameObject("Latido").AddComponent<HeartbeatAudio>();
            new GameObject("Musica").AddComponent<TensionMusic>();
            new GameObject("Sombras").AddComponent<LampShadows>();
            BuildAirDust();
            BuildFalseScares();
        }

        /// <summary>Sustos sin daño de cada equipo: vapor, caída y una rata hecha por código.</summary>
        private static void BuildFalseScares()
        {
            var go = new GameObject("SustosFalsos");
            var scares = go.AddComponent<FalseScares>();

            var steam = new GameObject("Reventon");
            steam.transform.SetParent(go.transform, false);
            var system = steam.AddComponent<ParticleSystem>();
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = system.main;
            main.playOnAwake = false;
            main.loop = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.8f, 1.4f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(2.4f, 4f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.25f, 0.45f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startColor = new Color(0.85f, 0.88f, 0.9f, 0.4f);
            main.gravityModifier = -0.05f;
            main.maxParticles = 260;
            var emission = system.emission;
            emission.rateOverTime = 180f;
            var shape = system.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 12f;
            shape.radius = 0.03f;
            var drag = system.limitVelocityOverLifetime;
            drag.enabled = true;
            drag.dampen = 0.12f;
            drag.limit = 0.4f;
            var size = system.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.5f, 1f, 3.6f));
            var fade = system.colorOverLifetime;
            fade.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f) }, new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.1f), new GradientAlphaKey(0.45f, 0.6f), new GradientAlphaKey(0f, 1f) });
            fade.color = gradient;
            var steamRenderer = steam.GetComponent<ParticleSystemRenderer>();
            steamRenderer.sharedMaterial = M.Dust;
            steamRenderer.shadowCastingMode = ShadowCastingMode.Off;

            // Rata: cuerpo alargado, cabeza en punta, orejas, patas y cola. Mira hacia +Z.
            var r = new PropMesh();
            r.Sphere(M.Rubber, new Vector3(0f, 0.045f, 0f), 0.05f, 12);
            r.Sphere(M.Rubber, new Vector3(0f, 0.045f, -0.05f), 0.048f, 12);
            r.Sphere(M.Rubber, new Vector3(0f, 0.05f, 0.075f), 0.032f, 10);
            r.Cylinder(M.Rubber, new Vector3(0f, 0.045f, 0.095f), new Vector3(0f, 0.035f, 0.135f), 0.014f, 8);
            foreach (float x in new[] { -0.02f, 0.02f })
            {
                r.Sphere(M.Glove, new Vector3(x, 0.08f, 0.07f), 0.012f, 8);
                r.Cylinder(M.Glove, new Vector3(x * 1.6f, 0.03f, 0.04f), new Vector3(x * 1.8f, 0.002f, 0.05f), 0.006f, 6);
                r.Cylinder(M.Glove, new Vector3(x * 1.6f, 0.03f, -0.06f), new Vector3(x * 1.8f, 0.002f, -0.07f), 0.006f, 6);
            }
            r.Pipe(M.Glove, 0.006f, new Vector3(0f, 0.04f, -0.095f), new Vector3(0.02f, 0.025f, -0.17f), new Vector3(-0.015f, 0.012f, -0.25f), new Vector3(0.01f, 0.006f, -0.31f));
            var rat = r.Build("Rata", go.transform, labMeshes, isStatic: false);
            foreach (var rr in rat.GetComponentsInChildren<Renderer>()) rr.shadowCastingMode = ShadowCastingMode.Off;

            var voice = new GameObject("Voz");
            voice.transform.SetParent(go.transform, false);
            var audio = voice.AddComponent<AudioSource>();
            audio.playOnAwake = false;
            audio.spatialBlend = 1f;
            audio.rolloffMode = AudioRolloffMode.Linear;
            audio.minDistance = 1f;
            audio.maxDistance = 14f;
            audio.dopplerLevel = 0f;
            voice.SetActive(false);

            SetRef(scares, "steam", system);
            SetRef(scares, "rat", rat.transform);
            SetRef(scares, "voice", audio);
        }

        private static VolumeProfile LabPostProcess()
        {
            const string path = "Assets/_Project/Data/World/PostProcess_Lab.asset";
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, path);
            }
            T Get<T>() where T : VolumeComponent
            {
                if (profile.TryGet<T>(out var c)) return c;
                c = profile.Add<T>();
                AssetDatabase.AddObjectToAsset(c, profile);
                return c;
            }
            var tone = Get<Tonemapping>();
            tone.mode.Override(TonemappingMode.ACES); // curva de cine: negros más densos y luces que se queman con suavidad
            var bloom = Get<Bloom>();
            bloom.threshold.Override(1.1f);
            bloom.intensity.Override(0.55f);
            bloom.scatter.Override(0.65f);
            var vignette = Get<Vignette>();
            vignette.intensity.Override(0.33f);
            vignette.smoothness.Override(0.45f);
            var grain = Get<FilmGrain>();
            grain.type.Override(FilmGrainLookup.Medium1);
            grain.intensity.Override(0.30f);
            grain.response.Override(0.75f);
            var color = Get<ColorAdjustments>();
            color.contrast.Override(9f);
            color.postExposure.Override(0.55f); // ACES oscurece: se compensa para no perder legibilidad
            color.saturation.Override(-24f);
            // Sombras verdosas y frías, luces enfermizas.
            var grade = Get<ShadowsMidtonesHighlights>();
            grade.shadows.Override(new Vector4(0.90f, 1.02f, 1.04f, 0f));
            grade.highlights.Override(new Vector4(1.03f, 1.02f, 0.93f, 0f));
            var lens = Get<ChromaticAberration>();
            lens.intensity.Override(0.07f);
            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();
            return profile;
        }

        /// <summary>Volumen de color de una sala; <see cref="ZoneGrade"/> lo funde según dónde esté la cámara.</summary>
        private static void ZoneGradeVolume(string name, Vector3 center, Vector3 size, Color filter, float saturation, float contrast, Vector4 shadows)
        {
            string path = $"Assets/_Project/Data/World/PostProcess_{name}.asset";
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, path);
            }
            T Get<T>() where T : VolumeComponent
            {
                if (profile.TryGet<T>(out var c)) return c;
                c = profile.Add<T>();
                AssetDatabase.AddObjectToAsset(c, profile);
                return c;
            }
            var color = Get<ColorAdjustments>();
            color.colorFilter.Override(filter);
            color.saturation.Override(-24f + saturation);
            color.contrast.Override(9f + contrast);
            var grade = Get<ShadowsMidtonesHighlights>();
            grade.shadows.Override(shadows);
            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();

            var go = new GameObject(name);
            go.transform.position = center;
            var volume = go.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 10f;
            volume.weight = 0f;
            volume.sharedProfile = profile;
            var zone = go.AddComponent<ZoneGrade>();
            var so = new SerializedObject(zone);
            so.FindProperty("size").vector3Value = size;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>Polvo en suspensión alrededor de quien mira: se ve al cruzar un haz de luz.</summary>
        private static void BuildAirDust()
        {
            var go = new GameObject("Polvo");
            var system = go.AddComponent<ParticleSystem>();
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = system.main;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(6f, 12f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.01f, 0.05f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.003f, 0.010f);
            main.startColor = new Color(0.72f, 0.76f, 0.74f, 0.22f);
            main.maxParticles = 420;
            main.prewarm = true;
            main.loop = true;
            var emission = system.emission;
            emission.rateOverTime = 42f;
            var shape = system.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(9f, 3.2f, 9f);
            var noise = system.noise;
            noise.enabled = true;
            noise.strength = 0.06f;
            noise.frequency = 0.35f;
            var fade = system.colorOverLifetime;
            fade.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f) }, new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.25f), new GradientAlphaKey(1f, 0.75f), new GradientAlphaKey(0f, 1f) });
            fade.color = gradient;
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = M.Dust;
            renderer.maxParticleSize = 0.012f;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            go.AddComponent<AirDust>();
            BuildBeamDust();
        }

        /// <summary>
        /// Polvo denso justo delante de la mirada: es donde apunta la linterna, así que brilla en el haz
        /// y en la oscuridad no se ve (el material solo refleja la luz que le llega).
        /// </summary>
        private static void BuildBeamDust()
        {
            var go = new GameObject("Polvo_Haz");
            var system = go.AddComponent<ParticleSystem>();
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = system.main;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(2.5f, 5f);
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.003f, 0.009f);
            main.startColor = new Color(0.76f, 0.78f, 0.74f, 0.24f); // sutil: polvo fino en el haz, nunca puntos blancos grandes
            main.maxParticles = 900;
            main.prewarm = true;
            main.loop = true;
            var emission = system.emission;
            emission.rateOverTime = 160f; // se rellena rápido al girar la cabeza
            var shape = system.shape;
            shape.shapeType = ParticleSystemShapeType.Box; // un prisma a lo largo de la mirada: de 1,3 a 4,9 m (evita motas pegadas a la cámara)
            shape.scale = new Vector3(2.6f, 1.9f, 3.6f);
            var noise = system.noise;
            noise.enabled = true;
            noise.strength = 0.05f;
            noise.frequency = 0.5f;
            noise.scrollSpeed = 0.15f;
            var fade = system.colorOverLifetime;
            fade.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f) }, new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.3f), new GradientAlphaKey(1f, 0.7f), new GradientAlphaKey(0f, 1f) });
            fade.color = gradient;
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = M.Dust;
            renderer.maxParticleSize = 0.012f;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            var dust = go.AddComponent<AirDust>();
            var so = new SerializedObject(dust);
            so.FindProperty("ahead").floatValue = 3.1f;
            so.FindProperty("followView").boolValue = true;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void BuildIntroGlimpse(GameObject missionGo, IntroCamera introCamera, bool forest = false)
        {
            // D-20: lo que cruza el pasillo al final de la cinemática inicial. En el bosque, el que vive allí.
            if (forest)
            {
                var butcher = CreatureModelFromPrefab(SwinePrefabPath, "Intro_Criatura", missionGo.transform, IntroCamera.GlimpseStart, Quaternion.identity);
                MakePuppet(SwinePrefabPath, butcher);
                PointLight(butcher, new Vector3(0f, 2.2f, 1.8f), new Color(0.72f, 0.82f, 1f), 3.2f, 5f).name = "Luz_Silueta";
                butcher.gameObject.SetActive(false);
                SetRef(introCamera, "glimpse", butcher);
                return;
            }
            var glimpse = CreatureModel("Intro_Criatura", missionGo.transform, IntroCamera.GlimpseStart, Quaternion.identity);
            // Con su animación de patas: la calcula con lo que se mueve la raíz, igual que en partida pero sin agente.
            var glimpseAnimator = glimpse.gameObject.AddComponent<SomethingWaits.Creatures.Tracker.TrackerAnimator>();
            SetRef(glimpseAnimator, "root", glimpse);
            SetArray(glimpseAnimator, "bones", System.Enum.GetNames(typeof(SomethingWaits.Creatures.Tracker.TrackerBone))
                .Select(n => glimpse.GetComponentsInChildren<Transform>(true).First(t => t.name == n)).ToArray());
            PointLight(glimpse, new Vector3(0f, 2.3f, 1.4f), new Color(1f, 0.62f, 0.5f), 2.4f, 5f).name = "Luz_Silueta";
            glimpse.gameObject.SetActive(false);
            SetRef(introCamera, "glimpse", glimpse);
        }

        private static void BuildLabSession(GameObject playerPrefab)
        {
            var spawnRoot = new GameObject("SpawnPoints");
            var points = new Object[ConnectionRules.MaxPlayers];
            for (int i = 0; i < points.Length; i++)
            {
                var p = new GameObject($"Spawn_{i + 1}").transform;
                p.SetParent(spawnRoot.transform, false);
                p.position = new Vector3(-1.5f + i % 3 * 1.5f, 0.05f, (i < 3 ? -28.4f : -30.4f) + (forest ? -10f : 0f));
                points[i] = p;
            }
            var spawnSet = spawnRoot.AddComponent<SpawnPointSet>();
            SetArray(spawnSet, "points", points);

            var overview = new GameObject("OverviewCamera");
            overview.transform.SetPositionAndRotation(new Vector3(-1.2f, 1.65f, 16.2f), Quaternion.Euler(1f, -62f, 0f)); // contención: fondo del menú
            if (forest) overview.transform.SetPositionAndRotation(new Vector3(-10.6f, 1.8f, 26.6f), Quaternion.Euler(-2f, 46f, 0f)); // la orilla del lago
            var cam = overview.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            cam.nearClipPlane = 0.05f;
            cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;
            overview.AddComponent<AudioListener>();
            SetFloat(overview.AddComponent<OverviewCamera>(), "sway", 2.5f);

            var stimulusGo = new GameObject("StimulusService");
            SetRef(stimulusGo.AddComponent<StimulusService>(), "settings", GetOrCreate<StimulusSettings>(StimulusSettingsPath));
            stimulusGo.AddComponent<StimulusDebugOverlay>();
            stimulusGo.AddComponent<CreatureDebugOverlay>();

            var netGo = new GameObject("NetworkManager");
            var nm = netGo.AddComponent<NetworkManager>();
            nm.NetworkConfig = new NetworkConfig
            {
                NetworkTransport = netGo.AddComponent<UnityTransport>(),
                PlayerPrefab = playerPrefab,
                ConnectionApproval = true,
            };
            var prefabList = AssetDatabase.LoadAssetAtPath<NetworkPrefabsList>(NetworkPrefabsListPath);
            if (prefabList != null) nm.NetworkConfig.Prefabs.NetworkPrefabsLists.Add(prefabList);
            var session = netGo.AddComponent<SessionService>();
            SetRef(session, "spawnPoints", spawnSet);
            SetRef(netGo.AddComponent<ConnectionMenu>(), "session", session);
        }

        // ---------------- Campos serializados ----------------

        private static void SetColor(Object target, string field, Color value) => SetProperty(target, field, p => p.colorValue = value);
        private static void SetVector2(Object target, string field, Vector2 value) => SetProperty(target, field, p => p.vector2Value = value);
        private static void SetString(Object target, string field, string value) => SetProperty(target, field, p => p.stringValue = value);
        private static void SetStrings(Object target, string field, params string[] values) => SetProperty(target, field, p =>
        {
            p.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) p.GetArrayElementAtIndex(i).stringValue = values[i];
        });

        private static void SetProperty(Object target, string field, System.Action<SerializedProperty> set)
        {
            var so = new SerializedObject(target);
            var prop = so.FindProperty(field);
            if (prop == null)
            {
                Debug.LogError($"[PrototypeAssetBuilder] Campo '{field}' no encontrado en {target.GetType().Name}.");
                return;
            }
            set(prop);
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
