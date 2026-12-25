using System.Collections.Generic;
using System.Linq;
using SomethingWaits.Inventory;
using SomethingWaits.World;
using Unity.Netcode;
using UnityEngine;
using M = SomethingWaits.DebugTools.Editor.LabMaterials;

namespace SomethingWaits.DebugTools.Editor
{
    /// <summary>
    /// Encargos para explorar el bosque (usuario, 2026-12-24). Ninguno hace falta para escapar:
    /// la ronda del guarda (cinco relojes), la línea de la antena (tres cajas, en su orden) la luz del lago (tres faroles) y las tres columnas de humo que se miran desde la torre (PrototypeAssetBuilder.ForestTower).
    /// </summary>
    public static partial class PrototypeAssetBuilder
    {
        private static readonly (string name, float x, float z, float yaw)[] RoundClocks =
        {
            ("Verja", 3.2f, -32.2f, -90f), ("Comedor", -16.2f, -8.1f, 180f), ("Cabanas", -30.6f, 13.5f, 140f), ("Lago", -2.9f, 17.4f, -90f), ("Antena", 28.0f, 7.2f, 0f),
        };

        /// <summary>En el orden en que se conectan.</summary>
        private static readonly (string name, float x, float z, float yaw)[] LineBoxes =
        {
            ("Garaje", 23.6f, -14.4f, 0f), ("Estacion", 16.9f, 0.7f, -70f), ("Antena", 31.2f, 12.4f, -60f),
        };

        private static readonly (string name, float x, float z, float yaw)[] LakeLanterns =
        {
            ("Acampada", -19.9f, -23.4f, 180f), ("Cabana3", -20.8f, 15.8f, -90f), ("Muelle", -6.3f, 31.2f, 90f),
        };

        private static readonly Vector3 ShoreCrateAt = new(-11.0f, 0f, 20.6f);

        /// <summary>Donde no conviene que crezca nada delante.</summary>
        private static IEnumerable<Vector2> ErrandSpots() =>
            RoundClocks.Concat(LineBoxes).Concat(LakeLanterns).Select(s => new Vector2(s.x, s.z)).Append(new Vector2(ShoreCrateAt.x, ShoreCrateAt.z)).Concat(SignalFires.Select(s => new Vector2(s.x, s.z)));

        private static readonly List<(NetworkContainer container, ItemDefinition[] items, string note, string title, string body)> errandRewards = new();

        private static NetworkErrand BuildForestErrands()
        {
            errandRewards.Clear();
            var chest = RewardBox("Arcon_Guarda", V(3.0f, 0f, 0.36f), 180f);
            var crate = RewardBox("Caja_Orilla", V(ShoreCrateAt.x, GroundHeight(ShoreCrateAt.x, ShoreCrateAt.z) + 0.02f, ShoreCrateAt.z), -60f);
            errandRewards.Add((chest, new[] { dartGunItem, syringeItem, batteryItem }, "Bosque_Ronda", "Última ronda",
                "Treinta años firmando cinco relojes. Lo hacía para demostrar que alguien pasaba por aquí de noche.\n\nEl último invierno llegué a la verja y el reloj ya estaba firmado. Con mi letra. Marcaba diez minutos más que el mío.\n\nDejo el arcón cerrado. Quien complete la ronda entera, que se quede lo que hay. Se lo habrá ganado antes que yo."));
            errandRewards.Add((crate, new[] { decoyItem, syringeItem, batteryItem }, "Bosque_Orilla", "Dentro de la caja, seco",
                "Si lees esto es que habéis encendido los tres.\n\nNo son para que veamos el lago. Son para que lo que hay en el lago sepa dónde está la orilla. Lleva cuatro años dando vueltas y cada noche deja algo en la arena, como quien paga.\n\nHoy ha dejado esta caja. Las mantas son nuestras. Las perdimos el año que viene."));

            // ---- 1. La ronda del guarda ----
            var clocks = RoundClocks.Select((s, i) => BuildRoundClock(s.name, V(s.x, GroundHeight(s.x, s.z), s.z), s.yaw, i)).ToArray();
            Errand("Encargo_1_Ronda", "La ronda del guarda", "Ronda completa: el arcón del vestíbulo ya se puede abrir", clocks, chest);

            // ---- 2. La línea de la antena ----
            var boxes = LineBoxes.Select((s, i) => BuildLineBox(s.name, V(s.x, GroundHeight(s.x, s.z), s.z), s.yaw, i)).ToArray();
            var line = Errand("Encargo_2_Linea", "La línea de la antena", "La antena vuelve a oír: ya se sabe en qué edificio está cada muestra", boxes, null, "Ha saltado la línea: hay que volver a empezar, y en su orden");

            // ---- 3. La luz del lago ----
            var lamps = LakeLanterns.Select((s, i) => BuildHookLantern(s.name, V(s.x, s.name == "Muelle" ? 0f : GroundHeight(s.x, s.z), s.z), s.yaw, i)).ToArray();
            Errand("Encargo_3_Lago", "Los faroles del lago", "Los tres faroles encendidos: algo se mueve bajo el agua y ha dejado una caja abierta en la orilla", lamps, crate, null, BuildLakeLight());
            // ---- 4. Las tres columnas ----
            BuildTowerErrand();
            Physics.SyncTransforms();
            return line;
        }

        private static NetworkErrand Errand(string name, string title, string finished, ErrandPoint[] points, NetworkContainer reward, string undone = null, GameObject whenDone = null)
        {
            var go = new GameObject(name);
            go.transform.SetParent(labDynamic, false);
            go.AddComponent<NetworkObject>();
            var errand = go.AddComponent<NetworkErrand>();
            SetString(errand, "title", title);
            SetString(errand, "finished", finished);
            SetString(errand, "undone", undone ?? string.Empty);
            SetBool(errand, "inOrder", undone != null);
            SetArray(errand, "points", points);
            if (reward != null)
            {
                SetRef(errand, "reward", reward);
                SetRef(reward.GetComponent<ErrandLock>(), "errand", errand);
            }
            if (whenDone != null) SetArray(errand, "whenDone", new Object[] { whenDone });
            foreach (var p in points) SetRef(p, "errand", errand);
            return errand;
        }

        /// <summary>Caja metálica con tapa. La cierra su encargo: ni llave ni herramienta.</summary>
        private static NetworkContainer RewardBox(string name, Vector3 at, float yaw)
        {
            var box = BuildContainer(new ContainerSpec(name, Furniture.Crate, LockBy.None, string.Empty, at), at, yaw);
            SetBool(box, "startLocked", true);
            SetString(box, "noun", name.StartsWith("Arcon_") ? "arcón" : "caja");
            SetString(box.gameObject.AddComponent<ErrandLock>(), "noun", name switch { "Arcon_Guarda" => "Arcón del guarda", "Arcon_Torre" => "Arcón de la torre", _ => "Caja de la orilla" });
            return box;
        }

        /// <summary>Al final, con el reparto hecho: lo que guardan los dos arcones y su última nota.</summary>
        private static void FillErrandRewards(Transform pickups, GameObject prefab)
        {
            foreach (var (box, items, note, title, body) in errandRewards)
            {
                var t = box.transform;
                for (int i = 0; i < items.Length; i++)
                    Pickup(pickups, prefab, $"{box.name}_{i + 1}", items[i], box.Inside + t.right * (-0.33f + i * 0.33f) - t.forward * 0.02f);
                Vector3 at = box.Inside + t.forward * -0.26f + Vector3.up * 0.01f;
                var root = Interactive("Nota_" + note, at, t.eulerAngles.y + 8f, out var audio);
                audio.maxDistance = 8f;
                var m = new PropMesh();
                m.Box(M.Paper, Vector3.zero, V(0.30f, 0.003f, 0.21f), 0f);
                for (int i = 0; i < 6; i++) m.Box(M.Rubber, V(-0.02f - i % 3 * 0.012f, 0.002f, 0.07f - i * 0.026f), V(0.22f - i % 3 * 0.024f, 0.001f, 0.005f), 0f);
                m.Fill(root, labMeshes);
                var c = root.AddComponent<BoxCollider>();
                c.isTrigger = true;
                c.center = V(0f, 0.04f, 0f);
                c.size = V(0.36f, 0.10f, 0.26f);
                var paper = root.AddComponent<ReadableNote>();
                SetRef(paper, "audioSource", audio);
                SetRef(paper, "inside", box);
                SetString(paper, "title", title);
                SetString(paper, "body", body);
            }
        }

        private static ErrandPoint Point(GameObject root, AudioSource audio, ErrandPoint.Kind kind, int index, string prompt, Transform moving, Vector3 turned, Object[] pending, Object[] done)
        {
            var p = root.AddComponent<ErrandPoint>();
            SetRef(p, "audioSource", audio);
            SetInt(p, "index", index);
            SetInt(p, "kind", (int)kind);
            SetString(p, "prompt", prompt);
            if (moving != null) SetRef(p, "moving", moving);
            SetProperty(p, "turned", x => x.vector3Value = turned);
            SetArray(p, "whilePending", pending);
            SetArray(p, "whileDone", done);
            return p;
        }

        private static GameObject Pilot(Transform parent, string name, Material glow, Vector3 at, float radius)
        {
            var m = new PropMesh();
            m.Sphere(glow, at, radius, 14);
            return m.Build(name, parent, labMeshes, isStatic: false);
        }

        /// <summary>Reloj de ronda en su poste con tejadillo: se gira la llave y queda firmado. El frente es +Z.</summary>
        private static ErrandPoint BuildRoundClock(string name, Vector3 at, float yaw, int index)
        {
            var root = Interactive("Ronda_" + name, at, yaw, out var audio);
            audio.maxDistance = 26f;
            var m = new PropMesh();
            m.Cylinder(M.Bark, V(0f, -0.4f, 0f), V(0f, 1.74f, 0f), 0.065f, 10);
            m.Box(M.WoodWorn, V(0f, 1.42f, 0.075f), V(0.34f, 0.46f, 0.03f), 0.006f);
            foreach (float s in new[] { -1f, 1f }) m.Box(M.Shingle, V(s * 0.12f, 1.75f, 0.10f), V(0.28f, 0.025f, 0.36f), 0f, Quaternion.Euler(0f, 0f, s * -26f));
            m.Cylinder(M.MetalGreen, V(0f, 1.46f, 0.09f), V(0f, 1.46f, 0.17f), 0.115f, 28, 0.008f);
            m.Cylinder(M.Chrome, V(0f, 1.46f, 0.168f), V(0f, 1.46f, 0.176f), 0.104f, 28, 0f);
            m.Cylinder(M.Paper, V(0f, 1.46f, 0.174f), V(0f, 1.46f, 0.179f), 0.092f, 28, 0f);
            for (int i = 0; i < 12; i++)
            {
                var turn = Quaternion.Euler(0f, 0f, i * 30f);
                m.Box(M.Rubber, V(0f, 1.46f, 0.180f) + turn * V(0f, 0.078f, 0f), V(0.005f, i % 3 == 0 ? 0.020f : 0.011f, 0.001f), 0f, turn);
            }
            m.Box(M.Rubber, V(0f, 1.46f, 0.181f) + Quaternion.Euler(0f, 0f, 58f) * V(0f, 0.022f, 0f), V(0.007f, 0.050f, 0.001f), 0f, Quaternion.Euler(0f, 0f, 58f));
            m.Box(M.Rubber, V(0f, 1.46f, 0.182f) + Quaternion.Euler(0f, 0f, -95f) * V(0f, 0.032f, 0f), V(0.005f, 0.070f, 0.001f), 0f, Quaternion.Euler(0f, 0f, -95f));
            m.Box(M.MetalYellow, V(0f, 1.27f, 0.095f), V(0.20f, 0.055f, 0.006f), 0.002f); // chapa con el número
            for (int i = 0; i <= index; i++) m.Box(M.Rubber, V(-0.012f * index + i * 0.024f, 1.27f, 0.099f), V(0.007f, 0.030f, 0.002f), 0f);
            m.Cylinder(M.MetalBare, V(0f, 1.385f, 0.17f), V(0f, 1.385f, 0.19f), 0.016f, 12);
            m.Fill(root, labMeshes);
            var key = new PropMesh();
            key.Cylinder(M.MetalYellow, V(0f, 0f, 0f), V(0f, 0f, 0.035f), 0.006f, 8);
            key.Box(M.MetalYellow, V(0f, 0f, 0.045f), V(0.044f, 0.014f, 0.007f), 0.003f);
            var turning = key.Build("Llave", root.transform, labMeshes, V(0f, 1.385f, 0.188f), isStatic: false).transform;
            Solid(root, V(0f, 1.42f, 0.09f), V(0.36f, 0.50f, 0.22f));
            Post(root, 1.7f);
            return Point(root, audio, ErrandPoint.Kind.Clock, index, "Firmar la ronda", turning, V(0f, 0f, -180f),
                new Object[] { Pilot(root.transform, "Pendiente", M.GlowRed, V(0.13f, 1.61f, 0.10f), 0.014f) }, new Object[] { Pilot(root.transform, "Firmado", M.GlowGreen, V(0.13f, 1.61f, 0.10f), 0.014f) });
        }

        /// <summary>Poste de la línea con su caja de empalme y la palanca. El frente es +Z.</summary>
        private static ErrandPoint BuildLineBox(string name, Vector3 at, float yaw, int index)
        {
            var root = Interactive("Linea_" + name, at, yaw, out var audio);
            audio.maxDistance = 30f;
            var m = new PropMesh();
            m.Cylinder(M.Bark, V(0f, -0.5f, 0f), V(0f, 5.4f, 0f), 0.10f, 12);
            m.Box(M.WoodWorn, V(0f, 5.05f, 0f), V(1.5f, 0.10f, 0.10f), 0.01f);
            foreach (float x in new[] { -0.62f, -0.30f, 0.30f, 0.62f }) m.Lathe(M.GlassGreen, V(x, 5.10f, 0f), Vector3.up, new[] { new Vector2(0f, 0f), new Vector2(0.035f, 0f), new Vector2(0.045f, 0.03f), new Vector2(0.030f, 0.05f), new Vector2(0.040f, 0.07f), new Vector2(0.018f, 0.11f), new Vector2(0f, 0.115f) }, 12, smooth: true);
            m.Pipe(M.Rubber, 0.016f, V(-0.05f, 1.62f, 0.12f), V(-0.05f, 3.0f, 0.115f), V(-0.05f, 4.98f, 0.115f));
            m.Box(M.MetalGrey, V(0f, 1.36f, 0.17f), V(0.40f, 0.54f, 0.18f), 0.012f);
            m.Box(M.MetalDark, V(0f, 1.36f, 0.262f), V(0.34f, 0.48f, 0.010f), 0.004f);
            m.Box(M.Hazard, V(0f, 1.155f, 0.269f), V(0.30f, 0.045f, 0.004f), 0f);
            m.Box(M.MetalBare, V(0.06f, 1.37f, 0.270f), V(0.05f, 0.24f, 0.008f), 0.002f); // guía de la palanca
            for (int i = 0; i <= index; i++) m.Box(M.MetalYellow, V(-0.11f + i * 0.030f, 1.24f, 0.269f), V(0.012f, 0.050f, 0.004f), 0f); // una, dos o tres muescas
            m.Fill(root, labMeshes);
            var lever = new PropMesh();
            lever.Cylinder(M.MetalDark, V(-0.03f, 0f, 0f), V(0.03f, 0f, 0f), 0.020f, 12);
            lever.Box(M.MetalBare, V(0f, 0.075f, 0.018f), V(0.020f, 0.15f, 0.012f), 0.003f);
            lever.Cylinder(M.MetalRed, V(-0.045f, 0.155f, 0.022f), V(0.045f, 0.155f, 0.022f), 0.017f, 12, 0.005f);
            var arm = lever.Build("Palanca", root.transform, labMeshes, V(0.06f, 1.37f, 0.275f), isStatic: false).transform;
            Solid(root, V(0f, 1.36f, 0.17f), V(0.42f, 0.58f, 0.24f));
            Post(root, 5.4f);
            return Point(root, audio, ErrandPoint.Kind.Junction, index, "Conectar la línea", arm, V(165f, 0f, 0f),
                new Object[] { Pilot(root.transform, "Cortada", M.GlowRed, V(-0.10f, 1.50f, 0.272f), 0.020f) }, new Object[] { Pilot(root.transform, "Conectada", M.GlowGreen, V(-0.10f, 1.50f, 0.272f), 0.020f) });
        }

        /// <summary>Gancho de hierro con un farol colgado. Encendido, se queda encendido. El frente es +Z.</summary>
        private static ErrandPoint BuildHookLantern(string name, Vector3 at, float yaw, int index)
        {
            var root = Interactive("Farol_Lago_" + name, at, yaw, out var audio);
            audio.maxDistance = 14f;
            Vector3 hang = V(0f, 1.24f, 0.26f);
            var m = new PropMesh();
            m.Pipe(M.MetalRust, 0.016f, V(0f, -0.4f, 0f), V(0f, 1.72f, 0f), V(0f, 1.86f, 0.10f), V(0f, 1.80f, 0.24f), V(0f, 1.60f, 0.26f));
            m.Pipe(M.MetalRust, 0.006f, V(0f, 1.60f, 0.26f), V(0f, 1.575f, 0.26f));
            m.Fill(root, labMeshes);
            var off = new PropMesh();
            LanternBody(off, hang, lit: false);
            var on = new GameObject("Encendido");
            on.transform.SetParent(root.transform, false);
            var burning = new PropMesh();
            LanternBody(burning, hang, lit: true);
            burning.Fill(on, labMeshes);
            LanternFlame(on, hang, 4.0f, 9f);
            Solid(root, hang + Vector3.up * 0.17f, V(0.26f, 0.40f, 0.26f));
            Post(root, 1.8f, 0.05f);
            return Point(root, audio, ErrandPoint.Kind.Lantern, index, "Encender el farol", null, Vector3.zero, new Object[] { off.Build("Apagado", root.transform, labMeshes, isStatic: false) }, new Object[] { on });
        }

        private static void Solid(GameObject root, Vector3 center, Vector3 size)
        {
            var c = root.AddComponent<BoxCollider>();
            c.center = center;
            c.size = size;
        }

        private static void Post(GameObject root, float height, float radius = 0.09f)
        {
            var c = root.AddComponent<CapsuleCollider>();
            c.radius = radius;
            c.height = height;
            c.center = Vector3.up * (height * 0.5f);
        }

        private static GameObject BuildLakeLight()
        {
            var root = new GameObject("Luz_Lago");
            root.transform.SetParent(labDynamic, false);
            root.transform.position = V(plan.lake.cx, WaterLevel, plan.lake.cz);
            // Sin contorno: un resplandor que mira a quien lo mira, con la mitad bajo el agua.
            var body = VisualPart(PrimitiveType.Quad, "Cuerpo", root.transform, Vector3.zero, V(5.5f, 3.2f, 1f));
            var r = body.GetComponent<Renderer>();
            r.sharedMaterial = GlowMaterial("Luz_Lago", "SomethingWaits/LightGlow", "_Color", new Color(0.30f, 0.62f, 0.80f), 0f);
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            var glow = PointLight(root.transform, V(0f, 0.35f, 0f), new Color(0.55f, 0.86f, 1f), 9f, 15f);
            var light = root.AddComponent<LakeLight>();
            SetRef(light, "glow", glow);
            SetRef(light, "body", body.transform);
            return root;
        }
    }
}
