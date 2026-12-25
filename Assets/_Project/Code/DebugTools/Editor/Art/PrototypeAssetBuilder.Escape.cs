using System.Collections.Generic;
using SomethingWaits.World;
using UnityEngine;
using UnityEngine.Rendering;
using M = SomethingWaits.DebugTools.Editor.LabMaterials;

namespace SomethingWaits.DebugTools.Editor
{
    /// <summary>
    /// Decorado de la cinemática final (D-20 / Fase 3), lejos del laboratorio e inactivo hasta que se escapa:
    /// rellano cerrado sin vacíos, cabina con 6 huecos sin solape, hueco de 30 m bien iluminado con lámparas y cables,
    /// foso limpio con las 6 copias visuales de criaturas, muelle exterior iluminado bajo la lluvia y edificio con ventana de remate.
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
            SwinePrefabPath, // solo en el bosque
        };

        private static void BuildEscapeSet(GameObject missionGo)
        {
            var root = new GameObject("Escenario_Escape");
            root.transform.position = EscapeSetAt;
            var t = root.transform;
            var random = new System.Random(2026);

            // ---- Hueco, rellano y exterior (fijos) ----
            var m = new PropMesh();
            float top = EscapeShaft + 4.4f, bottom = -1.5f, h = top - bottom, cy = (top + bottom) * 0.5f;
            // En el bosque no hay hueco: la cabina sube al aire por una torre de celosía. Solo queda de obra el foso y el frente del andén.
            float side0 = forest ? 0.35f : top, front0 = forest ? 3.3f : top;
            var landing = forest ? M.Boards : M.WallLab;
            m.Box(M.WallConcrete, new Vector3(0f, (side0 + bottom) * 0.5f, 3.1f), new Vector3(4.3f, side0 - bottom, 0.12f), 0f);
            foreach (float s in new[] { -1f, 1f })
            {
                m.Box(M.WallConcrete, new Vector3(s * 2.1f, (side0 + bottom) * 0.5f, 1.45f), new Vector3(0.12f, side0 - bottom, 3.4f), 0f);
                m.Box(M.WallConcrete, new Vector3(s * 1.58f, (front0 + bottom) * 0.5f, -0.22f), new Vector3(1.16f, front0 - bottom, 0.12f), 0f);
                m.Box(M.MetalGrey, new Vector3(s * 1.96f, cy, 1.4f), new Vector3(0.07f, h, 0.14f), 0.01f); // guías
                m.Box(M.MetalYellow, new Vector3(s * 1.04f, 1.2f, -0.3f), new Vector3(0.1f, 2.4f, 0.08f), 0.01f); // marco abajo
                m.Box(M.MetalYellow, new Vector3(s * 1.04f, EscapeShaft + 1.2f, -0.3f), new Vector3(0.1f, 2.4f, 0.08f), 0.01f); // marco arriba
            }
            if (forest) m.Box(landing, new Vector3(0f, 2.9f, -0.22f), new Vector3(2.0f, 0.9f, 0.12f), 0f);
            else m.Box(M.WallConcrete, new Vector3(0f, (2.45f + EscapeShaft) * 0.5f, -0.22f), new Vector3(2.0f, EscapeShaft - 2.45f, 0.12f), 0f);
            m.Box(M.WallConcrete, new Vector3(0f, bottom * 0.5f, -0.22f), new Vector3(2.2f, Mathf.Abs(bottom) + 0.1f, 0.12f), 0f); // muro del foso bajo el umbral
            if (!forest) m.Box(M.WallConcrete, new Vector3(0f, (EscapeShaft + 2.45f + top) * 0.5f, -0.22f), new Vector3(2.0f, top - EscapeShaft - 2.45f, 0.12f), 0f);
            m.Box(M.MetalYellow, new Vector3(0f, 2.45f, -0.3f), new Vector3(2.18f, 0.1f, 0.08f), 0.01f);
            m.Box(M.MetalYellow, new Vector3(0f, EscapeShaft + 2.45f, -0.3f), new Vector3(2.18f, 0.1f, 0.08f), 0.01f);
            m.Box(M.FloorConcrete, new Vector3(0f, bottom, 1.45f), new Vector3(4.3f, 0.12f, 3.4f), 0f);
            m.Box(M.WallConcrete, new Vector3(0f, top + 0.12f, 1.45f), new Vector3(4.7f, 0.25f, 3.9f), 0.02f);
            if (forest) EscapeTower(m, t, bottom, top, random);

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

            // Rellano de abajo: completamente cerrado (tapa los huecos laterales a los lados del ascensor, cero vacío azul).
            m.Box(M.FloorConcrete, new Vector3(0f, -0.06f, -3.2f), new Vector3(6.6f, 0.12f, 6.2f), 0f);
            m.Box(M.Hazard, new Vector3(0f, 0.004f, -0.62f), new Vector3(2.2f, 0.01f, 0.32f), 0f);
            foreach (float s in new[] { -1f, 1f })
            {
                m.Box(landing, new Vector3(s * 3.2f, 1.6f, -3.2f), new Vector3(0.14f, 3.3f, 6.2f), 0f);
                // Paneles de cierre entre la pared del ascensor (x = ±2.1) y las paredes del rellano (x = ±3.2).
                m.Box(landing, new Vector3(s * 2.68f, 1.6f, -0.22f), new Vector3(1.25f, 3.3f, 0.14f), 0f);
            }
            m.Box(landing, new Vector3(0f, 1.6f, -6.25f), new Vector3(6.6f, 3.3f, 0.14f), 0f);
            m.Box(forest ? M.BoardsDark : M.Ceiling, new Vector3(0f, 3.2f, -3.2f), new Vector3(6.6f, 0.12f, 6.2f), 0f);
            m.Box(M.MetalDark, new Vector3(-1.6f, 1.25f, -0.3f), new Vector3(0.18f, 0.3f, 0.06f), 0.01f); // botonera
            m.Box(M.GlowRed, new Vector3(-1.6f, 1.25f, -0.34f), new Vector3(0.05f, 0.05f, 0.01f), 0f);
            m.Box(M.GlowRed, new Vector3(0f, 2.75f, -0.32f), new Vector3(0.5f, 0.1f, 0.04f), 0f);

            // Exterior: suelo amplio, caseta y edificio de superficie con ventanas (para el remate final desde lejos).
            float g = EscapeShaft - 0.05f;
            m.Box(M.FloorConcrete, new Vector3(0f, g, -14.8f), new Vector3(56f, 0.1f, 29f), 0f);
            foreach (float s in new[] { -1f, 1f }) m.Box(M.FloorConcrete, new Vector3(s * 15.1f, g, 1.45f), new Vector3(25.8f, 0.1f, 3.4f), 0f);
            m.Box(M.FloorConcrete, new Vector3(0f, g, 6.5f), new Vector3(56f, 0.1f, 7f), 0f);
            m.Box(M.Hazard, new Vector3(0f, EscapeShaft + 0.004f, -0.75f), new Vector3(2.4f, 0.01f, 0.5f), 0f);
            for (int i = 0; i < 6; i++) m.Box(M.MetalYellow, new Vector3(-9f + i * 3.6f, EscapeShaft + 0.006f, -9.5f), new Vector3(1.8f, 0.01f, 0.12f), 0f);

            // Edificio de superficie (ala izquierda y derecha + planta superior con ventanas oscuras, rodeando la salida del ascensor).
            m.Box(M.WallConcrete, new Vector3(-5.2f, EscapeShaft + 4.4f, 2.4f), new Vector3(6.2f, 8.8f, 5.2f), 0.02f);
            m.Box(M.WallConcrete, new Vector3(5.2f, EscapeShaft + 4.4f, 2.4f), new Vector3(6.2f, 8.8f, 5.2f), 0.02f);
            m.Box(M.WallConcrete, new Vector3(0f, EscapeShaft + 6.6f, 2.4f), new Vector3(4.6f, 4.4f, 5.2f), 0.02f);
            m.Box(M.MetalDark, new Vector3(0f, EscapeShaft + 8.95f, 2.4f), new Vector3(16.8f, 0.35f, 5.5f), 0.02f); // cornisa
            // Ventanas oscuras de la planta superior (la derecha-centro será la ventana roja del remate).
            foreach (float wx in new[] { -5.2f, -2.6f, 0f, 2.6f, 5.2f })
            {
                // El marco son cuatro listones: si fuera una caja entera taparía el cristal.
                float wy = EscapeShaft + 6.2f;
                m.Box(M.Rubber, new Vector3(wx, wy, -0.21f), new Vector3(1.40f, 1.20f, 0.04f), 0f);
                foreach (float s in new[] { -1f, 1f })
                {
                    m.Box(M.MetalDark, new Vector3(wx + s * 0.73f, wy, -0.28f), new Vector3(0.10f, 1.40f, 0.18f), 0.01f);
                    m.Box(M.MetalDark, new Vector3(wx, wy + s * 0.64f, -0.28f), new Vector3(1.56f, 0.12f, 0.18f), 0.01f);
                }
            }
            // Antena y piloto en la azotea.
            m.Cylinder(M.MetalGrey, new Vector3(-4.5f, EscapeShaft + 9.0f, 2.0f), new Vector3(-4.5f, EscapeShaft + 12.2f, 2.0f), 0.06f, 8);
            m.Sphere(M.GlowRed, new Vector3(-4.5f, EscapeShaft + 12.3f, 2.0f), 0.10f, 10);

            m.Box(M.MetalDark, new Vector3(0f, EscapeShaft + 2.95f, -0.5f), new Vector3(0.7f, 0.26f, 0.34f), 0.02f); // foco
            m.Box(M.GlowAmber, new Vector3(0f, EscapeShaft + 2.83f, -0.55f), new Vector3(0.6f, 0.02f, 0.26f), 0f);
            foreach (var (x, z) in new[] { (-6.5f, -6.5f), (6.5f, -7.5f), (-7.5f, -14.5f), (7.5f, -14.5f) })
            {
                m.Cylinder(M.MetalGrey, new Vector3(x, EscapeShaft, z), new Vector3(x, EscapeShaft + 5.2f, z), 0.09f, 10);
                m.Box(M.MetalDark, new Vector3(x, EscapeShaft + 5.25f, z + 0.35f), new Vector3(0.35f, 0.16f, 0.9f), 0.02f);
                m.Box(M.GlowAmber, new Vector3(x, EscapeShaft + 5.16f, z + 0.45f), new Vector3(0.26f, 0.02f, 0.6f), 0f);
            }
            if (!forest) m.Box(M.MetalTeal, new Vector3(-9.5f, EscapeShaft + 1.3f, -3.5f), new Vector3(2.45f, 2.6f, 6.1f), 0.03f);
            if (!forest) m.Box(M.MetalRed, new Vector3(-9.8f, EscapeShaft + 3.9f, -4.0f), new Vector3(2.45f, 2.6f, 6.1f), 0.03f);
            foreach (var (x, z) in new[] { (5.4f, -3.2f), (6.2f, -4.6f), (5.0f, -5.2f) })
            {
                m.Box(M.Cardboard, new Vector3(x, EscapeShaft + 0.08f, z), new Vector3(1.2f, 0.14f, 1.0f), 0.01f);
                m.Box(M.Cardboard, new Vector3(x, EscapeShaft + 0.5f, z), new Vector3(1.0f, 0.7f, 0.85f), 0.02f);
            }
            foreach (var (x, z) in new[] { (3.8f, -1.8f), (4.3f, -1.4f), (4.1f, -2.4f) })
                m.Cylinder(M.MetalRed, new Vector3(x, EscapeShaft, z), new Vector3(x, EscapeShaft + 0.9f, z), 0.29f, 16, 0.02f);
            for (float x = -22f; x <= 22f; x += 3f)
                m.Cylinder(M.MetalGrey, new Vector3(x, EscapeShaft, -24f), new Vector3(x, EscapeShaft + 2.3f, -24f), 0.04f, 8);
            foreach (float y in new[] { 0.3f, 1.2f, 2.25f }) m.Box(M.MetalGrey, new Vector3(0f, EscapeShaft + y, -24f), new Vector3(44f, 0.04f, 0.04f), 0f);
            foreach (var (x, z, sx, sz) in new[] { (1.1f, -4.2f, 2.6f, 1.5f), (-2.6f, -7.0f, 1.8f, 1.1f), (3.0f, -8.8f, 3.2f, 1.6f), (-0.6f, -2.2f, 1.2f, 0.7f) })
                m.Box(M.Water, new Vector3(x, EscapeShaft + 0.006f, z), new Vector3(sx, 0.008f, sz), 0f);
            for (int i = 0; i < 22 && !forest; i++)
            {
                float x = -60f + i * 5.6f + (float)random.NextDouble() * 2f, z = 55f + (float)random.NextDouble() * 25f;
                float bh = 8f + (float)random.NextDouble() * 22f, bw = 4f + (float)random.NextDouble() * 4f;
                m.Box(M.MetalDark, new Vector3(x, EscapeShaft - 2f + bh * 0.5f, z), new Vector3(bw, bh, 4f), 0f);
                for (int k = 0; k < 7; k++)
                    if (random.NextDouble() < 0.45)
                        m.Box(random.NextDouble() < 0.8 ? M.GlowAmber : M.GlowMoon, new Vector3(x - bw * 0.35f + (float)random.NextDouble() * bw * 0.7f, EscapeShaft + (float)random.NextDouble() * (bh - 3f), z - 2.02f), new Vector3(0.6f, 0.8f, 0.02f), 0f);
            }
            m.Build("Hueco_y_Exterior", t, labMeshes, isStatic: false);

            // Ventana del remate final: cristal que se enciende en rojo + silueta oscura que cruza detrás.
            var finaleWindowGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
            finaleWindowGo.name = "Ventana_Remate";
            Object.DestroyImmediate(finaleWindowGo.GetComponent<Collider>());
            finaleWindowGo.transform.SetParent(t, false);
            finaleWindowGo.transform.localPosition = new Vector3(2.6f, EscapeShaft + 6.2f, -0.245f);
            finaleWindowGo.transform.localScale = new Vector3(1.38f, 1.18f, 0.03f);
            var finaleWindowPane = finaleWindowGo.GetComponent<Renderer>();
            finaleWindowPane.sharedMaterial = M.GlowRed;
            finaleWindowPane.shadowCastingMode = ShadowCastingMode.Off;
            finaleWindowPane.enabled = false;

            var finaleSilGo = new GameObject("Silueta_Ventana");
            finaleSilGo.transform.SetParent(t, false);
            finaleSilGo.transform.localPosition = new Vector3(2.35f, EscapeShaft + 5.62f, -0.29f);
            finaleSilGo.transform.localScale = new Vector3(1f, 1f, 0.12f); // recorte plano entre el cristal y el marco
            var silMesh = new PropMesh();
            silMesh.Sphere(M.Rubber, new Vector3(0.03f, 0.74f, 0f), 0.115f, 16); // cabeza, algo ladeada
            silMesh.Sphere(M.Rubber, new Vector3(0.02f, 0.66f, 0f), 0.085f, 14); // mandíbula
            silMesh.Cylinder(M.Rubber, new Vector3(0f, 0.40f, 0f), new Vector3(0.02f, 0.64f, 0f), 0.05f, 10); // cuello largo
            foreach (float s in new[] { -1f, 1f }) silMesh.Sphere(M.Rubber, new Vector3(s * 0.17f, 0.36f, 0f), 0.10f, 14); // hombros
            silMesh.Box(M.Rubber, new Vector3(0f, 0.20f, 0f), new Vector3(0.44f, 0.40f, 0.2f), 0.09f);
            silMesh.Build("Silueta_Malla", finaleSilGo.transform, labMeshes, isStatic: false);
            foreach (var sr in finaleSilGo.GetComponentsInChildren<Renderer>()) sr.shadowCastingMode = ShadowCastingMode.Off;
            finaleSilGo.SetActive(false);

            var finaleWindowLight = PointLight(t, new Vector3(2.6f, EscapeShaft + 5.2f, -1.3f), new Color(1f, 0.14f, 0.10f), 3.2f, 7f);
            finaleWindowLight.name = "Luz_Ventana_Remate";
            finaleWindowLight.enabled = false;

            // Iluminación del rellano, hueco y exterior (reforzada para ver siluetas y velocidad también en calidad Baja).
            PointLight(t, new Vector3(0f, 2.7f, -1.4f), new Color(1f, 0.14f, 0.10f), 2.4f, 8.5f).name = "Emergencia_Rellano";
            PointLight(t, new Vector3(0f, 1.8f, -4.2f), new Color(0.62f, 0.70f, 0.88f), 1.0f, 7.5f).name = "Relleno_Rellano";
            foreach (var at in shaftLamps) PointLight(t, at, new Color(1f, 0.68f, 0.36f), 2.6f, 7.5f).name = "Lampara_Hueco";

            var flood = new GameObject("Foco_Caseta").AddComponent<Light>();
            flood.transform.SetParent(t, false);
            flood.transform.localPosition = new Vector3(0f, EscapeShaft + 2.85f, -0.75f);
            flood.transform.localRotation = Quaternion.LookRotation(new Vector3(0f, -0.65f, -1f));
            flood.type = LightType.Spot;
            flood.spotAngle = 105f;
            flood.innerSpotAngle = 60f;
            flood.range = 24f;
            flood.intensity = 18f;
            flood.color = new Color(1f, 0.74f, 0.44f);
            flood.shadows = LightShadows.Soft;

            foreach (var (x, z) in new[] { (-6.5f, -6.1f), (6.5f, -7.1f), (-7.5f, -14.1f), (7.5f, -14.1f) })
                PointLight(t, new Vector3(x, EscapeShaft + 4.9f, z), new Color(1f, 0.66f, 0.34f), 7.5f, 22f).name = "Farola";
            // Luz de frente: sin ella se les ve la espalda iluminada y la cara negra.
            PointLight(t, new Vector3(3.4f, EscapeShaft + 3.6f, -7.6f), new Color(0.86f, 0.90f, 1f), 30f, 16f).name = "Clave_Exterior";
            // Contraluz suave y relleno de cielo para recortar claramente las siluetas al salir a la lluvia.
            PointLight(t, new Vector3(0f, EscapeShaft + 6.5f, -5.5f), new Color(0.55f, 0.66f, 0.86f), 4.2f, 26f).name = "Relleno_Exterior";
            PointLight(t, new Vector3(0f, EscapeShaft + 14f, -16f), new Color(0.48f, 0.58f, 0.78f), 2.8f, 48f).name = "Cielo";
            PointLight(t, new Vector3(0f, EscapeShaft + 9f, 40f), new Color(0.35f, 0.42f, 0.6f), 2.5f, 60f).name = "Resplandor_Ciudad";

            // ---- Cabina (sube) ----
            var cabin = new GameObject("Cabina").transform;
            cabin.SetParent(t, false);
            var c = new PropMesh();
            c.Box(M.MetalDark, new Vector3(0f, -0.06f, 1.4f), new Vector3(3.2f, 0.12f, 2.8f), 0.01f);
            c.Box(M.Grate, new Vector3(0f, 0.004f, 1.4f), new Vector3(3.0f, 0.01f, 2.6f), 0f);
            c.Box(M.MetalGrey, new Vector3(0f, 1.3f, 2.82f), new Vector3(3.2f, 2.6f, 0.06f), 0.01f);
            foreach (float s in new[] { -1f, 1f })
            {
                c.Box(M.MetalGrey, new Vector3(s * 1.6f, 1.3f, 1.4f), new Vector3(0.06f, 2.6f, 2.84f), 0.01f);
                c.Box(M.MetalBare, new Vector3(s * 1.28f, 1.3f, -0.01f), new Vector3(0.64f, 2.6f, 0.07f), 0.01f);
                c.Pipe(M.Chrome, 0.022f, new Vector3(s * 1.5f, 0.95f, 0.35f), new Vector3(s * 1.5f, 0.95f, 2.7f));
                for (int i = 0; i < 4; i++) c.Box(M.MetalDark, new Vector3(s * 1.565f, 1.3f, 0.35f + i * 0.7f), new Vector3(0.01f, 2.5f, 0.02f), 0f);
            }
            c.Pipe(M.Chrome, 0.022f, new Vector3(-1.4f, 0.95f, 2.72f), new Vector3(1.4f, 0.95f, 2.72f));
            c.Box(M.MetalBare, new Vector3(0f, 2.45f, -0.01f), new Vector3(1.92f, 0.3f, 0.07f), 0.01f);
            c.Box(M.MetalGrey, new Vector3(0f, 2.63f, 1.4f), new Vector3(3.2f, 0.06f, 2.84f), 0.01f);
            c.Box(M.TubeOn, new Vector3(0f, 2.59f, 1.4f), new Vector3(1.8f, 0.02f, 0.7f), 0f);
            c.Box(M.MetalDark, new Vector3(0f, 2.76f, 1.4f), new Vector3(3.2f, 0.2f, 2.84f), 0.02f);
            c.Cylinder(M.MetalDark, new Vector3(-0.4f, 2.86f, 1.4f), new Vector3(0.4f, 2.86f, 1.4f), 0.22f, 18, 0.01f); // polea
            c.Box(M.MetalBare, new Vector3(1.55f, 1.25f, 0.4f), new Vector3(0.04f, 0.6f, 0.28f), 0.01f); // botonera
            for (int i = 0; i < 4; i++) c.Sphere(i == 3 ? M.GlowGreen : M.GlowAmber, new Vector3(1.52f, 1.05f + i * 0.13f, 0.4f), 0.022f, 10);
            c.Box(M.Paper, new Vector3(-1.565f, 1.6f, 1.2f), new Vector3(0.01f, 0.42f, 0.3f), 0f);
            // Luces potentes en el techo y piloto rojo debajo para iluminar las paredes del hueco al subir.
            c.Box(M.MetalDark, new Vector3(0.9f, 2.92f, 2.1f), new Vector3(0.32f, 0.14f, 0.32f), 0.02f);
            c.Box(M.GlowAmber, new Vector3(0.9f, 3.0f, 2.1f), new Vector3(0.24f, 0.02f, 0.24f), 0f);
            c.Box(M.TubeOn, new Vector3(-0.85f, 2.92f, 1.2f), new Vector3(0.36f, 0.06f, 0.9f), 0f);
            c.Box(M.GlowRed, new Vector3(0f, -0.13f, 1.4f), new Vector3(0.42f, 0.03f, 0.42f), 0f);
            c.Build("Cabina_Malla", cabin, labMeshes, isStatic: false);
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
                d.Box(M.MetalBare, new Vector3(0f, 1.17f, -0.07f), new Vector3(0.95f, 2.32f, 0.05f), 0.01f);
                d.Box(M.Chrome, new Vector3(side * -0.47f, 1.17f, -0.1f), new Vector3(0.02f, 2.3f, 0.02f), 0f);
                d.Box(M.MetalDark, new Vector3(0f, 0.15f, -0.1f), new Vector3(0.9f, 0.25f, 0.01f), 0f);
                for (int i = 0; i < 3; i++) d.Box(M.MetalGrey, new Vector3(0f, 0.6f + i * 0.7f, -0.098f), new Vector3(0.88f, 0.015f, 0.005f), 0f);
                d.Box(M.MetalBare, new Vector3(0f, 1.17f, -0.044f), new Vector3(0.95f, 2.32f, 0.004f), 0f);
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

            // ---- Copias solo visuales de las 6 criaturas (sin cerebro, sin red, sin colliders) ----
            int kinds = MatchSetup.CountIn(forest ? MatchMap.Bosque : MatchMap.Laboratorio);
            var lungers = new Object[kinds];
            var watchers = new Object[kinds];
            for (int i = 0; i < kinds; i++)
            {
                string id = MatchSetup.Creatures[i].Id;
                var l = CreatureModelFromPrefab(EscapeCreaturePrefabs[i], $"Criatura_Lanzandose_{id}", t, new Vector3(-1.85f, 0f, -4.2f), Quaternion.Euler(0f, 24f, 0f));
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

            // ---- Lluvia: dos capas de trazos que bajan sin parar ----
            var rain = new GameObject("Lluvia").transform;
            rain.SetParent(t, false);
            rain.localPosition = new Vector3(0f, EscapeShaft, -7f);
            var r = new PropMesh();
            for (int layer = 0; layer < 2; layer++)
                for (int i = 0; i < 1300; i++)
                {
                    var p = new Vector3((float)random.NextDouble() * 28f - 14f, layer * 14f + (float)random.NextDouble() * 14f, (float)random.NextDouble() * 22f - 14f);
                    if (Mathf.Abs(p.x) < 2.3f && p.z > 5.6f) continue;
                    r.Box(M.Rain, p, new Vector3(0.01f, 0.42f + (float)random.NextDouble() * 0.2f, 0.01f), 0f, Quaternion.Euler(0f, 0f, 4f));
                }
            r.Build("Lluvia_Malla", rain, labMeshes, isStatic: false);
            foreach (var renderer in rain.GetComponentsInChildren<Renderer>()) renderer.shadowCastingMode = ShadowCastingMode.Off;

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
            SetRef(camera, "rain", rain);
            SetRef(camera, "audioSource", audio);
            SetRef(camera, "finaleWindowLight", finaleWindowLight);
            SetRef(camera, "finaleWindowPane", finaleWindowPane);
            SetRef(camera, "finaleSilhouette", finaleSilGo.transform);
            SetFloat(camera, "shaftHeight", EscapeShaft);
            root.SetActive(false);
        }

        /// <summary>El bosque alrededor de la huida: torre de celosía, la peña a la que se agarra y pinos abajo y arriba.</summary>
        private static void EscapeTower(PropMesh m, Transform set, float bottom, float top, System.Random random)
        {
            foreach (float sx in new[] { -1f, 1f })
                foreach (float z in new[] { -0.22f, 3.1f })
                    m.Box(M.MetalRust, new Vector3(sx * 2.12f, (3.3f + top) * 0.5f, z), new Vector3(0.16f, top - 3.3f, 0.16f), 0.01f);
            void Bar(Vector3 a, Vector3 b) => m.Cylinder(M.MetalRust, a, b, 0.035f, 6);
            for (float y = 0.5f; y < top - 3f; y += 3f)
            {
                bool even = Mathf.RoundToInt(y / 3f) % 2 == 0;
                foreach (float sx in new[] { -1f, 1f })
                    Bar(new Vector3(sx * 2.12f, y, even ? -0.1f : 3.1f), new Vector3(sx * 2.12f, y + 3f, even ? 3.1f : -0.1f));
                Bar(new Vector3(even ? -2.12f : 2.12f, y, 3.12f), new Vector3(even ? 2.12f : -2.12f, y + 3f, 3.12f));
            }
            float R(float a, float b) => a + (float)random.NextDouble() * (b - a);
            // La peña, detrás: bloques torcidos hasta la cumbre.
            for (int i = 0; i < 46; i++)
            {
                float y = -2f + i * 0.68f, w = R(5f, 10f);
                m.Box(M.Rock, new Vector3(R(-9f, 9f), y, R(8.2f, 10.5f)), new Vector3(w, R(3.4f, 6f), R(4f, 6f)), 0.35f, Quaternion.Euler(R(-9f, 9f), R(-24f, 24f), R(-12f, 12f)));
            }
            for (int i = 0; i < 9; i++) Bar(new Vector3(-2.1f, 3f + i * 3.2f, 3.1f), new Vector3(-2.6f, 3.4f + i * 3.2f, 7.4f)); // anclajes
            m.Box(M.ForestGround, new Vector3(0f, bottom - 0.4f, 0f), new Vector3(90f, 0.4f, 90f), 0f);

            var pines = new GameObject("Pinos").transform;
            pines.SetParent(set, false);
            void Pine(float x, float y, float z, float scale)
            {
                var p = Grow(pines, escapePines[random.Next(escapePines.Length)], Vector3.zero, R(0f, 360f), scale, solid: false);
                p.transform.localPosition = new Vector3(x, y, z);
                p.isStatic = false;
            }
            // Abajo: las copas van quedando atrás según sube la cabina.
            for (int i = 0; i < 34; i++)
            {
                float a = R(150f, 390f) * Mathf.Deg2Rad, d = R(6.5f, 26f);
                float x = Mathf.Cos(a) * d, z = Mathf.Sin(a) * d;
                if (z > 6f || Mathf.Abs(x) < 4.4f && z > -8.5f) continue;
                Pine(x, bottom - 0.2f, z, R(0.9f, 1.45f));
            }
            // Arriba: detrás de la estación y a los lados del claro.
            for (int i = 0; i < 40; i++)
            {
                float x = R(-34f, 34f), z = R(8f, 30f);
                Pine(x, EscapeShaft - 0.2f, z, R(0.95f, 1.35f));
            }
            for (int i = 0; i < 26; i++)
                Pine((i % 2 == 0 ? -1f : 1f) * R(12.5f, 27f), EscapeShaft - 0.2f, R(-26f, 6f), R(0.8f, 1.2f));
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
