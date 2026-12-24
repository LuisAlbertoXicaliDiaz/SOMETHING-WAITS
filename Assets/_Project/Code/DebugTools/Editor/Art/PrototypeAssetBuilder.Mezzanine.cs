using SomethingWaits.World;
using UnityEngine;
using H = SomethingWaits.DebugTools.Editor.HorrorProps;
using M = SomethingWaits.DebugTools.Editor.LabMaterials;
using P = SomethingWaits.DebugTools.Editor.LabProps;

namespace SomethingWaits.DebugTools.Editor
{
    /// <summary>
    /// Ampliación de la planta alta (D-19): la sala de Muestras, junto al rellano de la escalera este, y la entreplanta
    /// metálica del Muelle, a la altura de la planta alta, con su propia escalera hasta la nave.
    /// Las dos cierran recorridos: Ala técnica → Muestras → rellano → Entreplanta → Muelle.
    /// </summary>
    public static partial class PrototypeAssetBuilder
    {
        // Muestras: x 30…36, z -14…0. El muro este va a 35,8 para no pisar la cara del muro del Muelle.
        private const float SamplesZ0 = -14f, SamplesEastX = 35.8f, SamplesNestDoorZ = -12.7f, SamplesLandingDoorX = 34.5f;
        // Entreplanta: rejilla a 4 m sobre la franja oeste del Muelle.
        private const float MezzX1 = 41.2f, MezzZ0 = -3f, MezzZ1 = 13f, MezzStairX0 = 39.6f, MezzStairX1 = 40.8f, MezzStairZ0 = -9.5f, MezzDoorZ = 1.5f, BoothX = 39.4f, BoothZ = 6.5f;

        /// <summary>Muros, suelo y techo de Muestras. Los huecos de los muros compartidos se abren en BuildUpperShell.</summary>
        private static void BuildSamplesShell(PropMesh m)
        {
            var lab = M.WallLab;
            var con = M.WallConcrete;
            m.At(V(0f, Upper, 0f));
            Wall(m, true, SamplesZ0, 30f, 36f, con, lab);
            Wall(m, false, SamplesEastX, SamplesZ0, 0f, lab, con);
            Slab(m, 30f, 36f, SamplesZ0, 0f, M.FloorTile, M.Ceiling);
        }

        private static void BuildSamples(MonoBehaviour generator)
        {
            // Dividido en Norte (encimera/escritorio/camilla) y Sur (tanques/cuerpo) + manchas sin sombra, bajo PlantaAlta_Interiores.
            var parent = upperStatic != null ? upperStatic : labStatic;
            var m = new PropMesh();
            const float top = 0.925f; // encimera de la mesa de laboratorio
            float bench = SamplesEastX - 0.75f;
            P.Bench(m.At(U(bench, -7.4f), -90f), 4.2f, sink: true);
            P.Microscope(m.At(U(bench, -8.6f), -90f), top);
            P.Glassware(m.At(U(bench, -7.2f), -90f), top, 1501);
            P.TubeRack(m.At(U(bench, -6.2f), -90f), top);
            P.Papers(m.At(U(bench, -5.8f)), top, 1502);
            P.Stool(m.At(U(bench - 1.0f, -8.2f), 30f));
            P.Stool(m.At(U(bench - 0.9f, -6.6f), 70f));
            P.Shelf(m.At(U(30.45f, -6.6f), -90f), 2.6f, 1503);
            P.Shelf(m.At(U(30.45f, -3.4f), -90f), 2.6f, 1504);
            P.Desk(m.At(U(31.4f, -1.0f), 0f), 1.8f);
            P.Monitor(m.At(U(31.0f, -0.85f), 180f), 0.765f, "screen_log");
            P.Papers(m.At(U(31.9f, -0.9f)), 0.765f, 1505);
            P.Chair(m.At(U(31.5f, -2.1f), 200f));
            P.Gurney(m.At(U(32.8f, -4.4f), 75f));
            H.BodyBag(m.At(U(32.8f, -4.4f), 75f), 0.74f);
            Sign(m, "muestras", U(32.8f, 2.55f, 0.17f), Vector3.forward);
            m.Build("Alta_Muestras_Norte", parent, labMeshes);

            m = new PropMesh();
            // Tanques de especímenes contra el muro sur; uno reventado.
            // Al este de la puerta del ala técnica (z -13,3…-12,1), para no taparla.
            P.SpecimenTank(m.At(U(32.9f, -12.9f)), broken: false);
            P.SpecimenTank(m.At(U(33.95f, -12.9f)), broken: true, figure: false);
            P.SpecimenTank(m.At(U(35.0f, -12.9f)), broken: false, figure: false);
            H.Sprawled(m.At(U(33.6f, -9.0f), -60f), M.SuitDark);
            P.Papers(m.At(U(34.0f, -10.4f)), 0f, 1506, 1.1f);
            m.Build("Alta_Muestras_Sur", parent, labMeshes);

            var d = new PropMesh();
            H.Floor(d, M.DecalPool, U(33.8f, -11.6f), 20f, 2.2f, 1.8f);
            H.Floor(d, M.DecalSmear, U(32.4f, -9.6f), 160f, 1.2f, 3.0f);
            H.Wall(d, M.DecalClaws, U(30.16f, 1.5f, -9.2f), Vector3.right, 1.6f, 1.4f);
            H.Wall(d, M.DecalHands, U(SamplesEastX - 0.16f, 1.3f, -11.8f), Vector3.left, 1.1f, 1.0f);
            BuildNoShadow(d, "Alta_Muestras_Manchas", parent);

            var cold = new Color(0.82f, 0.94f, 1f);
            CeilingLamp("Luz_Muestras_1", U(33f, WallHeight, -3.6f), 90f, generator, cold, 6.4f, shadows: true);
            CeilingLamp("Luz_Muestras_2", U(33f, WallHeight, -10.4f), 90f, generator, cold, 5.2f, shadows: false, flicker: 0.6f);
            PointGlow("Brillo_Muestras", U(33.4f, 0.9f, -12.4f), new Color(0.45f, 1f, 0.70f), 1.1f, 3.4f);
            Hide("Taquilla_Muestras", HidingKind.Locker, U(SamplesEastX - 0.5f, -2.4f), 90f);
        }

        private static void BuildMezzanine(MonoBehaviour generator)
        {
            var m = new PropMesh();
            float cx = (DockX0 + MezzX1) * 0.5f, cz = (MezzZ0 + MezzZ1) * 0.5f, deck = Upper;

            // ---- Estructura: rejilla, vigas y pilares ----
            m.Solid(M.Grate, V(cx, deck - 0.05f, cz), V(MezzX1 - DockX0, 0.1f, MezzZ1 - MezzZ0), 0.004f);
            for (float z = MezzZ0 + 0.1f; z <= MezzZ1; z += 4f)
                m.Box(M.MetalDark, V(cx, deck - 0.22f, z), V(MezzX1 - DockX0, 0.24f, 0.14f), 0.006f);
            m.Box(M.MetalYellow, V(MezzX1 - 0.07f, deck - 0.22f, cz), V(0.14f, 0.26f, MezzZ1 - MezzZ0), 0.006f);
            foreach (float z in new[] { MezzZ0 + 0.15f, 1.0f, 5.0f, 9.0f, MezzZ1 - 0.15f })
                m.Solid(M.MetalYellow, V(MezzX1 - 0.15f, (deck - 0.1f) * 0.5f, z), V(0.2f, deck - 0.1f, 0.2f), 0.01f);

            // Barandilla (con colisión: nadie cae ni salta a las estanterías).
            Railing(V(MezzX1 - 0.04f, deck, MezzZ0), V(MezzX1 - 0.04f, deck, MezzZ1));
            Railing(V(DockX0 + 0.1f, deck, MezzZ1 - 0.04f), V(MezzX1, deck, MezzZ1 - 0.04f));
            // Se abre donde desemboca el conducto del Quirófano.
            Railing(V(DockX0 + 0.1f, deck, MezzZ0 + 0.04f), V(DuctDockX - DuctOuter - 0.04f, deck, MezzZ0 + 0.04f));
            Railing(V(DuctDockX + DuctOuter + 0.04f, deck, MezzZ0 + 0.04f), V(MezzStairX0, deck, MezzZ0 + 0.04f));
            Railing(V(MezzStairX1, deck, MezzZ0 + 0.04f), V(MezzX1, deck, MezzZ0 + 0.04f));

            // ---- Escalera hasta la nave: peldaños macizos y una rampa invisible para pisar ----
            const int steps = 20;
            float run = MezzZ0 - MezzStairZ0, tread = run / steps, rise = deck / steps, sx = (MezzStairX0 + MezzStairX1) * 0.5f, sw = MezzStairX1 - MezzStairX0;
            for (int i = 0; i < steps; i++)
            {
                float h = (i + 1) * rise, z = MezzStairZ0 + (i + 0.5f) * tread;
                m.Box(M.MetalDark, V(sx, h * 0.5f, z), V(sw, h, tread), 0.004f);
                m.Box(M.MetalYellow, V(sx, h + 0.002f, z - tread * 0.5f + 0.025f), V(sw - 0.08f, 0.006f, 0.04f), 0.001f);
            }
            Vector3 from = V(sx, 0f, MezzStairZ0 - tread), to = V(sx, deck, MezzZ0 - tread);
            var slope = Quaternion.LookRotation(to - from);
            m.Collider((from + to) * 0.5f - slope * Vector3.up * 0.12f, V(sw, 0.24f, Vector3.Distance(from, to)), slope);
            // El último peldaño es llano: sin él queda un hueco hasta la rejilla que la navegación no cruza.
            m.Collider(V(sx, deck - 0.12f, MezzZ0 - tread * 0.5f), V(sw, 0.24f, tread + 0.1f));
            // Debajo, macizo: ni se pasa por abajo ni la navegación cuenta con ese hueco.
            for (int i = 0; i < 4; i++)
            {
                float z1 = MezzZ0 - i * run * 0.25f, z0 = z1 - run * 0.25f, h = deck * (z0 - MezzStairZ0) / run - 0.08f;
                if (h > 0.2f) m.Collider(V(sx, h * 0.5f, (z0 + z1) * 0.5f), V(sw, h, z1 - z0));
            }
            foreach (float x in new[] { MezzStairX0 + 0.04f, MezzStairX1 - 0.04f })
                m.Pipe(M.MetalYellow, 0.024f, V(x, 0.95f, MezzStairZ0 - 0.1f), V(x, deck + 0.95f, MezzZ0 - 0.05f));

            // ---- Caseta del encargado: cristal, en el extremo norte ----
            m.At(V(0f, deck, 0f));
            GlassWall(m, true, BoothZ, DockX0, BoothX);
            GlassWall(m, false, BoothX, BoothZ, MezzZ1, new Opening(9.6f, 1.0f));
            m.At(Vector3.zero);
            P.Desk(m.At(U(37.6f, 12.4f), 180f), 2.4f);
            P.Monitor(m.At(U(37.2f, 12.55f), 0f), 0.765f, "screen_access");
            P.Papers(m.At(U(38.3f, 12.5f)), 0.765f, 1511);
            P.Chair(m.At(U(37.7f, 11.3f), 15f));
            P.Shelf(m.At(U(38.0f, BoothZ + 0.45f), 180f), 2.2f, 1512);
            P.Papers(m.At(U(38.6f, 9.0f)), 0f, 1513, 0.7f);

            // ---- Zona abierta: género apilado, el arcón de herramientas y alguien que no llegó a bajar ----
            var random = new System.Random(1515);
            // La puerta del rellano (x 36, z 0,9…2,1) y el paso hasta la escalera quedan libres.
            foreach (var (x, z) in new[] { (38.75f, -2.25f), (38.3f, 4.9f) })
            {
                m.At(Vector3.zero);
                Pallet(m, U(x, z));
                P.Crate(m.At(U(x, z), x * 13f + z), 0.8f, 0.14f);
                if (random.NextDouble() > 0.4) P.Crate(m.At(U(x + 0.05f, z - 0.05f), z * 11f), 0.6f, 0.94f);
            }
            P.Locker(m.At(U(DockX0 + 0.45f, 3.8f), -90f), 2);
            P.Rack(m.At(U(DockX0 + 0.45f, 5.4f), -90f), 1514);
            H.Sprawled(m.At(U(39.6f, 2.8f), 120f), M.SuitDark);
            H.Floor(m, M.DecalPool, U(39.4f, 3.2f), 40f, 1.8f, 1.6f);
            H.Floor(m, M.DecalSmear, U(40.2f, -1.0f), 5f, 1.0f, 3.2f);
            P.Papers(m.At(U(40.1f, 6.0f)), 0f, 1516, 0.8f);
            m.At(Vector3.zero);
            Sign(m, "entreplanta", U(35.83f, 2.55f, 2.9f), Vector3.left);
            m.Build("Muelle_Entreplanta", dockStatic != null ? dockStatic : labStatic, labMeshes);

            var warm = new Color(1f, 0.84f, 0.62f);
            CeilingLamp("Luz_Entreplanta", V(39f, DockHeight - 0.9f, 1.5f), 0f, generator, warm, 9f, shadows: true, range: 9f);
            CeilingLamp("Luz_Caseta_Entreplanta", V(37.7f, DockHeight - 0.9f, 10f), 0f, generator, new Color(0.9f, 0.95f, 1f), 6f, shadows: false, flicker: 0.45f);
            CeilingLamp("Luz_Bajo_Entreplanta", V(38.6f, deck - 0.3f, 4.5f), 90f, generator, warm, 5f, shadows: false);
            Hide("Taquilla_Entreplanta", HidingKind.Locker, U(DockX0 + 0.5f, 11.0f), -90f);

            void Railing(Vector3 a, Vector3 b)
            {
                var dir = b - a;
                float length = dir.magnitude;
                if (length < 0.05f) return;
                dir /= length;
                var up = Vector3.up;
                m.Pipe(M.MetalYellow, 0.025f, a + up * 1.05f, b + up * 1.05f);
                m.Pipe(M.MetalYellow, 0.018f, a + up * 0.55f, b + up * 0.55f);
                m.Box(M.MetalYellow, (a + b) * 0.5f + up * 0.06f, new Vector3(Mathf.Abs(dir.x) * length + 0.04f, 0.12f, Mathf.Abs(dir.z) * length + 0.04f), 0.004f);
                int posts = Mathf.Max(1, Mathf.CeilToInt(length / 1.8f));
                for (int i = 0; i <= posts; i++)
                {
                    var p = Vector3.Lerp(a, b, i / (float)posts);
                    m.Cylinder(M.MetalYellow, p, p + up * 1.07f, 0.026f, 10, 0f);
                }
                m.Collider((a + b) * 0.5f + up * 0.6f, new Vector3(Mathf.Abs(dir.x) * length + 0.06f, 1.2f, Mathf.Abs(dir.z) * length + 0.06f));
            }
        }
    }
}
