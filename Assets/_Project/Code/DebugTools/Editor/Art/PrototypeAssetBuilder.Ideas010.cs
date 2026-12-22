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
            // 2. Sala de lavado del Bioterio (muro oeste, lejos de las 4 puertas, del escondite en (35.4, 33.4) y del conducto en (22, 34))
            BuildSteamValve("Valvula_Vapor_Bioterio_Lavado", V(22.18f, 1.35f, 41.2f), 90f, valveSettings, new Vector3(0f, -0.15f, 1.6f));
            // 3. Pasillo entre Bombas y Muelle (centro del corredor x 30..36, z -8.75..-6.75; 3 m de cada puerta)
            BuildSteamValve("Valvula_Vapor_Pasillo_Bombas_Muelle", V(33.0f, 1.35f, -6.92f), 180f, valveSettings, new Vector3(0f, -0.15f, 0.85f));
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
            wm.Cylinder(M.MetalRed, V(0f, 0f, -0.02f), V(0f, 0f, 0.02f), 0.18f, 16);
            wm.Box(M.MetalDark, V(0f, 0f, 0f), V(0.32f, 0.035f, 0.025f), 0.004f);
            wm.Box(M.MetalDark, V(0f, 0f, 0f), V(0.035f, 0.32f, 0.025f), 0.004f);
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
    }
}
