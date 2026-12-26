using System.Collections.Generic;
using System.Linq;
using SomethingWaits.World;
using UnityEditor;
using SomethingWaits.Players;
using UnityEngine;
using UnityEngine.Rendering;
using M = SomethingWaits.DebugTools.Editor.LabMaterials;

namespace SomethingWaits.DebugTools.Editor
{
    /// <summary>
    /// Lo último del bosque (usuario, 2026-12-26): grupos electrógenos repartidos por fuera de los edificios, que hay que encender y que se oyen
    /// de lejos, y la salida por la carretera en la camioneta. Generador y barrera, modelados en Blender (ArtSource/Props).
    /// </summary>
    public static partial class PrototypeAssetBuilder
    {
        /// <summary>
        /// Sitios posibles, siempre al aire libre y con la espalda contra una pared: la partida elige tres. El nombre es el que sale en el objetivo.
        /// El orden no se cambia: el índice es el bit de la máscara de la partida.
        /// </summary>
        private static readonly (string id, string name, float x, float z, float yaw)[] ForestGeneratorSpots =
        {
            ("Estacion", "el de detrás de la estación", 7.75f, 10.78f, 180f), ("Comedor", "el del comedor", -25.4f, -16.78f, 0f), ("Cabanas", "el de las cabañas", -26.78f, 19.6f, 90f),
            ("Lago", "el de la casa de botes", -1.22f, 22.4f, -90f), ("Garaje", "el del garaje", 21.4f, -16.22f, 180f), ("Antena", "el de la antena", 25.3f, 4.28f, 180f),
            ("Teleferico", "el del teleférico", -26.78f, 34.6f, 90f), ("Colonia", "el de la cabaña 6", -56.22f, 24.4f, -90f),
        };

        private static readonly Vector3 ExitTruckAt = new(-3.4f, 0f, -42.6f), ExitBarrierAt = new(2.95f, 0f, -46.75f);
        /// <summary>De cara a la carretera: cuando la barrera se levanta, solo hay que arrancar.</summary>
        private const float ExitTruckYaw = 190f;

        private static Object[] BuildForestGenerators()
        {
            var parts = BakedProps.Load("ArtSource/Props/Generador/salida/Generador.bin", labMeshes);
            var skin = BakedProps.Skin("Generador");
            var made = new List<Object>();
            foreach (var s in ForestGeneratorSpots)
            {
                var root = Interactive("Generador_" + s.id, V(s.x, GroundHeight(s.x, s.z), s.z), s.yaw, out var audio);
                audio.maxDistance = 48f;
                audio.minDistance = 3f;
                var hum = AddAudio(root);
                hum.loop = true;
                hum.volume = 0.8f;
                hum.minDistance = 2.5f;
                hum.maxDistance = 48f;
                var box = root.AddComponent<BoxCollider>();
                box.center = V(0f, 0.68f, 0f);
                box.size = V(1.92f, 1.40f, 0.84f);
                Transform Part(string name, Vector3 at) => BakedProps.Put(name, root.transform, parts[name], skin, at, Quaternion.identity, isStatic: false).transform;
                var body = Part("Cuerpo", Vector3.zero);
                var lever = Part("Palanca", V(0.215f, 0.520f, -0.335f));
                var fan = Part("Ventilador", V(-0.732f, 0.545f, 0f));
                var lamp = BakedProps.Put("Testigo", root.transform, parts["Testigo"], M.GlowAmber, Vector3.zero, Quaternion.identity, isStatic: false, shadows: false);
                var glow = PointLight(root.transform, V(0.50f, 1.34f, -0.35f), new Color(1f, 0.62f, 0.18f), 1.6f, 4.6f);
                glow.enabled = false;

                var smoke = CampParticles(root.transform, "Humo", 1.44f, 40, 9f, out var main, out var renderer);
                smoke.transform.localPosition = V(-0.65f, 1.44f, 0.155f);
                main.prewarm = false;
                main.startLifetime = new ParticleSystem.MinMaxCurve(2.2f, 3.6f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(0.9f, 1.5f);
                main.startSize = new ParticleSystem.MinMaxCurve(0.16f, 0.30f);
                main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
                main.startColor = new Color(0.07f, 0.07f, 0.075f, 0.5f);
                var shape = smoke.shape;
                shape.radius = 0.02f;
                var grow = smoke.sizeOverLifetime;
                grow.enabled = true;
                grow.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.6f, 1f, 4.2f));
                Fade(smoke, 0.08f, 1f, 0.45f);
                renderer.sharedMaterial = M.CampSmoke;

                var g = root.AddComponent<NetworkGenerator>();
                SetRef(g, "audioSource", audio);
                SetRef(g, "humSource", hum);
                SetFloat(g, "startupSeconds", 5.5f);
                SetBool(g, "requiresFuse", true); // el «fusible» son las seis muestras: hasta entonces están precintados
                SetBool(g, "canTurnOff", false);
                SetString(g, "zoneName", s.name);
                SetString(g, "waitingPrompt", "Precintado: primero, las seis muestras");
                SetFloat(g, "noiseSeconds", 40f);
                SetFloat(g, "noiseInterval", 5f);
                SetString(g, "startClip", "generador_arranque");
                SetString(g, "humClip", "generador_marcha");
                SetRef(g, "indicatorRenderer", lamp.GetComponent<Renderer>());
                SetRef(g, "statusLight", glow);
                var motion = root.AddComponent<GeneratorMotion>();
                SetRef(motion, "body", body);
                SetRef(motion, "fan", fan);
                SetRef(motion, "lever", lever);
                SetRef(motion, "smoke", smoke);
                SetRef(motion, "hum", hum);
                made.Add(g);
            }
            return made.ToArray();
        }

        // ---------------- Salida ----------------

        /// <summary>Faros de la camioneta aparcada, solo para el primer plano de la cinemática de inicio.</summary>
        private static void BuildIntroHeadlights(Transform parent, IntroCamera camera)
        {
            var root = new GameObject("Intro_Faros").transform;
            root.SetParent(parent, false);
            root.SetPositionAndRotation(ExitTruckAt, Quaternion.Euler(0f, ExitTruckYaw, 0f)); // el morro, hacia la salida y la cámara
            var shaft = FlashlightVisuals.BuildBeam(15f, 15f, 0.09f);
            shaft.hideFlags = HideFlags.None;
            shaft.name = "Haz_Faro";
            AssetDatabase.AddObjectToAsset(shaft, labMeshes);
            var lamps = new List<Object>();
            var glows = new List<Object>();
            var shafts = new List<Object>();
            var tails = new List<Object>();
            foreach (float s in new[] { -1f, 1f })
            {
                var lamp = PointLight(root, V(s * 0.70f, 0.88f, 2.46f), new Color(1f, 0.90f, 0.68f), 130f, 40f);
                lamp.name = "Faro";
                lamp.type = LightType.Spot;
                lamp.spotAngle = 64f;
                lamp.innerSpotAngle = 24f;
                lamp.shadows = LightShadows.Soft;
                lamp.transform.localRotation = Quaternion.Euler(2.5f, s * 3f - 7f, 0f); // hacia la barrera
                lamps.Add(lamp);
                var lens = VisualPart(PrimitiveType.Sphere, "Cristal", lamp.transform, V(0f, 0f, -0.06f), V(0.19f, 0.19f, 0.05f));
                lens.GetComponent<Renderer>().sharedMaterial = GlowMaterial("Flashlight_Lens", "Universal Render Pipeline/Unlit", "_BaseColor", new Color(6f, 5.6f, 4.8f), 0f);
                var halo = VisualPart(PrimitiveType.Quad, "Halo", lamp.transform, V(0f, 0f, 0.05f), Vector3.one * 3.4f);
                halo.GetComponent<Renderer>().sharedMaterial = GlowMaterial("Faro_Halo", "SomethingWaits/LightGlow", "_Color", new Color(1f, 0.86f, 0.62f), 0f);
                glows.Add(halo.GetComponent<Renderer>());
                var cone = new GameObject("Haz", typeof(MeshFilter), typeof(MeshRenderer));
                cone.transform.SetParent(lamp.transform, false);
                cone.GetComponent<MeshFilter>().sharedMesh = shaft;
                var r = cone.GetComponent<MeshRenderer>();
                r.shadowCastingMode = ShadowCastingMode.Off;
                r.sharedMaterial = GlowMaterial("Faro_Haz", "SomethingWaits/LightGlow", "_Color", new Color(1f, 0.86f, 0.62f), 1f);
                shafts.Add(r);
            }
            // Los pilotos, que tiñen de rojo la valla de atrás.
            foreach (float s in new[] { -1f, 1f })
            {
                var red = VisualPart(PrimitiveType.Quad, "Piloto", root, V(s * 0.86f, 0.90f, -2.52f), Vector3.one * 1.1f);
                red.GetComponent<Renderer>().sharedMaterial = GlowMaterial("Piloto_Halo", "SomethingWaits/LightGlow", "_Color", new Color(1f, 0.10f, 0.05f), 0f);
                tails.Add(red.GetComponent<Renderer>());
            }
            var back = PointLight(root, V(0f, 0.75f, -3.1f), new Color(1f, 0.12f, 0.07f), 4f, 7f);
            back.name = "Luz_Trasera";
            var sound = root.gameObject.AddComponent<AudioSource>();
            sound.playOnAwake = false;
            sound.loop = true;
            sound.spatialBlend = 0f;
            var lights = root.gameObject.AddComponent<IntroHeadlights>();
            SetArray(lights, "lamps", lamps.ToArray());
            SetArray(lights, "halos", glows.ToArray());
            SetArray(lights, "shafts", shafts.ToArray());
            SetArray(lights, "tails", tails.ToArray());
            SetRef(lights, "back", back);
            SetRef(lights, "engine", sound);
            root.gameObject.SetActive(false);
            SetRef(camera, "headlights", lights);
        }

        /// <summary>
        /// La camioneta (quieta, la pone <see cref="BuildForestGate"/>) y la barrera de la carretera. Lleva el nombre y las fases del ascensor del
        /// laboratorio porque para la misión es lo mismo: algo que tarda, se abre y se va cuando están todos.
        /// </summary>
        private static NetworkElevator BuildForestExit()
        {
            var root = Interactive("Ascensor", ExitTruckAt, ExitTruckYaw, out var audio);
            audio.maxDistance = 30f;
            var exit = root.AddComponent<NetworkElevator>();
            SetRef(exit, "audioSource", audio);
            SetFloat(exit, "arrivalSeconds", 20f); // lo mismo que el ascensor: los últimos segundos hay que aguantarlos
            SetFloat(exit, "doorSeconds", 2.4f); // lo que tose el motor
            SetProperty(exit, "cabin", p => p.boundsValue = new Bounds(V(0f, 1.2f, 0f), V(4.7f, 2.8f, 7.6f))); // la camioneta y paso y medio alrededor

            // Intermitentes de avería, que se encienden con la barrera.
            var hazards = new List<Object>();
            foreach (float z in new[] { 2.45f, -2.62f })
            {
                var light = PointLight(root.transform, V(0.8f, 0.95f, z), new Color(1f, 0.55f, 0.12f), 4f, 6f);
                light.name = "Intermitente";
                light.gameObject.SetActive(false);
                hazards.Add(light);
            }

            var parts = BakedProps.Load("ArtSource/Props/Barrera/salida/Barrera.bin", labMeshes);
            var skin = BakedProps.Skin("Barrera");
            var barrier = new GameObject("Barrera").transform;
            barrier.SetParent(root.transform, false);
            barrier.SetPositionAndRotation(V(ExitBarrierAt.x, GroundHeight(ExitBarrierAt.x, ExitBarrierAt.z), ExitBarrierAt.z), Quaternion.Euler(0f, 0f, 0f));
            BakedProps.Put("Cuerpo", barrier, parts["Cuerpo"], skin, Vector3.zero, Quaternion.identity, isStatic: false);
            var post = barrier.gameObject.AddComponent<BoxCollider>();
            post.center = V(0f, 0.6f, 0f);
            post.size = V(0.48f, 1.25f, 0.40f);
            var boom = BakedProps.Put("Pluma", barrier, parts["Pluma"], skin, V(0f, 1.030f, 0.265f), Quaternion.identity, isStatic: false);
            var arm = boom.AddComponent<BoxCollider>();
            arm.center = V(-2.9f, -0.08f, 0f);
            arm.size = V(5.6f, 0.3f, 0.10f);
            var lens = BakedProps.Put("Testigo", barrier, parts["Testigo"], M.GlowAmber, Vector3.zero, Quaternion.identity, isStatic: false, shadows: false);
            var beacon = PointLight(barrier, V(0f, 1.62f, 0f), new Color(1f, 0.55f, 0.12f), 5f, 9f);
            beacon.name = "Baliza";
            lens.transform.SetParent(beacon.transform, true); // la lente solo luce cuando gira
            beacon.gameObject.SetActive(false);
            hazards.Add(beacon);
            var bell = AddAudio(barrier.gameObject);
            bell.loop = true;
            bell.volume = 0.5f;
            bell.minDistance = 3f;
            bell.maxDistance = 45f;
            SetArray(exit, "beacons", hazards.ToArray());
            SetRef(exit, "siren", bell);
            SetRef(exit, "barrier", boom.transform);
            return exit;
        }
    }
}
