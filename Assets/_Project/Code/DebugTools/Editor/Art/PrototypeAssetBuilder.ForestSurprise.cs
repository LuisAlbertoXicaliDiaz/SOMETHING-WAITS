using System.Collections.Generic;
using System.Linq;
using SomethingWaits.Players;
using SomethingWaits.World;
using Unity.Netcode;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using M = SomethingWaits.DebugTools.Editor.LabMaterials;

namespace SomethingWaits.DebugTools.Editor
{
    /// <summary>
    /// Misiones sorpresa del bosque (Docs/design/MISIONES_SORPRESA_PLAN.md): «La camioneta no arranca» y los sitios de piezas que comparte con «Pedir auxilio».
    /// Modelos de Blender: ArtSource/Props/PiezasCamioneta y el capó de Camioneta.bin.
    /// </summary>
    public static partial class PrototypeAssetBuilder
    {
        private const string SurpriseSettingsPath = "Assets/_Project/Data/World/SurpriseSettings.asset";
        private static Transform exitTruckRoot;

        /// <summary>
        /// Sitios posibles para las piezas: 14 zonas abiertas distintas, sin llave ni herramienta,
        /// a más de 20 m de la camioneta y sin tapar ninguna muestra del 07.
        /// </summary>
        private static readonly (string zone, string name, float x, float z, bool outdoor)[] TruckPieceSpots =
        {
            ("Laboratorio", "Laboratorio", -9.5f, -0.5f, false),
            ("Archivo", "Archivo", -1.6f, 7.2f, false),
            ("Comedor", "Comedor", -23.8f, -9.8f, false),
            ("Cocina", "Cocina", -34.4f, -10.8f, false),
            ("Cabana1", "Cabana1", -36.4f, 7.6f, false),
            ("Cabana2", "Cabana2", -36.8f, 18.2f, false),
            ("Cabana3", "Cabana3", -23.2f, 19.6f, false),
            ("Cabana4", "Cabana4", -51.6f, 0.2f, false),
            ("Embarcadero", "Embarcadero", -5.6f, 22.4f, false),
            ("GarajeOeste", "GarajeOeste", 21.8f, -24.4f, false),
            ("Calderas", "Calderas", 33.2f, -21.0f, false),
            ("Torre", "Torre", 11.5f, -19.7f, true),
            ("Acampada", "Acampada", -18.6f, -23.0f, true),
            ("SendaNorte", "SendaNorte", 10.0f, 15.8f, true),
        };

        private static Object[] BuildForestSurprises()
        {
            var settings = EnsureAsset<SurpriseSettings>(SurpriseSettingsPath);
            var parts = BakedProps.Load("ArtSource/Props/PiezasCamioneta/salida/PiezasCamioneta.bin", labMeshes);
            var skin = BakedProps.Skin("PiezasCamioneta");
            var truckParts = BakedProps.Load("ArtSource/Props/Camioneta/salida/Camioneta.bin", labMeshes);
            var truckSkin = BakedProps.Skin("Camioneta", "verde");

            var missionGo = new GameObject("Sorpresa_Camioneta");
            missionGo.transform.SetParent(labDynamic, false);
            missionGo.AddComponent<NetworkObject>();
            var repair = missionGo.AddComponent<TruckRepair>();
            var truckAudio = AddAudio(missionGo);
            truckAudio.spatialBlend = 1f;
            truckAudio.maxDistance = 24f;
            truckAudio.transform.position = ExitTruckAt;

            // Capó móvil y piezas montadas en la camioneta de salida.
            Transform hood = null;
            GameObject mountedBattery = null, mountedHose = null, mountedJerrycan = null;
            GameObject[] headlights = System.Array.Empty<GameObject>();
            if (exitTruckRoot != null)
            {
                hood = BakedProps.Put("Capo", exitTruckRoot, truckParts["Capo"], truckSkin, V(0f, 1.075f, 1.03f), Quaternion.identity, isStatic: false).transform;
                mountedBattery = BakedProps.Put("Bateria_Montada", exitTruckRoot, parts["Bateria"], skin, V(-0.46f, 0.735f, 1.32f), Quaternion.identity, isStatic: false);
                mountedHose = BakedProps.Put("Manguera_Montada", exitTruckRoot, parts["Manguera"], skin, V(-0.025f, 0.93f, 2.0f), Quaternion.identity, isStatic: false);
                mountedJerrycan = BakedProps.Put("Bidon_Montado", exitTruckRoot, parts["Bidon"], skin, V(-1.22f, 0f, 1.75f), Quaternion.Euler(0f, -70f, 0f), isStatic: false);
                mountedBattery.SetActive(false);
                mountedHose.SetActive(false);
                mountedJerrycan.SetActive(false);
                headlights = BuildTruckHeadlights(exitTruckRoot);
            }

            // Punto de montaje ante el capó.
            var mountAt = exitTruckRoot != null ? exitTruckRoot.TransformPoint(V(0f, 0f, 2.55f)) : ExitTruckAt + Vector3.forward * 2.55f;
            var mountGo = Interactive("Montar_Camioneta", mountAt, ExitTruckYaw, out var mountAudio);
            mountAudio.maxDistance = 18f;
            var mountLoop = AddAudio(mountGo);
            mountLoop.loop = true;
            mountLoop.spatialBlend = 1f;
            mountLoop.maxDistance = 18f;
            var mountBox = mountGo.AddComponent<BoxCollider>();
            mountBox.isTrigger = true;
            mountBox.center = V(0f, 1.0f, 0f);
            mountBox.size = V(1.8f, 1.3f, 0.85f);
            var mount = mountGo.AddComponent<TruckMount>();
            SetRef(mount, "audioSource", mountAudio);
            SetRef(mount, "loopSource", mountLoop);
            SetRef(mount, "repair", repair);

            // Cargador en la mesa de la garita, apartando los papeles y lejos del lanzadardos (x = 5.0).
            var charger = BuildBatteryCharger(parts, skin, repair);

            // Sitios de piezas repartidos en zonas abiertas.
            var spots = new List<Object>();
            var radioParts = new Parts("Auxilio");
            var glass = RadioGlass();
            foreach (var s in TruckPieceSpots)
            {
                float y = s.outdoor ? GroundHeight(s.x, s.z) : 0f;
                Vector3 at = V(s.x, y, s.z);
                if (Vector3.Distance(at, ExitTruckAt) < settings.MinPieceDistance)
                    Debug.LogWarning($"[PrototypeAssetBuilder] Pieza_{s.name} está a menos de {settings.MinPieceDistance} m de la camioneta.");
                if (NavMesh.SamplePosition(at, out var navHit, 1.5f, NavMesh.AllAreas))
                {
                    // El suelo de verdad: las tarimas del embarcadero y de las cabañas están por encima del terreno.
                    at = navHit.position;
                    if (Physics.Raycast(at + Vector3.up * 0.6f, Vector3.down, out var ground, 1.5f, ~(1 << ProbeLayer), QueryTriggerInteraction.Ignore)) at = ground.point;
                    else Debug.LogWarning($"[PrototypeAssetBuilder] Pieza_{s.name} no tiene suelo debajo de {at}.");
                    Debug.Log($"[PrototypeAssetBuilder] Pieza_{s.name} en {at}");
                }
                else
                    Debug.LogWarning($"[PrototypeAssetBuilder] Pieza_{s.name} no tiene malla de navegación cerca de {at}.");

                var spot = BuildPieceSpot(s.zone, s.name, at, s.name.Length * 37f,
                    (MissionPieceId.Battery, root => BakedProps.Put("Bateria", root, parts["Bateria"], skin, Vector3.zero, Quaternion.identity, isStatic: false)),
                    (MissionPieceId.Hose, root => BakedProps.Put("Manguera", root, parts["Manguera"], skin, V(0f, 0.09f, 0f), Quaternion.identity, isStatic: false)),
                    (MissionPieceId.Jerrycan, root => BakedProps.Put("Bidon", root, parts["Bidon"], skin, Vector3.zero, Quaternion.identity, isStatic: false)),
                    (MissionPieceId.Crystal, root => OnCrate(root, "Cristal", top => radioParts.Put("Cristal", top, V(0f, 0.020f, 0f), V(90f, 0f, 0f)))),
                    (MissionPieceId.Tube, root => OnCrate(root, "Lampara", top => LooseTube(radioParts, glass, top, V(0f, 0.015f, 0f), out _))),
                    (MissionPieceId.Telegraph, root => OnCrate(root, "Manipulador", top => LooseKey(radioParts, top, Vector3.zero, out _))));
                spots.Add(spot);
            }

            SetRef(repair, "settings", settings);
            SetArray(repair, "spots", spots.ToArray());
            SetRef(repair, "truckOrigin", exitTruckRoot);
            SetRef(repair, "hood", hood);
            SetRef(repair, "mountedBattery", mountedBattery);
            SetRef(repair, "mountedHose", mountedHose);
            SetRef(repair, "mountedJerrycan", mountedJerrycan);
            SetArray(repair, "headlights", headlights.Cast<Object>().ToArray());
            SetRef(repair, "truckAudio", truckAudio);
            Debug.Log($"[PrototypeAssetBuilder] Misión sorpresa camioneta: {spots.Count} sitios, cargador en {charger.transform.position}.");
            Physics.SyncTransforms();
            var distress = BuildDistress(settings, radioParts);
            SetArray(distress, "spots", spots.ToArray()); // los mismos sitios: solo hay una misión por partida
            return new Object[] { repair, distress };
        }

        private static BatteryCharger BuildBatteryCharger(Dictionary<string, Mesh> parts, Material skin, TruckRepair repair)
        {
            // Mesa de la garita: centro (4.5, 0, -35.05), yaw 180, parte plana z ∈ [-35.53, -34.925], cima y = 0.7625.
            // Ancho total cargador + batería = 0.62 m (x ∈ [3.865, 4.484]); lanzadardos queda en x = 5.0.
            var root = Interactive("Cargador_Garita", V(4.02f, 0.7625f, -35.24f), 0f, out var audio);
            audio.maxDistance = 16f;
            var hum = AddAudio(root);
            hum.loop = true;
            hum.spatialBlend = 1f;
            hum.maxDistance = 18f;
            hum.volume = 0.65f;

            var hit = root.AddComponent<BoxCollider>();
            hit.isTrigger = true;
            hit.center = V(0.15f, 0.16f, -0.04f);
            hit.size = V(0.68f, 0.34f, 0.36f);

            BakedProps.Put("Cargador", root.transform, parts["Cargador"], skin, Vector3.zero, Quaternion.identity, isStatic: false);
            var indicator = BakedProps.Put("Testigo", root.transform, parts["Testigo"], M.GlowAmber, Vector3.zero, Quaternion.identity, isStatic: false, shadows: false);
            var needle = BakedProps.Put("Aguja", root.transform, parts["Aguja"], skin, V(0.085f, 0.196f, -0.1145f), Quaternion.Euler(0f, 0f, 50f), isStatic: false).transform;
            var looseClamps = BakedProps.Put("PinzasSueltas", root.transform, parts["PinzasSueltas"], skin, Vector3.zero, Quaternion.identity, isStatic: false);
            var attachedClamps = BakedProps.Put("PinzasPuestas", root.transform, parts["PinzasPuestas"], skin, Vector3.zero, Quaternion.identity, isStatic: false);
            var battery = BakedProps.Put("Bateria", root.transform, parts["Bateria"], skin, V(0.34f, 0f, 0f), Quaternion.identity, isStatic: false);
            attachedClamps.SetActive(false);
            battery.SetActive(false);

            var light = PointLight(root.transform, V(-0.022f, 0.212f, -0.15f), new Color(1f, 0.2f, 0.14f), 0.7f, 1.8f);
            light.name = "Luz_Cargador";
            light.enabled = false;

            var charger = root.AddComponent<BatteryCharger>();
            SetRef(charger, "audioSource", audio);
            SetRef(charger, "humSource", hum);
            SetRef(charger, "repair", repair);
            SetRef(charger, "batteryVisual", battery);
            SetRef(charger, "looseClamps", looseClamps);
            SetRef(charger, "attachedClamps", attachedClamps);
            SetRef(charger, "needle", needle);
            SetRef(charger, "indicator", indicator.GetComponent<Renderer>());
            SetRef(charger, "statusLight", light);
            return charger;
        }

        private static GameObject[] BuildTruckHeadlights(Transform truck)
        {
            var shaft = FlashlightVisuals.BuildBeam(15f, 15f, 0.09f);
            shaft.hideFlags = HideFlags.None;
            shaft.name = "Haz_Faro_Reparada";
            AssetDatabase.AddObjectToAsset(shaft, labMeshes);
            var haloMat = GlowMaterial("Faro_Reparado_Halo", "SomethingWaits/LightGlow", "_Color", new Color(1f, 0.86f, 0.62f), 0f);
            haloMat.SetFloat("_Strength", 0.38f);
            var hazMat = GlowMaterial("Faro_Reparado_Haz", "SomethingWaits/LightGlow", "_Color", new Color(1f, 0.86f, 0.62f), 1f);
            hazMat.SetFloat("_Strength", 0.14f);
            var wrapper = new GameObject("Faros_Reparados");
            wrapper.transform.SetParent(truck, false);
            foreach (float s in new[] { -1f, 1f })
            {
                var lamp = PointLight(wrapper.transform, V(s * 0.70f, 0.88f, 2.46f), new Color(1f, 0.90f, 0.68f), 45f, 28f);
                lamp.name = s < 0f ? "Faro_Reparado_Izq" : "Faro_Reparado_Der";
                lamp.type = LightType.Spot;
                lamp.spotAngle = 64f;
                lamp.innerSpotAngle = 24f;
                lamp.shadows = LightShadows.None; // evita que LampShadows los encienda por su cuenta mientras están ocultos
                lamp.transform.localRotation = Quaternion.Euler(2.5f, s * 3f - 7f, 0f);
                var lens = VisualPart(PrimitiveType.Sphere, "Cristal", lamp.transform, V(0f, 0f, -0.06f), V(0.19f, 0.19f, 0.05f));
                lens.GetComponent<Renderer>().sharedMaterial = GlowMaterial("Flashlight_Lens", "Universal Render Pipeline/Unlit", "_BaseColor", new Color(6f, 5.6f, 4.8f), 0f);
                var halo = VisualPart(PrimitiveType.Quad, "Halo", lamp.transform, V(0f, 0f, 0.05f), Vector3.one * 2.2f);
                halo.GetComponent<Renderer>().sharedMaterial = haloMat;
                var cone = new GameObject("Haz", typeof(MeshFilter), typeof(MeshRenderer));
                cone.transform.SetParent(lamp.transform, false);
                cone.GetComponent<MeshFilter>().sharedMesh = shaft;
                var r = cone.GetComponent<MeshRenderer>();
                r.shadowCastingMode = ShadowCastingMode.Off;
                r.sharedMaterial = hazMat;
            }
            wrapper.SetActive(false);
            return new[] { wrapper };
        }
    }
}
