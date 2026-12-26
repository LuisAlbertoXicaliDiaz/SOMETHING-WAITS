using System.Linq;
using SomethingWaits.Inventory;
using SomethingWaits.World;
using Unity.Netcode;
using UnityEditor;
using UnityEngine;
using M = SomethingWaits.DebugTools.Editor.LabMaterials;

namespace SomethingWaits.DebugTools.Editor
{
    /// <summary>
    /// Encargo 010: válvulas de vapor, sensores de movimiento viejos, informe de incidente y variaciones por partida.
    /// Todo se construye aquí desde código (nunca editado a mano en la escena).
    /// </summary>
    public static partial class PrototypeAssetBuilder
    {
        private const string SteamValveSettingsPath = "Assets/_Project/Data/World/SteamValveSettings.asset";
        private const string MotionSensorSettingsPath = "Assets/_Project/Data/World/MotionSensorSettings.asset";
        private const string IncidentReportSettingsPath = "Assets/_Project/Data/World/IncidentReportSettings.asset";
        private const string MatchVariationConfigPath = "Assets/_Project/Data/World/MatchVariationConfig.asset";

        private static void BuildIncidentReport(GameObject missionGo)
        {
            var settings = EnsureAsset<IncidentReportSettings>(IncidentReportSettingsPath);
            var report = missionGo.AddComponent<SomethingWaits.Missions.NetworkIncidentReport>();
            SetRef(report, "settings", settings);
        }

        private static void BuildIdeas010Devices()
        {
            var valveSettings = EnsureAsset<SteamValveSettings>(SteamValveSettingsPath);
            var sensorSettings = EnsureAsset<MotionSensorSettings>(MotionSensorSettingsPath);

            // ---- 4 Válvulas de vapor ----
            // 1. Galería de tuberías del Sótano (muro norte, despejado del murete x -0.1..4.1 y de las tuberías verticales)
            BuildSteamValve("Valvula_Vapor_Sotano_Tuberias", B(8.0f, 1.35f, 11.82f), 180f, valveSettings, new Vector3(0f, -0.15f, 2.0f));
            // 2. Sala de lavado del Bioterio (muro oeste, lejos de las 4 puertas, de la estantería en z 41.1..43.9, del escondite en (35.4, 33.4) y del conducto en (22, 34))
            BuildSteamValve("Valvula_Vapor_Bioterio_Lavado", V(22.18f, 1.35f, 40.1f), 90f, valveSettings, new Vector3(0f, -0.15f, 1.6f));
            // 3. Pasillo entre Bombas y Muelle (centro del corredor x 30..36, z -8.75..-6.75; entre dos arcos, sin tapar el cartel de x = 33)
            BuildSteamValve("Valvula_Vapor_Pasillo_Bombas_Muelle", V(32.1f, 1.35f, -6.92f), 180f, valveSettings, new Vector3(0f, -0.15f, 0.85f));
            // 4. Galería de la planta alta (muro oeste x = 18.18, lejos de puertas en z = -9, -6, 0.5, 3)
            BuildSteamValve("Valvula_Vapor_PlantaAlta_Galeria", U(18.18f, 1.35f, -2.5f), 90f, valveSettings, new Vector3(0f, -0.15f, 1.8f));

            // ---- 4 Sensores de movimiento viejos (siempre visibles antes de activarlos, evitables agachado, desactivables con Desarmador sin gastarlo) ----
            // 1. Galería del Bioterio (muro sur z = 32.18, lejos de escondites en x=1.5 y x=17.8 y de todas las puertas)
            BuildMotionSensor("Sensor_Movimiento_Bioterio_Galeria", V(11.0f, 2.25f, 32.18f), 0f, sensorSettings,
                zoneOffset: new Vector3(0f, -1.25f, 1.7f), zoneHalfExtents: new Vector3(2.0f, 1.2f, 1.5f));
            // 2. Taller de mantenimiento del Sótano (muro este x = -4.18, lejos de escalera x -10.8..-8.8, puerta z = -15 y taquilla (-19.5, -22.2))
            BuildMotionSensor("Sensor_Movimiento_Sotano_Taller", B(-4.18f, 2.25f, -11.0f), -90f, sensorSettings,
                zoneOffset: new Vector3(0f, -1.25f, 1.8f), zoneHalfExtents: new Vector3(1.6f, 1.2f, 1.6f));
            // 3. Pasillo del Muelle (pasillo Taller→Muelle x 20..36, z -28..-26; 8 m de la puerta y 8 m del giro)
            BuildMotionSensor("Sensor_Movimiento_Muelle_Pasillo", V(28.0f, 2.25f, -26.18f), 180f, sensorSettings,
                zoneOffset: new Vector3(0f, -1.25f, 0.85f), zoneHalfExtents: new Vector3(1.8f, 1.2f, 1.0f));
            // 4. Pasillo de la planta alta (muro este x = 21.82, lejos de escaleras, puertas z=0.5 / z=7.8 y de la válvula en z=-2.5)
            BuildMotionSensor("Sensor_Movimiento_PlantaAlta_Pasillo", U(21.82f, 2.25f, 4.2f), -90f, sensorSettings,
                zoneOffset: new Vector3(0f, -1.25f, 1.8f), zoneHalfExtents: new Vector3(1.4f, 1.2f, 1.7f));
        }

        private static T EnsureAsset<T>(string path) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;
            EnsureFolder(System.IO.Path.GetDirectoryName(path).Replace('\\', '/'));
            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        private static void BuildSteamValve(string name, Vector3 position, float yaw, SteamValveSettings settings, Vector3 cloudLocalOffset)
        {
            var root = Interactive(name, position, yaw, out var audio);
            audio.maxDistance = 24f;

            // Cuerpo de tubería + soporte de pared
            var body = new PropMesh();
            body.Box(M.MetalDark, V(0f, 0f, 0.03f), V(0.28f, 0.34f, 0.06f), 0.008f);
            body.Cylinder(M.MetalGrey, V(0f, -0.45f, 0.12f), V(0f, 0.45f, 0.12f), 0.065f, 12);
            body.Cylinder(M.Copper, V(0f, 0f, 0.12f), V(0f, 0f, 0.24f), 0.045f, 10);
            body.Fill(root, labMeshes);

            // Volante rojo giratorio
            var wheelGo = new GameObject("Volante");
            wheelGo.transform.SetParent(root.transform, false);
            wheelGo.transform.localPosition = V(0f, 0f, 0.25f);
            var wm = new PropMesh();
            // Aro, cuatro radios y cubo: un disco macizo parecía un plato.
            const int Rim = 16;
            for (int i = 0; i < Rim; i++)
            {
                float from = i * Mathf.PI * 2f / Rim, to = (i + 1.15f) * Mathf.PI * 2f / Rim;
                wm.Cylinder(M.MetalRed, V(Mathf.Cos(from) * 0.165f, Mathf.Sin(from) * 0.165f, 0f), V(Mathf.Cos(to) * 0.165f, Mathf.Sin(to) * 0.165f, 0f), 0.017f, 8);
            }
            for (int i = 0; i < 4; i++)
            {
                float at = (i + 0.5f) * Mathf.PI * 0.5f;
                wm.Cylinder(M.MetalRed, Vector3.zero, V(Mathf.Cos(at) * 0.16f, Mathf.Sin(at) * 0.16f, 0f), 0.012f, 8);
            }
            wm.Cylinder(M.MetalDark, V(0f, 0f, -0.025f), V(0f, 0f, 0.03f), 0.035f, 12);
            wm.Fill(wheelGo, labMeshes);

            // Origen de la nube de vapor proyectado hacia el pasillo
            var cloudOrigin = new GameObject("NubeOrigen").transform;
            cloudOrigin.SetParent(root.transform, false);
            cloudOrigin.localPosition = cloudLocalOffset;

            var col = root.AddComponent<BoxCollider>();
            col.isTrigger = true;
            col.center = V(0f, 0f, 0.16f);
            col.size = V(0.46f, 0.56f, 0.36f);

            var valve = root.AddComponent<NetworkSteamValve>();
            SetRef(valve, "audioSource", audio);
            SetRef(valve, "settings", settings);
            SetRef(valve, "cloudOrigin", cloudOrigin);
            SetRef(valve, "wheel", wheelGo.transform);
            SetRef(valve, "steamParticleMaterial", M.Dust);
            SetFloat(valve, "interactionRange", 2.6f);
        }

        private static void BuildMotionSensor(
            string name,
            Vector3 position,
            float yaw,
            MotionSensorSettings settings,
            Vector3 zoneOffset,
            Vector3 zoneHalfExtents)
        {
            var root = Interactive(name, position, yaw, out var audio);
            audio.maxDistance = 30f;

            // Carcasa industrial visible en pared
            var body = new PropMesh();
            body.Box(M.MetalDark, V(0f, 0f, 0.04f), V(0.28f, 0.22f, 0.08f), 0.008f);
            body.Box(M.MetalGrey, V(0f, 0f, 0.10f), V(0.22f, 0.16f, 0.10f), 0.006f);
            body.Box(M.Hazard, V(0f, -0.115f, 0.08f), V(0.24f, 0.035f, 0.09f), 0.004f);
            body.Fill(root, labMeshes);

            // Lente indicadora emisiva
            var lensGo = new GameObject("Lente");
            lensGo.transform.SetParent(root.transform, false);
            lensGo.transform.localPosition = V(0f, 0.01f, 0.16f);
            var lm = new PropMesh();
            lm.Box(M.GlowAmber, Vector3.zero, V(0.11f, 0.06f, 0.03f), 0.004f);
            lm.Fill(lensGo, labMeshes);
            var lensRenderer = lensGo.GetComponent<MeshRenderer>();

            // Luz de aviso para que el jugador siempre vea el sensor antes de entrar en la zona
            var indicatorLight = PointLight(root.transform, V(0f, -0.02f, 0.28f), settings.ArmedLightColor, settings.ArmedLightIntensity, 5.5f);
            indicatorLight.name = "Luz_Sensor";

            // Collider accesible desde el suelo (agachado o de pie) para desactivarlo con el Desarmador
            var col = root.AddComponent<BoxCollider>();
            col.isTrigger = true;
            col.center = V(0f, -0.35f, 0.16f);
            col.size = V(0.48f, 1.10f, 0.40f);

            var sensor = root.AddComponent<NetworkMotionSensor>();
            SetRef(sensor, "audioSource", audio);
            SetRef(sensor, "settings", settings);
            SetVector3(sensor, "zoneOffset", zoneOffset);
            SetVector3(sensor, "zoneHalfExtents", zoneHalfExtents);
            SetBool(sensor, "startLocked", true);
            SetRef(sensor, "indicatorLight", indicatorLight);
            SetRef(sensor, "indicatorLens", lensRenderer);
            SetFloat(sensor, "interactionRange", 2.8f);

            // Cerradura con Desarmador sin gastarlo (usa KeyLock existente)
            var keyLock = root.AddComponent<KeyLock>();
            SetRef(keyLock, "catalog", catalog);
            SetRef(keyLock, "key", screwdriverItem);
            SetBool(keyLock, "consumeKey", false);
        }

        private static void SetVector3(Object target, string name, Vector3 value)
        {
            var so = new SerializedObject(target);
            so.FindProperty(name).vector3Value = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>
        /// Paso 6: conecta NetworkMatchVariations en Lab_01 con candidatos secundarios seguros
        /// (nunca escaleras del Sótano, entrada Muelle→Bioterio, accesos principales ni única salida de una sala)
        /// y luces fundibles fuera de escaleras.
        /// </summary>
        private static void BuildMatchVariations(GameObject missionGo)
        {
            var config = EnsureAsset<MatchVariationConfig>(MatchVariationConfigPath);
            var scatter = Object.FindAnyObjectByType<ItemScatter>();
            var variations = missionGo.AddComponent<NetworkMatchVariations>();

            var shortcutSpecs = forest ? Named("Puerta_Estacion_Oeste", "Pasillo", "Puerta_Estacion_Este", "Pasillo", "Puerta_Garaje_Calderas", "Calderas") : new[]
            {
                ("Var_Puerta_B-C_Norte", "Var_Puerta_B-C_Norte", "Laboratorio", "Puerta_B-C_Norte"),
                ("Var_Puerta_Sot_Taller-Archivo", "Var_Puerta_Sot_Taller-Archivo", "Sotano", "Puerta_Sot_Taller-Archivo"),
                ("Var_Puerta_Sot_Galeria-Achique", "Var_Puerta_Sot_Galeria-Achique", "Sotano", "Puerta_Sot_Galeria-Achique"),
                ("Var_Puerta_Viv_Galeria-Corrales_O", "Var_Puerta_Viv_Galeria-Corrales_O", "Bioterio", "Puerta_Viv_Galeria-Corrales_O"),
                ("Var_Puerta_Viv_Recepcion-Frigorifica", "Var_Puerta_Viv_Recepcion-Frigorifica", "Bioterio", "Puerta_Viv_Recepcion-Frigorifica"),
            };

            var grateSpecs = forest ? Named("Puerta_Laboratorio_Pasillo", "Laboratorio", "Puerta_Control_Pasillo", "Control", "Puerta_Cocina", "Cocina") : new[]
            {
                ("Var_Puerta_B-D", "Var_Puerta_B-D", "Almacen", "Puerta_B-D"),
                ("Var_Puerta_Viv_Frigorifica-Corrales", "Var_Puerta_Viv_Frigorifica-Corrales", "Bioterio", "Puerta_Viv_Frigorifica-Corrales"),
                ("Var_Puerta_Sot_Cisterna-Galeria", "Var_Puerta_Sot_Cisterna-Galeria", "Sotano", "Puerta_Sot_Cisterna-Galeria"),
                ("Var_Puerta_Alta_Quirofano-Nido", "Var_Puerta_Alta_Quirofano-Nido", "Nido", "Puerta_Alta_Quirofano-Nido"),
            };

            var doorSlots = new System.Collections.Generic.List<NetworkMatchVariations.DoorVariationSlot>();
            foreach (var (id, edgeId, zone, doorName) in shortcutSpecs)
            {
                var go = GameObject.Find(doorName);
                var door = go != null ? go.GetComponent<NetworkDoor>() : null;
                if (door == null) { Debug.LogWarning($"[BuildMatchVariations] No se encontró puerta candidata {doorName}"); continue; }
                ChainedDoor(door);
                doorSlots.Add(new NetworkMatchVariations.DoorVariationSlot
                {
                    Id = id, Kind = VariationKind.ChainedShortcut, EdgeId = edgeId, Zone = zone, Door = door,
                });
            }

            foreach (var (id, edgeId, zone, doorName) in grateSpecs)
            {
                var go = GameObject.Find(doorName);
                var door = go != null ? go.GetComponent<NetworkDoor>() : null;
                if (door == null) { Debug.LogWarning($"[BuildMatchVariations] No se encontró rejilla/puerta candidata {doorName}"); continue; }
                BoltedVariationDoor(door);
                doorSlots.Add(new NetworkMatchVariations.DoorVariationSlot
                {
                    Id = id, Kind = VariationKind.BoltedGrate, EdgeId = edgeId, Zone = zone, Door = door,
                });
            }

            // Luces fundibles: SOLO luces secundarias de sala, nunca luces de escalera (Luz_Escalera_Sur / Luz_Escalera_Este).
            var lightNames = forest ? new[]
            {
                ("Luz_Laboratorio_2", "Laboratorio"), ("Luz_Pasillo_1", "Pasillo"), ("Luz_Pasillo_3", "Pasillo"), ("Luz_Comedor_2", "Comedor"), ("Luz_Cocina", "Cocina"),
                ("Luz_Garaje_2", "Garaje"), ("Luz_Cabana_1", "Cabana1"), ("Luz_Cabana_3", "Cabana3"), ("Luz_Cabana_4", "Cabana4"), ("Luz_Cabana_7", "Cabana7"), ("Luz_Calderas", "Calderas"),
            } : new[]
            {
                ("Luz_Viv_Galeria_2", "Bioterio"),
                ("Luz_Viv_Lavado", "Bioterio"),
                ("Luz_Viv_Cuidador", "Bioterio"),
                ("Luz_Sot_Taller", "Sotano"),
                ("Luz_Alta_2", "Recepcion"),
                ("Luz_Quirofano_2", "Quirofano"),
                ("Luz_Deposito_2", "Deposito"),
                ("Luz_Observacion_3", "Observacion"),
                ("Luz_Terapia_3", "Terapia"),
                ("Luz_Oeste_Pasillo_1", "PasilloOeste"),
            };
            var lightSlots = new System.Collections.Generic.List<NetworkMatchVariations.LightVariationSlot>();
            foreach (var (lampName, zone) in lightNames)
            {
                var go = GameObject.Find(lampName);
                var pl = go != null ? go.GetComponent<PoweredLights>() : null;
                if (pl == null) { Debug.LogWarning($"[BuildMatchVariations] No se encontró luz candidata {lampName}"); continue; }
                lightSlots.Add(new NetworkMatchVariations.LightVariationSlot { Id = lampName, Zone = zone, Light = pl });
            }

            var allZones = forest ? ForestZones().Select(z => z.Name).Append(OutdoorZone).ToArray() : new[]
            {
                "Seguridad", "Pasillo", "Laboratorio", "Almacen", "Generador", "Taller", "Vestuarios", "Dormitorios",
                "Bombas", "Archivo", "Muelle", "Bioterio", "Sotano", "Despacho", "Invernadero", "Criogenia",
                "Recepcion", "Quirofano", "Deposito", "Nido", "Observacion", "Subestacion", "Muestras",
                "Entreplanta", "Direccion", "OficinaMuelle", "CasetaEntreplanta",
                "PasilloOeste", "Celdas", "Terapia", "ArchivoMedico",
            };
            var goalZones = forest ? new[] { "Direccion" } : new[] { "Direccion", "Generador" };

            // En el bosque todo se une por fuera: cada edificio tiene su entrada, y los atajos son solo puertas de dentro.
            var edges = forest ? ForestZones().Where(z => z.Name != "Vestibulo").Select(z => Edge("Main_Vestibulo_" + z.Name, "Vestibulo", z.Name, z.RequiredAccess, main: true))
                .Append(Edge("Main_Vestibulo_" + OutdoorZone, "Vestibulo", OutdoorZone, main: true))
                .Concat(shortcutSpecs.Concat(grateSpecs).Select(s => Edge(s.Item2, "Vestibulo", s.Item3))).ToArray() : new[]

            {
                // Accesos principales (nunca candidatos)
                Edge("Main_Seguridad_Pasillo", "Seguridad", "Pasillo", main: true),
                Edge("Main_Seguridad_Almacen", "Seguridad", "Almacen", main: true),
                Edge("Main_Pasillo_Lab_Sur", "Pasillo", "Laboratorio", main: true),
                Edge("Main_Pasillo_Generador", "Pasillo", "Generador", main: true),
                Edge("Main_Lab_Dormitorios", "Laboratorio", "Dormitorios", main: true),
                Edge("Main_Dormitorios_Vestuarios", "Dormitorios", "Vestuarios", main: true),
                Edge("Main_Almacen_Taller", "Almacen", "Taller", main: true),
                Edge("Main_Taller_Bombas", "Taller", "Bombas", main: true),
                Edge("Main_Generador_Archivo", "Generador", "Archivo", main: true),
                Edge("Main_Taller_Muelle", "Taller", "Muelle", main: true),
                Edge("Main_Seguridad_Recepcion", "Seguridad", "Recepcion", main: true),
                Edge("Main_Archivo_Entreplanta", "Archivo", "Entreplanta", main: true),
                Edge("Main_Recepcion_Quirofano", "Recepcion", "Quirofano", main: true),
                Edge("Main_Recepcion_Deposito", "Recepcion", "Deposito", main: true),
                Edge("Main_Deposito_Nido", "Deposito", "Nido", main: true),
                Edge("Main_Lab_Despacho", "Laboratorio", "Despacho", MissionAccessFlags.Crowbar, main: true),
                Edge("Main_Archivo_Invernadero", "Archivo", "Invernadero", MissionAccessFlags.Screwdriver, main: true),
                Edge("Main_Despacho_Criogenia", "Despacho", "Criogenia", MissionAccessFlags.RedKeycard, main: true),
                Edge("Main_Deposito_Observacion", "Deposito", "Observacion", MissionAccessFlags.RedKeycard, main: true),
                Edge("Main_Observacion_Subestacion", "Observacion", "Subestacion", MissionAccessFlags.RedKeycard, main: true),
                Edge("Main_Deposito_PasilloOeste", "Deposito", "PasilloOeste", main: true),
                Edge("Main_PasilloOeste_Celdas", "PasilloOeste", "Celdas", main: true),
                Edge("Main_PasilloOeste_Terapia", "PasilloOeste", "Terapia", main: true),
                Edge("Main_PasilloOeste_ArchivoMedico", "PasilloOeste", "ArchivoMedico", main: true),
                Edge("Main_PasilloOeste_Subestacion", "PasilloOeste", "Subestacion", MissionAccessFlags.RedKeycard, main: true),
                Edge("Main_Nido_Muestras", "Nido", "Muestras", MissionAccessFlags.BlueKeycard, main: true),
                Edge("Main_Nido_Direccion", "Nido", "Direccion", MissionAccessFlags.FinalZone, main: true),
                Edge("Main_Muelle_OficinaMuelle", "Muelle", "OficinaMuelle", MissionAccessFlags.GreenKeycard, main: true),
                Edge("Main_Entreplanta_Caseta", "Entreplanta", "CasetaEntreplanta", MissionAccessFlags.GreenKeycard, main: true),
                // Protegidos D-19: entrada Muelle→Bioterio y las dos escaleras del Sótano (nunca candidatos)
                Edge("D19_Muelle_Bioterio", "Muelle", "Bioterio", d19: true),
                Edge("D19_Bombas_Sotano", "Bombas", "Sotano", d19: true),
                Edge("D19_Dormitorios_Sotano", "Dormitorios", "Sotano", d19: true),
                // Atajos y rejillas candidatas (secundarias, nunca única salida)
                Edge("Var_Puerta_B-C_Norte", "Pasillo", "Laboratorio"),
                Edge("Var_Puerta_Sot_Taller-Archivo", "Sotano", "Sotano"),
                Edge("Var_Puerta_Sot_Galeria-Achique", "Sotano", "Sotano"),
                Edge("Var_Puerta_Viv_Galeria-Corrales_O", "Bioterio", "Bioterio"),
                Edge("Var_Puerta_Viv_Recepcion-Frigorifica", "Bioterio", "Bioterio"),
                Edge("Var_Puerta_B-D", "Pasillo", "Almacen"),
                Edge("Var_Puerta_Viv_Frigorifica-Corrales", "Bioterio", "Bioterio"),
                Edge("Var_Puerta_Sot_Cisterna-Galeria", "Sotano", "Sotano"),
                Edge("Var_Puerta_Alta_Quirofano-Nido", "Quirofano", "Nido"),
            };

            var so = new SerializedObject(variations);
            so.FindProperty("config").objectReferenceValue = config;
            so.FindProperty("scatter").objectReferenceValue = scatter;
            so.FindProperty("startZone").stringValue = forest ? "Vestibulo" : "Seguridad";
            SetStringArray(so.FindProperty("allZones"), allZones);
            SetStringArray(so.FindProperty("missionGoalZones"), goalZones);

            var edgesProp = so.FindProperty("topologyEdges");
            edgesProp.arraySize = edges.Length;
            for (int i = 0; i < edges.Length; i++)
            {
                var p = edgesProp.GetArrayElementAtIndex(i);
                p.FindPropertyRelative("Id").stringValue = edges[i].Id;
                p.FindPropertyRelative("FromZone").stringValue = edges[i].FromZone;
                p.FindPropertyRelative("ToZone").stringValue = edges[i].ToZone;
                p.FindPropertyRelative("BaseRequiredAccess").intValue = (int)edges[i].BaseRequiredAccess;
                p.FindPropertyRelative("IsMainAccess").boolValue = edges[i].IsMainAccess;
                p.FindPropertyRelative("IsProtectedD19").boolValue = edges[i].IsProtectedD19;
            }

            var doorsProp = so.FindProperty("doorSlots");
            doorsProp.arraySize = doorSlots.Count;
            for (int i = 0; i < doorSlots.Count; i++)
            {
                var p = doorsProp.GetArrayElementAtIndex(i);
                p.FindPropertyRelative("Id").stringValue = doorSlots[i].Id;
                p.FindPropertyRelative("Kind").enumValueIndex = (int)doorSlots[i].Kind;
                p.FindPropertyRelative("EdgeId").stringValue = doorSlots[i].EdgeId;
                p.FindPropertyRelative("Zone").stringValue = doorSlots[i].Zone;
                p.FindPropertyRelative("Door").objectReferenceValue = doorSlots[i].Door;
            }

            var lightsProp = so.FindProperty("lightSlots");
            lightsProp.arraySize = lightSlots.Count;
            for (int i = 0; i < lightSlots.Count; i++)
            {
                var p = lightsProp.GetArrayElementAtIndex(i);
                p.FindPropertyRelative("Id").stringValue = lightSlots[i].Id;
                p.FindPropertyRelative("Zone").stringValue = lightSlots[i].Zone;
                p.FindPropertyRelative("Light").objectReferenceValue = lightSlots[i].Light;
            }

            so.ApplyModifiedPropertiesWithoutUndo();

            static (string, string, string, string)[] Named(params string[] doorAndZone) =>
                Enumerable.Range(0, doorAndZone.Length / 2).Select(k => ("Var_" + doorAndZone[k * 2], "Var_" + doorAndZone[k * 2], doorAndZone[k * 2 + 1], doorAndZone[k * 2])).ToArray();

            static NetworkMatchVariations.SerializedEdge Edge(string id, string from, string to, MissionAccessFlags req = MissionAccessFlags.None, bool main = false, bool d19 = false) =>
                new() { Id = id, FromZone = from, ToZone = to, BaseRequiredAccess = req, IsMainAccess = main, IsProtectedD19 = d19 };

            static void SetStringArray(SerializedProperty prop, string[] values)
            {
                prop.arraySize = values.Length;
                for (int i = 0; i < values.Length; i++) prop.GetArrayElementAtIndex(i).stringValue = values[i];
            }
        }

        /// <summary>
        /// Prepara una puerta/rejilla secundaria con cerradura de Desarmador (sin gastarlo) y placa atornillada visible
        /// solo cuando el host la bloquea por variación de partida.
        /// </summary>
        private static void BoltedVariationDoor(NetworkDoor door)
        {
            WithLock(door, screwdriverItem, consume: false);
            var hinge = door.transform.Find("Hinge");
            float w = door.DoorSize.x > 0.5f ? door.DoorSize.x : 1.2f;
            float x = w - 0.24f;
            var plate = new PropMesh();
            foreach (float side in new[] { -1f, 1f })
            {
                float z = side * 0.056f;
                plate.Box(M.MetalDark, V(x, 1.08f, z), V(0.32f, 0.24f, 0.018f), 0.005f);
                plate.Box(M.Hazard, V(x, 1.08f, z + side * 0.011f), V(0.28f, 0.036f, 0.004f), 0f);
                foreach (float sx in new[] { x - 0.12f, x + 0.12f })
                    foreach (float sy in new[] { 0.99f, 1.17f })
                        plate.Cylinder(M.MetalBare, V(sx, sy, z), V(sx, sy, z + side * 0.022f), 0.014f, 8);
            }
            var go = new GameObject("Placa_Tornillos");
            go.transform.SetParent(hinge != null ? hinge : door.transform, false);
            plate.Fill(go, labMeshes);
            var visual = door.gameObject.AddComponent<LockedVisual>();
            SetRef(visual, "owner", door);
            SetArray(visual, "whileLocked", new Object[] { go });
        }

        /// <summary>
        /// Paso 7: añade chispazos suaves y puramente visuales al panel de achique cuando el agua baja del 50 %.
        /// </summary>
        private static void AttachBilgePanelSparks()
        {
            var panel = Object.FindAnyObjectByType<BilgePumpPanel>();
            if (panel == null) return;

            var sparksRoot = new GameObject("Chispas_Achique");
            sparksRoot.transform.SetParent(panel.transform, false);
            sparksRoot.transform.localPosition = V(0f, 1.18f, -0.24f);

            var light = PointLight(sparksRoot.transform, Vector3.zero, new Color(1f, 0.72f, 0.32f), 0f, 3.8f);
            light.name = "Luz_Chispas_Achique";
            light.enabled = false;

            var ps = sparksRoot.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.28f, 0.55f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.7f, 1.6f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.025f, 0.055f);
            main.startColor = new Color(1f, 0.76f, 0.34f, 0.9f);
            main.gravityModifier = 0.65f;
            main.maxParticles = 24;
            var emission = ps.emission;
            emission.enabled = false;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 32f;
            shape.radius = 0.04f;
            var renderer = sparksRoot.GetComponent<ParticleSystemRenderer>();
            if (renderer != null)
            {
                renderer.sharedMaterial = M.Dust;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }

            var sparks = panel.gameObject.AddComponent<BilgePanelSparks>();
            SetRef(sparks, "panel", panel);
            SetRef(sparks, "sparkLight", light);
            SetRef(sparks, "sparkParticles", ps);
        }
    }
}
