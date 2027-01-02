using System.Collections.Generic;
using SomethingWaits.World;
using UnityEngine;
using UnityEngine.Rendering;
using M = SomethingWaits.DebugTools.Editor.LabMaterials;
using P = SomethingWaits.DebugTools.Editor.LabProps;

namespace SomethingWaits.DebugTools.Editor
{
    /// <summary>
    /// Decorado de la cinemática final (D-20 / Fase 3), lejos del laboratorio e inactivo hasta que se escapa:
    /// pasillo de llegada con lámparas que se apagan, cabina con 6 huecos sin solape, hueco de 30 m con lámparas y cables, foso con las copias
    /// visuales de las criaturas y, arriba, la trampilla y el exterior de la Instalación 04 (PrototypeAssetBuilder.Installation.cs; también abre la inicial).
    /// Sin colliders: solo se mira.
    /// </summary>
    public static partial class PrototypeAssetBuilder
    {
        private static readonly Vector3 EscapeSetAt = new(300f, 0f, 0f);
        private const float EscapeShaft = 30f;

        private static readonly string[] EscapeCreaturePrefabs =
        {
            TrackerPrefabPath,
            GuestPrefabPath,
            ObserverPrefabPath,
            ClimberPrefabPath,
            ResidentPrefabPath,
            GoatPrefabPath,
            SwinePrefabPath, // solo en el bosque (PrototypeAssetBuilder.ForestEscape.cs)
        };

        /// <summary>Acero cepillado, liso: solo el rayado fino de la chapa desnuda, sin sus manchas.</summary>
        private static Material CabinSteel(string name, Color tint, float smoothness)
        {
            var mat = M.Asset(name, "Universal Render Pipeline/Lit");
            mat.SetColor("_BaseColor", tint);
            mat.SetTexture("_BumpMap", LabMaterials.Texture("metal_bare_normal"));
            mat.SetTextureScale("_BaseMap", Vector2.one / 0.9f);
            mat.SetFloat("_BumpScale", 0.35f);
            mat.EnableKeyword("_NORMALMAP");
            mat.SetFloat("_Metallic", 0.55f);
            mat.SetFloat("_Smoothness", smoothness);
            UnityEditor.EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void BuildEscapeSet(GameObject missionGo)
        {
            var root = new GameObject("Escenario_Escape");
            root.transform.position = EscapeSetAt;
            var t = root.transform;
            var random = new System.Random(2026);

            // ---- Hueco, rellano y exterior (fijos) ----
            var m = new PropMesh();
            float top = EscapeShaft - 0.08f, bottom = -1.5f, h = top - bottom, cy = (top + bottom) * 0.5f;
            m.Box(M.WallConcrete, new Vector3(0f, (top + bottom) * 0.5f, 3.1f), new Vector3(4.3f, top - bottom, 0.12f), 0f);
            foreach (float s in new[] { -1f, 1f })
            {
                m.Box(M.WallConcrete, new Vector3(s * 2.1f, (top + bottom) * 0.5f, 1.45f), new Vector3(0.12f, top - bottom, 3.4f), 0f);
                m.Box(M.WallConcrete, new Vector3(s * 1.58f, (top + bottom) * 0.5f, -0.22f), new Vector3(1.16f, top - bottom, 0.12f), 0f);
                m.Box(M.MetalGrey, new Vector3(s * 1.96f, cy, 1.4f), new Vector3(0.07f, h, 0.14f), 0.01f); // guías
                m.Box(M.MetalYellow, new Vector3(s * 1.04f, 1.2f, -0.3f), new Vector3(0.1f, 2.4f, 0.08f), 0.01f); // marco abajo
            }
            m.Box(M.WallConcrete, new Vector3(0f, (2.45f + top) * 0.5f, -0.22f), new Vector3(2.0f, top - 2.45f, 0.12f), 0f);
            m.Box(M.WallConcrete, new Vector3(0f, bottom * 0.5f, -0.22f), new Vector3(2.2f, Mathf.Abs(bottom) + 0.1f, 0.12f), 0f); // muro del foso bajo el umbral
            m.Box(M.MetalYellow, new Vector3(0f, 2.45f, -0.3f), new Vector3(2.18f, 0.1f, 0.08f), 0.01f);
            m.Box(M.FloorConcrete, new Vector3(0f, bottom, 1.45f), new Vector3(4.3f, 0.12f, 3.4f), 0f);

            // Vigas cada 2 m, cables verticales y lámparas emisivas cada 3 m a ambos lados para que se note la velocidad incluso en Baja.
            for (float y = 2f; y < top - 0.8f; y += 2f)
            {
                m.Box(M.MetalDark, new Vector3(0f, y, 2.98f), new Vector3(4.0f, 0.14f, 0.12f), 0.01f);
                foreach (float s in new[] { -1f, 1f }) m.Box(M.MetalDark, new Vector3(s * 1.98f, y, 1.45f), new Vector3(0.12f, 0.14f, 3.2f), 0.01f);
            }
            foreach (float cx in new[] { -1.55f, -1.25f, -1.08f, 1.15f, 1.50f })
                m.Cylinder(M.Rubber, new Vector3(cx, bottom, 2.96f), new Vector3(cx, top, 2.96f), 0.022f, 6);
            m.Box(M.MetalGrey, new Vector3(1.0f, cy, 2.98f), new Vector3(0.08f, h, 0.08f), 0.01f);

            var shaftLamps = new List<Vector3>();
            int lampIdx = 0;
            for (float y = 2.5f; y < EscapeShaft; y += 3f)
            {
                float side = (lampIdx % 2 == 0) ? 1f : -1f;
                var at = new Vector3(side * 1.98f, y, 2.15f);
                m.Box(M.MetalDark, at, new Vector3(0.12f, 0.18f, 0.65f), 0.01f);
                m.Box(lampIdx % 3 == 0 ? M.TubeOn : M.GlowAmber, at + new Vector3(-side * 0.065f, 0f, 0f), new Vector3(0.015f, 0.12f, 0.56f), 0f);
                // Franja amarilla de referencia en la pared opuesta para reforzar la sensación de velocidad.
                m.Box(M.MetalYellow, new Vector3(-side * 2.02f, y, 1.6f), new Vector3(0.02f, 0.10f, 1.4f), 0f);
                if (lampIdx % 2 == 0) shaftLamps.Add(at + new Vector3(-side * 0.35f, 0f, 0f));
                lampIdx++;
            }

            // ---- Pasillo de llegada: 21 m rectos hasta una puerta reventada ----
            const float hall = 21f;
            m.Box(M.FloorConcrete, new Vector3(0f, -0.06f, -hall * 0.5f - 0.2f), new Vector3(4.6f, 0.12f, hall), 0f);
            m.Box(M.Hazard, new Vector3(0f, 0.004f, -0.62f), new Vector3(2.2f, 0.01f, 0.32f), 0f);
            m.Box(M.Ceiling, new Vector3(0f, 3.06f, -hall * 0.5f - 0.2f), new Vector3(4.6f, 0.12f, hall), 0f);
            foreach (float s in new[] { -1f, 1f })
            {
                m.Box(M.WallLab, new Vector3(s * 2.2f, 1.5f, -hall * 0.5f - 0.2f), new Vector3(0.14f, 3.1f, hall), 0f);
                m.Box(M.MetalDark, new Vector3(s * 2.11f, 0.09f, -hall * 0.5f - 0.2f), new Vector3(0.05f, 0.18f, hall), 0.01f); // rodapié
                for (float z = -3.9f; z > -hall; z -= 3.4f) m.Box(M.WallConcrete, new Vector3(s * 2.06f, 1.5f, z), new Vector3(0.2f, 3.0f, 0.34f), 0.02f);
                m.Box(M.WallConcrete, new Vector3(s * 1.52f, 1.5f, -hall - 0.2f), new Vector3(1.36f, 3.1f, 0.2f), 0.02f);
            }
            m.Box(M.WallConcrete, new Vector3(0f, 2.7f, -hall - 0.2f), new Vector3(1.8f, 0.7f, 0.2f), 0.02f);
            m.Box(M.Rubber, new Vector3(0f, 1.2f, -hall - 0.9f), new Vector3(2.4f, 2.6f, 0.05f), 0f); // al otro lado no hay nada
            m.Box(M.MetalTeal, new Vector3(-0.78f, 1.08f, -hall + 0.28f), new Vector3(0.84f, 2.1f, 0.06f), 0.01f, Quaternion.Euler(4f, 62f, -7f));
            m.Box(M.MetalTeal, new Vector3(0.9f, 0.10f, -hall + 1.5f), new Vector3(0.84f, 0.06f, 2.1f), 0.01f, Quaternion.Euler(2f, 24f, 3f));
            P.Duct(m, new Vector3(1.55f, 2.78f, -hall + 0.2f), new Vector3(1.55f, 2.78f, -0.5f));
            P.CableTray(m, new Vector3(-1.5f, 2.85f, -hall + 0.2f), new Vector3(-1.5f, 2.85f, -0.5f));
            m.Pipe(M.MetalRed, 0.045f, new Vector3(-1.95f, 2.6f, -hall + 0.2f), new Vector3(-1.95f, 2.6f, -0.5f));
            P.Gurney(m.At(new Vector3(1.55f, 0f, -9.3f), 84f));
            P.Barrel(m.At(new Vector3(1.75f, 0f, -14.6f)), M.MetalYellow);
            P.Papers(m.At(new Vector3(-0.3f, 0f, -7.2f)), 0f, 17, 0.9f);
            P.Papers(m.At(new Vector3(0.4f, 0f, -12.8f)), 0f, 23, 0.8f);
            m.At(Vector3.zero);
            m.Panel(M.DecalSmear, new Vector3(-0.35f, 0.006f, -10.4f), Vector3.up, new Vector2(1.5f, 3.4f));
            m.Panel(M.DecalHands, new Vector3(-2.12f, 1.25f, -5.6f), Vector3.right, new Vector2(1.3f, 1.0f));
            m.Panel(M.DecalClaws, new Vector3(2.12f, 1.45f, -6.4f), Vector3.left, new Vector2(1.5f, 1.1f));
            Poster(m, "poster_contencion", new Vector3(-2.12f, 1.65f, -2.3f), Vector3.right);
            Sign(m, "extraccion", new Vector3(0f, 2.78f, -0.36f), Vector3.back);
            m.Box(M.MetalDark, new Vector3(-1.6f, 1.25f, -0.3f), new Vector3(0.18f, 0.3f, 0.06f), 0.01f); // botonera
            m.Box(M.GlowRed, new Vector3(-1.6f, 1.25f, -0.34f), new Vector3(0.05f, 0.05f, 0.01f), 0f);
            m.Box(M.GlowRed, new Vector3(0f, 2.52f, -hall - 0.06f), new Vector3(0.42f, 0.12f, 0.05f), 0.01f);

            m.Build("Hueco", t, labMeshes, isStatic: false);

            // Las lámparas del pasillo se apagan una a una: cada tubo va aparte.
            var landingLamps = new List<Object>();
            var landingTubes = new List<Object>();
            for (int i = 0; i < 6; i++)
            {
                float z = -2.1f - i * 3.4f;
                var housing = new PropMesh();
                housing.Box(M.MetalWhite, new Vector3(0f, 2.96f, z), new Vector3(0.30f, 0.08f, 1.30f), 0.012f);
                housing.Build($"Lampara_Pasillo_{i}", t, labMeshes, isStatic: false);
                var tube = new PropMesh();
                foreach (float x in new[] { -0.06f, 0.06f }) tube.Cylinder(M.TubeOn, new Vector3(x, 2.90f, z - 0.6f), new Vector3(x, 2.90f, z + 0.6f), 0.018f, 12, 0f);
                var tubes = tube.Build($"Tubos_Pasillo_{i}", t, labMeshes, isStatic: false).GetComponent<Renderer>();
                tubes.shadowCastingMode = ShadowCastingMode.Off;
                landingTubes.Add(tubes);
                var lamp = PointLight(t, new Vector3(0f, 2.86f, z), new Color(0.80f, 0.92f, 1f), 17f, 7.5f);
                lamp.name = $"Luz_Pasillo_{i}";
                lamp.type = LightType.Spot;
                lamp.spotAngle = 138f;
                lamp.innerSpotAngle = 70f;
                lamp.transform.localRotation = Quaternion.LookRotation(Vector3.down, Vector3.forward);
                lamp.shadows = i % 2 == 0 ? LightShadows.Soft : LightShadows.None;
                landingLamps.Add(lamp);
            }

            // Iluminación del rellano y del hueco (reforzada para ver siluetas y velocidad también en calidad Baja).
            PointLight(t, new Vector3(0f, 2.7f, -1.4f), new Color(1f, 0.14f, 0.10f), 1.5f, 6.5f).name = "Emergencia_Puerta";
            PointLight(t, new Vector3(0f, 2.3f, -hall + 0.7f), new Color(1f, 0.14f, 0.09f), 5f, 9f).name = "Emergencia_Fondo";
            foreach (var at in shaftLamps) PointLight(t, at, new Color(1f, 0.68f, 0.36f), 2.6f, 7.5f).name = "Lampara_Hueco";

            // ---- Cabina (sube) ----
            var cabin = new GameObject("Cabina").transform;
            cabin.SetParent(t, false);
            var c = new PropMesh();
            // Acero cepillado con zócalo oscuro: un montacargas de laboratorio, no una chapa desconchada (usuario, 2027-01-01).
            Material steel = CabinSteel("Cabina_Acero", new Color(0.44f, 0.47f, 0.49f), 0.46f), kick = CabinSteel("Cabina_Zocalo", new Color(0.13f, 0.15f, 0.16f), 0.38f), roof = CabinSteel("Cabina_Techo", new Color(0.24f, 0.26f, 0.27f), 0.30f);
            c.Box(M.MetalDark, new Vector3(0f, -0.06f, 1.4f), new Vector3(3.2f, 0.12f, 2.8f), 0.01f);
            c.Box(M.Grate, new Vector3(0f, 0.004f, 1.4f), new Vector3(3.0f, 0.01f, 2.6f), 0f);
            c.Box(steel, new Vector3(0f, 1.3f, 2.82f), new Vector3(3.2f, 2.6f, 0.06f), 0.01f);
            foreach (float s in new[] { -1f, 1f })
            {
                c.Box(steel, new Vector3(s * 1.6f, 1.3f, 1.4f), new Vector3(0.06f, 2.6f, 2.84f), 0.01f);
                c.Box(steel, new Vector3(s * 1.28f, 1.3f, -0.01f), new Vector3(0.64f, 2.6f, 0.07f), 0.01f);
                c.Pipe(M.Chrome, 0.022f, new Vector3(s * 1.5f, 0.95f, 0.35f), new Vector3(s * 1.5f, 0.95f, 2.7f));
                for (int i = 0; i < 4; i++) c.Box(M.MetalDark, new Vector3(s * 1.565f, 1.3f, 0.35f + i * 0.7f), new Vector3(0.01f, 2.5f, 0.02f), 0f);
            }
            // Zócalo, juntas de los paneles y tornillos.
            c.Box(kick, new Vector3(0f, 0.32f, 2.783f), new Vector3(3.1f, 0.64f, 0.014f), 0f);
            c.Box(M.Chrome, new Vector3(0f, 0.645f, 2.780f), new Vector3(3.1f, 0.018f, 0.02f), 0f);
            foreach (float s in new[] { -1f, 1f })
            {
                c.Box(kick, new Vector3(s * 1.563f, 0.32f, 1.42f), new Vector3(0.014f, 0.64f, 2.74f), 0f);
                c.Box(M.Chrome, new Vector3(s * 1.560f, 0.645f, 1.42f), new Vector3(0.02f, 0.018f, 2.74f), 0f);
                for (int i = 0; i < 4; i++) foreach (float y in new[] { 0.72f, 2.44f }) foreach (float side in new[] { -0.06f, 0.06f })
                    c.Sphere(M.Chrome, new Vector3(s * 1.568f, y, 0.35f + i * 0.7f + side), 0.011f, 8);
                c.Box(M.MetalDark, new Vector3(s * 0.52f, 1.62f, 2.787f), new Vector3(0.02f, 1.9f, 0.01f), 0f);
                foreach (float y in new[] { 0.72f, 2.44f }) foreach (float side in new[] { -0.06f, 0.06f }) c.Sphere(M.Chrome, new Vector3(s * 0.52f + side, y, 2.788f), 0.011f, 8);
            }
            c.Panel(M.DecalHands, new Vector3(-0.95f, 1.18f, 2.786f), Vector3.back, new Vector2(0.9f, 0.7f)); // alguien subió antes
            c.Pipe(M.Chrome, 0.022f, new Vector3(-1.4f, 0.95f, 2.72f), new Vector3(1.4f, 0.95f, 2.72f));
            c.Box(steel, new Vector3(0f, 2.45f, -0.01f), new Vector3(1.92f, 0.3f, 0.07f), 0.01f);
            c.Box(roof, new Vector3(0f, 2.63f, 1.4f), new Vector3(3.2f, 0.06f, 2.84f), 0.01f);
            c.Box(M.MetalDark, new Vector3(0f, 2.76f, 1.4f), new Vector3(3.2f, 0.2f, 2.84f), 0.02f);
            c.Cylinder(M.MetalDark, new Vector3(-0.4f, 2.86f, 1.4f), new Vector3(0.4f, 2.86f, 1.4f), 0.22f, 18, 0.01f); // polea
            c.Box(M.MetalBare, new Vector3(1.55f, 1.25f, 0.4f), new Vector3(0.04f, 0.6f, 0.28f), 0.01f); // botonera
            for (int i = 0; i < 4; i++) c.Sphere(i == 3 ? M.GlowGreen : M.GlowAmber, new Vector3(1.52f, 1.05f + i * 0.13f, 0.4f), 0.022f, 10);
            Poster(c, "poster_contencion", new Vector3(-1.562f, 1.6f, 2.15f), Vector3.right);
            // El intercomunicador por el que habla la Central mientras suben.
            c.Box(M.MetalDark, new Vector3(-1.552f, 1.48f, 0.75f), new Vector3(0.045f, 0.34f, 0.24f), 0.012f);
            for (int i = 0; i < 7; i++) c.Box(M.Rubber, new Vector3(-1.528f, 1.50f + i * 0.020f, 0.75f), new Vector3(0.006f, 0.008f, 0.17f), 0f);
            c.Sphere(M.GlowRed, new Vector3(-1.528f, 1.39f, 0.69f), 0.014f, 10);
            c.Box(M.MetalYellow, new Vector3(-1.528f, 1.39f, 0.79f), new Vector3(0.012f, 0.05f, 0.07f), 0.006f);
            // Luces potentes en el techo y piloto rojo debajo para iluminar las paredes del hueco al subir.
            c.Box(M.MetalDark, new Vector3(0.9f, 2.92f, 2.1f), new Vector3(0.32f, 0.14f, 0.32f), 0.02f);
            c.Box(M.GlowAmber, new Vector3(0.9f, 3.0f, 2.1f), new Vector3(0.24f, 0.02f, 0.24f), 0f);
            c.Box(M.TubeOn, new Vector3(-0.85f, 2.92f, 1.2f), new Vector3(0.36f, 0.06f, 0.9f), 0f);
            c.Box(M.GlowRed, new Vector3(0f, -0.13f, 1.4f), new Vector3(0.42f, 0.03f, 0.42f), 0f);
            c.Build("Cabina_Malla", cabin, labMeshes, isStatic: false);
            var ceiling = new PropMesh();
            ceiling.Box(M.TubeOn, new Vector3(0f, 2.59f, 1.4f), new Vector3(1.5f, 0.02f, 0.34f), 0f);
            var cabinTube = ceiling.Build("Tubo_Cabina", cabin, labMeshes, isStatic: false).GetComponent<Renderer>();
            cabinTube.shadowCastingMode = ShadowCastingMode.Off;
            var cabinLight = PointLight(cabin, new Vector3(0f, 2.3f, 1.4f), new Color(0.95f, 0.97f, 1f), 2.8f, 7f);
            cabinLight.name = "Luz_Cabina";
            cabinLight.shadows = LightShadows.Soft;
            PointLight(cabin, new Vector3(0f, 3.55f, 1.6f), new Color(1f, 0.72f, 0.42f), 6.5f, 12f).name = "Luz_Techo_Cabina";
            PointLight(cabin, new Vector3(0f, -0.55f, 1.4f), new Color(1f, 0.22f, 0.14f), 3.4f, 9f).name = "Piloto_Bajo_Cabina";

            Transform Leaf(string name, float side)
            {
                var leaf = new GameObject(name).transform;
                leaf.SetParent(cabin, false);
                var d = new PropMesh();
                d.Box(steel, new Vector3(0f, 1.17f, -0.07f), new Vector3(0.95f, 2.32f, 0.05f), 0.01f);
                d.Box(M.Chrome, new Vector3(side * -0.47f, 1.17f, -0.1f), new Vector3(0.02f, 2.3f, 0.02f), 0f);
                d.Box(M.MetalDark, new Vector3(0f, 0.15f, -0.1f), new Vector3(0.9f, 0.25f, 0.01f), 0f);
                for (int i = 0; i < 3; i++) d.Box(M.MetalGrey, new Vector3(0f, 0.6f + i * 0.7f, -0.098f), new Vector3(0.88f, 0.015f, 0.005f), 0f);
                d.Box(steel, new Vector3(0f, 1.17f, -0.044f), new Vector3(0.95f, 2.32f, 0.004f), 0f);
                d.Build(name + "_Malla", leaf, labMeshes, isStatic: false);
                leaf.localPosition = new Vector3(side * 1.42f, 0f, 0f);
                return leaf;
            }
            var left = Leaf("Puerta_Izquierda", -1f);
            var right = Leaf("Puerta_Derecha", 1f);

            // 6 huecos bien separados (0,88 m lateral × 1,0 m fondo) para que 6 personajes nunca se atraviesen.
            var slots = new Object[6];
            for (int i = 0; i < 6; i++)
            {
                var slot = new GameObject($"Hueco_{i + 1}").transform;
                slot.SetParent(cabin, false);
                int col = i % 3;
                int row = i / 3;
                slot.localPosition = new Vector3((col - 1) * 0.88f, 0f, row == 0 ? 0.85f : 1.85f);
                slot.localRotation = Quaternion.Euler(0f, 180f + (col - 1) * 7f, 0f);
                slots[i] = slot;
            }

            BuildInstallation(t, cabin, random);

            // ---- Copias solo visuales de las 6 criaturas (sin cerebro, sin red, sin colliders) ----
            int kinds = MatchSetup.CountIn(MatchMap.Laboratorio);
            var lungers = new Object[kinds];
            var watchers = new Object[kinds];
            for (int i = 0; i < kinds; i++)
            {
                string id = MatchSetup.Creatures[i].Id;
                var l = CreatureModelFromPrefab(EscapeCreaturePrefabs[i], $"Criatura_Lanzandose_{id}", t, new Vector3(0.45f, 0f, -12.4f), Quaternion.identity);
                MakePuppet(EscapeCreaturePrefabs[i], l);
                l.gameObject.SetActive(false);
                lungers[i] = l;

                var w = CreatureModelFromPrefab(EscapeCreaturePrefabs[i], $"Criatura_Fondo_{id}", t, new Vector3(-0.55f, bottom + 0.06f, 0.45f), Quaternion.Euler(0f, 38f, 0f));
                MakePuppet(EscapeCreaturePrefabs[i], w);
                w.gameObject.SetActive(false);
                watchers[i] = w;
            }
            // Luces dedicadas en el fondo del hueco (iluminan a cualquier criatura de las 6 sin depender de su jerarquía).
            PointLight(t, new Vector3(0.95f, bottom + 1.85f, 2.15f), new Color(1f, 0.22f, 0.14f), 3.6f, 6.5f).name = "Luz_Fondo_Roja";
            PointLight(t, new Vector3(-1.1f, bottom + 2.1f, 1.85f), new Color(0.55f, 0.65f, 0.85f), 1.8f, 6.5f).name = "Luz_Fondo_Relleno";

            // La lluvia del bosque, que cae siempre alrededor de la cámara.
            var drops = RainStreaks("Lluvia", M.Asset("LluviaBosque", "SomethingWaits/ForestRain"));
            drops.transform.SetParent(t, false);

            var audio = AddAudio(missionGo);
            audio.spatialBlend = 0f;
            var camera = missionGo.AddComponent<EscapeCamera>();
            SetRef(camera, "set", root);
            SetRef(camera, "cabin", cabin);
            SetRef(camera, "leftDoor", left);
            SetRef(camera, "rightDoor", right);
            SetArray(camera, "slots", slots);
            SetRef(camera, "cabinLight", cabinLight);
            SetRef(camera, "lunger", lungers[0]);
            SetRef(camera, "watcher", watchers[0]);
            SetArray(camera, "lungers", lungers);
            SetArray(camera, "watchers", watchers);
            SetArray(camera, "landingLamps", landingLamps.ToArray());
            SetArray(camera, "landingTubes", landingTubes.ToArray());
            SetRef(camera, "cabinTube", cabinTube);
            SetRef(camera, "drops", drops);
            SetRef(camera, "audioSource", audio);
            SetFloat(camera, "shaftHeight", EscapeShaft);
            // La cinemática inicial empieza en este mismo patio.
            var intro = missionGo.GetComponent<IntroCamera>();
            SetRef(intro, "yard", root);
            SetRef(intro, "shutter", t.Find("Solo_Inicial").gameObject);
            SetRef(intro, "yardRain", drops);
            root.SetActive(false);
        }

        /// <summary>Copia solo visual del modelo real de cualquier criatura (prefab), sin cerebro, red ni colliders.</summary>
        private static Transform CreatureModelFromPrefab(string prefabPath, string name, Transform parent, Vector3 position, Quaternion rotation)
        {
            var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            Transform model = null;
            if (prefab != null)
            {
                model = prefab.transform.Find("Model") ?? prefab.transform.Find("Lift/Model") ?? prefab.transform.Find("Lift");
            }
            if (model == null) return CreatureSilhouette(name, parent, position, rotation);

            var go = new GameObject(name).transform;
            go.SetParent(parent, false);
            go.localPosition = position;
            go.localRotation = rotation;
            var copy = Object.Instantiate(model.gameObject, go, false);
            copy.name = "Model";
            copy.transform.localPosition = Vector3.zero;
            copy.transform.localRotation = Quaternion.identity;
            foreach (var b in copy.GetComponentsInChildren<MonoBehaviour>(true)) if (b is not Creatures.Core.CreatureDangle) Object.DestroyImmediate(b);
            foreach (var a in copy.GetComponentsInChildren<Animator>(true)) Object.DestroyImmediate(a);
            foreach (var c in copy.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
            foreach (var a in copy.GetComponentsInChildren<AudioSource>(true)) Object.DestroyImmediate(a);
            foreach (var l in copy.GetComponentsInChildren<Light>(true)) Object.DestroyImmediate(l);
            foreach (var r in copy.GetComponentsInChildren<Renderer>(true))
            {
                r.enabled = true;
                r.forceRenderingOff = false;
                if (r is SkinnedMeshRenderer s) s.updateWhenOffscreen = true;
            }
            return go;
        }

        /// <summary>Pone en la copia el mismo animador que lleva el prefab, sobre los huesos de la copia y sin agente.</summary>
        private static void MakePuppet(string prefabPath, Transform copy)
        {
            var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            var source = prefab != null ? prefab.GetComponent<Creatures.Core.IPuppetAnimator>() as MonoBehaviour : null;
            if (source == null)
            {
                Debug.LogError($"[PrototypeAssetBuilder] {prefabPath} no tiene animador para la cinemática.");
                return;
            }
            var byName = new Dictionary<string, Transform>();
            foreach (var bone in copy.GetComponentsInChildren<Transform>(true)) byName.TryAdd(bone.name, bone);
            var bones = new UnityEditor.SerializedObject(source).FindProperty("bones");
            var mine = new Object[bones.arraySize];
            for (int i = 0; i < mine.Length; i++) mine[i] = byName[bones.GetArrayElementAtIndex(i).objectReferenceValue.name];
            var animator = copy.gameObject.AddComponent(source.GetType());
            SetRef(animator, "root", copy);
            SetArray(animator, "bones", mine);

            var puppet = copy.gameObject.AddComponent<Creatures.Core.EscapePuppet>();
            SetArray(puppet, "rightArm", new Object[] { byName["RightUpperArm"], byName["RightForearm"], byName["RightHand"] });
            SetArray(puppet, "leftArm", new Object[] { byName["LeftUpperArm"], byName["LeftForearm"], byName["LeftHand"] });
            SetRef(puppet, "head", byName["Head"]);
            SetFloat(puppet, "extraLook", prefabPath == TrackerPrefabPath || prefabPath == ObserverPrefabPath ? 55f : 20f);
        }

        /// <summary>Compatibilidad con IntroCamera (Lab.cs).</summary>
        private static Transform CreatureModel(string name, Transform parent, Vector3 position, Quaternion rotation) =>
            CreatureModelFromPrefab(TrackerPrefabPath, name, parent, position, rotation);

        /// <summary>Silueta de respaldo si aún no existe el prefab.</summary>
        private static Transform CreatureSilhouette(string name, Transform parent, Vector3 position, Quaternion rotation)
        {
            var go = new GameObject(name).transform;
            go.SetParent(parent, false);
            go.localPosition = position;
            go.localRotation = rotation;
            var m = new PropMesh();
            var skin = M.CreatureSkin;
            m.Lathe(skin, new Vector3(0f, 1.05f, 0f), new Vector3(0f, 1f, 0.25f), new[]
            {
                new Vector2(0f, 0f), new Vector2(0.13f, 0.02f), new Vector2(0.16f, 0.25f), new Vector2(0.21f, 0.6f), new Vector2(0.17f, 0.82f), new Vector2(0.07f, 0.95f), new Vector2(0f, 0.97f),
            }, 14, smooth: true);
            m.Cylinder(skin, new Vector3(0f, 1.95f, 0.24f), new Vector3(0f, 2.08f, 0.32f), 0.05f, 8);
            m.Sphere(skin, new Vector3(0f, 2.15f, 0.38f), 0.13f, 14);
            m.Build(name + "_Malla", go, labMeshes, isStatic: false);
            return go;
        }
    }
}
