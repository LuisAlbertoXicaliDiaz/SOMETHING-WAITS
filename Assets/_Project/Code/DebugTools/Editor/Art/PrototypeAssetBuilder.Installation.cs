using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using M = SomethingWaits.DebugTools.Editor.LabMaterials;

namespace SomethingWaits.DebugTools.Editor
{
    /// <summary>
    /// El exterior de la Instalación 04, para las dos cinemáticas (usuario, 2027-01-01: «no parece un laboratorio secreto, parece una bodega», «debe salir
    /// hacia arriba»): un claro entre pinos al pie de la montaña, el portón blindado en la roca y, delante, la trampilla por la que emerge la cabina.
    /// Modelos: ArtSource/Props/Instalacion. Todo en metros desde el eje de la cabina; el suelo, a la altura del hueco. Sin colliders: solo se mira.
    /// </summary>
    public static partial class PrototypeAssetBuilder
    {
        /// <summary>El centro del hueco de la trampilla, y dónde está el portón.</summary>
        private const float TrapZ = 1.40f, PortalZ = 12.5f;

        private static void BuildInstallation(Transform set, Transform cabin, System.Random random)
        {
            if (M.Pine == null) M.BuildForest();
            const float E = EscapeShaft;
            var parts = BakedProps.Load("ArtSource/Props/Instalacion/salida/Instalacion.bin", labMeshes);
            var skin = BakedProps.Skin("Instalacion");
            var root = new GameObject("Exterior").transform;
            root.SetParent(set, false);
            root.localPosition = V(0f, E, 0f);
            GameObject Put(string part, Vector3 at, float yaw = 0f, Transform parent = null, Material with = null, bool shadows = true) =>
                BakedProps.Put(part, parent != null ? parent : root, parts[part], with != null ? with : skin, at, Quaternion.Euler(0f, yaw, 0f), isStatic: false, shadows: shadows);

            // ---- Suelo, con el hueco de la trampilla; la losa de hormigón y la grava mojada ----
            var m = new PropMesh();
            void Ground(Material mat, float x0, float x1, float z0, float z1, float top) => m.Box(mat, V((x0 + x1) * 0.5f, top - 0.05f, (z0 + z1) * 0.5f), V(x1 - x0, 0.1f, z1 - z0), 0f);
            void Around(Material mat, float half, float z0, float z1, float top)
            {
                Ground(mat, -half, -2.1f, z0, z1, top);
                Ground(mat, 2.1f, half, z0, z1, top);
                Ground(mat, -2.1f, 2.1f, z0, TrapZ - 1.9f, top);
                Ground(mat, -2.1f, 2.1f, TrapZ + 1.9f, z1, top);
            }
            Around(M.WetGround, 9.5f, -9.5f, PortalZ + 1f, 0.02f);
            Ground(M.ForestGround, -46f, -9.5f, -44f, PortalZ + 8f, 0f);
            Ground(M.ForestGround, 9.5f, 46f, -44f, PortalZ + 8f, 0f);
            Ground(M.ForestGround, -9.5f, 9.5f, -44f, -9.5f, 0f);
            for (int i = 0; i < 2; i++) Ground(M.WetGround, (i * 2 - 1) * 1.15f - 0.38f, (i * 2 - 1) * 1.15f + 0.38f, -40f, -9.5f, 0.012f); // las rodadas del camino
            foreach (float x in new[] { -6.2f, 6.2f }) m.Box(M.MetalDark, V(x, 0.022f, 1.5f), V(0.05f, 0.012f, 21f), 0f); // juntas de la losa
            foreach (float z in new[] { -5.5f, 7.4f }) m.Box(M.MetalDark, V(0f, 0.022f, z), V(19f, 0.012f, 0.05f), 0f);
            // La valla, con la puerta del camino abierta.
            void Fence(Vector3 a, Vector3 b)
            {
                Vector3 dir = (b - a).normalized;
                float length = Vector3.Distance(a, b);
                int posts = Mathf.Max(1, Mathf.RoundToInt(length / 2.8f));
                for (int i = 0; i <= posts; i++)
                {
                    Vector3 p = a + dir * (length * i / posts);
                    m.Cylinder(M.MetalRust, p, p + Vector3.up * 2.9f, 0.04f, 8, 0f);
                    m.Cylinder(M.MetalRust, p + Vector3.up * 2.9f, p + V(0f, 3.25f, -0.32f), 0.025f, 6, 0f);
                    if (i == posts) continue;
                    Vector3 q = a + dir * (length * (i + 1) / posts);
                    m.Quad(M.ChainLink, p, p + Vector3.up * 2.8f, q + Vector3.up * 2.8f, q, i * 2.8f, (i + 1) * 2.8f, 2.8f);
                    foreach (float h in new[] { 0.1f, 2.8f }) m.Cylinder(M.MetalDark, p + Vector3.up * h, q + Vector3.up * h, 0.014f, 6, 0f);
                    for (int w = 1; w <= 3; w++) m.Cylinder(M.MetalRust, p + V(0f, 2.9f + w * 0.11f, -0.10f * w), q + V(0f, 2.9f + w * 0.11f, -0.10f * w), 0.008f, 4, 0f);
                }
            }
            Fence(V(-23f, 0f, -17f), V(-3.4f, 0f, -17f));
            Fence(V(3.4f, 0f, -17f), V(23f, 0f, -17f));
            Fence(V(-23f, 0f, 11f), V(-23f, 0f, -17f));
            Fence(V(23f, 0f, -17f), V(23f, 0f, 11f));
            m.Build("Terreno", root, labMeshes, isStatic: false);

            // ---- La montaña y el portón ----
            var rock = BakedProps.Load("ArtSource/Props/Instalacion/salida/Ladera.bin", labMeshes)["Ladera"];
            BakedProps.Put("Ladera", root, rock, M.Rock, V(0f, 0f, PortalZ), Quaternion.identity, isStatic: false);
            Put("Portal", V(0f, 0f, PortalZ));
            Put("Portal_Luz", V(0f, 0f, PortalZ), with: M.GlowAmber, shadows: false);
            Put("Garita", V(7.6f, 0f, -6.2f), 24f);
            Put("Seta", V(-8.4f, 0f, 7.4f));
            Put("Seta", V(9.6f, 0f, 5.6f), 40f);
            Put("Antena", V(14.2f, 0f, 6.4f), -28f);
            Put("Antena_Luz", V(14.2f, 0f, 6.4f), -28f, with: M.GlowRed, shadows: false);
            Put("Mastil", V(-8.8f, 0f, -4.6f), -62f);
            Put("Mastil_Luz", V(-8.8f, 0f, -4.6f), -62f, with: M.TubeOn, shadows: false);
            Put("Senal", V(5.2f, 1.55f, -17.05f));
            Put("Senal", V(-6.6f, 1.55f, -17.05f));

            // ---- La trampilla: las hojas giran en su bisagra (EscapeCamera) ----
            Put("Marco", V(0f, 0.02f, TrapZ));
            Put("Marco_Luz", V(0f, 0.02f, TrapZ), with: M.GlowAmber, shadows: false);
            Put("Hoja_I", V(-1.95f, 0.03f, TrapZ));
            Put("Hoja_D", V(1.95f, 0.03f, TrapZ));
            Put("Blindaje", Vector3.zero, parent: cabin);
            Put("Blindaje_Luz", Vector3.zero, parent: cabin, with: M.GlowAmber, shadows: false);

            // ---- El bosque que lo esconde ----
            var species = LoadSpecies(n => n.StartsWith("Pino") || n.StartsWith("Abeto") || n.StartsWith("Roca"));
            Species[] tall = species["Pino"], young = species["Abeto"], rocks = species["Roca"];
            var woods = new GameObject("Pinos").transform;
            woods.SetParent(root, false);
            float R(float a, float b) => a + (float)random.NextDouble() * (b - a);
            var placed = new System.Collections.Generic.List<Vector2>();
            void Plant(Species s, float x, float z, float y, float scale, bool shadow)
            {
                var tree = Grow(woods, s, root.TransformPoint(V(x, y, z)), R(0f, 360f), scale, solid: false);
                foreach (var r in tree.GetComponentsInChildren<MeshRenderer>()) { if (!shadow) r.shadowCastingMode = ShadowCastingMode.Off; }
                foreach (var c in tree.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
                placed.Add(new Vector2(x, z));
            }
            for (int i = 0; i < 2600 && placed.Count < 84; i++)
            {
                float x = R(-44f, 44f), z = R(-43f, 9f);
                bool inside = Mathf.Abs(x) < 24.5f && z > -18.6f, road = Mathf.Abs(x) < 4.2f && z < -16f;
                if (road || inside && !(Mathf.Abs(x) > 16.5f && z > -9f) || placed.Any(q => (q - new Vector2(x, z)).sqrMagnitude < 9.5f)) continue;
                Plant(tall[random.Next(tall.Length)], x, z, -0.05f, R(0.85f, 1.25f), Mathf.Abs(x) < 26f && z > -24f);
            }
            for (int i = 0; i < 26; i++) Plant(tall[random.Next(tall.Length)], -31f + i * 2.5f + R(-0.9f, 0.9f), PortalZ + R(7.6f, 13f), R(8.6f, 11.5f), R(0.75f, 1.1f), false); // arriba de la roca
            for (int i = 0; i < 16; i++) Plant(young[random.Next(young.Length)], (i % 2 * 2 - 1) * R(11.5f, 22f), R(-15.5f, 9f), -0.03f, R(0.7f, 1.2f), true);
            for (int i = 0; i < 12; i++) Plant(rocks[random.Next(rocks.Length)], (i % 2 * 2 - 1) * R(7.5f, 21f), PortalZ - R(0.2f, 3.4f), -0.08f, R(0.6f, 1.5f), true);

            // ---- La camioneta en la que han venido ----
            var car = BakedProps.Load("ArtSource/Props/Camioneta/salida/Camioneta.bin", labMeshes);
            var paint = BakedProps.Skin("Camioneta", "verde");
            var truck = new GameObject("Camioneta").transform;
            truck.SetParent(root, false);
            truck.localPosition = V(-5.4f, 0.02f, -11.8f);
            truck.localRotation = Quaternion.Euler(0f, 21f, 0f);
            BakedProps.Put("Cuerpo", truck, car["Cuerpo"], paint, Vector3.zero, Quaternion.identity, isStatic: false);
            BakedProps.Put("Capo", truck, car["Capo"], paint, V(0f, 1.075f, 1.03f), Quaternion.identity, isStatic: false);
            BakedProps.Put("Vidrio", truck, car["Vidrio"], BakedProps.Skin("Camioneta", "verde", "Camioneta_Vidrio", clear: 0.62f), Vector3.zero, Quaternion.identity, isStatic: false, shadows: false);

            // ---- Luces: pocas y con sitio negro entre ellas; las de las caras las pone cada plano (FilmLook) ----
            Light Beam(string name, Transform parent, Vector3 from, Vector3 at, Color colour, float intensity, float angle, float range, bool shadows)
            {
                var l = PointLight(parent, from, colour, intensity, range);
                l.name = name;
                (l.type, l.spotAngle, l.innerSpotAngle, l.shadows) = (LightType.Spot, angle, angle * 0.5f, shadows ? LightShadows.Soft : LightShadows.None);
                l.transform.localRotation = Quaternion.LookRotation(at - from);
                return l;
            }
            Beam("Foco_Mastil", root, V(-8.6f, 7.1f, -4.5f), V(0.5f, 0f, 3.0f), new Color(0.86f, 0.92f, 1f), 620f, 74f, 34f, true);
            foreach (float s in new[] { -1f, 1f }) PointLight(root, V(s * 2.75f, 3.45f, PortalZ - 1.75f), new Color(1f, 0.50f, 0.16f), 9f, 7f).name = "Luz_Portal";
            PointLight(root, V(14.2f, 11.2f, 6.2f), new Color(1f, 0.12f, 0.08f), 4f, 8f).name = "Piloto_Antena";
            PointLight(root, V(0f, 17f, -9f), new Color(0.42f, 0.54f, 0.78f), 120f, 46f).name = "Cielo";
            // Rotativas: dos haces que dan vueltas mientras la trampilla trabaja (las mueve la cámara).
            foreach (var (name, x) in new[] { ("Rotativa_I", -2.37f), ("Rotativa_D", 2.37f) })
            {
                var spin = new GameObject(name).transform;
                spin.SetParent(root, false);
                spin.localPosition = V(x, 0.42f, TrapZ - 2.17f);
                Beam("Haz", spin, Vector3.zero, V(0f, 0.16f, 1f), new Color(1f, 0.46f, 0.10f), 26f, 96f, 15f, false); // ancho y flojo: de cerca un haz cerrado quema un círculo en la chapa
                Beam("Haz_2", spin, Vector3.zero, V(0f, 0.16f, -1f), new Color(1f, 0.46f, 0.10f), 26f, 96f, 15f, false); // ancho y flojo: de cerca un haz cerrado quema un círculo en la chapa
                spin.gameObject.SetActive(false);
            }

            // Solo en la cinemática inicial: la camioneta acaba de llegar y alumbra el portón.
            var arrival = new GameObject("Solo_Inicial");
            arrival.transform.SetParent(set, false);
            var lenses = new PropMesh();
            foreach (float s in new[] { -1f, 1f }) lenses.Cylinder(M.WindowGlow, V(s * 0.715f, 0.845f, 2.30f), V(s * 0.715f, 0.845f, 2.352f), 0.088f, 20, 0.01f);
            var lens = lenses.Build("Faros", arrival.transform, labMeshes, isStatic: false).transform;
            lens.SetPositionAndRotation(truck.position, truck.rotation);
            lens.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            foreach (float s in new[] { -1f, 1f })
                Beam("Faro", lens, V(s * 0.70f, 0.90f, 2.42f), V(s * 0.9f, 0.55f, 9f), new Color(1f, 0.90f, 0.68f), 190f, 50f, 34f, s < 0f);
            arrival.SetActive(false);
        }
    }
}
