using SomethingWaits.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using H = SomethingWaits.DebugTools.Editor.HorrorProps;
using M = SomethingWaits.DebugTools.Editor.LabMaterials;
using P = SomethingWaits.DebugTools.Editor.LabProps;

namespace SomethingWaits.DebugTools.Editor
{
    /// <summary>
    /// Ala S · Sótano inundado (planta −1, y = −4,0 m, ~1.800 m², D-19):
    /// seis salas con dos o más salidas, agua hasta los tobillos (0,15 m) con rutas secas más largas,
    /// panel de achique opcional (40 s, ruido fuerte, nivel sincronizado) y dos entradas siempre abiertas:
    /// 1) escalera compacta desde la Sala de bombas (x 16,4…18,6, z -7,8…-1,4),
    /// 2) escotilla con escalera estrecha transitable desde Dormitorios (x -10,8…-8,8, z -13,8…-7,4).
    /// </summary>
    public static partial class PrototypeAssetBuilder
    {
        private const float BaseY = -4f;
        /// <summary>Altura del suelo seco de Cuadros eléctricos sobre el del sótano.</summary>
        private const float PanelRoomY = 0.30f;
        private const float BaseX0 = -20f, BaseX1 = 30f, BaseZ0 = -24f, BaseZ1 = 12f;
        private const float BasePumpStairX0 = 16.4f, BasePumpStairX1 = 18.6f, BasePumpStairZ0 = -7.8f, BasePumpStairZ1 = -1.4f;
        private const float BaseDormStairX0 = -11.4f, BaseDormStairX1 = -9.8f, BaseDormStairZ0 = -12.8f, BaseDormStairZ1 = -7.6f;
        private const string BasementWaterDataPath = "Assets/_Project/Data/World/BasementWaterSettings.asset";

        private static Transform basementVisualRoot;

        private static Vector3 B(float x, float z) => new(x, BaseY, z);
        private static Vector3 B(float x, float y, float z) => new(x, BaseY + y, z);

        private static void BuildBasementShell()
        {
            basementVisualRoot = new GameObject("Ala_Sotano").transform;
            basementVisualRoot.SetParent(labStatic, false);

            var con = M.WallConcrete;
            var m = new PropMesh();

            m.At(V(0f, BaseY, 0f));
            wallTop = WallHeight;

            // Muros exteriores del bloque del sótano (x -20…30, z -24…12).
            Wall(m, true, BaseZ0, BaseX0, BaseX1, con, con);
            Wall(m, true, BaseZ1, BaseX0, BaseX1, con, con);
            Wall(m, false, BaseX0, BaseZ0, BaseZ1, con, con);
            Wall(m, false, BaseX1, BaseZ0, BaseZ1, con, con);

            // Muros interiores: 6 salas, todas con >= 2 salidas.
            // Vertical oeste x = -4 (separa Taller/Archivo de Cisterna/Galería).
            Wall(m, false, -4f, BaseZ0, -6f, con, con, new Opening(-15f, 1.4f)); // Taller ↔ Cisterna
            Wall(m, false, -4f, -6f, BaseZ1, con, con, new Opening(-4f, 1.4f, 1.25f), new Opening(3f, 1.4f)); // desvío agachado + Archivo ↔ Galería
            // Vertical este x = 14 (separa Cisterna/Galería de Cuadros/Achique).
            Wall(m, false, 14f, BaseZ0, -10f, con, con, new Opening(-15f, 1.4f, DoorHeight + PanelRoomY)); // Cisterna ↔ Cuadros
            Wall(m, false, 14f, -10f, BaseZ1, con, con, new Opening(3f, 1.4f));   // Galería ↔ Achique
            // Horizontal oeste/centro z = -6 (separa Taller/Cisterna de Archivo/Galería).
            Wall(m, true, -6f, BaseX0, -4f, con, con, new Opening(-12f, 1.4f)); // Taller ↔ Archivo
            Wall(m, true, -6f, -4f, 14f, con, con, new Opening(5f, 1.6f));      // Cisterna ↔ Galería
            // Horizontal este z = -10 (separa Cuadros eléctricos de Sala de achique).
            Wall(m, true, -10f, 14f, BaseX1, con, con, new Opening(22f, 1.4f, DoorHeight + PanelRoomY)); // Cuadros ↔ Achique

            // Suelos del sótano (en coordenadas absolutas: reseteamos m.At antes de usar B(...)).
            m.At(Vector3.zero);
            BasementFloorWithHatch(m);
            // Plataforma seca elevada en Cuadros eléctricos (x 14,1…29,9, z -23,9…-10,1, +0,30 m) + rampas suaves.
            m.Solid(M.FloorConcrete, B(22f, 0.15f, -17f), V(15.6f, 0.30f, 13.6f), 0f);
            // Rellanos secos bajo las dos puertas: están a la altura de la sala, así la hoja gira sobre suelo llano y la rampa queda fuera.
            m.Solid(M.FloorConcrete, B(13.65f, PanelRoomY * 0.5f, -15f), V(1.3f, PanelRoomY, 1.5f), 0f);
            m.Solid(M.FloorConcrete, B(22f, PanelRoomY * 0.5f, -9.65f), V(1.5f, PanelRoomY, 1.3f), 0f);
            RampBridge(m, B(11.8f, 0f, -15f), B(13.05f, PanelRoomY, -15f), 1.5f);
            RampBridge(m, B(22f, 0f, -7.8f), B(22f, PanelRoomY, -9.05f), 1.5f);
            // Pasarela seca perimetral más larga en la Cisterna (elección: lento/silencioso vs rápido/ruidoso).
            m.Solid(M.Grate, B(5f, 0.14f, -22.9f), V(17.6f, 0.28f, 1.8f), 0.005f);
            RampBridge(m, B(-2.9f, 0f, -21.2f), B(-2.9f, 0.28f, -22.0f), 1.6f);
            RampBridge(m, B(12.9f, 0f, -21.2f), B(12.9f, 0.28f, -22.0f), 1.6f);
            // Plataforma seca junto al panel de achique en Sala de achique (0,18 m: por encima del agua de 0,15 m y cómoda de subir).
            m.Solid(M.Grate, B(26.4f, 0.09f, 5.0f), V(6.6f, 0.18f, 5.4f), 0.005f);
            RampBridge(m, B(22.2f, 0f, 5.0f), B(23.1f, 0.18f, 5.0f), 2.0f);

            // Techos del sótano (y = -0,80) con huecos REALES bajo las dos escaleras.
            CeilingWithTwoHoles(m);

            // Escaleras transitables (jugadores y criaturas) + marco de escotilla abierta en Dormitorios.
            // En su propia malla, fuera del nodo que se oculta: las barandillas se ven desde la planta baja.
            var stairs = new PropMesh();
            BasementStair(stairs, BasePumpStairX0, BasePumpStairX1, BasePumpStairZ0, BasePumpStairZ1, descendNorth: true, hatchFrame: false);
            BasementStair(stairs, BaseDormStairX0, BaseDormStairX1, BaseDormStairZ0, BaseDormStairZ1, descendNorth: false, hatchFrame: true);
            StairSkirt(stairs, BasePumpStairX0, BasePumpStairX1, BasePumpStairZ0, BasePumpStairZ1);
            StairSkirt(stairs, BaseDormStairX0, BaseDormStairX1, BaseDormStairZ0, BaseDormStairZ1);
            stairs.Build("Escaleras_Sotano", labStatic, labMeshes);

            wallTop = WallHeight;
            m.Build("Muros_Sotano", basementVisualRoot, labMeshes);
        }

        /// <summary>Tapa la ranura entre el techo del sótano (y -0,6) y la losa de arriba (y -0,2) en los cuatro lados del hueco.</summary>
        private static void StairSkirt(PropMesh m, float x0, float x1, float z0, float z1)
        {
            const float t = 0.1f, y = -0.4f, h = 0.4f;
            float cx = (x0 + x1) * 0.5f, cz = (z0 + z1) * 0.5f;
            foreach (float x in new[] { x0 - t * 0.5f, x1 + t * 0.5f }) m.Solid(M.WallConcrete, V(x, y, cz), V(t, h, z1 - z0 + t * 2f), 0f);
            foreach (float z in new[] { z0 - t * 0.5f, z1 + t * 0.5f }) m.Solid(M.WallConcrete, V(cx, y, z), V(x1 - x0, h, t), 0f);
        }

        private static void CeilingWithTwoHoles(PropMesh m)
        {
            float cy = BaseY + WallHeight + 0.1f;
            void Piece(float x0, float x1, float z0, float z1)
            {
                if (x1 - x0 <= 0.05f || z1 - z0 <= 0.05f) return;
                m.Solid(M.WallConcrete, new Vector3((x0 + x1) * 0.5f, cy, (z0 + z1) * 0.5f), new Vector3(x1 - x0, 0.2f, z1 - z0), 0f);
            }
            // Franja oeste (x -20…-4): hueco Dormitorios (-10,8…-8,8, z -13,8…-7,4).
            Piece(BaseX0, -4f, BaseZ0, BaseDormStairZ0);
            Piece(BaseX0, -4f, BaseDormStairZ1, BaseZ1);
            Piece(BaseX0, BaseDormStairX0, BaseDormStairZ0, BaseDormStairZ1);
            Piece(BaseDormStairX1, -4f, BaseDormStairZ0, BaseDormStairZ1);
            // Franja central (x -4…14): completa.
            Piece(-4f, 14f, BaseZ0, BaseZ1);
            // Franja este (x 14…30): hueco Bombas (16,4…18,6, z -7,8…-1,4).
            Piece(14f, BaseX1, BaseZ0, BasePumpStairZ0);
            Piece(14f, BaseX1, BasePumpStairZ1, BaseZ1);
            Piece(14f, BasePumpStairX0, BasePumpStairZ0, BasePumpStairZ1);
            Piece(BasePumpStairX1, BaseX1, BasePumpStairZ0, BasePumpStairZ1);
        }

        private static void RampBridge(PropMesh m, Vector3 low, Vector3 high, float width)
        {
            Vector3 diff = high - low;
            float len = diff.magnitude;
            var rot = Quaternion.LookRotation(diff);
            const float thick = 0.12f;
            m.Solid(M.Grate, (low + high) * 0.5f - rot * Vector3.up * (thick * 0.5f), V(width, thick, len + 0.12f), 0.004f, rot);
        }

        /// <summary>
        /// Escalera recta compacta de 4 m de desnivel (2,0–2,2 × 6,4 m, pendiente ~32° < 40° de NavMesh):
        /// rampa de colisión continua + peldaños visuales + barandillas. Sin escalera de mano: la usan jugadores y criaturas.
        /// </summary>
        private static void BasementStair(PropMesh m, float x0, float x1, float z0, float z1, bool descendNorth, bool hatchFrame)
        {
            float w = x1 - x0, cx = (x0 + x1) * 0.5f;
            float zTop = descendNorth ? z0 : z1;
            float zBot = descendNorth ? z1 : z0;
            float dir = descendNorth ? 1f : -1f;
            const int steps = 16;
            float run = Mathf.Abs(zBot - zTop);
            float tread = run / steps;
            float rise = 4f / steps;

            // Peldaños visuales.
            for (int i = 0; i < steps; i++)
            {
                float topY = -(i + 1) * rise;
                float zc = zTop + dir * (i + 0.5f) * tread;
                m.Box(M.FloorConcrete, V(cx, topY - 0.10f, zc), V(w - 0.08f, 0.20f, tread + 0.02f), 0.004f);
                m.Box(M.MetalYellow, V(cx, topY + 0.002f, zc - dir * (tread * 0.45f)), V(w - 0.16f, 0.006f, 0.035f), 0f);
            }
            // Rampa continua invisible de colisión (sin tropiezos para CharacterController ni NavMeshAgent).
            Vector3 pTop = V(cx, 0f, zTop), pBot = V(cx, BaseY, zBot);
            Vector3 delta = pBot - pTop;
            var rot = Quaternion.LookRotation(delta);
            const float thick = 0.22f;
            m.Collider((pTop + pBot) * 0.5f - rot * Vector3.up * (thick * 0.5f), V(w - 0.04f, thick, delta.magnitude + 0.25f), rot);

            // Barandillas laterales y zócalo alrededor de los lados largos del hueco arriba (para no caerse de lado).
            foreach (float sx in new[] { x0 + 0.05f, x1 - 0.05f })
            {
                m.Pipe(M.MetalYellow, 0.025f, V(sx, 0.95f, zTop), V(sx, BaseY + 0.95f, zBot));
                m.Solid(M.MetalDark, V(sx, 0.48f, (z0 + z1) * 0.5f), V(0.06f, 0.96f, run), 0.008f);
            }
            // Cierre trasero del hueco arriba (solo se entra por la boca superior).
            m.Solid(M.MetalDark, V(cx, 0.48f, zBot), V(w, 0.96f, 0.08f), 0.008f);

            if (hatchFrame)
            {
                // Marco metálico de escotilla abierta en Dormitorios + tapas abatidas a los lados.
                m.Box(M.Hazard, V(cx, 0.01f, zTop - dir * 0.28f), V(w + 0.3f, 0.015f, 0.36f), 0f);
                foreach (float side in new[] { -1f, 1f })
                    m.Box(M.MetalRust, V(cx + side * (w * 0.5f + 0.08f), 0.72f, zTop + dir * 0.9f), V(0.06f, 1.1f, 1.8f), 0.01f);
            }
        }

        private static void BuildBasement(MonoBehaviour generator)
        {
            var root = basementVisualRoot != null ? basementVisualRoot : labStatic;

            // ---- Puertas interiores (siempre libres; todas las salas con >= 2 salidas) ----
            LabDoor("Puerta_Sot_Taller-Archivo", B(-12f - 0.7f, -6f), 0f, 1.4f, 100f);
            LabDoor("Puerta_Sot_Taller-Cisterna", B(-4f, -15f - 0.7f), -90f, 1.4f, 100f);
            ChainedDoor(LabDoor("Puerta_Sot_Archivo-Galeria", B(-4f, 3f - 0.7f), -90f, 1.4f, 100f, locked: true, paint: M.MetalGrey, light: M.GlowAmber));
            LabDoor("Puerta_Sot_Cisterna-Galeria", B(5f - 0.8f, -6f), 0f, 1.6f, 100f);
            ChainedDoor(LabDoor("Puerta_Sot_Cisterna-Cuadros", B(14f, PanelRoomY, -15f - 0.7f), -90f, 1.4f, 100f, locked: true, paint: M.MetalGrey, light: M.GlowAmber));
            LabDoor("Puerta_Sot_Galeria-Achique", B(14f, 3f - 0.7f), -90f, 1.4f, 100f);
            LabDoor("Puerta_Sot_Cuadros-Achique", B(22f - 0.7f, PanelRoomY, -10f), 0f, 1.4f, 100f);

            var m = new PropMesh();

            // 1. Taller de mantenimiento (x -20…-4, z -24…-6, seco): bancos, estanterías, carro de herramientas, palés, barriles y rastros.
            P.Bench(m.At(B(-19.2f, -19.5f), -90f), 3.2f);
            P.Bench(m.At(B(-14.5f, -23.3f), 0f), 2.8f);
            P.Papers(m.At(B(-14.5f, -23.3f)), 0.925f, 3100);
            P.Shelf(m.At(B(-19.4f, -12.0f), -90f), 3.4f, 3101);
            P.Crate(m.At(B(-5.2f, -22.5f), 14f), 0.95f);
            P.Crate(m.At(B(-6.4f, -22.6f), -8f), 0.80f);
            P.Crate(m.At(B(-5.2f, -22.5f), -12f), 0.58f, 0.95f);
            P.Barrel(m.At(B(-17.8f, -7.4f), 25f), M.MetalRust);
            P.Barrel(m.At(B(-16.9f, -7.2f), -15f), M.MetalYellow);
            P.Barrel(m.At(B(-5.2f, -7.2f), 45f), M.MetalRed);
            // Carro de herramientas y palés vacíos.
            m.At(B(-16.2f, -16.8f), 18f);
            m.Solid(M.MetalRed, V(0f, 0.48f, 0f), V(0.55f, 0.72f, 0.85f), 0.015f);
            m.Box(M.MetalDark, V(0f, 0.86f, 0f), V(0.57f, 0.04f, 0.87f), 0.008f);
            for (int i = 0; i < 3; i++) Pallet(m.At(B(-7.4f, i * 0.14f, -19.5f), i * 6f - 5f), Vector3.zero);
            H.Floor(m, M.DecalSmear, B(-12.5f, -11.5f), 20f, 1.0f, 2.8f);
            H.Wall(m, M.DecalHands, B(-19.83f, 1.3f, -17.5f), Vector3.right, 0.95f, 0.85f);

            // 2. Archivo hundido (x -20…-4, z -6…12, inundado): estanterías caídas, escritorio volcado, cajas flotando y papeles.
            P.Shelf(m.At(B(-19.4f, 4.0f), -90f), 3.4f, 3102);
            P.Shelf(m.At(B(-14.0f, 11.4f), 180f), 3.2f, 3103);
            P.Desk(m.At(B(-16.8f, 9.2f), 14f), 2.0f);
            P.Chair(m.At(B(-15.5f, 8.2f), -65f));
            // Dos estanterías tumbadas en el agua y cajas flotando.
            m.At(B(-12.5f, 0.35f, 3.2f), 22f);
            m.Solid(M.MetalRust, V(0f, 0f, 0f), V(2.4f, 0.55f, 0.85f), 0.02f, Quaternion.Euler(78f, 0f, 6f));
            m.At(B(-7.2f, 0.32f, 7.6f), -35f);
            m.Solid(M.MetalGrey, V(0f, 0f, 0f), V(2.0f, 0.50f, 0.80f), 0.02f, Quaternion.Euler(80f, 0f, -8f));
            m.At(Vector3.zero);
            foreach (var (x, z, yaw) in new[] { (-16.2f, -1.5f, 18f), (-9.2f, 8.2f, -24f), (-7.0f, 0.5f, 36f), (-14.8f, 5.2f, -12f), (-10.2f, -3.2f, 28f) })
                P.Crate(m.At(B(x, 0.08f, z), yaw), 0.68f);
            P.Papers(m.At(B(-16.0f, 0.16f, 6.5f)), 0f, 3104, 1.4f);
            P.Papers(m.At(B(-9.8f, 0.16f, 4.8f)), 0f, 3105, 1.1f);
            H.Wall(m, M.DecalClaws, B(-19.83f, 1.5f, 7.2f), Vector3.right, 1.6f, 1.0f);

            // 3. Cisterna (x -4…14, z -24…-6, inundada): 6 columnas con bases de óxido, cadenas, bidones/tablones flotando y válvulas.
            m.At(Vector3.zero);
            foreach (float x in new[] { 0.5f, 5.0f, 9.5f })
                foreach (float z in new[] { -18.5f, -11.5f })
                {
                    m.Solid(M.WallConcrete, B(x, WallHeight * 0.5f, z), V(1.1f, WallHeight, 1.1f), 0.04f);
                    m.Box(M.MetalRust, B(x, 0.25f, z), V(1.18f, 0.45f, 1.18f), 0.01f); // marca de humedad/óxido
                    m.Pipe(M.MetalDark, 0.025f, B(x + 0.65f, WallHeight, z), B(x + 0.65f, 1.85f, z)); // cadenas colgando
                }
            foreach (var (fx, fz, fyaw) in new[] { (2.4f, -14.8f, 32f), (7.6f, -16.2f, -18f), (11.6f, -9.0f, 54f) })
                m.Box(M.WoodWorn, B(fx, 0.16f, fz), V(1.45f, 0.06f, 0.34f), 0.008f, Quaternion.Euler(0f, fyaw, 0f)); // tablones flotando
            P.Barrel(m.At(B(12.6f, -19.2f), 15f), M.MetalRust);
            P.Barrel(m.At(B(-2.6f, -8.2f), -30f), M.MetalTeal);
            // Barandilla a lo largo de la pasarela seca sur de la Cisterna.
            m.At(Vector3.zero);
            m.Pipe(M.MetalYellow, 0.028f, B(-2.0f, 1.10f, -22.05f), B(12.0f, 1.10f, -22.05f));
            for (float px = -2.0f; px <= 12.0f; px += 2.8f)
                m.Cylinder(M.MetalDark, B(px, 0.28f, -22.05f), B(px, 1.10f, -22.05f), 0.025f, 8);

            // 4. Galería de tuberías (x -4…14, z -6…12, inundada): tuberías, ruedas de válvula rojas, bandejas de cables y cajas.
            foreach (float z in new[] { -2.5f, 8.5f })
            {
                m.Pipe(M.MetalRust, 0.18f, B(-3.5f, 2.75f, z), B(13.5f, 2.75f, z));
                m.Pipe(M.MetalGrey, 0.14f, B(-3.5f, 2.40f, z + 0.55f), B(13.5f, 2.40f, z + 0.55f));
                m.Pipe(M.Copper, 0.08f, B(-3.5f, 2.65f, z - 0.45f), B(13.5f, 2.65f, z - 0.45f));
                // Válvulas rojas verticales bajando a los laterales.
                foreach (float vx in new[] { 0.5f, 6.0f, 11.0f })
                {
                    m.Cylinder(M.MetalGrey, B(vx, 0f, z + (z > 0 ? 1.8f : -1.8f)), B(vx, 2.75f, z + (z > 0 ? 1.8f : -1.8f)), 0.08f, 10);
                    m.Cylinder(M.MetalRed, B(vx, 1.35f, z + (z > 0 ? 1.55f : -1.55f)), B(vx, 1.35f, z + (z > 0 ? 1.65f : -1.65f)), 0.22f, 14);
                }
            }
            P.CableTray(m, B(-3.5f, 2.95f, 3.0f), B(13.5f, 2.95f, 3.0f));
            // Tuberías de techo longitudinales por todo el sótano (aprovechables visualmente y por el Trepador).
            foreach (float x in new[] { -14f, -8f, 1f, 9f, 22f })
                m.Pipe(M.MetalDark, 0.11f, B(x, 2.85f, BaseZ0 + 0.5f), B(x, 2.85f, BaseZ1 - 0.5f));
            // Muretes de válvulas laterales en Galería (dejan pasillo ancho central z 1…5).
            m.Solid(M.MetalRust, B(2.0f, 0.7f, 10.6f), V(4.2f, 1.4f, 1.0f), 0.02f);
            m.Solid(M.MetalRust, B(8.5f, 0.7f, -4.6f), V(4.2f, 1.4f, 1.0f), 0.02f);
            P.Barrel(m.At(B(12.2f, 10.5f), 20f), M.MetalYellow);
            P.Barrel(m.At(B(-2.2f, -4.5f), -10f), M.MetalRust);

            // 5. Cuadros eléctricos (x 14…30, z -24…-10, seca y elevada +0,30 m): paneles, racks, cables en el suelo y franja de peligro.
            foreach (float x in new[] { 17.5f, 20.5f, 23.5f, 26.5f })
                P.ElectricalPanel(m.At(B(x, 0.30f, -23.7f), 0f), 1.45f);
            P.ElectricalPanel(m.At(B(29.7f, 0.30f, -15.0f), 90f), 1.45f);
            P.ElectricalPanel(m.At(B(29.7f, 0.30f, -18.2f), 90f), 1.45f);
            P.Rack(m.At(B(26.5f, 0.30f, -10.8f), 180f), 3110);
            P.Rack(m.At(B(27.5f, 0.30f, -10.8f), 180f), 3111);
            P.Bench(m.At(B(18.0f, 0.30f, -11.0f), 180f), 2.4f);
            m.At(Vector3.zero);
            m.Pipe(M.Copper, 0.04f, B(17.5f, 0.34f, -22.8f), B(19.5f, 0.34f, -20.5f), B(23.5f, 0.34f, -20.8f));
            m.Box(M.Hazard, B(14.3f, 0.31f, -15.0f), V(0.35f, 0.01f, 1.5f), 0f);
            m.Box(M.Hazard, B(22.0f, 0.31f, -10.3f), V(1.5f, 0.01f, 0.35f), 0f);

            // 6. Sala de achique (x 14…30, z -10…12): tres bombas enormes con colectores, válvulas, bidones y franja de peligro.
            // Las bombas, hechas en Blender (ArtSource/Props/Achique/achique.py): miran al oeste y comparten malla.
            var pump = BakedProps.Load(PumpModel, labMeshes);
            var pumpWheels = new System.Collections.Generic.List<Object>();
            foreach (float z in new[] { 1.0f, 5.0f, 9.0f })
            {
                m.At(Vector3.zero);
                BakedProps.Put($"Bomba_Achique_{z:0}", root, pump["Bomba"], BakedProps.Skin("Achique"), B(28.0f, 0f, z), Quaternion.Euler(0f, 90f, 0f), isStatic: true);
                var facing = Quaternion.Euler(0f, 90f, 0f);
                pumpWheels.Add(BakedProps.Put($"Volante_Achique_{z:0}", root, pump["Volante"], BakedProps.Skin("Achique"), B(28.0f, 0f, z) + facing * V(0.27f, 1.57f, -0.76f), facing, isStatic: false).transform);
                m.Collider(B(28.0f, 0.95f, z), V(1.8f, 1.9f, 1.5f));
            }
            m.At(Vector3.zero);
            m.Pipe(M.MetalRust, 0.22f, B(28.0f, 2.75f, 0.2f), B(28.0f, 2.75f, 10.5f)); // colector general superior
            m.Box(M.Hazard, B(23.2f, 0.19f, 5.0f), V(0.32f, 0.01f, 5.2f), 0f);
            // Jaula de seguridad con barrotes alrededor del panel de achique (x 23,1…29,8, z 2,3…7,7): obliga a cortar su cadena con Pinzas.
            BuildPumpSecurityCage(m);
            P.Barrel(m.At(B(15.2f, 10.6f), 12f), M.MetalBlue);
            P.Barrel(m.At(B(16.0f, 10.4f), -25f), M.MetalYellow);
            P.Crate(m.At(B(23.5f, 10.5f), 8f), 0.85f);
            P.Bench(m.At(B(15.2f, -8.5f), -90f), 2.2f);
            H.Floor(m, M.DecalPool, B(20.5f, -3.5f), 15f, 2.0f, 1.8f);

            // Conducto agachado metálico entre Archivo hundido y Cisterna.
            WallCrawlDuct(m, B(-4f, -4f), alongX: true);
            Crawlway("Eco_Conducto_Sotano", B(-4f, 0.6f, -4f), V(2.0f, 1.3f, 1.5f));

            // Carteles hacia las dos entradas (arriba y abajo).
            m.At(Vector3.zero);
            Sign(m, "sotano", V(17.5f, 2.55f, -7.95f), Vector3.back);
            Sign(m, "sotano", V(-10.6f, 2.55f, -7.25f), Vector3.forward);
            Sign(m, "bombas", B(17.5f, 2.55f, -0.5f), Vector3.forward);
            Sign(m, "dormitorios", B(-10.6f, 2.55f, -14.5f), Vector3.back);
            Poster(m, "poster_tension", B(14.17f, 1.75f, -19.0f), Vector3.right);
            Poster(m, "poster_ruido", B(-3.83f, 1.65f, -10.5f), Vector3.right);
            m.Build("Sotano_Decorado", root, labMeshes);

            // ---- Superficie de agua inundada (y = -3,85 m) + FloodedWaterZone + WaterRippleZone + Panel de achique ----
            var waterGo = new GameObject("Agua_Sotano");
            waterGo.transform.SetParent(root, false);
            var waterMesh = new PropMesh();
            // Cubre las zonas inundadas: Archivo (-20..-4, -6..12), Cisterna (-4..14, -24..-6), Galería (-4..14, -6..12) y Achique (14..30, -10..12).
            waterMesh.Box(M.Water, new Vector3(-12f, 0f, 3f), new Vector3(15.8f, 0.02f, 17.8f), 0f);
            waterMesh.Box(M.Water, new Vector3(5f, 0f, -6f), new Vector3(17.8f, 0.02f, 35.8f), 0f);
            waterMesh.Box(M.Water, new Vector3(22f, 0f, 1f), new Vector3(15.8f, 0.02f, 21.8f), 0f);
            var surface = waterMesh.Build("Superficie_Agua", waterGo.transform, labMeshes, new Vector3(0f, BaseY + 0.15f, 0f), isStatic: false);
            surface.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;

            var waterSettings = GetOrCreate<BasementWaterSettings>(BasementWaterDataPath);
            var zone = waterGo.AddComponent<FloodedWaterZone>();
            var zso = new SerializedObject(zone);
            zso.FindProperty("worldBounds").boundsValue = new Bounds(new Vector3(5f, BaseY + 0.2f, -6f), new Vector3(50f, 1.0f, 36f));
            var dry = zso.FindProperty("dryRects");
            dry.arraySize = 6;
            dry.GetArrayElementAtIndex(0).rectValue = Rect.MinMaxRect(BaseX0, BaseZ0, -4f, -6f);      // Taller de mantenimiento (seco)
            dry.GetArrayElementAtIndex(1).rectValue = Rect.MinMaxRect(14f, BaseZ0, BaseX1, -10f);     // Cuadros eléctricos (seco)
            dry.GetArrayElementAtIndex(2).rectValue = Rect.MinMaxRect(-4f, -24f, 14f, -21.9f);        // Pasarela seca de Cisterna
            dry.GetArrayElementAtIndex(3).rectValue = Rect.MinMaxRect(23f, 2.2f, 30f, 7.8f);          // Plataforma seca del panel
            dry.GetArrayElementAtIndex(4).rectValue = Rect.MinMaxRect(13f, -15.75f, 14f, -14.25f);    // Rellano de la puerta Cisterna-Cuadros
            dry.GetArrayElementAtIndex(5).rectValue = Rect.MinMaxRect(21.25f, -10f, 22.75f, -9f);     // Rellano de la puerta Cuadros-Achique
            zso.FindProperty("settings").objectReferenceValue = waterSettings;
            zso.ApplyModifiedPropertiesWithoutUndo();

            var ripples = waterGo.AddComponent<WaterRippleZone>();
            var rso = new SerializedObject(ripples);
            rso.FindProperty("zone").objectReferenceValue = zone;
            rso.FindProperty("rippleMaterial").objectReferenceValue = M.Glass;
            rso.ApplyModifiedPropertiesWithoutUndo();

            BuildBilgePumpPanel(B(25.6f, 0.18f, 5.0f), waterSettings, zone, surface.transform, pumpWheels);
            BuildDrainHatch();
            ChainedDoor(LabDoor("Puerta_Jaula_Achique", B(23.1f, 0.18f, 5.0f - 0.7f), -90f, 1.4f, 100f, locked: true, paint: M.MetalGrey, light: M.GlowAmber));

            // Fugas de vapor en Galería de tuberías y extractores dinámicos en ductos del Sótano.
            SteamLeak("Vapor_Sotano_1", B(2.0f, 2.35f, -2.5f), new Vector3(0f, -0.6f, 0.8f), parent: root);
            SteamLeak("Vapor_Sotano_2", B(9.5f, 2.35f, 8.5f), new Vector3(0f, -0.6f, -0.8f), parent: root);
            SpinningVent(root, B(-12.0f, 2.88f, -15.0f), Vector3.down, 180f, stutter: true, seed: 11f);
            SpinningVent(root, B(5.0f, 2.88f, 3.0f), Vector3.down, 230f, stutter: false, seed: 12f);
            SpinningVent(root, B(22.0f, 2.88f, 4.0f), Vector3.down, 160f, stutter: true, seed: 13f);

            // Escondites (D-21): 3 en zonas secas/laterales.
            Hide("Taquilla_Sotano_Taller", HidingKind.Locker, B(-19.5f, -22.2f), -90f);
            Hide("Contenedor_Sotano_Tuberias", HidingKind.Bin, B(-3.4f, 9.6f), -90f);
            Hide("Taquilla_Sotano_Cuadros", HidingKind.Locker, B(14.6f, 0.30f, -22.4f), -90f);

            // Oscuridad casi total con pocas luces de emergencia rojas y 3 focos apagables (LampShadows).
            var dimCold = new Color(0.70f, 0.82f, 0.90f);
            CeilingLamp("Luz_Sot_Taller", B(-12.0f, WallHeight, -16.0f), 0f, generator, dimCold, 5.0f, shadows: true);
            CeilingLamp("Luz_Sot_Cuadros", B(22.0f, WallHeight, -17.0f), 0f, generator, new Color(1f, 0.86f, 0.60f), 5.5f, shadows: true, flicker: 0.5f);
            CeilingLamp("Luz_Sot_Achique", B(23.0f, WallHeight, 4.0f), 0f, generator, dimCold, 5.5f, shadows: true);

            EmergencyLight("Emergencia_Sot_1", B(-19.82f, 2.4f, -15.0f), Vector3.right, null, 2.8f, 9.5f, parent: root);
            EmergencyLight("Emergencia_Sot_2", B(-12.0f, 2.4f, 11.82f), Vector3.back, null, 2.6f, 9.5f, parent: root);
            EmergencyLight("Emergencia_Sot_3", B(5.0f, 2.4f, -23.82f), Vector3.forward, null, 3.0f, 11.0f, parent: root);
            EmergencyLight("Emergencia_Sot_4", B(5.0f, 2.4f, 11.82f), Vector3.back, null, 2.8f, 10.0f, parent: root);
            EmergencyLight("Emergencia_Sot_5", B(29.82f, 2.4f, -17.0f), Vector3.left, null, 2.6f, 9.0f, parent: root);
            EmergencyLight("Emergencia_Sot_6", B(29.82f, 2.4f, 5.0f), Vector3.left, null, 3.0f, 10.0f, parent: root);

            ZoneGradeVolume("Ambiente_Sotano", new Vector3(5f, BaseY + 1.6f, -6f), new Vector3(50f, 3.4f, 36f),
                new Color(0.76f, 0.82f, 0.88f), -22f, 12f, new Vector4(0.80f, 0.84f, 0.90f, 0f));

            // Optimización local: apaga renderizado y luces estáticas del Sótano cuando no hay nadie cerca.
            var vis = root.gameObject.AddComponent<WingVisibility>();
            var vso = new SerializedObject(vis);
            // Desde arriba solo se ve por los huecos de las dos escaleras: Bombas y Dormitorios, con algo de margen por sus puertas.
            var below = MinMax(BaseX0 - 0.5f, BaseY - 0.5f, BaseZ0 - 0.5f, BaseX1 + 0.5f, 0.5f, BaseZ1 + 0.5f);
            SetBounds(vso, "volumes", below, MinMax(13f, -0.5f, -17f, 33f, WallHeight + 0.3f, 2f), MinMax(-23f, -0.5f, -18f, -3f, WallHeight + 0.3f, -3f));
            // Las luces no tienen sombra y atraviesan el suelo: solo lucen con la vista ya por debajo de él.
            SetBounds(vso, "lightVolumes", below);
            vso.ApplyModifiedPropertiesWithoutUndo();
        }

        private static Bounds MinMax(float x0, float y0, float z0, float x1, float y1, float z1)
        {
            var b = new Bounds();
            b.SetMinMax(new Vector3(x0, y0, z0), new Vector3(x1, y1, z1));
            return b;
        }

        private static void SetBounds(SerializedObject target, string property, params Bounds[] values)
        {
            var list = target.FindProperty(property);
            list.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) list.GetArrayElementAtIndex(i).boundsValue = values[i];
        }

        private const string PumpModel = "ArtSource/Props/Achique/salida/Achique.bin";

        private static void BuildBilgePumpPanel(Vector3 position, BasementWaterSettings settings, FloodedWaterZone zone, Transform waterSurface, System.Collections.Generic.List<Object> wheels)
        {
            var root = Interactive("Panel_Achique", position, 90f, out var audio);
            audio.maxDistance = 28f;
            var parts = BakedProps.Load(PumpModel, labMeshes);
            var skin = BakedProps.Skin("Achique");
            GameObject Part(string name, string part, Material material, bool shadows) =>
                BakedProps.Put(name, root.transform, parts[part], material, Vector3.zero, Quaternion.identity, isStatic: false, shadows);
            var solid = Part("Malla_Panel_Achique", "Panel", skin, true).AddComponent<BoxCollider>();
            solid.center = V(0f, 0.80f, 0f);
            solid.size = V(0.95f, 1.60f, 0.55f);
            Part("Piloto_Ambar", "Ambar", M.GlowAmber, false);
            Part("Piloto_Rojo", "Rojo", M.GlowRed, false);

            var trigger = root.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.center = V(0f, 0.9f, -0.30f);
            trigger.size = V(1.1f, 1.8f, 1.1f);

            var panel = root.AddComponent<BilgePumpPanel>();
            SetRef(panel, "audioSource", audio);
            SetRef(panel, "settings", settings);
            SetRef(panel, "waterZone", zone);
            SetRef(panel, "waterSurface", waterSurface);
            SetFloat(panel, "floorY", BaseY);
            SetBool(panel, "startLocked", true);
            WithLock(panel, screwdriverItem, consume: false);

            var small = Part("Volante_Cuadro", "VolanteCuadro", skin, false).transform;
            small.localPosition = V(-0.03f, 0.72f, -0.35f);
            wheels.Add(small);
            var spin = root.AddComponent<PumpWheels>();
            SetRef(spin, "panel", panel);
            SetArray(spin, "wheels", wheels.ToArray());

            // Tapa atornillada de seguridad sobre los controles: se retira al abrir el panel con el Destornillador.
            var guardGo = Part("Tapa_Seguridad_Achique", "Tapa", skin, false);
            var lockedVis = root.AddComponent<LockedVisual>();
            SetRef(lockedVis, "owner", panel);
            SetArray(lockedVis, "whileLocked", new Object[] { guardGo });
        }

        /// <summary>Jaula de barrotes de suelo a techo alrededor del Panel de achique con vano de 1,4 m para su puerta encadenada.</summary>
        private static void BuildPumpSecurityCage(PropMesh m)
        {
            const float x0 = 23.1f, x1 = 29.8f, z0 = 2.3f, z1 = 7.7f;
            const float y0 = 0.18f, y1 = WallHeight;
            float h = y1 - y0, yc = (y0 + y1) * 0.5f;
            m.At(Vector3.zero);

            void BarredSpan(Vector3 a, Vector3 b, float bottomY, float topY)
            {
                Vector3 d = b - a;
                float len = d.magnitude;
                if (len < 0.05f) return;
                Vector3 mid = (a + b) * 0.5f;
                bool alongX = Mathf.Abs(d.x) >= Mathf.Abs(d.z);
                float sh = topY - bottomY, sy = (bottomY + topY) * 0.5f;
                // Travesaños inferior, medio y superior + colisión sólida para que nadie pueda colarse o interactuar a través.
                foreach (float ry in new[] { bottomY + 0.06f, (bottomY + topY) * 0.5f, topY - 0.06f })
                    m.Box(M.MetalDark, B(mid.x, ry, mid.z), alongX ? V(len, 0.07f, 0.07f) : V(0.07f, 0.07f, len), 0.005f);
                int bars = Mathf.Max(2, Mathf.RoundToInt(len / 0.24f));
                for (int i = 0; i <= bars; i++)
                {
                    Vector3 p = Vector3.Lerp(a, b, i / (float)bars);
                    m.Cylinder(M.MetalRust, B(p.x, bottomY, p.z), B(p.x, topY, p.z), 0.018f, 8);
                }
                m.Collider(B(mid.x, sy, mid.z), alongX ? V(len, sh, 0.12f) : V(0.12f, sh, len));
            }

            // Muros norte y sur de la jaula hasta el muro este.
            BarredSpan(V(x0, 0f, z0), V(x1, 0f, z0), y0, y1);
            BarredSpan(V(x0, 0f, z1), V(x1, 0f, z1), y0, y1);
            // Frente oeste (x = 23,1) con vano central z = 4,3…5,7 para Puerta_Jaula_Achique + dintel superior.
            BarredSpan(V(x0, 0f, z0), V(x0, 0f, 4.3f), y0, y1);
            BarredSpan(V(x0, 0f, 5.7f), V(x0, 0f, z1), y0, y1);
            BarredSpan(V(x0, 0f, 4.3f), V(x0, 0f, 5.7f), y0 + DoorHeight, y1);
            // Postes esquineros reforzados.
            foreach (float pz in new[] { z0, 4.3f, 5.7f, z1 })
                m.Box(M.MetalDark, B(x0, yc, pz), V(0.10f, h, 0.10f), 0.008f);
        }
    }
}
