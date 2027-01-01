using System.Collections.Generic;
using System.Linq;
using SomethingWaits.World;
using Unity.Netcode;
using UnityEngine;
using M = SomethingWaits.DebugTools.Editor.LabMaterials;

namespace SomethingWaits.DebugTools.Editor
{
    /// <summary>
    /// Misiones sorpresa del laboratorio: «Presión en Criogenia» y «El traslado». Modelos de Blender (ArtSource/Props/Presion y Traslado) y sus
    /// medidas en Docs/design/MISIONES_SORPRESA_PLAN.md. Las paredes y los suelos se buscan: no tapan nada de lo que ya hay.
    /// </summary>
    public static partial class PrototypeAssetBuilder
    {
        /// <summary>Salas a las que se llega sin llave ni herramienta. El resto del mapa no vale para una pieza.</summary>
        private static readonly string[] OpenLabZones =
        {
            "Laboratorio", "Almacen", "Taller", "Vestuarios", "Dormitorios", "Bombas", "Archivo", "Muelle", "Bioterio", "Sotano",
            "Recepcion", "Quirofano", "Deposito", "Nido", "Terapia", "ArchivoMedico",
        };

        private static Object[] BuildLabSurprises()
        {
            var settings = EnsureAsset<SurpriseSettings>(SurpriseSettingsPath);
            var probes = BuildProbes();
            var pressure = new Parts("Presion");
            var transfer = new Parts("Traslado");
            // Primero lo que necesita una pared concreta; las piezas, en lo que quede.
            var made = new Object[] { BuildPressure(settings, pressure), BuildTransfer(settings, transfer) };
            Physics.SyncTransforms();
            var spots = BuildLabPieceSpots(pressure, transfer);
            Object.DestroyImmediate(probes.gameObject);
            foreach (var mission in made) SetArray(mission, "spots", spots);
            Debug.Log($"[PrototypeAssetBuilder] Misiones sorpresa del laboratorio: {spots.Length} sitios de piezas.");
            return made;
        }

        /// <summary>Las mallas y el material de un modelo de Blender.</summary>
        private sealed class Parts
        {
            private readonly Dictionary<string, Mesh> meshes;
            public readonly Material Skin;
            public Parts(string model)
            {
                meshes = BakedProps.Load($"ArtSource/Props/{model}/salida/{model}.bin", labMeshes);
                Skin = BakedProps.Skin(model);
            }

            public GameObject Put(string part, Transform parent, Vector3 at = default, Vector3 turn = default, Material material = null, string name = null, bool shadows = true) =>
                BakedProps.Put(name ?? part, parent, meshes[part], material != null ? material : Skin, at, Quaternion.Euler(turn), isStatic: false, shadows: shadows);
        }

        private static Object[] BuildLabPieceSpots(Parts pressure, Parts transfer)
        {
            var spots = new List<Object>();
            var zones = LabScatterZones().ToDictionary(z => z.Name);
            foreach (string name in OpenLabZones)
            {
                var zone = zones[name];
                var area = name switch
                {
                    "Sotano" => Rect.MinMaxRect(BaseX0 + 0.3f, BaseZ0 + 0.3f, -4.3f, -6.3f), // el taller: seco y sin cadenas
                    "Bioterio" => Rect.MinMaxRect(4.3f, 46.3f, 23.7f, VivZ1 - 0.3f),         // los corrales: sin llaves
                    _ => zone.Area,
                };
                if (!FindFloor(name, area, zone.Floor, V(0f, 0f, -18.6f), out var at)) continue;
                GameObject Wheel(Transform root) => pressure.Put("Volante", root, V(0f, 0.030f, 0f), V(90f, 0f, 0f));
                GameObject Key(Transform root) => OnCrate(root, "Llave", top => transfer.Put("Llave", top, V(0f, 0.0195f, 0f), V(0f, 35f, -90f)));
                spots.Add(BuildPieceSpot(name, name, at, name.Length * 37f,
                    (MissionPieceId.WheelA, Wheel), (MissionPieceId.WheelB, Wheel), (MissionPieceId.ClampKeyA, Key), (MissionPieceId.ClampKeyB, Key)));
                Physics.SyncTransforms();
                Debug.Log($"[PrototypeAssetBuilder] Pieza de {name} en {at}");
            }
            return spots.ToArray();
        }

        // ---------------- Presión en Criogenia ----------------

        private static PressureMission BuildPressure(SurpriseSettings settings, Parts parts)
        {
            var go = new GameObject("Sorpresa_Presion");
            go.transform.SetParent(labDynamic, false);
            go.AddComponent<NetworkObject>();
            var mission = go.AddComponent<PressureMission>();
            var props = new List<Object>();
            var lamps = new Object[18];
            string[] rooms = { "Contencion", "Laboratorio", "Bombas" };

            // El manómetro con los tres avisadores debajo.
            FindWall("El manómetro", Rect.MinMaxRect(-20f, 12f, -12f, 26f), 0f, V(-15.2f, 0f, 12f), new WallNeed(-0.45f, 0.45f, 0.58f, 1.95f, 0.20f), out var at, out float yaw);
            go.transform.SetPositionAndRotation(at + Vector3.up * 1.55f, Quaternion.Euler(0f, yaw, 0f));
            var gaugeAudio = AddAudio(go);
            gaugeAudio.maxDistance = 18f;
            var gauge = Holder("Cuerpo_Manometro", go.transform);
            props.Add(gauge);
            parts.Put("Manometro", gauge.transform);
            AddBox(gauge, V(0f, -0.07f, -0.06f), V(0.75f, 0.87f, 0.12f), trigger: false);
            var needle = parts.Put("Aguja", gauge.transform, V(0f, 0f, -0.100f), V(0f, 0f, 120f), shadows: false).transform;
            var greens = new[] { "Facil", "Normal", "Dificil", "Pesadilla" }.Select(d => (Object)parts.Put("Franja_" + d, gauge.transform, V(0f, 0f, -0.106f), shadows: false).transform).ToArray();
            for (int i = 1; i < greens.Length; i++) ((Transform)greens[i]).gameObject.SetActive(false);
            var dial = PointLight(gauge.transform, V(0f, 0.55f, -0.75f), new Color(1f, 0.86f, 0.62f), 0.35f, 2.2f); // se lee desde los avisadores
            dial.name = "Luz_Manometro";

            void Lamps(Transform parent, float x, int first)
            {
                string[] names = { "Mas", "Quieta", "Menos" };
                for (int k = 0; k < 3; k++) lamps[first + k] = parts.Put(names[k], parent, V(x, 0.062f - 0.062f * k, -0.096f), shadows: false).GetComponent<Renderer>();
            }

            var right = Quaternion.Euler(0f, yaw, 0f) * Vector3.right;
            for (int i = 0; i < 3; i++)
            {
                var root = Interactive("Avisador_" + rooms[i], at + Vector3.up * 0.80f + right * (0.30f * (i - 1)), yaw, out var audio);
                audio.maxDistance = 10f;
                AddBox(root, V(0f, -0.02f, -0.07f), V(0.24f, 0.38f, 0.16f), trigger: true);
                var body = Holder("Cuerpo", root.transform);
                props.Add(body);
                parts.Put("Avisador", body.transform);
                parts.Put("Rotulo_" + rooms[i], body.transform, V(0f, 0.122f, -0.0915f), shadows: false);
                var button = parts.Put("Pulsador", body.transform, V(0.048f, 0f, -0.092f), shadows: false).transform;
                Lamps(body.transform, -0.045f, i * 6);
                var caller = root.AddComponent<PressureCaller>();
                SetRef(caller, "audioSource", audio);
                SetRef(caller, "mission", mission);
                SetInt(caller, "valve", i);
                SetRef(caller, "button", button);
            }

            // Una válvula por sala, con su repetidor a la derecha.
            var where = new (Rect area, Vector3 hint)[]
            {
                (Rect.MinMaxRect(-12f, 14f, 6f, 26f), V(6f, 0f, 23f)),
                (Rect.MinMaxRect(-20f, -6f, -2f, 12f), V(-2f, 0f, 2f)),
                (Rect.MinMaxRect(16f, -14f, 30f, -1f), V(30f, 0f, -9f)),
            };
            var wheels = new Object[3];
            var pointers = new Object[3];
            var valveAudio = new Object[3];
            var glow = new Object[3];
            for (int i = 0; i < 3; i++)
            {
                FindWall("La válvula de " + rooms[i], where[i].area, 0f, where[i].hint, new WallNeed(-0.26f, 0.54f, 0.66f, 1.84f, 0.36f), out var foot, out float turn);
                var valve = Holder("Valvula_" + rooms[i], labDynamic, foot + Vector3.up * 1.25f);
                valve.transform.rotation = Quaternion.Euler(0f, turn, 0f);
                var audio = AddAudio(valve);
                audio.maxDistance = 20f;
                valveAudio[i] = audio;
                var body = Holder("Cuerpo", valve.transform);
                props.Add(body);
                parts.Put("Valvula", body.transform);
                AddBox(body, V(0f, 0f, -0.10f), V(0.34f, 1.10f, 0.20f), trigger: false); // el volante queda fuera: la mira llega a él
                pointers[i] = parts.Put("Indice", body.transform, V(-0.08f, 0.262f, -0.224f), shadows: false).transform;
                wheels[i] = parts.Put("Volante", body.transform, V(0f, 0f, -0.300f));
                parts.Put("Repetidor", body.transform, V(0.42f, 0.20f, 0f));
                var repeater = Holder("Luces", body.transform, V(0.42f, 0.20f, 0f)).transform;
                parts.Put("Rotulo_" + rooms[i], repeater, V(0f, 0.122f, -0.0915f), shadows: false);
                Lamps(repeater, 0f, i * 6 + 3);
                var light = PointLight(repeater, V(0f, 0.10f, -0.60f), Color.white, 0.55f, 3.4f);
                light.name = "Luz_Aviso";
                light.enabled = false;
                glow[i] = light;
                foreach (bool opens in new[] { true, false })
                {
                    var half = Interactive($"Volante_{rooms[i]}_{(opens ? "Abrir" : "Cerrar")}", valve.transform.TransformPoint(V(opens ? -0.13f : 0.13f, 0f, -0.27f)), turn, out var halfAudio);
                    halfAudio.maxDistance = 12f;
                    AddBox(half, Vector3.zero, V(0.26f, 0.52f, 0.16f), trigger: true);
                    var handle = half.AddComponent<PressureHandle>();
                    SetRef(handle, "audioSource", halfAudio);
                    SetRef(handle, "mission", mission);
                    SetInt(handle, "valve", i);
                    SetBool(handle, "opens", opens);
                }
                Physics.SyncTransforms();
            }

            SetRef(mission, "settings", settings);
            SetArray(mission, "props", props.ToArray());
            SetRef(mission, "needle", needle);
            SetArray(mission, "greens", greens);
            SetRef(mission, "gaugeAudio", gaugeAudio);
            SetArray(mission, "wheels", wheels);
            SetArray(mission, "pointers", pointers);
            SetArray(mission, "valveAudio", valveAudio);
            SetArray(mission, "lamps", lamps);
            SetRef(mission, "lampOff", parts.Skin);
            SetRef(mission, "lampMore", M.GlowGreen);
            SetRef(mission, "lampHold", M.GlowAmber);
            SetRef(mission, "lampLess", M.GlowRed);
            SetArray(mission, "glow", glow);
            return mission;
        }

        // ---------------- El traslado ----------------

        private static TransferMission BuildTransfer(SurpriseSettings settings, Parts parts)
        {
            var go = new GameObject("Sorpresa_Traslado");
            go.transform.SetParent(labDynamic, false);
            go.AddComponent<NetworkObject>();
            var mission = go.AddComponent<TransferMission>();

            // La base, al lado del ascensor.
            FindWall("La base de la cápsula", Rect.MinMaxRect(6f, 14f, 16f, 26f), 0f, V(9f, 0f, 26f), new WallNeed(-0.38f, 0.38f, 0f, 0.9f, 0.58f), out var at, out float yaw);
            var standRoot = Interactive("Base_Capsula", at - Quaternion.Euler(0f, yaw, 0f) * Vector3.forward * 0.30f, yaw, out var standAudio);
            standAudio.maxDistance = 16f;
            AddBox(standRoot, V(0f, 0.42f, 0f), V(0.78f, 0.84f, 0.60f), trigger: true);
            var standBody = Holder("Cuerpo", standRoot.transform);
            parts.Put("Base", standBody.transform);
            Blocks(standBody, V(0f, 0.25f, 0f), V(0.66f, 0.50f, 0.50f));
            var pilot = parts.Put("Piloto", standBody.transform, V(0.062f, 0.372f, -0.108f), material: M.GlowRed, shadows: false).GetComponent<Renderer>();
            var standLight = PointLight(standBody.transform, V(0.062f, 0.45f, -0.45f), new Color(1f, 0.25f, 0.15f), 0.6f, 1.8f);
            standLight.name = "Luz_Base";
            var stand = standRoot.AddComponent<CapsuleStand>();
            SetRef(stand, "audioSource", standAudio);
            SetRef(stand, "mission", mission);

            // Un anclaje por sitio posible; el host elige.
            var anchors = new List<Object>();
            foreach (var (place, area, floor, hint) in new[]
            {
                ("Sotano", Rect.MinMaxRect(BaseX0, BaseZ0, -4f, -6f), BaseY, B(-12f, -24f)),
                ("Quirofano", Rect.MinMaxRect(20f, -24f, 30f, -14f), Upper, U(30f, -21f)),
                ("Muelle", Rect.MinMaxRect(DockX0, DockZ0, DockX1, DockZ1), 0f, V(54f, 0f, DockZ0)),
            })
            {
                FindWall("El anclaje de " + place, area, floor, hint, new WallNeed(-0.36f, 0.36f, 0.98f, 1.52f, 0.40f), out var foot, out float turn);
                var root = Interactive("Anclaje_" + place, foot + Vector3.up * 1.25f, turn, out var audio);
                audio.maxDistance = 16f;
                var loop = AddAudio(root);
                loop.loop = true;
                loop.maxDistance = 20f;
                AddBox(root, V(0f, 0f, -0.21f), V(0.72f, 0.52f, 0.42f), trigger: true);
                var body = Holder("Cuerpo", root.transform);
                parts.Put("Anclaje", body.transform);
                AddBox(body, V(0f, 0f, -0.03f), V(0.62f, 0.46f, 0.06f), trigger: false);
                var left = parts.Put("Garra_Izquierda", body.transform, V(-0.160f, 0.175f, -0.072f)).transform;
                var right = parts.Put("Garra_Derecha", body.transform, V(0.160f, 0.175f, -0.072f)).transform;
                var keys = new[] { -0.268f, 0.268f }.Select(x => (Object)parts.Put("Llave", body.transform, V(x, 0.180f, -0.075f)).transform).ToArray();
                foreach (Transform k in keys) k.gameObject.SetActive(false);
                body.SetActive(false);
                var anchor = root.AddComponent<CapsuleAnchor>();
                SetRef(anchor, "audioSource", audio);
                SetRef(anchor, "mission", mission);
                SetString(anchor, "place", place);
                SetRef(anchor, "body", body);
                SetRef(anchor, "leftClaw", left);
                SetRef(anchor, "rightClaw", right);
                SetArray(anchor, "keys", keys);
                SetRef(anchor, "loopSource", loop);
                anchors.Add(anchor);
                Physics.SyncTransforms();
            }

            var first = ((CapsuleAnchor)anchors[0]).transform;
            var capsuleRoot = Interactive("Capsula", first.TransformPoint(V(0f, 0f, -0.215f)), first.eulerAngles.y, out var capsuleAudio);
            capsuleAudio.maxDistance = 20f;
            var heartAudio = AddAudio(capsuleRoot);
            heartAudio.minDistance = 0.8f;
            AddBox(capsuleRoot, Vector3.zero, V(0.58f, 0.34f, 0.30f), trigger: true); // no frena a nadie
            var capsuleBody = Holder("Cuerpo", capsuleRoot.transform);
            parts.Put("Capsula", capsuleBody.transform);
            parts.Put("Vidrio", capsuleBody.transform, material: BakedProps.Skin("Traslado", file: "Traslado_vidrio", tint: new Color(0.55f, 0.70f, 0.66f), clear: 0.22f), shadows: false);
            var heart = parts.Put("Latido", capsuleBody.transform, shadows: false).transform;
            heart.localScale = Vector3.one * 0.92f;
            var glow = PointLight(capsuleBody.transform, V(0f, 0.12f, -0.34f), new Color(1f, 0.20f, 0.13f), 0.4f, 2.4f);
            glow.name = "Luz_Latido";
            var capsule = capsuleRoot.AddComponent<CapsuleBody>();
            SetRef(capsule, "audioSource", capsuleAudio);
            SetRef(capsule, "mission", mission);
            SetRef(capsule, "body", capsuleBody);
            SetRef(capsule, "heart", heart);
            SetRef(capsule, "glow", glow);
            SetRef(capsule, "heartSource", heartAudio);

            SetRef(mission, "settings", settings);
            SetArray(mission, "props", new Object[] { standBody });
            SetArray(mission, "anchors", anchors.ToArray());
            SetRef(mission, "capsule", capsule);
            SetRef(mission, "stand", standRoot.transform);
            SetRef(mission, "standPilot", pilot);
            SetRef(mission, "pilotRed", M.GlowRed);
            SetRef(mission, "pilotGreen", M.GlowGreen);
            SetRef(mission, "standAudio", standAudio);
            return mission;
        }
    }
}
