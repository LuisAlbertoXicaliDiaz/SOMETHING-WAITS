using SomethingWaits.Inventory;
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
    /// Planta alta: recepción, quirófano, depósito, observación, nido y dirección (cerrada con llave), con dos escaleras
    /// (zona A al sur, archivo al este) para que arriba también haya siempre dos salidas.
    /// </summary>
    public static partial class PrototypeAssetBuilder
    {
        /// <summary>Altura del suelo de la planta alta.</summary>
        private const float Upper = 4f;
        private static Transform upperStatic, dockStatic;

        private static GameObject BuildNoShadow(PropMesh m, string name, Transform parent)
        {
            var go = m.Build(name, parent, labMeshes);
            if (go.TryGetComponent(out MeshRenderer mr)) mr.shadowCastingMode = ShadowCastingMode.Off;
            return go;
        }

        private static Vector3 U(float x, float z) => new Vector3(x, Upper, z);
        private static Vector3 U(float x, float y, float z) => new Vector3(x, Upper + y, z);

        // ---------------- Estructura ----------------

        private static void BuildUpperShell()
        {
            upperStatic = new GameObject("PlantaAlta_Interiores").transform;
            upperStatic.SetParent(labStatic, false);

            var lab = M.WallLab;
            var con = M.WallConcrete;

            // Huecos de escalera en la planta baja: los muros suben hasta el forjado.
            wallTop = Upper;
            var m = new PropMesh();
            Wall(m, true, -24f, 6f, 12f, con, con);
            Wall(m, false, 12f, -24f, -14f, con, con);
            m.Solid(M.FloorConcrete, V(9f, -0.1f, -19f), V(6f, 0.2f, 10f), 0f);
            Stairs(m, V(6.15f, 0f, -23.85f));
            m.Build("Escalera_Sur", labStatic, labMeshes);
            m = new PropMesh();
            Wall(m, true, 0f, 30f, 36f, con, con);
            Wall(m, true, 10f, 30f, 36f, con, con);
            Wall(m, false, 36f, 0f, 10f, con, con, new Opening(ShutterZ, ShutterWidth, ShutterHeight, frame: false)); // D-20: persiana al Muelle
            m.Solid(M.FloorConcrete, V(33f, -0.1f, 5f), V(6f, 0.2f, 10f), 0f);
            Stairs(m, V(30.15f, 0f, 0.15f));
            m.Build("Escalera_Este", labStatic, labMeshes);
            wallTop = WallHeight;

            m = new PropMesh();
            m.At(V(0f, Upper, 0f));
            Wall(m, true, -24f, 6f, 30f, con, lab, new Opening(DuctReceptionX, CrawlWidth, CrawlHeight), new Opening(DuctSurgeryX, CrawlWidth, CrawlHeight));
            Wall(m, true, -14f, 6f, 30f, lab, lab, new Opening(19f, 1.2f), new Opening(26f, 1.2f));
            Wall(m, true, 10f, 6f, 30f, lab, con);
            Wall(m, false, 6f, -24f, 10f, con, lab, new Opening(DuctMorgueZ, CrawlWidth, CrawlHeight), new Opening(LinkDoorZ, 1.2f), new Opening(3.7f, 1.2f));
            Wall(m, false, 30f, -24f, SamplesZ0, lab, con, new Opening(DuctSurgeryZ, CrawlWidth, CrawlHeight));
            Wall(m, false, 30f, SamplesZ0, 0f, lab, lab, new Opening(SamplesNestDoorZ, 1.2f)); // Ala técnica → Muestras
            Wall(m, false, 30f, 0f, 10f, lab, con, new Opening(1.5f, 1.2f));
            Wall(m, false, 12f, -24f, -14f, con, lab, new Opening(-22.3f, 1.2f));
            Wall(m, false, 20f, -24f, -14f, lab, lab, new Opening(-19f, 1.4f));
            m.Build("Muros_Alta_1", labStatic, labMeshes);
            m = new PropMesh();
            m.At(V(0f, Upper, 0f));
            Wall(m, false, 18f, -14f, 10f, lab, lab, new Opening(-9f, 1.4f), new Opening(3f, 1.2f));
            Wall(m, false, 22f, -14f, 10f, lab, con, new Opening(-6f, 1.8f, 2.3f), new Opening(0.5f, 2.2f, 2.5f), new Opening(7.8f, 1.2f));
            Wall(m, true, -4f, 6f, 18f, lab, lab, new Opening(9f, 1.2f));
            Wall(m, true, -2f, 22f, 30f, con, lab);
            Wall(m, true, 3f, 22f, 30f, lab, lab, new Opening(26f, 1.2f));
            Wall(m, true, 0f, 30f, 36f, lab, con, new Opening(SamplesLandingDoorX, 1.2f)); // rellano → Muestras
            Wall(m, true, 10f, 30f, 36f, con, con);
            Wall(m, false, 36f, 0f, 10f, con, con, new Opening(MezzDoorZ, 1.2f)); // rellano → Entreplanta del Muelle
            BuildSamplesShell(m);
            m.Build("Muros_Alta_2", labStatic, labMeshes);

            m = new PropMesh();
            m.At(V(0f, Upper, 0f));
            Slab(m, 12f, 20f, -24f, -14f, M.FloorTile, M.Ceiling);
            Slab(m, 20f, 30f, -24f, -14f, M.FloorTile, M.Ceiling);
            Slab(m, 6f, 18f, -14f, -4f, M.FloorTile, M.WallConcrete);
            Slab(m, 6f, 18f, -4f, 10f, M.FloorTile, M.Ceiling);
            Slab(m, 18f, 22f, -14f, 10f, M.FloorTile, M.Ceiling);
            Slab(m, 22f, 30f, -14f, -2f, M.FloorConcrete, M.WallConcrete);
            Slab(m, 22f, 30f, -2f, 10f, M.FloorTile, M.Ceiling);
            foreach (var (x, z) in new[] { (9f, -19f), (33f, 5f) }) m.Solid(M.WallConcrete, V(x, WallHeight + 0.1f, z), V(6f, 0.2f, 10f), 0f);
            m.Build("Suelos_y_Techos_Alta", upperStatic, labMeshes);
            BuildWestWingShell();
        }

        /// <summary>
        /// Escalera de ida y vuelta de 4 m en un hueco de 5,7 × 9,7. Se sube por el lado oeste y se llega arriba por el este.
        /// Se pisa una rampa invisible sobre los peldaños: ni el jugador ni la navegación tropiezan.
        /// </summary>
        private static void Stairs(PropMesh m, Vector3 corner)
        {
            const int steps = 11;
            const float rise = 2f / steps, tread = 3.2f / steps, start = 3.05f, end = 6.25f, width = 5.7f, depth = 9.7f, inner = 2.75f, outer = 2.95f;
            var con = M.WallConcrete;
            m.At(corner);
            for (int i = 0; i < steps; i++)
            {
                float top = (i + 1) * rise, z = start + (i + 0.5f) * tread, back = end - (i + 0.5f) * tread;
                m.Box(M.FloorConcrete, V(inner * 0.5f, top * 0.5f, z), V(inner, top, tread), 0.004f);
                m.Box(M.MetalYellow, V(inner * 0.5f, top + 0.002f, z - tread * 0.5f + 0.025f), V(inner - 0.1f, 0.006f, 0.04f), 0.001f);
                m.Box(M.FloorConcrete, V((outer + width) * 0.5f, 2f + top - 0.14f, back), V(width - outer, 0.28f, tread), 0.004f);
                m.Box(M.MetalYellow, V((outer + width) * 0.5f, 2f + top + 0.002f, back + tread * 0.5f - 0.025f), V(width - outer - 0.1f, 0.006f, 0.04f), 0.001f);
            }
            Ramp(inner * 0.5f, inner, V(0f, 0f, start - tread), V(0f, 2f, end - tread));
            Ramp((outer + width) * 0.5f, width - outer, V(0f, 2f, end + tread), V(0f, 4f, start + tread));
            // El último peldaño de cada tramo es llano: sin él queda un hueco que la navegación no cruza.
            m.Collider(V(inner * 0.5f, 1.88f, end - tread * 0.5f), V(inner, 0.24f, tread + 0.10f), Quaternion.identity);
            m.Collider(V((outer + width) * 0.5f, 3.88f, start + tread * 0.5f), V(width - outer, 0.24f, tread + 0.10f), Quaternion.identity);
            // Losa inclinada por debajo del segundo tramo.
            Vector3 low = V((outer + width) * 0.5f, 1.80f, end), high = V((outer + width) * 0.5f, 3.80f, start);
            m.Box(con, (low + high) * 0.5f, V(width - outer, 0.14f, Vector3.Distance(low, high)), 0f, Quaternion.LookRotation(low - high));

            m.Solid(M.FloorConcrete, V(width * 0.5f, 1f, (end + depth) * 0.5f), V(width, 2f, depth - end), 0f); // descansillo, macizo
            m.Solid(M.FloorConcrete, V(width * 0.5f, 3.9f, (start - 0.15f) * 0.5f), V(width + 0.3f, 0.2f, start + 0.15f), 0f);
            m.Solid(con, V((inner + outer) * 0.5f, 2.55f, (start + end) * 0.5f), V(outer - inner, 5.1f, end - start), 0.01f);
            m.Solid(con, V(inner * 0.5f, 4.5f, start - 0.05f), V(inner, 1.1f, 0.12f), 0.01f);
            m.Box(M.MetalDark, V((inner + outer) * 0.5f, 5.12f, (start + end) * 0.5f), V(0.26f, 0.05f, end - start + 0.06f), 0.01f);
            m.Box(M.MetalDark, V(inner * 0.5f, 5.07f, start - 0.05f), V(inner, 0.05f, 0.18f), 0.01f);
            // Pasamanos.
            m.Pipe(M.MetalYellow, 0.024f, V(0.09f, 0.95f, start - 0.2f), V(0.09f, 2.95f, end - 0.1f), V(0.09f, 2.95f, depth - 0.1f));
            m.Pipe(M.MetalYellow, 0.024f, V(width - 0.09f, 2.95f, depth - 0.1f), V(width - 0.09f, 2.95f, end + 0.1f), V(width - 0.09f, 4.95f, start + 0.2f));
            m.At(Vector3.zero);

            void Ramp(float x, float w, Vector3 from, Vector3 to)
            {
                const float thick = 0.24f;
                var rot = Quaternion.LookRotation(to - from);
                m.Collider(V(x, 0f, 0f) + (from + to) * 0.5f - rot * Vector3.up * (thick * 0.5f), V(w, thick, Vector3.Distance(from, to)), rot);
            }
        }

        // ---------------- Salas ----------------

        private static void BuildUpperFloor(MonoBehaviour generator)
        {
            if (upperStatic == null)
            {
                upperStatic = new GameObject("PlantaAlta_Interiores").transform;
                upperStatic.SetParent(labStatic, false);
            }

            LabDoor("Puerta_A-Escalera", V(6f, 0f, -23.3f), -90f, 1.2f, 100f);
            LabDoor("Puerta_I-Escalera", V(30f, 0f, 0.9f), -90f, 1.2f, 100f);
            LabDoor("Puerta_Alta_Recepcion", U(12f, -22.9f), -90f, 1.2f, 100f);
            LabDoor("Puerta_Alta_Quirofano", U(20f, -19.7f), -90f, 1.4f, 100f);
            LabDoor("Puerta_Alta_Pasillo", U(18.4f, -14f), 0f, 1.2f, -100f);
            LabDoor("Puerta_Alta_Quirofano-Nido", U(25.4f, -14f), 0f, 1.2f, -100f);
            LabDoor("Puerta_Alta_Deposito", U(18f, -9.7f), -90f, 1.4f, -100f);
            WithKey(LabDoor("Puerta_Alta_Observacion", U(18f, 2.4f), -90f, 1.2f, -100f, locked: true));
            WithKey(LabDoor("Puerta_Alta_Deposito-Observacion", U(8.4f, -4f), 0f, 1.2f, -100f, locked: true));
            LabDoor("Puerta_Alta_Escalera_Este", U(30f, 0.9f), -90f, 1.2f, -100f);
            // Zona final: requiere Tarjeta negra + Credencial juntas.
            WithLock(LabDoor("Puerta_Alta_Direccion", U(25.4f, 3f), 0f, 1.2f, -100f, locked: true), blackKeyItem, consume: false, credentialItem);

            BuildDirectorExit();

            BuildStairwells(generator);
            BuildReception(generator);
            BuildSurgery(generator);
            BuildMorgue(generator);
            BuildWard(generator);
            BuildUpperCorridors(generator);
            BuildNest(generator);
            BuildDirector(generator);
            BuildSamples(generator);

            // Optimización local: oculta las salas interiores de Planta Alta cuando la cámara está en Sótano,
            // Planta Baja lejos de las tres escaleras o Bioterio (colliders y red siguen siempre activos).
            var upperVis = upperStatic.gameObject.AddComponent<WingVisibility>();
            var uvso = new SerializedObject(upperVis);
            SetBounds(uvso, "volumes",
                MinMax(-28f, 2.4f, -27f, 44f, 10f, 28f), // con los conductos largos
                MinMax(5f, -0.5f, -25f, 13f, 8f, -13f),
                MinMax(29f, -0.5f, -1f, 37f, 8f, 11f),
                MinMax(-27f, -0.5f, 11f, -17f, 8f, 27f));
            uvso.ApplyModifiedPropertiesWithoutUndo();

            Hide("Contenedor_Escalera_Este", HidingKind.Bin, V(34.5f, 0f, 5.35f), 0f);
            Hide("Taquilla_Recepcion", HidingKind.Locker, U(12.5f, -17.2f), -90f);
            Hide("Contenedor_Quirofano", HidingKind.Bin, U(29.4f, -16.5f), 90f);
            Hide("Taquilla_Deposito", HidingKind.Locker, U(17.5f, -6.2f), 90f);
            Hide("Catre_Observacion_1", HidingKind.Bed, U(8.0f, 9.35f), 0f);
            Hide("Catre_Observacion_2", HidingKind.Bed, U(10.8f, 9.35f), 0f);
            Hide("Catre_Observacion_3", HidingKind.Bed, U(13.6f, 9.35f), 0f);
            Hide("Taquilla_Alta_Pasillo", HidingKind.Locker, U(18.5f, 7.4f), -90f);
            Hide("Taquilla_Alta_Cruce", HidingKind.Locker, U(24.2f, -1.5f), 180f);
        }

        /// <summary>La Tarjeta roja abre atajo de almacén y zonas de seguridad sin gastarse.</summary>
        private static void WithKey(NetworkDoor door) => WithLock(door, keyItem, consume: false);

        /// <summary>Añade cerradura simple o compuesta (tarjeta, herramienta o tarjeta negra + credencial).</summary>
        private static void WithLock(Component door, ItemDefinition primary, bool consume, params ItemDefinition[] additional)
        {
            var keyLock = door.gameObject.AddComponent<KeyLock>();
            SetRef(keyLock, "catalog", catalog);
            SetRef(keyLock, "key", primary);
            if (additional != null && additional.Length > 0)
                SetArray(keyLock, "additionalKeys", additional);
            SetBool(keyLock, "consumeKey", consume);
        }

        private static void BuildStairwells(MonoBehaviour generator)
        {
            var m = new PropMesh();
            H.BodyBag(m.At(V(10.4f, 0f, -18.6f), 86f), 0f);
            H.Wall(m, M.DecalHands, V(6.16f, 1.35f, -19.0f), Vector3.right, 1.1f, 1.0f);
            H.Wall(m, M.DecalSmear, V(6.16f, 3.2f, -16.6f), Vector3.right, 1.0f, 1.8f);
            H.Floor(m, M.DecalSmear, V(7.5f, 2f, -15.9f), 80f, 1.1f, 2.6f);
            H.Floor(m, M.DecalPool, V(9.4f, 2f, -15.4f), 0f, 1.5f, 1.4f);
            H.Wall(m, M.DecalClaws, V(9.0f, 3.5f, -14.16f), Vector3.back, 1.5f, 1.3f);
            H.Floor(m, M.DecalSplat, U(9.6f, -22.4f), 30f, 1.6f, 1.6f);
            Sign(m, "planta2", V(5.83f, 2.55f, -22.7f), Vector3.left);
            Sign(m, "entrada", V(6.17f, 2.55f, -22.7f), Vector3.right);
            Sign(m, "planta1", U(11.83f, 2.55f, -20.9f), Vector3.left);
            Sign(m, "planta2", V(29.83f, 2.55f, 1.5f), Vector3.left);
            Sign(m, "archivo", V(30.17f, 2.55f, 1.5f), Vector3.right);
            Sign(m, "planta1", U(29.83f, 2.55f, 1.5f), Vector3.left);
            H.Wall(m, M.DecalHands, V(35.84f, 3.2f, 8.4f), Vector3.left, 1.2f, 1.1f);
            H.Floor(m, M.DecalSmear, V(33.4f, 2f, 8.2f), -85f, 1.1f, 2.8f);
            m.At(Vector3.zero);
            Drawing(m, "dibujo_puerta", V(32.2f, 3.5f, 9.84f), Vector3.back, 5f);
            m.Build("Escaleras_Detalle", labStatic, labMeshes);

            var cold = new Color(0.80f, 0.92f, 1f);
            CeilingLamp("Luz_Escalera_Sur", U(9f, WallHeight, -16.6f), 90f, null, cold, 5.44f, shadows: true, flicker: 0.55f);
            CeilingLamp("Luz_Escalera_Este", U(33f, WallHeight, 7.6f), 90f, generator, cold, 9.6f, shadows: true, flicker: 0.4f);
            EmergencyLight("Emergencia_Escalera_Sur", V(11.82f, 2.5f, -22.2f), Vector3.left, generator);
            EmergencyLight("Emergencia_Escalera_Este", V(35.82f, 2.5f, 1.6f), Vector3.left, generator);
        }

        private static void BuildReception(MonoBehaviour generator)
        {
            var m = new PropMesh();
            P.Desk(m.At(U(16.0f, -18.6f), 0f), 2.8f);
            P.Monitor(m.At(U(15.3f, -18.4f), 180f), 0.765f, "screen_log");
            P.Papers(m.At(U(16.4f, -18.4f)), 0.765f, 601);
            P.Chair(m.At(U(16.9f, -17.2f), 140f));
            P.Papers(m.At(U(15.0f, -21.4f)), 0f, 602, 0.9f);
            H.Wheelchair(m.At(U(13.6f, -20.4f), 155f));
            P.Gurney(m.At(U(19.2f, -16.4f), 90f));
            H.Sheeted(m.At(U(19.2f, -16.4f), 90f), 0.85f);
            P.Locker(m.At(U(17.2f, -23.55f), 180f), 4);
            P.Shelf(m.At(U(13.6f, -23.5f), 180f), 1.8f, 611);
            H.Seated(m.At(U(16.6f, -14.18f), 0f), M.SuitDark);
            m.At(Vector3.zero);
            P.Duct(m, U(12.4f, 2.9f, -15.2f), U(19.7f, 2.9f, -15.2f), 0.6f, 0.4f);
            Sign(m, "quirofano", U(19.83f, 2.55f, -19f), Vector3.left);
            Sign(m, "planta1", U(12.17f, 2.55f, -22.3f), Vector3.right);
            Sign(m, "morgue", U(19f, 2.62f, -14.17f), Vector3.back);
            m.Build("Alta_Recepcion", upperStatic, labMeshes);

            var d = new PropMesh();
            H.Floor(d, M.DecalPool, U(16.6f, -14.9f), 40f, 1.7f, 1.4f);
            H.Wall(d, M.DecalSmear, U(16.6f, 1.15f, -14.16f), Vector3.back, 0.9f, 1.5f);
            H.Floor(d, M.DecalSmear, U(18.2f, -15.6f), 62f, 1.1f, 2.8f);
            H.Wall(d, M.DecalHands, U(19.84f, 1.3f, -21.6f), Vector3.left, 1.2f, 1.1f);
            H.Wall(d, M.DecalSplat, U(12.16f, 1.6f, -19.4f), Vector3.right, 1.5f, 1.5f);
            d.At(Vector3.zero);
            Poster(d, "poster_esconderse", U(18.9f, 1.65f, -23.84f), Vector3.forward);
            Drawing(d, "dibujo_muchos", U(12.16f, 1.5f, -15.4f), Vector3.right, -6f);
            BuildNoShadow(d, "Alta_Recepcion_Manchas", upperStatic);

            var cold = new Color(0.80f, 0.94f, 1f);
            CeilingLamp("Luz_Alta_1", U(16f, WallHeight, -20.4f), 90f, generator, cold, 9.6f, shadows: true, flicker: 0.35f);
            CeilingLamp("Luz_Alta_2", U(15f, WallHeight, -16.2f), 90f, generator, cold, 8f, shadows: false);
            EmergencyLight("Emergencia_Alta_1", U(15.2f, 2.5f, -23.82f), Vector3.forward, generator);
        }

        private static void BuildSurgery(MonoBehaviour generator)
        {
            var m = new PropMesh();
            H.OperatingTable(m.At(U(25f, -18.8f), 90f));
            H.SurgicalLamp(m.At(U(25f, -19.2f), 20f), WallHeight);
            H.InstrumentTray(m.At(U(23.6f, -18.2f), 80f), 3);
            H.InstrumentTray(m.At(U(26.5f, -20.4f), 35f), 5);
            H.IvStand(m.At(U(24.2f, -20.4f), 70f));
            H.IvStand(m.At(U(28.6f, -15.4f), 200f));
            H.Screen(m.At(U(22.6f, -15.6f), 12f), 4);
            H.Screen(m.At(U(28.2f, -17.4f), 4f), 9);
            P.Gurney(m.At(U(28.4f, -22.4f), 4f));
            H.Sheeted(m.At(U(28.4f, -22.4f), 4f), 0.85f);
            P.Bench(m.At(U(23.6f, -23.45f), 180f), 3.4f, sink: true);
            P.Glassware(m.At(U(22.8f, -23.4f), 180f), 0.925f, 21);
            P.TubeRack(m.At(U(24.6f, -23.4f), 170f), 0.925f);
            H.BodyBag(m.At(U(21.0f, -22.6f), 90f), 0f);
            H.BodyBag(m.At(U(21.1f, -15.9f), 94f), 0f);
            H.Wheelchair(m.At(U(26.6f, -16.1f), -150f));
            Sign(m, "quirofano", U(20.17f, 2.55f, -19f), Vector3.right);
            m.Build("Alta_Quirofano", upperStatic, labMeshes);

            var d = new PropMesh();
            H.Floor(d, M.DecalPool, U(25.1f, -18.0f), 10f, 2.4f, 2.2f);
            H.Floor(d, M.DecalSmear, U(25.5f, -16.2f), 10f, 1.3f, 3.0f);
            H.Floor(d, M.DecalSplat, U(23.4f, -19.8f), 80f, 1.6f, 1.6f);
            H.Wall(d, M.DecalSplat, U(29.84f, 1.7f, -16.2f), Vector3.left, 1.9f, 1.9f);
            H.Wall(d, M.DecalHands, U(27.3f, 1.2f, -14.16f), Vector3.back, 1.2f, 1.1f);
            H.Wall(d, M.DecalClaws, U(23.2f, 1.6f, -14.16f), Vector3.back, 1.8f, 1.4f);
            d.At(Vector3.zero);
            Drawing(d, "dibujo_amigo", U(29.84f, 1.5f, -20.9f), Vector3.left, 4f);
            BuildNoShadow(d, "Alta_Quirofano_Manchas", upperStatic);

            var white = new Color(0.90f, 0.98f, 1f);
            CeilingLamp("Luz_Quirofano_1", U(22.4f, WallHeight, -20.6f), 90f, generator, white, 9.6f, shadows: true);
            CeilingLamp("Luz_Quirofano_2", U(28.0f, WallHeight, -19.6f), 90f, generator, white, 9.6f, shadows: false, flicker: 0.5f);
            // La lámpara de la mesa tiene batería: alumbra a quien ya no está.
            var lamp = PointLight(labStatic, U(25.1f, 1.95f, -18.9f), new Color(0.86f, 1f, 0.94f), 9f, 5f);
            lamp.name = "Foco_Quirofano";
            lamp.type = LightType.Spot;
            lamp.spotAngle = 74f;
            lamp.innerSpotAngle = 30f;
            lamp.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            lamp.shadows = LightShadows.Soft;
            EmergencyLight("Emergencia_Quirofano", U(20.18f, 2.5f, -16.6f), Vector3.right, generator);
        }

        private static void BuildMorgue(MonoBehaviour generator)
        {
            var m = new PropMesh();
            H.MorgueDrawers(m.At(U(9.2f, -13.47f), 180f), 3);
            H.Sheeted(m.At(U(9.2f + 0.84f * -1f - 0.03f, -12.45f), 90f), 1.0f);
            H.MorgueDrawers(m.At(U(14.2f, -13.47f), 180f), -1);
            // En piezas: todo en una sola malla (175.000 vértices) se dibujaba roto en el juego.
            m.Build("Alta_Deposito_Nichos", upperStatic, labMeshes); m = new PropMesh();
            foreach (var (x, z, yaw) in new[] { (9.4f, -8.0f, 88f), (11.8f, -7.8f, 94f) })
            {
                P.Gurney(m.At(U(x, z), yaw));
                H.Sheeted(m.At(U(x, z), yaw), 0.85f);
            }
            m.Build("Alta_Deposito_Camillas", upperStatic, labMeshes); m = new PropMesh();
            H.OperatingTable(m.At(U(14.4f, -8.0f), 90f));
            H.InstrumentTray(m.At(U(15.5f, -8.6f), 70f), 12);
            P.Bench(m.At(U(14.2f, -4.55f), 0f), 3.2f, sink: true);
            P.Glassware(m.At(U(13.4f, -4.6f)), 0.925f, 33);
            m.Build("Alta_Deposito_Mesa", upperStatic, labMeshes); m = new PropMesh();
            // Amontonadas junto a la mesa: la puerta del Enlace (x 6, z -6,5) queda despejada.
            H.BodyBag(m.At(U(11.2f, -4.6f), 0f), 0f);
            H.BodyBag(m.At(U(11.3f, -5.3f), 4f), 0f);
            H.BodyBag(m.At(U(11.2f, -4.9f), -3f), 0.24f);
            H.BodyBag(m.At(U(10.6f, -6.0f), 14f), 0f);
            m.Build("Alta_Deposito_Bolsas", upperStatic, labMeshes); m = new PropMesh();
            Sign(m, "morgue", U(18.17f, 2.55f, -9f), Vector3.right);
            Sign(m, "observacion", U(9f, 2.62f, -4.17f), Vector3.back);
            m.At(Vector3.zero);
            P.Duct(m, U(6.4f, 2.9f, -9.6f), U(17.7f, 2.9f, -9.6f), 0.6f, 0.4f);
            m.Pipe(M.MetalWhite, 0.06f, U(6.4f, 2.9f, -12.9f), U(17.7f, 2.9f, -12.9f));
            m.Build("Alta_Deposito", upperStatic, labMeshes);

            var d = new PropMesh();
            H.Floor(d, M.DecalPool, U(8.4f, -10.7f), 0f, 1.5f, 1.3f);
            H.Floor(d, M.DecalSmear, U(10.6f, -9.9f), 75f, 1.2f, 3.2f);
            H.Floor(d, M.DecalSmear, U(13.6f, -10.0f), 98f, 1.2f, 3.2f);
            H.Floor(d, M.DecalSplat, U(14.6f, -7.1f), 0f, 1.5f, 1.5f);
            H.Wall(d, M.DecalHands, U(17.84f, 1.2f, -10.9f), Vector3.left, 1.2f, 1.1f);
            H.Wall(d, M.DecalClaws, U(6.16f, 2.0f, -10.7f), Vector3.right, 1.6f, 1.2f); // arañazos sobre la boca del conducto
            BuildNoShadow(d, "Alta_Deposito_Manchas", upperStatic);

            var ice = new Color(0.66f, 0.88f, 1f);
            CeilingLamp("Luz_Deposito_1", U(10.6f, WallHeight, -8.0f), 90f, generator, ice, 8f, shadows: true);
            CeilingLamp("Luz_Deposito_2", U(14.6f, WallHeight, -8.2f), 90f, generator, ice, 8f, shadows: true, flicker: 0.5f);
            PointGlow("Brillo_Deposito", U(8.4f, 1.4f, -12.2f), new Color(0.45f, 0.80f, 1f), 1.6f, 3.6f); // luz interior del nicho abierto
            EmergencyLight("Emergencia_Deposito", U(17.82f, 2.5f, -12.4f), Vector3.left, generator);
        }

        private static void BuildWard(MonoBehaviour generator)
        {
            var m = new PropMesh();
            // Cabina de observación tras un cristal.
            m.At(V(0f, Upper, 0f));
            GlassWall(m, true, 1.2f, 14f, 18f, new Opening(16.6f, 1.2f));
            GlassWall(m, false, 14f, -4f, 1.2f);
            P.Desk(m.At(U(15.1f, -1.6f), 90f), 2.2f);
            P.Monitor(m.At(U(15.2f, -2.1f), -90f), 0.765f, "screen_wave");
            P.Monitor(m.At(U(15.2f, -1.2f), -90f), 0.765f, "screen_log");
            P.Papers(m.At(U(15.2f, -0.8f)), 0.765f, 622);
            P.Chair(m.At(U(16.4f, -1.7f), 80f));
            P.Rack(m.At(U(17.4f, -3.4f), 90f), 620);
            Sign(m, "observacion", U(18.17f, 2.55f, 3f), Vector3.right);
            Sign(m, "morgue", U(9f, 2.62f, -3.83f), Vector3.forward);
            m.Build("Alta_Observacion_Cabina", upperStatic, labMeshes);

            // La sala: dividida en bloque propio para mejor culling de frustum/sombras.
            m = new PropMesh();
            H.Wheelchair(m.At(U(7.4f, 0.4f), -90f));
            H.Screen(m.At(U(10.2f, 4.6f), 8f), 14);
            H.IvStand(m.At(U(9.4f, 8.6f), 20f));
            H.IvStand(m.At(U(12.2f, 8.8f), 140f));
            foreach (var (x, z, yaw, s) in new[] { (12.6f, 2.8f, 30f, 2), (8.6f, 3.4f, -20f, 5), (11.4f, -1.0f, 75f, 8), (15.6f, 5.4f, 10f, 11) }) H.HangingGown(m.At(U(x, z), yaw), 2.9f, s);
            P.Stool(m.At(U(9.6f, 0.6f)));
            P.Papers(m.At(U(9.2f, 1.4f)), 0f, 623, 1.0f);
            P.Papers(m.At(U(13.2f, 6.4f)), 0f, 624, 0.9f);
            P.Locker(m.At(U(16.6f, 9.55f), 0f), 3);
            H.Sprawled(m.At(U(12.2f, 6.6f), 205f), M.GuestGown);
            m.Build("Alta_Observacion_Sala", upperStatic, labMeshes);

            var d = new PropMesh();
            H.Floor(d, M.DecalPool, U(12.0f, 6.6f), 20f, 2.0f, 1.8f);
            H.Wall(d, M.DecalHands, U(6.16f, 0.9f, 5.6f), Vector3.right, 1.3f, 1.1f);
            H.Wall(d, M.DecalClaws, U(12.0f, 1.5f, -3.84f), Vector3.forward, 1.6f, 1.4f);
            d.At(Vector3.zero);
            // Los dibujos rodean la silla: todos retratan al mismo.
            string[] ids = { "dibujo_amigo", "dibujo_puerta", "dibujo_muchos" };
            for (int i = 0; i < 11; i++) Drawing(d, ids[i % 3], U(6.16f, 0.75f + i * 7 % 4 * 0.38f, -2.9f + i * 0.52f), Vector3.right, (i * 29 % 13) - 6f);
            for (int i = 0; i < 5; i++) Drawing(d, ids[(i + 1) % 3], U(7.2f + i * 1.9f, 1.35f + i % 2 * 0.3f, 9.84f), Vector3.back, (i * 17 % 11) - 5f);
            BuildNoShadow(d, "Alta_Observacion_Manchas", upperStatic);

            var warm = new Color(1f, 0.90f, 0.72f);
            CeilingLamp("Luz_Observacion_1", U(9.6f, WallHeight, 6.4f), 0f, generator, warm, 8f, shadows: true, flicker: 0.45f);
            CeilingLamp("Luz_Observacion_2", U(10.6f, WallHeight, 0.4f), 0f, generator, warm, 8f, shadows: true);
            CeilingLamp("Luz_Observacion_3", U(16.2f, WallHeight, -1.4f), 0f, generator, warm, 6.4f, shadows: false);
            PointGlow("Brillo_Observacion", U(15.9f, 1.3f, -1.7f), new Color(0.35f, 1f, 0.6f), 1.2f, 3.6f);
            EmergencyLight("Emergencia_Observacion", U(6.18f, 2.6f, 7.6f), Vector3.right, generator);
        }

        private static void BuildUpperCorridors(MonoBehaviour generator)
        {
            var m = new PropMesh();
            H.Wheelchair(m.At(U(20.3f, 6.2f), 172f));
            P.Gurney(m.At(U(18.65f, -3.4f), 90f));
            P.Papers(m.At(U(20.4f, -11.4f)), 0f, 631, 0.8f);
            P.Papers(m.At(U(19.6f, 1.6f)), 0f, 632, 0.7f);
            H.Seated(m.At(U(20.6f, 9.82f), 0f), M.GuestGown);
            // Cruce hacia la escalera este y dirección.
            P.Crate(m.At(U(28.9f, -1.1f), 9f), 0.9f);
            P.Barrel(m.At(U(28.0f, -1.5f)), M.MetalWhite);
            H.BodyBag(m.At(U(26.8f, -1.45f), 2f), 0f);
            m.At(Vector3.zero);
            P.CableTray(m, U(21.4f, 2.95f, -13.8f), U(21.4f, 2.95f, 9.8f));
            P.Duct(m, U(18.6f, 2.92f, -13.8f), U(18.6f, 2.92f, 9.8f));
            Sign(m, "quirofano", U(19f, 2.62f, -13.83f), Vector3.forward);
            Sign(m, "direccion", U(26f, 2.62f, 2.83f), Vector3.back);
            m.Build("Alta_Pasillos", upperStatic, labMeshes);

            var d = new PropMesh();
            H.Floor(d, M.DecalPool, U(20.6f, 9.0f), 0f, 1.6f, 1.4f);
            H.Wall(d, M.DecalHands, U(20.6f, 1.5f, 9.84f), Vector3.back, 1.6f, 1.4f);
            H.Floor(d, M.DecalSmear, U(20.2f, -8.4f), 4f, 1.3f, 3.4f);
            H.Floor(d, M.DecalSmear, U(20.6f, -5.6f), 55f, 1.3f, 3.0f);
            H.Floor(d, M.DecalSmear, U(19.9f, 3.6f), -6f, 1.2f, 3.4f);
            H.Wall(d, M.DecalClaws, U(21.84f, 1.4f, -9.2f), Vector3.left, 2.2f, 1.6f);
            H.Wall(d, M.DecalSplat, U(18.16f, 1.6f, -0.6f), Vector3.right, 1.6f, 1.6f);
            H.Wall(d, M.DecalHands, U(21.84f, 1.2f, 3.6f), Vector3.left, 1.1f, 1.0f);
            H.Wall(d, M.DecalClaws, U(28.2f, 1.5f, 2.84f), Vector3.back, 1.7f, 1.4f);
            H.Floor(d, M.DecalSplat, U(27.6f, 1.2f), 45f, 1.5f, 1.5f);
            d.At(Vector3.zero);
            Drawing(d, "dibujo_amigo", U(18.16f, 1.45f, 5.4f), Vector3.right, 3f);
            Drawing(d, "dibujo_puerta", U(18.16f, 1.40f, 6.0f), Vector3.right, -5f);
            Drawing(d, "dibujo_muchos", U(21.84f, 1.5f, 5.6f), Vector3.left, 6f);
            Poster(d, "poster_rastro", U(18.16f, 1.65f, -12.2f), Vector3.right);
            BuildNoShadow(d, "Alta_Pasillos_Manchas", upperStatic);

            var cold = new Color(0.78f, 0.92f, 1f);
            for (int i = 0; i < 4; i++) CeilingLamp($"Luz_Alta_Pasillo_{i + 1}", U(20f, WallHeight, -11f + i * 6f), 0f, generator, cold, 8f, shadows: i % 2 == 0, flicker: i is 1 or 3 ? 0.55f : 0f, angle: 125f);
            CeilingLamp("Luz_Alta_Cruce", U(26f, WallHeight, 0.5f), 90f, generator, cold, 8f, shadows: true);
            EmergencyLight("Emergencia_Alta_Pasillo", U(18.18f, 2.4f, -5.6f), Vector3.right, generator);
            EmergencyLight("Emergencia_Alta_Fondo", U(21.82f, 2.4f, 8.8f), Vector3.left, generator);
            EmergencyLight("Emergencia_Alta_Cruce", U(29.82f, 2.5f, -0.6f), Vector3.left, generator);
        }

        private static void BuildNest(MonoBehaviour generator)
        {
            // Dividido en dos mitades espaciales (Este/Oeste) + manchas sin sombra para evitar malla monolítica de 331k tris.
            var m = new PropMesh();
            H.Growth(m.At(U(29.84f, -8.0f), 90f), 1.7f, 11, eggs: true);
            H.Growth(m.At(U(27.4f, -2.16f), 0f), 1.5f, 12, eggs: true);
            foreach (var (x, z, yaw, drop, s) in new[] { (27.4f, -11.6f, -60f, 0.25f, 4), (28.0f, -5.2f, -100f, 0.05f, 5) }) H.Cocoon(m.At(U(x, z), yaw), WallHeight, drop, s);
            m.Build("Alta_Nido_Este", upperStatic, labMeshes);

            m = new PropMesh();
            H.Growth(m.At(U(22.9f, -13.84f), 180f), 1.2f, 13, eggs: false);
            H.Growth(m.At(U(22.16f, -3.2f), -90f), 1.0f, 14, eggs: false);
            foreach (var (x, z, yaw, drop, s) in new[] { (24.4f, -10.6f, 20f, 0.10f, 3), (24.6f, -3.8f, 170f, 0.30f, 6) }) H.Cocoon(m.At(U(x, z), yaw), WallHeight, drop, s);
            H.Sprawled(m.At(U(26.2f, -7.0f), -25f), M.SuitDark);
            H.Seated(m.At(U(24.9f, -2.2f), 0f), M.GuestGown);
            m.Build("Alta_Nido_Oeste", upperStatic, labMeshes);

            var d = new PropMesh();
            H.Floor(d, M.DecalPool, U(26.2f, -7.0f), 60f, 2.8f, 2.6f);
            H.Floor(d, M.DecalPool, U(24.3f, -10.5f), 0f, 1.7f, 1.6f);
            H.Floor(d, M.DecalSmear, U(26.0f, -12.0f), 2f, 1.3f, 3.4f);
            H.Floor(d, M.DecalSmear, U(23.6f, -6.2f), 82f, 1.3f, 3.0f);
            H.Wall(d, M.DecalClaws, U(22.16f, 1.6f, -9.6f), Vector3.right, 2.2f, 1.8f);
            H.Wall(d, M.DecalSplat, U(28.9f, 1.7f, -13.84f), Vector3.forward, 1.9f, 1.9f);
            BuildNoShadow(d, "Alta_Nido_Manchas", upperStatic);

            PointGlow("Brillo_Nido_1", U(28.9f, 0.7f, -8.0f), new Color(1f, 0.20f, 0.10f), 2.2f, 5f);
            PointGlow("Brillo_Nido_2", U(27.2f, 0.6f, -3.2f), new Color(1f, 0.26f, 0.12f), 1.6f, 4f);
            CeilingLamp("Luz_Nido", U(25.8f, WallHeight, -8.4f), 90f, generator, new Color(1f, 0.74f, 0.60f), 5.12f, shadows: true, flicker: 0.75f);
        }

        private static void BuildDirector(MonoBehaviour generator)
        {
            var m = new PropMesh();
            P.Desk(m.At(U(26.4f, 8.0f), 180f), 2.8f);
            P.Monitor(m.At(U(27.2f, 7.85f), 0f), 0.765f, "screen_log");
            P.Papers(m.At(U(25.9f, 7.8f)), 0.765f, 641);
            P.Chair(m.At(U(26.5f, 6.6f), 20f));
            P.Shelf(m.At(U(23.6f, 9.5f)), 2.4f, 642);
            P.Shelf(m.At(U(29.5f, 5.6f), 90f), 2.4f, 643);
            P.Locker(m.At(U(22.45f, 6.0f), -90f), 3);
            P.Papers(m.At(U(25.0f, 5.2f)), 0f, 644, 1.0f);
            // Cadáver contra la pared este, separado del escáner de la pared norte (>1 m) como si no hubiera llegado a analizar la muestra.
            H.Seated(m.At(U(29.82f, 7.75f), 90f), M.SuitDark);
            H.HangingGown(m.At(U(23.2f, 3.9f), 35f), 2.9f, 21);
            Sign(m, "direccion", U(26f, 2.62f, 3.17f), Vector3.forward);
            m.Build("Alta_Direccion", upperStatic, labMeshes);

            var d = new PropMesh();
            H.Wall(d, M.DecalSplat, U(29.84f, 1.2f, 7.75f), Vector3.left, 1.4f, 1.4f);
            H.Floor(d, M.DecalPool, U(29.1f, 7.7f), 120f, 1.5f, 1.4f);
            d.At(Vector3.zero);
            for (int i = 0; i < 4; i++) Drawing(d, i % 2 == 0 ? "dibujo_amigo" : "dibujo_muchos", U(25.4f + i * 0.62f, 1.65f, 9.84f), Vector3.back, i * 3f - 4f);
            BuildNoShadow(d, "Alta_Direccion_Manchas", upperStatic);

            CeilingLamp("Luz_Direccion", U(26f, WallHeight, 6.4f), 90f, generator, new Color(1f, 0.86f, 0.66f), 9.6f, shadows: true);
            PointGlow("Brillo_Direccion", U(27.0f, 1.35f, 7.5f), new Color(0.45f, 0.95f, 1f), 1.3f, 3.6f);
        }

        // ---------------- Lo que pasó en la planta baja ----------------

        private static void BuildTraces()
        {
            // Dividido por zona espacial (en lugar de una única malla gigante de 553k tris) para que frustum/oclusión/sombras
            // solo envíen la geometría de las salas realmente visibles. Los cuerpos 3D conservan sombras activas;
            // las manchas planas sobre suelo/pared y dibujos en pared se construyen sin proyección de sombra.

            // A y B: entrada y pasillo central
            var m = new PropMesh();
            H.Sheeted(m.At(V(4.9f, 0f, -18.6f), 82f), 0.85f);
            m.Build("Rastros_AB", labStatic, labMeshes);
            var d = new PropMesh();
            H.Floor(d, M.DecalPool, V(1.6f, 0f, -16.4f), 0f, 1.7f, 1.5f);
            H.Floor(d, M.DecalSmear, V(4.6f, 0f, -22.7f), 88f, 1.2f, 3.0f);
            H.Wall(d, M.DecalHands, V(5.84f, 1.3f, -21.2f), Vector3.left, 1.2f, 1.1f);
            H.Floor(d, M.DecalSmear, V(0.35f, 0f, -5.2f), 6f, 1.2f, 3.4f);
            H.Floor(d, M.DecalSmear, V(0.1f, 0f, -2.0f), -4f, 1.2f, 3.4f);
            H.Floor(d, M.DecalSplat, V(-0.4f, 0f, 6.4f), 0f, 1.6f, 1.6f);
            H.Wall(d, M.DecalClaws, V(1.84f, 1.5f, -2.6f), Vector3.left, 2.0f, 1.5f);
            H.Wall(d, M.DecalHands, V(-1.84f, 1.3f, 6.0f), Vector3.right, 1.2f, 1.1f);
            H.Wall(d, M.DecalSplat, V(1.84f, 1.6f, 8.4f), Vector3.left, 1.5f, 1.5f);
            d.At(Vector3.zero);
            Drawing(d, "dibujo_muchos", V(1.84f, 1.45f, -11.8f), Vector3.left, 5f);
            BuildNoShadow(d, "Rastros_AB_Manchas", labStatic);

            // C: laboratorio
            m = new PropMesh();
            H.Sprawled(m.At(V(-9.6f, 0f, 8.0f), 28f), M.GuestGown);
            m.Build("Rastros_C", labStatic, labMeshes);
            d = new PropMesh();
            H.Floor(d, M.DecalPool, V(-9.4f, 0f, 8.0f), 0f, 2.1f, 1.9f);
            H.Wall(d, M.DecalClaws, V(-2.16f, 1.5f, 2.6f), Vector3.left, 1.9f, 1.5f);
            H.Floor(d, M.DecalSplat, V(-17.2f, 0f, 0.2f), 0f, 1.7f, 1.7f);
            BuildNoShadow(d, "Rastros_C_Manchas", labStatic);

            // D y E: almacén y generador
            m = new PropMesh();
            H.Seated(m.At(V(2.18f, 0f, -9.6f), -90f), M.SuitDark);
            H.BodyBag(m.At(V(3.2f, 0f, 1.4f), 88f), 0f);
            m.Build("Rastros_DE", labStatic, labMeshes);
            d = new PropMesh();
            H.Wall(d, M.DecalSmear, V(2.16f, 1.1f, -9.6f), Vector3.right, 0.9f, 1.5f);
            H.Floor(d, M.DecalPool, V(2.9f, 0f, -9.6f), 70f, 1.6f, 1.4f);
            H.Wall(d, M.DecalHands, V(7.6f, 1.2f, -1.84f), Vector3.forward, 1.2f, 1.1f);
            BuildNoShadow(d, "Rastros_DE_Manchas", labStatic);

            // F y G: contención y extracción
            m = new PropMesh();
            H.Cocoon(m.At(V(-4.6f, 0f, 15.6f), 160f), WallHeight, 0.15f, 21);
            H.BodyBag(m.At(V(7.2f, 0f, 16.8f), 88f), 0f);
            m.Build("Rastros_FG", labStatic, labMeshes);
            d = new PropMesh();
            H.Floor(d, M.DecalPool, V(-6f, 0f, 24.2f), 0f, 2.0f, 1.8f);
            H.Floor(d, M.DecalSmear, V(-5.8f, 0f, 21.4f), 4f, 1.3f, 3.4f);
            H.Wall(d, M.DecalClaws, V(5.84f, 1.4f, 22.6f), Vector3.left, 2.2f, 1.7f);
            H.Wall(d, M.DecalHands, V(13.6f, 1.3f, 25.84f), Vector3.back, 1.2f, 1.1f);
            BuildNoShadow(d, "Rastros_FG_Manchas", labStatic);

            // H: vestuarios y dormitorios
            m = new PropMesh();
            H.Seated(m.At(V(-18.4f, 0f, -15.2f), 0f), M.GuestGown);
            H.HangingGown(m.At(V(-11.2f, 0f, -12.4f), 25f), 2.9f, 31);
            H.HangingGown(m.At(V(-16.6f, 0f, -9.4f), 70f), 2.9f, 32);
            H.Wheelchair(m.At(V(-18.8f, 0f, -22.8f), 40f)); // esquina libre de Vestuarios (lejos de la escotilla al Sótano)
            m.Build("Rastros_H", labStatic, labMeshes);
            d = new PropMesh();
            H.Floor(d, M.DecalPool, V(-18.4f, 0f, -16.0f), 20f, 1.6f, 1.4f);
            H.Floor(d, M.DecalSmear, V(-9.2f, 0f, -13.4f), 5f, 1.2f, 3.0f);
            d.At(Vector3.zero);
            string[] ids = { "dibujo_amigo", "dibujo_puerta", "dibujo_muchos" };
            for (int i = 0; i < 6; i++) Drawing(d, ids[i % 3], V(-19.84f, 1.0f + i * 5 % 3 * 0.35f, -9.0f + i * 0.36f), Vector3.right, (i * 23 % 13) - 6f);
            for (int i = 0; i < 3; i++) Drawing(d, ids[i], V(-17.2f + i * 2.7f, 1.45f, -6.16f), Vector3.back, (i * 11 % 9) - 4f);
            Drawing(d, "dibujo_amigo", V(-19.84f, 1.5f, -18.4f), Vector3.right, 4f);
            BuildNoShadow(d, "Rastros_H_Manchas", labStatic);

            // I y J: bombas, archivo e invernadero
            m = new PropMesh();
            H.Growth(m.At(V(27.2f, 0f, -13.84f), 180f), 1.1f, 41, eggs: false);
            H.Cocoon(m.At(V(24.8f, 0f, 20.4f), 200f), WallHeight, 0.2f, 22);
            H.Growth(m.At(V(29.84f, 0f, 22.4f), 90f), 1.2f, 42, eggs: true);
            m.Build("Rastros_IJ", labStatic, labMeshes);
            d = new PropMesh();
            H.Wall(d, M.DecalSplat, V(29.84f, 1.6f, 3.4f), Vector3.left, 1.6f, 1.6f);
            H.Floor(d, M.DecalSmear, V(28.9f, 0f, 1.6f), 88f, 1.2f, 2.6f);
            d.At(Vector3.zero);
            Drawing(d, "dibujo_puerta", V(22.6f, 1.5f, -0.84f), Vector3.forward, -4f);
            BuildNoShadow(d, "Rastros_IJ_Manchas", labStatic);

            // K: criogenia
            m = new PropMesh();
            H.Sheeted(m.At(V(-15.4f, 0f, 17.4f), 92f), 0.85f);
            H.Sheeted(m.At(V(-13.6f, 0f, 17.2f), 86f), 0.85f);
            H.BodyBag(m.At(V(-17.2f, 0f, 22.9f), 94f), 0f);
            m.Build("Rastros_K", labStatic, labMeshes);
            d = new PropMesh();
            H.Floor(d, M.DecalSmear, V(-14.6f, 0f, 14.6f), 20f, 1.2f, 3.0f);
            BuildNoShadow(d, "Rastros_K_Manchas", labStatic);
        }

        /// <summary>Dibujo infantil pegado torcido en la pared.</summary>
        private static void Drawing(PropMesh m, string id, Vector3 position, Vector3 normal, float tilt)
        {
            var kept = m.Matrix;
            m.Matrix = Matrix4x4.TRS(position, Quaternion.AngleAxis(tilt, normal), Vector3.one);
            m.Panel(M.Image("poster_" + id), normal * 0.004f, normal, new Vector2(0.34f, 0.44f));
            m.Matrix = kept;
        }

        // ---------------- Rejillas ----------------

        /// <summary>Rejillas a ras de suelo por las que cabe la criatura. Devuelve el punto de delante de cada una.</summary>
        private static Vector3[] BuildVents()
        {
            var places = forest ? ForestVents : new (Vector3 wall, Vector3 normal)[]
            {
                (V(-5.85f, 0f, -20.3f), Vector3.right), (V(-1.85f, 0f, 5.4f), Vector3.right), (V(-5.6f, 0f, -5.85f), Vector3.forward), (V(10.35f, 0f, -13.85f), Vector3.forward),
                (V(6.6f, 0f, 9.85f), Vector3.back), (V(-19.85f, 0f, -12.6f), Vector3.right), (V(-13.0f, 0f, -23.85f), Vector3.forward), (V(23.5f, 0f, -13.85f), Vector3.forward),
                (V(23.7f, 0f, 9.85f), Vector3.back), (V(24.6f, 0f, 23.85f), Vector3.back), (V(-14.4f, 0f, 12.15f), Vector3.forward),
                (U(14.6f, -14.15f), Vector3.back), (U(6.15f, -9.0f), Vector3.right), (U(6.15f, 7.0f), Vector3.right), (U(21.85f, 5.6f), Vector3.left), (U(29.85f, -11.0f), Vector3.left),
                (U(-18.85f, -3.5f), Vector3.right), (U(-18.85f, -13.6f), Vector3.right),
            };
            var m = new PropMesh();
            var fronts = new Vector3[places.Length];
            for (int i = 0; i < places.Length; i++)
            {
                var (wall, normal) = places[i];
                Vector3 side = Vector3.Cross(Vector3.up, normal), at = wall + Vector3.up * 0.42f;
                m.Box(M.Rubber, at + normal * 0.004f, Abs(side * 0.80f + Vector3.up * 0.72f + normal * 0.012f), 0f);
                P.Vent(m, at + normal * 0.03f, normal, 0.84f, 0.76f);
                foreach (float s in new[] { -0.44f, 0.44f }) m.Box(M.MetalBare, at + side * s + normal * 0.03f, Abs(side * 0.05f + Vector3.up * 0.84f + normal * 0.06f), 0.006f);
                foreach (float y in new[] { -0.40f, 0.40f }) m.Box(M.MetalBare, at + Vector3.up * y + normal * 0.03f, Abs(side * 0.92f + Vector3.up * 0.05f + normal * 0.06f), 0.006f);
                H.Floor(m, M.DecalSplat, wall + normal * 0.55f, i * 40f, 0.9f, 0.9f);
                m.At(Vector3.zero);
                fronts[i] = wall + normal * 0.75f;
            }
            m.Build("Rejillas", labStatic, labMeshes);
            return fronts;

            static Vector3 Abs(Vector3 v) => new Vector3(Mathf.Abs(v.x), Mathf.Abs(v.y), Mathf.Abs(v.z));
        }
    }
}
