using System.Collections.Generic;
using SomethingWaits.Inventory;
using SomethingWaits.World;
using UnityEditor;
using UnityEngine;
using M = SomethingWaits.DebugTools.Editor.LabMaterials;

namespace SomethingWaits.DebugTools.Editor
{
    /// <summary>Modelos de los objetos (linterna, batería, llave, fusible) e iconos.</summary>
    public static partial class PrototypeAssetBuilder
    {
        private const string ItemModelFolder = ItemPrefabFolder + "/Models";
        private static GameObject torchModel;

        /// <summary>Asset que guarda las mallas generadas; se vacía para regenerarlas.</summary>
        internal static Object MeshContainer(string path)
        {
            EnsureFolder(System.IO.Path.GetDirectoryName(path).Replace('\\', '/'));
            var main = AssetDatabase.LoadAssetAtPath<MeshLibrary>(path);
            if (main == null)
            {
                main = ScriptableObject.CreateInstance<MeshLibrary>();
                AssetDatabase.CreateAsset(main, path);
                return main;
            }
            foreach (var sub in AssetDatabase.LoadAllAssetsAtPath(path))
                if (sub != null && sub != main) Object.DestroyImmediate(sub, true);
            // No se guarda todavía: si la generación se corta a medias, en disco sigue la malla anterior y no un archivo vacío.
            EditorUtility.SetDirty(main);
            return main;
        }

        private static void BuildItemModels()
        {
            EnsureFolder(ItemModelFolder);
            var meshes = MeshContainer("Assets/_Project/Art/Models/Items.asset");

            // Linterna: mango en el origen, lente hacia +Z. La comparten la mano y el objeto del suelo.
            var torch = new PropMesh();
            torch.Lathe(M.Rubber, new Vector3(0f, 0f, -0.115f), Vector3.forward, new[]
            {
                new Vector2(0f, 0f), new Vector2(0.016f, 0f), new Vector2(0.021f, 0.005f), new Vector2(0.021f, 0.022f),
                new Vector2(0.0185f, 0.025f), new Vector2(0.0185f, 0.150f), new Vector2(0.022f, 0.155f), new Vector2(0.022f, 0.170f), new Vector2(0f, 0.170f),
            }, 24);
            for (int i = 0; i < 6; i++) torch.Cylinder(M.Rubber, new Vector3(0f, 0f, -0.075f + i * 0.017f), new Vector3(0f, 0f, -0.067f + i * 0.017f), 0.0205f, 24, 0.002f);
            torch.Lathe(M.MetalDark, new Vector3(0f, 0f, 0.050f), Vector3.forward, new[]
            {
                new Vector2(0f, 0f), new Vector2(0.022f, 0f), new Vector2(0.036f, 0.035f), new Vector2(0.038f, 0.040f), new Vector2(0.038f, 0.085f),
                new Vector2(0.034f, 0.088f), new Vector2(0.030f, 0.075f), new Vector2(0f, 0.075f),
            }, 28);
            torch.Cylinder(M.MetalYellow, new Vector3(0f, 0f, 0.105f), new Vector3(0f, 0f, 0.112f), 0.0395f, 28, 0.002f);
            torch.Box(M.MetalRed, new Vector3(0f, 0.023f, 0.030f), new Vector3(0.012f, 0.008f, 0.022f), 0.003f);
            torchModel = SaveModel(torch, "Model_Linterna_Mano", meshes, Vector3.zero, Quaternion.identity);
            // En el suelo: tumbada y algo mayor para que se vea.
            var torchFloor = SaveModel(torch, "Model_Linterna", meshes, new Vector3(0f, 0.055f, 0f), Quaternion.Euler(0f, 25f, 0f), 1.35f);

            var battery = new PropMesh();
            battery.Box(M.Plastic, new Vector3(0f, 0.065f, 0f), new Vector3(0.12f, 0.13f, 0.075f), 0.008f);
            battery.Box(M.MetalYellow, new Vector3(0f, 0.105f, 0f), new Vector3(0.124f, 0.040f, 0.079f), 0.006f);
            battery.Cylinder(M.Copper, new Vector3(-0.032f, 0.125f, 0f), new Vector3(-0.032f, 0.142f, 0f), 0.013f, 16);
            battery.Cylinder(M.MetalBare, new Vector3(0.032f, 0.125f, 0f), new Vector3(0.032f, 0.142f, 0f), 0.013f, 16);
            battery.Box(M.GlowAmber, new Vector3(0f, 0.055f, 0.038f), new Vector3(0.05f, 0.010f, 0.004f), 0.001f);
            battery.Box(M.GlowAmber, new Vector3(0f, 0.055f, -0.038f), new Vector3(0.05f, 0.010f, 0.004f), 0.001f);
            var batteryFloor = SaveModel(battery, "Model_Bateria", meshes, Vector3.zero, Quaternion.Euler(0f, 15f, 0f), 1.25f);

            var card = new PropMesh();
            card.Box(M.MetalRed, Vector3.zero, new Vector3(0.095f, 0.005f, 0.140f), 0.002f);
            card.Box(M.Rubber, new Vector3(0f, 0.0028f, 0.040f), new Vector3(0.096f, 0.001f, 0.020f), 0f);
            card.Box(M.Copper, new Vector3(-0.022f, 0.0028f, -0.005f), new Vector3(0.026f, 0.002f, 0.022f), 0.001f);
            card.Box(M.Paper, new Vector3(0.018f, 0.0028f, -0.038f), new Vector3(0.040f, 0.001f, 0.036f), 0f);
            card.Box(M.GlowRed, new Vector3(0.030f, 0.0028f, 0.005f), new Vector3(0.012f, 0.002f, 0.012f), 0f);
            card.Cylinder(M.MetalBare, new Vector3(0f, 0f, 0.068f), new Vector3(0f, 0.006f, 0.068f), 0.008f, 14, 0.001f);
            var keyFloor = SaveModel(card, "Model_Llave", meshes, new Vector3(0f, 0.015f, 0f), Quaternion.Euler(0f, -20f, 0f), 1.5f);

            var fuse = new PropMesh();
            Fuse(fuse, Vector3.zero);
            var fuseFloor = SaveModel(fuse, "Model_Fusible", meshes, Vector3.zero, Quaternion.identity, 1.1f);

            // Desarmador ergonómico: mango azul cobalto con collarín hexagonal, paneles amarillos,
            // almohadillas de agarre, varilla cromada y punta Phillips negra imantada.
            var driver = BuildScrewdriverMesh();
            var driverFloor = SaveModel(driver, "Model_Desarmador", meshes, new Vector3(0f, 0.018f, 0f), Quaternion.identity, 1.0f);

            // Palanca forjada clásica: barra octogonal roja en el centro, extremos en acero pulido,
            // gancho curvo continuo (~128°) con uña bifurcada en V y cola en cincel afilado.
            var crowbar = BuildCrowbarMesh();
            var crowbarFloor = SaveModel(crowbar, "Model_Palanca", meshes, new Vector3(0f, 0.019f, 0f), Quaternion.identity, 1.05f);

            // Tarjeta negra de alta seguridad con chip dorado.
            var blackCard = new PropMesh();
            blackCard.Box(M.MetalDark, Vector3.zero, new Vector3(0.095f, 0.005f, 0.140f), 0.002f);
            blackCard.Box(M.MetalYellow, new Vector3(0f, 0.0028f, 0.040f), new Vector3(0.096f, 0.001f, 0.016f), 0f);
            blackCard.Box(M.Copper, new Vector3(-0.022f, 0.0028f, -0.005f), new Vector3(0.026f, 0.002f, 0.022f), 0.001f);
            blackCard.Box(M.GlowAmber, new Vector3(0.030f, 0.0028f, 0.005f), new Vector3(0.014f, 0.002f, 0.014f), 0f);
            var blackKeyFloor = SaveModel(blackCard, "Model_TarjetaNegra", meshes, new Vector3(0f, 0.015f, 0f), Quaternion.Euler(0f, 20f, 0f), 1.5f);

            // Credencial de identificación con funda azulada.
            var badge = new PropMesh();
            badge.Box(M.MetalTeal, Vector3.zero, new Vector3(0.110f, 0.006f, 0.145f), 0.002f);
            badge.Box(M.Paper, new Vector3(0f, 0.0035f, -0.010f), new Vector3(0.092f, 0.001f, 0.105f), 0f);
            badge.Box(M.MetalDark, new Vector3(-0.018f, 0.0042f, 0.012f), new Vector3(0.034f, 0.001f, 0.040f), 0f);
            badge.Box(M.GlowCyan, new Vector3(0.022f, 0.0042f, -0.030f), new Vector3(0.034f, 0.001f, 0.012f), 0f);
            var badgeFloor = SaveModel(badge, "Model_Credencial", meshes, new Vector3(0f, 0.015f, 0f), Quaternion.Euler(0f, -15f, 0f), 1.45f);

            // Lanzadardos de CO2 (referencia del usuario, 2026-12-14): cañón largo y fino, bombona paralela debajo,
            // cuerpo con cilindro trasero, mira de punto rojo, guardamonte y empuñadura inclinada.
            // Espacio del arma: origen en el centro de la empuñadura (donde cierra el puño), cañón hacia +Z, arriba +Y.
            var gun = BuildDartGunMesh(out var gunSight);
            var gunLying = Quaternion.Euler(0f, 0f, 90f);
            var gunLift = new Vector3(0f, 0.027f, 0f);
            var gunFloor = SaveModel(gun, "Model_Lanzadardos", meshes, gunLift, gunLying, 1.0f);
            SetModel(dartGunItem, gunFloor, null);
            // En la mano: el puño (eje Z de la palma) sigue la empuñadura y el arma apunta al frente. El modelo es el del
            // suelo, que va tumbado: el giro de la mano lo deshace.
            var fist = Quaternion.Euler(-(90f - DartGunRake), 0f, 0f);
            var gunInHand = Quaternion.Inverse(fist) * Quaternion.Inverse(gunLying);
            const float gunHeld = 0.9f;
            SetHeld(dartGunItem, new Vector3(0f, 0f, -0.035f) - gunInHand * gunLift * gunHeld, gunInHand.eulerAngles, gunHeld);
            SetHand(dartGunItem, new Vector3(0.05f, 0.03f, 0.02f), fist.eulerAngles, new Vector3(-12f, 0f, 0f));
            SetAim(dartGunItem, gunLift + gunLying * gunSight, gunLying * Vector3.forward, gunLying * Vector3.up);

            SetModel(flashlightItem, torchFloor, "icon_linterna");
            SetModel(batteryItem, batteryFloor, "icon_bateria");
            SetModel(keyItem, keyFloor, "icon_llave");
            SetModel(fuseItem, fuseFloor, "icon_fusible");
            SetModel(screwdriverItem, driverFloor, null);
            SetModel(crowbarItem, crowbarFloor, null);
            SetModel(blackKeyItem, blackKeyFloor, null);
            SetModel(credentialItem, badgeFloor, null);
            // En la mano (palma en el origen, dedos alrededor de Z).
            SetHeld(flashlightItem, Vector3.zero, Vector3.zero, 1f);
            SetHeld(keyItem, new Vector3(0f, 0.02f, 0.055f), new Vector3(-55f, 20f, 0f), 0.72f);
            SetHeld(screwdriverItem, new Vector3(0.006f, -0.022f, 0.045f), Vector3.zero, 1.0f);
            SetHand(screwdriverItem, new Vector3(0.045f, 0.055f, 0f), new Vector3(-16f, 26f, 0f), new Vector3(0f, -6f, -70f)); // gira como al desatornillar
            SetHeld(crowbarItem, new Vector3(-0.007f, -0.010f, 0.02f), new Vector3(0f, 0f, -90f), 0.88f);
            SetHand(crowbarItem, new Vector3(0.04f, 0.045f, 0.02f), new Vector3(-36f, 24f, 0f), new Vector3(34f, 0f, 0f)); // hace palanca
            SetHeld(blackKeyItem, new Vector3(0f, 0.02f, 0.055f), new Vector3(-55f, 20f, 0f), 0.72f);
            SetHeld(credentialItem, new Vector3(0f, 0.02f, 0.055f), new Vector3(-55f, 20f, 0f), 0.72f);
            BuildD20ItemModels(meshes);
            BuildCellKeyModel();
        }

        /// <summary>Objetos de D-20: tarjetas de color, cizalla, vial, manivela y nota con código. Con el detalle de la palanca y el desarmador.</summary>
        private static void BuildD20ItemModels(Object meshes)
        {
            var cardHeld = new Vector3(0f, 0.02f, 0.055f);
            var cardEuler = new Vector3(-55f, 20f, 0f);
            (ItemDefinition item, Material body, Material light, string name, float yaw, int seed)[] cards =
            {
                (blueKeyItem, M.MetalBlue, M.GlowBlue, "Model_TarjetaAzul", 25f, 1),
                (greenKeyItem, M.MetalGreen, M.GlowGreen, "Model_TarjetaVerde", -30f, 2),
                (yellowKeyItem, M.MetalYellow, M.GlowAmber, "Model_TarjetaAmarilla", 10f, 3),
            };
            foreach (var (item, body, light, name, yaw, seed) in cards)
            {
                SetModel(item, SaveModel(BuildColorCardMesh(body, light, seed), name, meshes, new Vector3(0f, 0.012f, 0f), Quaternion.Euler(0f, yaw, 0f), 1.5f), null);
                SetHeld(item, cardHeld, cardEuler, 0.72f);
            }

            SetModel(boltCutterItem, SaveModel(BuildBoltCutterMesh(), "Model_Cizalla", meshes, new Vector3(0f, 0.016f, 0f), Quaternion.Euler(0f, 30f, 0f), 1.0f), null);
            SetHeld(boltCutterItem, new Vector3(-0.012f, -0.04f, 0.16f), new Vector3(0f, 0f, -90f), 0.75f);
            SetHand(boltCutterItem, new Vector3(0.04f, 0.045f, 0.02f), new Vector3(-30f, 24f, 0f), new Vector3(20f, 0f, 0f));

            SetModel(vialItem, SaveModel(BuildVialMesh(), "Model_Vial", meshes, new Vector3(0f, 0.021f, 0f), Quaternion.Euler(0f, 20f, 90f), 1.4f), null);

            SetModel(crankItem, SaveModel(BuildCrankMesh(), "Model_Manivela", meshes, new Vector3(-0.05f, 0.017f, -0.05f), Quaternion.Euler(0f, 25f, 0f), 1.0f), null);
            SetHeld(crankItem, new Vector3(-0.055f, -0.013f, 0.135f), Vector3.zero, 0.8f);
            SetHand(crankItem, new Vector3(0.03f, 0.03f, 0f), new Vector3(-18f, 14f, 0f), Vector3.zero); // se coge por el puño, no por el codo

            SetModel(codeNoteItem, SaveModel(BuildCodeNoteMesh(), "Model_NotaCodigo", meshes, new Vector3(0f, 0.004f, 0f), Quaternion.Euler(0f, -12f, 0f), 1.4f), null);
            SetHeld(codeNoteItem, cardHeld, cardEuler, 0.8f);
        }

        /// <summary>
        /// Tarjeta de acceso de color: cuerpo de PVC con borde biselado, banda blanca con texto en relieve, foto del titular,
        /// chip de contactos, holograma, piloto, banda magnética por detrás y una pinza con un trozo de cordón.
        /// </summary>
        private static PropMesh BuildColorCardMesh(Material body, Material light, int seed)
        {
            var m = new PropMesh();
            var random = new System.Random(seed * 97);
            const float w = 0.054f, l = 0.086f, t = 0.0022f;
            m.Box(body, Vector3.zero, new Vector3(w, t, l), 0.0009f);
            m.Box(M.MetalWhite, new Vector3(0f, t * 0.5f + 0.0002f, -0.012f), new Vector3(w - 0.004f, 0.0004f, 0.046f), 0f);
            // Foto del titular: fondo gris, cabeza y hombros.
            m.Box(M.MetalGrey, new Vector3(-0.013f, t * 0.5f + 0.0005f, -0.014f), new Vector3(0.019f, 0.0003f, 0.024f), 0f);
            m.Sphere(M.Cardboard, new Vector3(-0.013f, t * 0.5f + 0.0007f, -0.010f), 0.0048f, 10);
            m.Box(M.SuitDark, new Vector3(-0.013f, t * 0.5f + 0.0007f, -0.022f), new Vector3(0.014f, 0.0004f, 0.007f), 0.001f);
            // Texto en relieve (nombre, cargo, número).
            for (int i = 0; i < 4; i++)
            {
                float len = 0.012f + (float)random.NextDouble() * 0.010f;
                m.Box(M.MetalDark, new Vector3(0.006f + len * 0.5f, t * 0.5f + 0.0006f, -0.003f - i * 0.0055f), new Vector3(len, 0.0002f, 0.0016f), 0f);
            }
            // Chip de contactos dorado con sus pistas.
            m.Box(M.Copper, new Vector3(-0.012f, t * 0.5f + 0.0004f, 0.018f), new Vector3(0.012f, 0.0004f, 0.010f), 0.0006f);
            m.Box(M.MetalDark, new Vector3(-0.012f, t * 0.5f + 0.0007f, 0.018f), new Vector3(0.0004f, 0.0002f, 0.010f), 0f);
            m.Box(M.MetalDark, new Vector3(-0.012f, t * 0.5f + 0.0007f, 0.018f), new Vector3(0.012f, 0.0002f, 0.0004f), 0f);
            // Holograma y piloto.
            m.Box(M.Chrome, new Vector3(0.014f, t * 0.5f + 0.0004f, 0.018f), new Vector3(0.012f, 0.0003f, 0.012f), 0.002f);
            m.Box(light, new Vector3(0.020f, t * 0.5f + 0.0005f, 0.032f), new Vector3(0.005f, 0.0005f, 0.003f), 0f);
            // Banda de color superior con ranura para el cordón.
            m.Box(M.MetalDark, new Vector3(0f, t * 0.5f + 0.0003f, 0.0365f), new Vector3(0.014f, 0.0004f, 0.004f), 0.0005f);
            // Banda magnética por detrás.
            m.Box(M.Rubber, new Vector3(0f, -t * 0.5f - 0.0002f, 0.012f), new Vector3(w, 0.0003f, 0.010f), 0f);
            m.Box(M.Paper, new Vector3(0f, -t * 0.5f - 0.0002f, -0.015f), new Vector3(0.036f, 0.0003f, 0.008f), 0f);
            // Pinza metálica y cordón corto.
            m.Box(M.Chrome, new Vector3(0f, 0.0005f, 0.047f), new Vector3(0.011f, 0.0035f, 0.010f), 0.0012f);
            m.Cylinder(M.Chrome, new Vector3(-0.005f, 0.0005f, 0.054f), new Vector3(0.005f, 0.0005f, 0.054f), 0.0022f, 10);
            m.Pipe(light == M.GlowBlue ? M.ToolBlue : M.Rubber, 0.0026f,
                new Vector3(0f, 0.0005f, 0.056f), new Vector3(0.004f, 0.0012f, 0.070f), new Vector3(0.012f, 0.0014f, 0.082f), new Vector3(0.024f, 0.0012f, 0.088f));
            return m;
        }

        /// <summary>
        /// Cizalla de cortar candados: cabezal de doble palanca con placas laterales atornilladas, mordazas cromadas biseladas,
        /// tornillo de ajuste, brazos tubulares rojos que se abren un poco y empuñaduras de goma con estrías.
        /// Origen en el pivote de los brazos; las mordazas hacia +Z.
        /// </summary>
        private static PropMesh BuildBoltCutterMesh()
        {
            var m = new PropMesh();
            // Mordazas: cuña cromada con filo, una a cada lado del eje.
            foreach (float s in new[] { -1f, 1f })
            {
                m.Box(M.MetalBare, new Vector3(s * 0.0085f, 0f, 0.160f), new Vector3(0.016f, 0.014f, 0.062f), 0.003f);
                m.Box(M.Chrome, new Vector3(s * 0.0035f, 0f, 0.196f), new Vector3(0.008f, 0.012f, 0.024f), 0.002f, Quaternion.Euler(0f, s * -8f, 0f));
                m.Box(M.MetalDark, new Vector3(s * 0.0012f, 0f, 0.207f), new Vector3(0.002f, 0.010f, 0.010f), 0.0005f);
                // Placas laterales del cabezal, por arriba y por abajo.
                foreach (float y in new[] { -0.0095f, 0.0095f })
                    m.Box(M.MetalDark, new Vector3(s * 0.010f, y, 0.122f), new Vector3(0.024f, 0.004f, 0.070f), 0.002f);
            }
            // Tornillos del cabezal (cabeza hexagonal y tuerca).
            foreach (float z in new[] { 0.098f, 0.130f, 0.152f })
                foreach (float x in new[] { -0.012f, 0.012f })
                {
                    m.Cylinder(M.Chrome, new Vector3(x, -0.014f, z), new Vector3(x, 0.014f, z), 0.0042f, 6, 0.0006f);
                    m.Cylinder(M.MetalBare, new Vector3(x, -0.0125f, z), new Vector3(x, 0.0125f, z), 0.0025f, 10);
                }
            // Tornillo de ajuste entre los brazos.
            m.Cylinder(M.MetalBare, new Vector3(-0.014f, 0f, 0.090f), new Vector3(0.014f, 0f, 0.090f), 0.0028f, 10);
            m.Cylinder(M.Chrome, new Vector3(0.014f, 0f, 0.090f), new Vector3(0.019f, 0f, 0.090f), 0.0055f, 6, 0.0008f);
            // Brazos: tubo rojo que sale del cabezal, se abre en las empuñaduras y vuelve un poco hacia dentro al final.
            foreach (float s in new[] { -1f, 1f })
            {
                var a = new Vector3(s * 0.012f, 0f, 0.092f);
                var b = new Vector3(s * 0.022f, 0f, 0.020f);
                var c = new Vector3(s * 0.048f, 0f, -0.160f);
                var d = new Vector3(s * 0.054f, 0f, -0.300f);
                m.Box(M.MetalDark, new Vector3(s * 0.015f, 0f, 0.070f), new Vector3(0.016f, 0.016f, 0.050f), 0.003f, Quaternion.Euler(0f, s * 8f, 0f));
                m.Pipe(M.MetalRed, 0.0105f, a, b, c, d);
                // Empuñadura de goma con estrías, de c-algo hasta el final.
                Vector3 axis = (d - c).normalized;
                var grip = new List<Vector2> { new(0f, 0f), new(0.0135f, 0f), new(0.0150f, 0.004f) };
                for (int i = 0; i < 9; i++)
                {
                    float h = 0.012f + i * 0.013f;
                    grip.Add(new Vector2(0.0150f, h - 0.004f));
                    grip.Add(new Vector2(0.0162f, h));
                    grip.Add(new Vector2(0.0150f, h + 0.004f));
                }
                grip.Add(new Vector2(0.0158f, 0.128f));
                grip.Add(new Vector2(0.0170f, 0.134f));
                grip.Add(new Vector2(0.0120f, 0.142f));
                grip.Add(new Vector2(0f, 0.144f));
                m.Lathe(M.Rubber, c + axis * 0.004f, axis, grip.ToArray(), 16, smooth: true);
                m.Cylinder(M.MetalYellow, c - axis * 0.004f, c + axis * 0.004f, 0.0158f, 16, 0.001f); // virola
            }
            return m;
        }

        /// <summary>
        /// Vial de muestra: tubo de vidrio con fondo redondo y líquido verde con menisco, tapón de rosca estriado,
        /// etiqueta con código de barras y franja de riesgo biológico, y una gota seca por fuera. Eje en +Y.
        /// </summary>
        private static PropMesh BuildVialMesh()
        {
            var m = new PropMesh();
            m.Lathe(M.Glass, Vector3.zero, Vector3.up, new[]
            {
                new Vector2(0f, 0f), new Vector2(0.008f, 0.0015f), new Vector2(0.0135f, 0.006f), new Vector2(0.0155f, 0.014f),
                new Vector2(0.0155f, 0.112f), new Vector2(0.0138f, 0.118f), new Vector2(0.0138f, 0.126f), new Vector2(0f, 0.126f),
            }, 24, smooth: true);
            m.Cylinder(M.GlowGreen, new Vector3(0f, 0.010f, 0f), new Vector3(0f, 0.068f, 0f), 0.0055f, 12); // brillo de dentro
            m.Lathe(M.GlassGreen, new Vector3(0f, 0.002f, 0f), Vector3.up, new[]
            {
                new Vector2(0f, 0f), new Vector2(0.007f, 0.0015f), new Vector2(0.0118f, 0.005f), new Vector2(0.0135f, 0.012f),
                new Vector2(0.0135f, 0.072f), new Vector2(0.0128f, 0.075f), new Vector2(0.006f, 0.074f), new Vector2(0f, 0.0735f),
            }, 20, smooth: true);
            // Burbujas en suspensión.
            foreach (var (x, y, z, r) in new[] { (0.004f, 0.030f, 0.003f, 0.0016f), (-0.005f, 0.048f, -0.002f, 0.0012f), (0.001f, 0.061f, -0.006f, 0.0010f) })
                m.Sphere(M.Glass, new Vector3(x, y, z), r, 8);
            // Tapón de rosca rojo con estrías.
            m.Lathe(M.MetalRed, new Vector3(0f, 0.118f, 0f), Vector3.up, new[]
            {
                new Vector2(0f, 0f), new Vector2(0.0170f, 0f), new Vector2(0.0174f, 0.002f), new Vector2(0.0174f, 0.026f),
                new Vector2(0.0160f, 0.030f), new Vector2(0f, 0.030f),
            }, 24, smooth: false);
            for (int i = 0; i < 24; i++)
            {
                float a = i * Mathf.PI * 2f / 24f;
                m.Box(M.MetalRed, new Vector3(Mathf.Cos(a) * 0.0177f, 0.132f, Mathf.Sin(a) * 0.0177f), new Vector3(0.0012f, 0.022f, 0.0018f), 0f, Quaternion.Euler(0f, -a * Mathf.Rad2Deg, 0f));
            }
            m.Cylinder(M.MetalWhite, new Vector3(0f, 0.148f, 0f), new Vector3(0f, 0.1495f, 0f), 0.009f, 16, 0.0004f);
            // Etiqueta que rodea medio tubo, con código de barras, número y franja amarilla.
            for (int i = 0; i < 12; i++)
            {
                float a = Mathf.Lerp(-80f, 80f, i / 11f) * Mathf.Deg2Rad;
                var n = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
                var rot = Quaternion.LookRotation(n);
                m.Box(M.Paper, n * 0.0160f + Vector3.up * 0.060f, new Vector3(0.0045f, 0.040f, 0.0006f), 0f, rot);
                if (i >= 2 && i <= 8 && i % 2 == 0) m.Box(M.MetalDark, n * 0.0165f + Vector3.up * 0.052f, new Vector3(0.0012f + (i % 4) * 0.0005f, 0.012f, 0.0004f), 0f, rot);
                if (i is >= 3 and <= 9) m.Box(M.MetalYellow, n * 0.0165f + Vector3.up * 0.075f, new Vector3(0.0047f, 0.006f, 0.0004f), 0f, rot);
            }
            m.Box(M.MetalDark, new Vector3(0f, 0.066f, 0.0166f), new Vector3(0.012f, 0.0016f, 0.0004f), 0f);
            m.Box(M.MetalRed, new Vector3(0f, 0.0755f, 0.0168f), new Vector3(0.006f, 0.0045f, 0.0004f), 0f);
            m.Sphere(M.GlowGreen, new Vector3(-0.012f, 0.096f, 0.010f), 0.0022f, 8); // gota seca
            return m;
        }

        /// <summary>
        /// Manivela de persiana: boca cuadrada hueca para el eje, barra con collarín y pasador, brazo plano soldado
        /// con cordones de soldadura y puño giratorio de goma con estrías y tapa. Barra a lo largo de +Z, brazo hacia +X.
        /// </summary>
        private static PropMesh BuildCrankMesh()
        {
            var m = new PropMesh();
            // Boca cuadrada (hueca: cuatro caras y fondo oscuro).
            foreach (var (c, s) in new[] { (new Vector3(0f, 0.0095f, 0.214f), new Vector3(0.024f, 0.005f, 0.036f)), (new Vector3(0f, -0.0095f, 0.214f), new Vector3(0.024f, 0.005f, 0.036f)), (new Vector3(0.0095f, 0f, 0.214f), new Vector3(0.005f, 0.024f, 0.036f)), (new Vector3(-0.0095f, 0f, 0.214f), new Vector3(0.005f, 0.024f, 0.036f)) })
                m.Box(M.MetalDark, c, s, 0.0015f);
            m.Box(M.Rubber, new Vector3(0f, 0f, 0.226f), new Vector3(0.014f, 0.014f, 0.004f), 0f);
            m.Cylinder(M.MetalBare, new Vector3(0f, 0.0125f, 0.205f), new Vector3(0f, 0.0145f, 0.205f), 0.0035f, 8); // pasador
            // Barra redonda con collarín.
            m.Cylinder(M.MetalBare, new Vector3(0f, 0f, 0.012f), new Vector3(0f, 0f, 0.196f), 0.0085f, 14);
            m.Lathe(M.MetalDark, new Vector3(0f, 0f, 0.180f), Vector3.forward, new[] { new Vector2(0f, 0f), new Vector2(0.0125f, 0f), new Vector2(0.0130f, 0.003f), new Vector2(0.0130f, 0.010f), new Vector2(0.0110f, 0.014f), new Vector2(0f, 0.014f) }, 16);
            // Codo soldado y brazo plano.
            m.Box(M.MetalBare, new Vector3(0.006f, 0f, 0f), new Vector3(0.030f, 0.022f, 0.026f), 0.004f);
            m.Box(M.MetalBare, new Vector3(0.085f, 0f, 0f), new Vector3(0.150f, 0.010f, 0.024f), 0.003f);
            m.Box(M.MetalDark, new Vector3(0.085f, 0.0055f, 0f), new Vector3(0.120f, 0.0006f, 0.004f), 0f);
            for (int i = 0; i < 7; i++)
                m.Sphere(M.MetalDark, new Vector3(0.019f + i * 0.0012f, 0.006f, -0.012f + i * 0.004f), 0.0028f, 6); // cordón de soldadura
            // Puño giratorio de goma con estrías, arandela y tapa.
            m.Cylinder(M.Chrome, new Vector3(0.155f, 0f, 0f), new Vector3(0.155f, 0f, -0.010f), 0.011f, 14, 0.001f);
            var grip = new List<Vector2> { new(0f, 0f), new(0.012f, 0f) };
            for (int i = 0; i < 8; i++)
            {
                float h = 0.008f + i * 0.011f;
                grip.Add(new Vector2(0.0140f, h - 0.003f));
                grip.Add(new Vector2(0.0152f, h));
                grip.Add(new Vector2(0.0140f, h + 0.003f));
            }
            grip.Add(new Vector2(0.0140f, 0.094f));
            grip.Add(new Vector2(0f, 0.096f));
            m.Lathe(M.Rubber, new Vector3(0.155f, 0f, -0.010f), Vector3.back, grip.ToArray(), 16, smooth: true);
            m.Cylinder(M.MetalBare, new Vector3(0.155f, 0f, -0.106f), new Vector3(0.155f, 0f, -0.112f), 0.0075f, 6, 0.0008f);
            return m;
        }

        /// <summary>
        /// Nota con el código: hoja de libreta arrancada (borde con dientes), doblada en tres y medio abierta,
        /// renglones, escritura a mano, un número rodeado en rojo, una mancha y un trozo de cinta adhesiva.
        /// El número de verdad cambia en cada partida: se lee al mirarla o al tenerla en la mano.
        /// </summary>
        private static PropMesh BuildCodeNoteMesh()
        {
            var m = new PropMesh();
            var random = new System.Random(4071);
            const float w = 0.105f, part = 0.050f, t = 0.0006f;
            Quaternion[] folds = { Quaternion.Euler(-8f, 0f, 0f), Quaternion.identity, Quaternion.Euler(14f, 0f, 0f) };
            Vector3[] centers = { new(0f, 0.0034f, 0.0495f), Vector3.zero, new(0f, 0.0060f, -0.0490f) };
            for (int p = 0; p < 3; p++)
            {
                var r = folds[p];
                var c = centers[p];
                m.Box(M.Paper, c, new Vector3(w, t, part), 0f, r);
                // Renglones azulados y margen rojo.
                for (int i = 0; i < 5; i++)
                    m.Box(M.MetalTeal, c + r * new Vector3(0f, t * 0.5f + 0.0001f, -0.020f + i * 0.0095f), new Vector3(w - 0.004f, 0.0001f, 0.0005f), 0f, r);
                m.Box(M.MetalRed, c + r * new Vector3(-0.040f, t * 0.5f + 0.0001f, 0f), new Vector3(0.0005f, 0.0001f, part), 0f, r);
                // Escritura: trazos cortos inclinados a lo largo de cada renglón.
                for (int i = 0; i < 4; i++)
                {
                    float x = -0.035f, end = 0.044f - (float)random.NextDouble() * 0.03f;
                    while (x < end)
                    {
                        float len = 0.002f + (float)random.NextDouble() * 0.004f;
                        m.Box(M.MetalDark, c + r * new Vector3(x + len * 0.5f, t * 0.5f + 0.0002f, -0.016f + i * 0.0095f), new Vector3(len, 0.0001f, 0.0009f), 0f, r * Quaternion.Euler(0f, (float)random.NextDouble() * 50f - 25f, 0f));
                        x += len + 0.0012f + (float)random.NextDouble() * 0.0025f;
                    }
                }
            }
            // Borde arrancado de la libreta: dientes de papel.
            for (float x = -w * 0.5f; x < w * 0.5f; x += 0.006f)
                m.Box(M.Paper, centers[0] + folds[0] * new Vector3(x + 0.003f, 0f, part * 0.5f + 0.0015f), new Vector3(0.0045f, t, 0.003f + (float)random.NextDouble() * 0.002f), 0f, folds[0] * Quaternion.Euler(0f, (float)random.NextDouble() * 20f - 10f, 0f));
            // Cuatro cifras grandes rodeadas en rojo en la parte central.
            for (int d = 0; d < 4; d++)
            {
                float x = -0.024f + d * 0.016f;
                m.Box(M.MetalDark, new Vector3(x, t * 0.5f + 0.0003f, 0.002f), new Vector3(0.0016f, 0.0001f, 0.012f), 0f, Quaternion.Euler(0f, 8f, 0f));
                m.Box(M.MetalDark, new Vector3(x + 0.003f, t * 0.5f + 0.0003f, 0.008f), new Vector3(0.007f, 0.0001f, 0.0016f), 0f);
                if (d % 2 == 0) m.Box(M.MetalDark, new Vector3(x + 0.003f, t * 0.5f + 0.0003f, -0.004f), new Vector3(0.007f, 0.0001f, 0.0016f), 0f);
            }
            for (int i = 0; i < 20; i++)
            {
                float a = i * Mathf.PI * 2f / 20f;
                m.Box(M.MetalRed, new Vector3(Mathf.Cos(a) * 0.040f, t * 0.5f + 0.0004f, 0.002f + Mathf.Sin(a) * 0.014f), new Vector3(0.0075f, 0.0001f, 0.0013f), 0f, Quaternion.Euler(0f, -a * Mathf.Rad2Deg + 90f, 0f));
            }
            // Mancha de café o algo peor, y cinta adhesiva que la sujetaba a la pared.
            m.Cylinder(M.Cardboard, new Vector3(0.032f, t * 0.5f, -0.040f), new Vector3(0.032f, t * 0.5f + 0.0002f, -0.040f), 0.011f, 18, 0f);
            m.Box(M.GlassGreen, centers[0] + folds[0] * new Vector3(0f, t + 0.0003f, 0.018f), new Vector3(0.030f, 0.0003f, 0.012f), 0f, folds[0] * Quaternion.Euler(0f, 6f, 0f));
            return m;
        }

        [MenuItem("SOMETHING WAITS/Prototipo/Regenerar modelos de objetos")]
        public static void BuildItemModelsOnly()
        {
            LabMaterials.Build();
            catalog = GetOrCreateCatalog();
            BuildItemModels();
            var pickup = BuildPickupPrefab();
            RegisterNetworkPrefab(pickup);
            BuildPlayerPrefab(GetOrCreateMovementSettings(), pickup);
            AssetDatabase.SaveAssets();
            Debug.Log("[PrototypeAssetBuilder] Modelos de objetos y manos del jugador regenerados.");
        }

        /// <summary>
        /// Repara de forma atómica los contenedores de mallas y prefabs (objetos, jugador y criaturas)
        /// sin regenerar ni modificar ninguna escena .unity.
        /// </summary>
        [MenuItem("SOMETHING WAITS/Prototipo/Reparar mallas y prefabs (sin escenas)")]
        public static void RepairPrefabsWithoutScenes()
        {
            EnsureFolder(DataFolder);
            EnsureFolder(PrefabFolder);
            EnsureFolder(ItemFolder);
            EnsureFolder(ItemPrefabFolder);
            EnsureFolder("Assets/_Project/Data/World");

            var settings = GetOrCreateMovementSettings();
            LabMaterials.Build();
            catalog = GetOrCreateCatalog();
            BuildItemModels();
            var pickup = BuildPickupPrefab();
            RegisterNetworkPrefab(pickup);
            BuildPlayerPrefab(settings, pickup);
            var tracker = BuildTrackerPrefab();
            BuildRoster(
                ("rastreador", tracker),
                ("huesped", BuildGuestPrefab()),
                ("observador", BuildObserverPrefab()),
                ("trepador", BuildClimberPrefab()),
                ("residente", BuildResidentPrefab()),
                ("cabrio", BuildGoatPrefab()),
                (MatchSetup.ForestOnly, BuildSwinePrefab()));
            AssetDatabase.SaveAssets();
            Debug.Log("[PrototypeAssetBuilder] Contenedores de mallas y prefabs sincronizados (escenas intactas).");
        }

        /// <summary>
        /// Desarmador Phillips ergonómico de alta calidad: mango azul cobalto contorneado, collarín hexagonal
        /// antirodadura, inserciones amarillas con ojal trasero, relieve antideslizante, varilla cromada y punta negra en cruz.
        /// Eje centrado en (0, 0, Z) para un agarre exacto en la palma.
        /// </summary>
        private static PropMesh BuildScrewdriverMesh()
        {
            var m = new PropMesh();

            // 1. Cuerpo ergonómico azul cobalto (cola redondeada → panza → cintura → collarín).
            m.Lathe(M.ToolBlue, new Vector3(0f, 0f, -0.105f), Vector3.forward, new[]
            {
                new Vector2(0f, 0f),
                new Vector2(0.0080f, 0.002f),
                new Vector2(0.0135f, 0.008f),
                new Vector2(0.0168f, 0.018f),
                new Vector2(0.0178f, 0.032f),
                new Vector2(0.0172f, 0.048f),
                new Vector2(0.0145f, 0.064f),
                new Vector2(0.0118f, 0.078f),
                new Vector2(0.0124f, 0.090f),
                new Vector2(0.0142f, 0.100f),
                new Vector2(0f, 0.100f),
            }, 28, smooth: true);

            // 2. Collarín hexagonal antirodadura (transición limpia del cuello al acero).
            m.Lathe(M.ToolBlue, new Vector3(0f, 0f, -0.007f), Vector3.forward, new[]
            {
                new Vector2(0f, 0f),
                new Vector2(0.0138f, 0f),
                new Vector2(0.0182f, 0.005f),
                new Vector2(0.0182f, 0.022f),
                new Vector2(0.0145f, 0.027f),
                new Vector2(0.0058f, 0.027f),
                new Vector2(0f, 0.027f),
            }, 6, smooth: false);

            // 3. Inserciones laterales ergonómicas amarillas (+X y -X) siguiendo la silueta de la panza.
            for (int side = -1; side <= 1; side += 2)
            {
                var zPts = new[] { -0.094f, -0.082f, -0.066f, -0.050f, -0.036f };
                var xRad = new[] { 0.0148f, 0.0177f, 0.0183f, 0.0170f, 0.0138f };
                var yHalf = new[] { 0.0052f, 0.0072f, 0.0078f, 0.0068f, 0.0046f };
                var rings = new Vector3[zPts.Length][];
                for (int i = 0; i < zPts.Length; i++)
                {
                    float xOut = side * xRad[i];
                    float xIn = side * (xRad[i] - 0.0038f);
                    float yh = yHalf[i];
                    float z = zPts[i];
                    rings[i] = new[]
                    {
                        new Vector3(xIn, -yh, z),
                        new Vector3(xOut, -yh * 0.72f, z),
                        new Vector3(xOut, yh * 0.72f, z),
                        new Vector3(xIn, yh, z),
                    };
                }
                m.Loft(M.ToolYellow, rings, capStart: true, capEnd: true, smooth: true);
            }

            // Ojal/agujero colgador en la parte trasera del mango amarillo.
            m.Cylinder(M.ToolTipDark, new Vector3(-0.0165f, 0f, -0.088f), new Vector3(0.0165f, 0f, -0.088f), 0.0032f, 14, 0.0006f);

            // 4. Almohadillas con textura de puntos/estrías antideslizantes arriba y abajo (+Y y -Y).
            for (int side = -1; side <= 1; side += 2)
            {
                for (int row = 0; row < 5; row++)
                {
                    float z = -0.084f + row * 0.0115f;
                    float archR = row is 1 or 2 ? 0.0179f : row == 3 ? 0.0168f : 0.0156f;
                    for (int col = -1; col <= 1; col++)
                    {
                        float ang = col * 0.24f;
                        Vector3 dotPos = new Vector3(Mathf.Sin(ang) * archR, side * Mathf.Cos(ang) * archR, z);
                        m.Sphere(M.ToolBlue, dotPos, 0.0017f, 8);
                    }
                }
            }

            // 5. Varilla cilíndrica de acero cromado brillante.
            m.Cylinder(M.Chrome, new Vector3(0f, 0f, 0.018f), new Vector3(0f, 0f, 0.174f), 0.0037f, 20, 0.0005f);

            // 6. Punta Phillips de cruz negra imantada.
            m.Lathe(M.ToolTipDark, new Vector3(0f, 0f, 0.173f), Vector3.forward, new[]
            {
                new Vector2(0f, 0f),
                new Vector2(0.0037f, 0f),
                new Vector2(0.0037f, 0.006f),
                new Vector2(0.0024f, 0.019f),
                new Vector2(0.0009f, 0.025f),
                new Vector2(0f, 0.025f),
            }, 16, smooth: true);

            // 4 aletas en cruz características de la punta Phillips.
            for (int fin = 0; fin < 4; fin++)
            {
                float a = fin * Mathf.PI * 0.5f;
                Vector3 radial = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
                Vector3 perp = new Vector3(-radial.y, radial.x, 0f);
                var finRings = new[]
                {
                    new[]
                    {
                        radial * 0.0012f + perp * -0.0010f + Vector3.forward * 0.177f,
                        radial * 0.0039f + perp * -0.0007f + Vector3.forward * 0.177f,
                        radial * 0.0039f + perp * 0.0007f + Vector3.forward * 0.177f,
                        radial * 0.0012f + perp * 0.0010f + Vector3.forward * 0.177f,
                    },
                    new[]
                    {
                        radial * 0.0010f + perp * -0.0009f + Vector3.forward * 0.188f,
                        radial * 0.0035f + perp * -0.0005f + Vector3.forward * 0.188f,
                        radial * 0.0035f + perp * 0.0005f + Vector3.forward * 0.188f,
                        radial * 0.0010f + perp * 0.0009f + Vector3.forward * 0.188f,
                    },
                    new[]
                    {
                        radial * 0.0005f + perp * -0.0005f + Vector3.forward * 0.197f,
                        radial * 0.0017f + perp * -0.0003f + Vector3.forward * 0.197f,
                        radial * 0.0017f + perp * 0.0003f + Vector3.forward * 0.197f,
                        radial * 0.0005f + perp * 0.0005f + Vector3.forward * 0.197f,
                    },
                };
                m.Loft(M.ToolTipDark, finRings, capStart: true, capEnd: true, smooth: false);
            }

            return m;
        }

        /// <summary>
        /// Palanca clásica de acero forjado de una sola pieza (extrusión continua Loft):
        /// barra octogonal roja en el tramo central, cuello y gancho curvo de ~128° en acero pulido
        /// con uña bifurcada en V, y extremo inferior doblado en cincel fino.
        /// Centrada en y = 0 para un agarre exacto alrededor del eje Z del puño.
        /// </summary>
        private static PropMesh BuildCrowbarMesh()
        {
            var m = new PropMesh();
            const float y = 0f;
            const float barHalf = 0.0092f;
            const float barChamfer = 0.0038f;

            static Vector3[] Ring(Vector3 pos, Vector3 tangent, float halfThick, float halfWidth, float chamfer)
            {
                Vector3 fwd = tangent.normalized;
                Vector3 up = Vector3.up;
                Vector3 right = Vector3.Cross(up, fwd).normalized;
                float t = Mathf.Max(0.0005f, halfThick);
                float w = Mathf.Max(0.0005f, halfWidth);
                float c = Mathf.Min(chamfer, Mathf.Min(t, w) * 0.48f);
                return new[]
                {
                    pos + right * t + up * (w - c),
                    pos + right * (t - c) + up * w,
                    pos + right * (-t + c) + up * w,
                    pos + right * -t + up * (w - c),
                    pos + right * -t + up * (-w + c),
                    pos + right * (-t + c) + up * -w,
                    pos + right * (t - c) + up * -w,
                    pos + right * t + up * (-w + c),
                };
            }

            // 1. Cola inferior en cincel angulado (acero desnudo pulido).
            Vector3 redStartPos = new Vector3(0f, y, -0.172f);
            Vector3[] redStartRing = Ring(redStartPos, Vector3.forward, barHalf, barHalf, barChamfer);
            var tailRings = new[]
            {
                Ring(new Vector3(-0.036f, y, -0.278f), new Vector3(0.46f, 0f, 0.89f), 0.0011f, 0.0115f, 0.0004f),
                Ring(new Vector3(-0.024f, y, -0.258f), new Vector3(0.42f, 0f, 0.91f), 0.0034f, 0.0118f, 0.0010f),
                Ring(new Vector3(-0.012f, y, -0.238f), new Vector3(0.32f, 0f, 0.95f), 0.0068f, 0.0108f, 0.0022f),
                Ring(new Vector3(-0.002f, y, -0.216f), new Vector3(0.10f, 0f, 0.995f), 0.0088f, 0.0095f, 0.0034f),
                Ring(new Vector3(0f, y, -0.194f), Vector3.forward, barHalf, barHalf, barChamfer),
                redStartRing,
            };
            m.Loft(M.MetalBare, tailRings, capStart: true, capEnd: false, smooth: true);

            // 2. Tramo central recto pintado de rojo (sin goma, limpio y esbelto).
            Vector3 redEndPos = new Vector3(0f, y, 0.148f);
            Vector3[] redEndRing = Ring(redEndPos, Vector3.forward, barHalf, barHalf, barChamfer);
            var shaftRings = new[]
            {
                redStartRing,
                Ring(new Vector3(0f, y, -0.06f), Vector3.forward, barHalf, barHalf, barChamfer),
                Ring(new Vector3(0f, y, 0.05f), Vector3.forward, barHalf, barHalf, barChamfer),
                redEndRing,
            };
            m.Loft(M.MetalRed, shaftRings, capStart: false, capEnd: false, smooth: false);

            // 3. Cuello superior + curva continua (~128°) + base ensanchada de la pala (100% acero pulido).
            const float radius = 0.036f;
            var center = new Vector3(radius, y, 0.178f);
            const int arcSteps = 12;
            const float startAngle = Mathf.PI;          // 180° -> tangente +Z
            const float endAngle = 0.29f * Mathf.PI;    // ~52° -> giro de ~128° en diagonal hacia abajo-derecha

            var hookList = new System.Collections.Generic.List<Vector3[]>
            {
                redEndRing,
                Ring(new Vector3(0f, y, 0.178f), Vector3.forward, barHalf, barHalf, barChamfer),
            };

            for (int i = 1; i <= arcSteps; i++)
            {
                float u = (float)i / arcSteps;
                float a = Mathf.Lerp(startAngle, endAngle, u);
                Vector3 pos = center + new Vector3(Mathf.Cos(a) * radius, 0f, Mathf.Sin(a) * radius);
                Vector3 tan = new Vector3(Mathf.Sin(a), 0f, -Mathf.Cos(a));
                // Se aplana y ensancha suavemente al salir de la curva.
                float flatten = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.35f, 1f, u));
                float ht = Mathf.Lerp(barHalf, 0.0056f, flatten);
                float hw = Mathf.Lerp(barHalf, 0.0155f, flatten);
                float ch = Mathf.Lerp(barChamfer, 0.0020f, flatten);
                hookList.Add(Ring(pos, tan, ht, hw, ch));
            }

            Vector3 curveEnd = center + new Vector3(Mathf.Cos(endAngle) * radius, 0f, Mathf.Sin(endAngle) * radius);
            Vector3 hookDir = new Vector3(Mathf.Sin(endAngle), 0f, -Mathf.Cos(endAngle)).normalized;

            // Base plana de la pala antes de la bifurcación en V.
            hookList.Add(Ring(curveEnd + hookDir * 0.016f, hookDir, 0.0050f, 0.0172f, 0.0017f));
            hookList.Add(Ring(curveEnd + hookDir * 0.032f, hookDir, 0.0045f, 0.0185f, 0.0015f));
            m.Loft(M.MetalBare, hookList.ToArray(), capStart: false, capEnd: true, smooth: true);

            // 4. Dos dientes afilados separados por una ranura en V limpia (misma pieza de acero pulido).
            Vector3 prongBase = curveEnd + hookDir * 0.029f;
            Vector3 tipTiltDir = (hookDir + new Vector3(-hookDir.z, 0f, hookDir.x) * 0.04f).normalized;
            for (int side = -1; side <= 1; side += 2)
            {
                var prongRings = new[]
                {
                    Ring(prongBase + Vector3.up * (side * 0.0103f), hookDir, 0.0045f, 0.0080f, 0.0015f),
                    Ring(prongBase + hookDir * 0.018f + Vector3.up * (side * 0.0108f), hookDir, 0.0038f, 0.0076f, 0.0013f),
                    Ring(prongBase + hookDir * 0.036f + tipTiltDir * 0.004f + Vector3.up * (side * 0.0112f), tipTiltDir, 0.0026f, 0.0070f, 0.0009f),
                    Ring(prongBase + hookDir * 0.036f + tipTiltDir * 0.017f + Vector3.up * (side * 0.0114f), tipTiltDir, 0.0012f, 0.0064f, 0.0004f),
                };
                m.Loft(M.MetalBare, prongRings, capStart: true, capEnd: true, smooth: true);
            }

            return m;
        }

        /// <summary>Fusible industrial de pie: casquillos de cobre, cuerpo de cristal y filamento encendido.</summary>
        internal static void Fuse(PropMesh m, Vector3 at)
        {
            m.Cylinder(M.Copper, at, at + Vector3.up * 0.065f, 0.055f, 26, 0.006f);
            m.Cylinder(M.Copper, at + Vector3.up * 0.215f, at + Vector3.up * 0.28f, 0.055f, 26, 0.006f);
            m.Cylinder(M.MetalBare, at + Vector3.up * 0.28f, at + Vector3.up * 0.30f, 0.022f, 18, 0.003f);
            m.Cylinder(M.GlowCyan, at + Vector3.up * 0.06f, at + Vector3.up * 0.22f, 0.008f, 12, 0f);
            for (int i = 0; i < 3; i++)
            {
                float a = i * Mathf.PI * 2f / 3f;
                Vector3 side = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 0.046f;
                m.Cylinder(M.MetalDark, at + side + Vector3.up * 0.06f, at + side + Vector3.up * 0.22f, 0.005f, 8, 0f);
            }
            m.Cylinder(M.Glass, at + Vector3.up * 0.063f, at + Vector3.up * 0.217f, 0.042f, 24, 0f);
        }

        private static void SetModel(ItemDefinition item, GameObject model, string icon)
        {
            SetRef(item, "model", model);
            SetRef(item, "icon", string.IsNullOrEmpty(icon) ? null : M.Texture(icon));
        }

        /// <summary>
        /// Lo que se coge de lado, como un vaso, o por el mango: cada cosa derecha en la mano, no apoyada en la palma abierta.
        /// Los dedos los cierra CharacterModels.Grips con el mismo criterio; si se cambia algo aquí, hay que volver a poner los personajes.
        /// </summary>
        internal static void HoldLikeInRealLife()
        {
            ItemDefinition I(string n) => AssetDatabase.LoadAssetAtPath<ItemDefinition>(AssetDatabase.GUIDToAssetPath(AssetDatabase.FindAssets("Item_" + n + " t:ItemDefinition")[0]));
            SetUpright(I("Bateria"), Vector3.up, new Vector3(0f, 0.076f, 0f), 180f, 0.50f, new Vector3(0.05f, 0.05f, 0.03f), new Vector3(-78f, 14f, 0f), new Vector3(16f, 0f, 0f));
            SetUpright(I("Fusible"), Vector3.up, new Vector3(0f, 0.150f, 0f), 0f, 0.50f, new Vector3(0.05f, 0.05f, 0.04f), new Vector3(-70f, 14f, 0f), new Vector3(24f, 0f, 0f));
            SetUpright(I("Mono"), Vector3.up, new Vector3(0f, 0.060f, 0f), -25f, 0.85f, new Vector3(0.05f, 0.125f, 0.11f), new Vector3(-80f, 16f, 0f), new Vector3(0f, 0f, 30f));
            var up = new Vector3(-0.927f, 0f, 0.375f); // tumbada en el suelo y girada 22°
            SetUpright(I("Bengala"), up, new Vector3(0.061f, 0.024f, -0.024f), 0f, 0.92f, new Vector3(0.06f, 0.05f, 0.07f), new Vector3(-58f, 12f, 0f), new Vector3(-28f, 0f, 0f));
            SetUpright(I("Vial"), new Vector3(-0.93f, 0f, 0.365f), new Vector3(-0.076f, 0.020f, 0.025f), 0f, 0.85f, new Vector3(0.06f, 0.10f, 0.06f), new Vector3(-66f, 12f, 0f), Vector3.zero);
            // La aguja, hacia abajo y hacia delante; el émbolo, bajo el pulgar.
            SetUpright(I("Jeringa"), new Vector3(0.951f, 0f, 0.309f), new Vector3(-0.002f, 0.020f, -0.001f), 0f, 1f, new Vector3(0.06f, 0.11f, 0.07f), new Vector3(-112f, 10f, 0f), new Vector3(-22f, 0f, 0f));
            // La cuña, por el lado grueso y con la punta hacia la puerta.
            SetHeld(I("Cuna"), new Vector3(0f, -0.02f, 0.045f), new Vector3(0f, 152f, 0f), 0.92f);
            SetHand(I("Cuna"), new Vector3(0.09f, 0.06f, 0.07f), new Vector3(-12f, 10f, 0f), new Vector3(24f, 0f, 0f));
            // Las cintas, cogidas por un lado y con la etiqueta hacia quien las lleva.
            foreach (string tape in new[] { "CintaBienvenida", "CintaCierre" })
                if (AssetDatabase.FindAssets("Item_" + tape + " t:ItemDefinition").Length > 0)
                    SetUpright(I(tape), Vector3.right, new Vector3(-0.075f, 0.0125f, 0f), 0f, 0.95f, new Vector3(0.05f, 0.08f, 0.06f), new Vector3(-74f, 14f, 0f), new Vector3(20f, 0f, 0f));
        }

        /// <summary>
        /// Coloca un objeto con su eje a lo largo de la palma y lo que se agarra en su centro. Eje y punto, en el espacio del modelo sin escalar;
        /// «spin» lo gira sobre sí mismo y «hand» y «turn» llevan la mano a su postura.
        /// </summary>
        internal static void SetUpright(ItemDefinition item, Vector3 axis, Vector3 at, float spin, float scale, Vector3 hand, Vector3 turn, Vector3 use)
        {
            var q = Quaternion.AngleAxis(spin, Vector3.forward) * Quaternion.FromToRotation(axis.normalized, Vector3.forward);
            SetHeld(item, -(q * at * scale), q.eulerAngles, scale);
            SetHand(item, hand, turn, use);
        }

        private static void SetHeld(ItemDefinition item, Vector3 position, Vector3 euler, float scale)
        {
            var so = new SerializedObject(item);
            so.FindProperty("heldPosition").vector3Value = position;
            so.FindProperty("heldEuler").vector3Value = euler;
            so.FindProperty("heldScale").floatValue = scale;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(item);
        }

        private static void SetAim(ItemDefinition item, Vector3 sight, Vector3 forward, Vector3 up)
        {
            var so = new SerializedObject(item);
            so.FindProperty("canAim").boolValue = true;
            so.FindProperty("sightPoint").vector3Value = sight;
            so.FindProperty("sightForward").vector3Value = forward;
            so.FindProperty("sightUp").vector3Value = up;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(item);
        }

        /// <summary>Inclinación de la empuñadura del lanzadardos hacia atrás (grados).</summary>
        private const float DartGunRake = 22f;

        /// <summary>Lanzadardos de CO2. Origen en el centro de la empuñadura; devuelve el punto rojo de la mira.</summary>
        private static PropMesh BuildDartGunMesh(out Vector3 sight)
        {
            var m = new PropMesh();
            var rake = Quaternion.Euler(DartGunRake, 0f, 0f);
            Vector3 up = rake * Vector3.up;

            // Empuñadura inclinada, algo más ancha abajo, con estrías y talón.
            m.Box(M.Rubber, Vector3.zero, new Vector3(0.030f, 0.110f, 0.040f), 0.010f, rake);
            for (int i = 0; i < 5; i++)
                m.Box(M.MetalDark, up * (-0.035f + i * 0.016f) + rake * new Vector3(0f, 0f, -0.0205f), new Vector3(0.026f, 0.005f, 0.004f), 0.001f, rake);
            m.Box(M.MetalDark, up * -0.056f + rake * new Vector3(0f, 0f, -0.002f), new Vector3(0.034f, 0.010f, 0.046f), 0.004f, rake);

            // Cuerpo, cilindro trasero (cámara de aire) y botones laterales.
            m.Box(M.MetalDark, new Vector3(0f, 0.078f, 0.020f), new Vector3(0.032f, 0.056f, 0.160f), 0.006f);
            m.Box(M.MetalGrey, new Vector3(0f, 0.078f, 0.020f), new Vector3(0.0335f, 0.010f, 0.120f), 0.002f);
            m.Cylinder(M.MetalDark, new Vector3(0f, 0.084f, -0.105f), new Vector3(0f, 0.084f, -0.050f), 0.025f, 24, 0.005f);
            m.Cylinder(M.MetalGrey, new Vector3(0f, 0.084f, -0.110f), new Vector3(0f, 0.084f, -0.103f), 0.021f, 24, 0.002f);
            for (int side = -1; side <= 1; side += 2)
            {
                m.Cylinder(M.MetalBare, new Vector3(side * 0.016f, 0.094f, -0.020f), new Vector3(side * 0.021f, 0.094f, -0.020f), 0.008f, 16, 0.001f);
                m.Cylinder(M.MetalBare, new Vector3(side * 0.016f, 0.066f, 0.045f), new Vector3(side * 0.020f, 0.066f, 0.045f), 0.005f, 12, 0.001f);
            }

            // Bloque delantero que sujeta el cañón y la bombona.
            m.Box(M.MetalDark, new Vector3(0f, 0.076f, 0.112f), new Vector3(0.030f, 0.052f, 0.030f), 0.005f);

            // Cañón largo y fino con collarín y boca hueca.
            m.Cylinder(M.MetalDark, new Vector3(0f, 0.092f, 0.095f), new Vector3(0f, 0.092f, 0.135f), 0.0115f, 20, 0.002f);
            m.Cylinder(M.MetalGrey, new Vector3(0f, 0.092f, 0.130f), new Vector3(0f, 0.092f, 0.380f), 0.0075f, 20, 0.001f);
            m.Lathe(M.MetalDark, new Vector3(0f, 0.092f, 0.370f), Vector3.forward, new[]
            {
                new Vector2(0.0045f, 0.016f), new Vector2(0.0045f, 0f), new Vector2(0.0098f, 0f), new Vector2(0.0098f, 0.016f), new Vector2(0.0045f, 0.016f),
            }, 20);
            m.Cylinder(M.Rubber, new Vector3(0f, 0.092f, 0.362f), new Vector3(0f, 0.092f, 0.384f), 0.0046f, 12, 0f);

            // Bombona de CO2 paralela bajo el cañón, con punta redonda y una anilla.
            m.Cylinder(M.MetalBare, new Vector3(0f, 0.058f, 0.125f), new Vector3(0f, 0.058f, 0.245f), 0.0125f, 20, 0.001f);
            m.Sphere(M.MetalBare, new Vector3(0f, 0.058f, 0.245f), 0.0125f, 16);
            m.Cylinder(M.MetalDark, new Vector3(0f, 0.058f, 0.150f), new Vector3(0f, 0.058f, 0.158f), 0.0135f, 20, 0.001f);

            // Guardamonte y gatillo.
            var guard = new System.Collections.Generic.List<Vector3>();
            var center = new Vector3(0f, 0.032f, 0.050f);
            for (int i = 0; i <= 10; i++)
            {
                float a = Mathf.Lerp(75f, -160f, i / 10f) * Mathf.Deg2Rad;
                guard.Add(center + new Vector3(0f, Mathf.Sin(a), Mathf.Cos(a)) * 0.021f);
            }
            m.Pipe(M.MetalDark, 0.0032f, guard.ToArray());
            m.Box(M.MetalBare, new Vector3(0f, 0.036f, 0.044f), new Vector3(0.006f, 0.024f, 0.006f), 0.002f, Quaternion.Euler(12f, 0f, 0f));

            // Mira de punto rojo: raíl, soporte, tubo hueco, cristal y el punto.
            m.Box(M.MetalGrey, new Vector3(0f, 0.110f, 0.010f), new Vector3(0.020f, 0.008f, 0.110f), 0.002f);
            m.Box(M.MetalDark, new Vector3(0f, 0.120f, 0.018f), new Vector3(0.024f, 0.014f, 0.040f), 0.003f);
            var tube = new Vector3(0f, 0.142f, 0.000f);
            m.Lathe(M.MetalDark, tube, Vector3.forward, new[]
            {
                new Vector2(0.0125f, 0.036f), new Vector2(0.0125f, 0f), new Vector2(0.0160f, 0f), new Vector2(0.0160f, 0.036f), new Vector2(0.0125f, 0.036f),
            }, 24);
            m.Cylinder(M.Glass, tube + new Vector3(0f, 0f, 0.030f), tube + new Vector3(0f, 0f, 0.031f), 0.0125f, 24, 0f);
            sight = tube + new Vector3(0f, 0f, 0.031f);
            m.Sphere(M.GlowRed, sight, 0.0014f, 10);
            return m;
        }

        private static void SetHand(ItemDefinition item, Vector3 position, Vector3 euler, Vector3 use)
        {
            var so = new SerializedObject(item);
            so.FindProperty("handPosition").vector3Value = position;
            so.FindProperty("handEuler").vector3Value = euler;
            so.FindProperty("useEuler").vector3Value = use;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(item);
        }

        private static GameObject SaveModel(PropMesh mesh, string name, Object container, Vector3 position, Quaternion rotation, float scale = 1f)
        {
            var root = new GameObject(name);
            try
            {
                var part = mesh.Build(name, root.transform, container, isStatic: false);
                part.transform.localPosition = position;
                part.transform.localRotation = rotation;
                part.transform.localScale = Vector3.one * scale;
                AssetDatabase.SaveAssetIfDirty(container);
                return PrefabUtility.SaveAsPrefabAsset(root, $"{ItemModelFolder}/{name}.prefab");
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static GameObject Attach(GameObject model, Transform bone, Vector3 position, Quaternion rotation)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(model);
            go.transform.SetParent(bone, false);
            go.transform.localPosition = position;
            go.transform.localRotation = rotation;
            go.SetActive(false);
            return go;
        }
    }
}
