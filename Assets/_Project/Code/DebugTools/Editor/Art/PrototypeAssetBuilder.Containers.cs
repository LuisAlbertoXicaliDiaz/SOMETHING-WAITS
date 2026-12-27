using System.Collections.Generic;
using System.Linq;
using SomethingWaits.Inventory;
using SomethingWaits.World;
using UnityEditor;
using UnityEngine;
using M = SomethingWaits.DebugTools.Editor.LabMaterials;
using R = SomethingWaits.World.MissionItemRole;

namespace SomethingWaits.DebugTools.Editor
{
    /// <summary>
    /// Muebles que se abren (D-20, usuario 2026-12-17): taquillas, armarios, nevera, cuadros eléctricos, jaula,
    /// cajas de carga y cajas fuertes. Cada uno guarda un sitio del reparto dentro; las tarjetas de color, el vial,
    /// el segundo fusible y (en Difícil) la tarjeta negra solo aparecen dentro de uno. Cada mueble se coloca solo:
    /// busca cerca del punto indicado un hueco con pared detrás, sitio delante para abrirlo y lejos de puertas,
    /// escondites y notas.
    /// </summary>
    public static partial class PrototypeAssetBuilder
    {
        private enum Furniture { Locker, LowCabinet, Reagents, Fridge, Panel, Cage, Safe, Crate, Wardrobe, Cupboard, Trunk, Stump, Backpack, Cooler, TackleBox, WoodBox, BearLocker, Beehive }
        private enum LockBy { None, Blue, Green, Yellow, BoltCutter, Crowbar, Code }

        private readonly struct ContainerSpec
        {
            public readonly string Name, Zone;
            public readonly Furniture Kind;
            public readonly LockBy Lock;
            public readonly Vector3 Hint;
            /// <summary>Con giro, va justo ahí; sin él, busca una pared libre cerca.</summary>
            public readonly float? Yaw;
            public bool Outside => Zone == OutdoorZone;
            public ContainerSpec(string name, Furniture kind, LockBy lockBy, string zone, Vector3 hint, float? yaw = null)
            {
                Name = name; Kind = kind; Lock = lockBy; Zone = zone; Hint = hint; Yaw = yaw;
            }
        }

        private static readonly List<(ContainerSpec spec, NetworkContainer container)> builtContainers = new();

        private static ContainerSpec[] LabContainers() => forest ? ForestContainers() : new[]
        {
            // Planta baja: libres para empezar a buscar.
            new ContainerSpec("Armario_Seguridad", Furniture.LowCabinet, LockBy.None, "Seguridad", V(-4.6f, 0f, -15.0f)),
            new ContainerSpec("Vitrina_Laboratorio", Furniture.Reagents, LockBy.None, "Laboratorio", V(-19.4f, 0f, -2.0f)),
            new ContainerSpec("Vitrina_Azul_Laboratorio", Furniture.Reagents, LockBy.Blue, "Laboratorio", V(-12.0f, 0f, 4.6f)),
            new ContainerSpec("Armario_Almacen", Furniture.LowCabinet, LockBy.None, "Almacen", V(5.8f, 0f, -2.5f)),
            new ContainerSpec("Caja_Almacen", Furniture.Crate, LockBy.Crowbar, "Almacen", V(15.2f, 0f, -6.0f)),
            new ContainerSpec("Taquilla_Taller", Furniture.Locker, LockBy.None, "Taller", V(12.6f, 0f, -20.6f)),
            new ContainerSpec("Cuadro_Taller", Furniture.Panel, LockBy.Yellow, "Taller", V(21.6f, 0f, -17.0f)),
            new ContainerSpec("Taquilla_Vestuarios", Furniture.Locker, LockBy.None, "Vestuarios", V(-12.0f, 0f, -23.4f)),
            new ContainerSpec("Taquilla_Encargado", Furniture.Locker, LockBy.Green, "Dormitorios", V(-19.5f, 0f, -10.0f)),
            new ContainerSpec("Cuadro_Bombas", Furniture.Panel, LockBy.Yellow, "Bombas", V(29.6f, 0f, -4.0f)),
            new ContainerSpec("Armario_Archivo", Furniture.LowCabinet, LockBy.None, "Archivo", V(20.0f, 0f, 9.5f)),
            new ContainerSpec("Armario_Invernadero", Furniture.LowCabinet, LockBy.None, "Invernadero", V(29.4f, 0f, 12.0f)),
            new ContainerSpec("CajaFuerte_Despacho", Furniture.Safe, LockBy.Code, "Despacho", V(-19.4f, 0f, 11.4f)),
            new ContainerSpec("Nevera_Criogenia", Furniture.Fridge, LockBy.None, "Criogenia", V(-12.6f, 0f, 22.0f)),

            // Muelle: jaula con cadena, cajas que se fuerzan y la oficina del encargado (tarjeta verde).
            new ContainerSpec("Jaula_Muelle", Furniture.Cage, LockBy.BoltCutter, "Muelle", V(64.6f, 0f, -20.0f)),
            new ContainerSpec("Caja_Muelle_Norte", Furniture.Crate, LockBy.Crowbar, "Muelle", V(60.0f, 0f, 20.8f)),
            new ContainerSpec("Caja_Muelle_Sur", Furniture.Crate, LockBy.None, "Muelle", V(50.0f, 0f, -30.8f)),
            new ContainerSpec("Taquilla_Muelle", Furniture.Locker, LockBy.None, "Muelle", V(46.0f, 0f, -31.4f)),
            new ContainerSpec("Armario_Muelle", Furniture.LowCabinet, LockBy.None, "Muelle", V(65.5f, 0f, 2.0f)),
            new ContainerSpec("CajaFuerte_Oficina_Muelle", Furniture.Safe, LockBy.Code, "OficinaMuelle", V(36.4f, 0f, 21.0f)),
            new ContainerSpec("Taquilla_Oficina_Muelle", Furniture.Locker, LockBy.None, "OficinaMuelle", V(38.6f, 0f, 21.4f)),

            // Bioterio: más utilidad para Pinzas, Palanca y Tarjeta azul, más muebles libres.
            new ContainerSpec("Jaula_Bioterio", Furniture.Cage, LockBy.BoltCutter, "Bioterio", V(20.6f, 0f, 33.0f)),
            new ContainerSpec("Caja_Bioterio", Furniture.Crate, LockBy.Crowbar, "Bioterio", V(11.0f, 0f, 61.0f)),
            new ContainerSpec("Armario_Bioterio_Lavado", Furniture.LowCabinet, LockBy.None, "Bioterio", V(27.0f, 0f, 45.4f)),
            new ContainerSpec("Taquilla_Cuidador_Cont", Furniture.Locker, LockBy.None, "Bioterio", V(-13.4f, 0f, 55.0f)),
            new ContainerSpec("Vitrina_Quirofano_Vet", Furniture.Reagents, LockBy.Blue, "Bioterio", V(31.5f, 0f, 61.4f)),

            // Sótano inundado (planta -1): más utilidad para Pinzas, Palanca, Tarjeta verde y Amarilla.
            new ContainerSpec("Caja_Sotano_Taller", Furniture.Crate, LockBy.Crowbar, "Sotano", B(-14.5f, -21.5f)),
            new ContainerSpec("Armario_Sotano_Taller", Furniture.LowCabinet, LockBy.None, "Sotano", B(-19.4f, -15.5f)),
            new ContainerSpec("Taquilla_Sotano_Archivo", Furniture.Locker, LockBy.Green, "Sotano", B(-19.4f, 9.0f)),
            new ContainerSpec("Cuadro_Sotano_Electrico", Furniture.Panel, LockBy.Yellow, "Sotano", B(15.2f, 0.30f, -18.5f)),
            new ContainerSpec("Jaula_Sotano_Cuadros", Furniture.Cage, LockBy.BoltCutter, "Sotano", B(28.5f, 0.30f, -22.5f)),

            // Planta alta.
            new ContainerSpec("Armario_Recepcion", Furniture.LowCabinet, LockBy.None, "Recepcion", U(19.5f, -23.4f)),
            new ContainerSpec("Vitrina_Quirofano", Furniture.Reagents, LockBy.None, "Quirofano", U(29.5f, -18.0f)),
            new ContainerSpec("Taquilla_Deposito", Furniture.Locker, LockBy.None, "Deposito", U(6.6f, -12.0f)),
            new ContainerSpec("Armario_Celdas", Furniture.LowCabinet, LockBy.None, "Celdas", U(-4.5f, -5.0f)),
            new ContainerSpec("Taquilla_Terapia_Pacientes", Furniture.Locker, LockBy.None, "Terapia", U(-4.4f, -14.0f)),
            new ContainerSpec("Vitrina_Terapia", Furniture.Reagents, LockBy.Blue, "Terapia", U(-18.6f, -11.0f)),
            new ContainerSpec("Armario_Archivo_Medico", Furniture.LowCabinet, LockBy.None, "ArchivoMedico", U(-0.5f, -16.4f)),
            new ContainerSpec("Taquilla_Observacion", Furniture.Locker, LockBy.None, "Observacion", U(17.5f, 8.0f)),
            new ContainerSpec("Cuadro_Subestacion", Furniture.Panel, LockBy.Yellow, "Subestacion", U(-3.6f, 8.0f)),
            new ContainerSpec("Nevera_Muestras", Furniture.Fridge, LockBy.None, "Muestras", U(30.5f, -10.0f)),
            new ContainerSpec("Vitrina_Muestras", Furniture.Reagents, LockBy.None, "Muestras", U(35.5f, -6.5f)),
            new ContainerSpec("Caja_Entreplanta", Furniture.Crate, LockBy.None, "Entreplanta", U(38.0f, -2.0f)),
            new ContainerSpec("Cuadro_Caseta", Furniture.Panel, LockBy.Yellow, "CasetaEntreplanta", U(36.2f, 8.6f)),
        };

        /// <summary>Ancho, alto, fondo; y altura a la que va (los cuadros cuelgan de la pared).</summary>
        private static (Vector3 size, float mount) FurnitureSize(Furniture kind) => kind switch
        {
            Furniture.Locker => (V(0.56f, 1.86f, 0.52f), 0f),
            Furniture.LowCabinet => (V(0.86f, 0.92f, 0.52f), 0f),
            Furniture.Reagents => (V(0.92f, 1.90f, 0.44f), 0f),
            Furniture.Fridge => (V(0.72f, 1.74f, 0.66f), 0f),
            Furniture.Panel => (V(0.62f, 0.78f, 0.24f), 0.95f),
            Furniture.Cage => (V(1.30f, 2.00f, 1.10f), 0f),
            Furniture.Safe => (V(0.62f, 0.70f, 0.58f), 0f),
            Furniture.Wardrobe => (V(0.78f, 1.88f, 0.54f), 0f),
            Furniture.Cupboard => (V(0.88f, 0.92f, 0.50f), 0f),
            Furniture.Trunk => (V(0.98f, 0.52f, 0.70f), 0f),
            Furniture.Stump => (V(0.92f, 0.58f, 0.92f), 0f),
            Furniture.Backpack => (V(0.48f, 0.60f, 0.38f), 0f),
            Furniture.Cooler => (V(0.74f, 0.44f, 0.46f), 0f),
            Furniture.TackleBox => (V(0.60f, 0.30f, 0.40f), 0f),
            Furniture.WoodBox => (V(1.24f, 0.82f, 0.77f), 0f),
            Furniture.BearLocker => (V(0.94f, 1.12f, 0.72f), 0f),
            Furniture.Beehive => (V(0.54f, 0.98f, 0.54f), 0f),
            _ => (V(1.10f, 0.74f, 0.80f), 0f),
        };

        private static R FurnitureRoles(Furniture kind)
        {
            var cards = R.ColorKeycards | R.RedKeycard;
            var badge = forest ? R.Credential : R.None; // en el laboratorio la credencial solo está en la celda de Dogdi
            return kind switch
            {
                Furniture.Locker => cards | R.BoltCutter | R.Screwdriver | badge | R.CodeNote | R.Battery | R.BlackKeycard,
                Furniture.LowCabinet => cards | R.BoltCutter | R.Screwdriver | R.Crank | badge | R.CodeNote | R.Battery | R.BlackKeycard,
                Furniture.Wardrobe => cards | R.BoltCutter | R.Screwdriver | badge | R.CodeNote | R.Battery | R.BlackKeycard,
                Furniture.Cupboard => cards | R.BoltCutter | R.Screwdriver | R.Crank | badge | R.CodeNote | R.Battery | R.BlackKeycard,
                Furniture.Trunk or Furniture.WoodBox or Furniture.BearLocker => cards | R.BoltCutter | R.Crank | R.Crowbar | R.Screwdriver | R.CodeNote | R.Battery,
                Furniture.Stump or Furniture.Backpack or Furniture.Cooler or Furniture.TackleBox or Furniture.Beehive => cards | R.Screwdriver | R.CodeNote | R.Battery,
                Furniture.Reagents => cards | R.CodeNote | R.Battery | badge | R.BlackKeycard,
                Furniture.Fridge => R.Vial,
                Furniture.Panel => R.Fuse,
                Furniture.Cage => cards | R.Crank | R.Crowbar | R.Screwdriver | R.Battery | R.CodeNote,
                Furniture.Safe => R.BlackKeycard | R.Battery,
                _ => cards | R.BoltCutter | R.Crank | R.Crowbar | R.Screwdriver | R.Battery,
            };
        }

        private static string FurnitureSurface(Furniture kind) => kind switch
        {
            Furniture.Fridge => ItemScatter.SurfaceFridge,
            Furniture.Panel => ItemScatter.SurfacePanel,
            Furniture.Safe => ItemScatter.SurfaceSafe,
            _ => $"{ItemScatter.SurfaceContainer}/{kind}",
        };

        private static MissionAccessFlags LockAccess(LockBy l) => l switch
        {
            LockBy.Blue => MissionAccessFlags.BlueKeycard,
            LockBy.Green => MissionAccessFlags.GreenKeycard,
            LockBy.Yellow => MissionAccessFlags.YellowKeycard,
            LockBy.BoltCutter => MissionAccessFlags.BoltCutter,
            LockBy.Crowbar => MissionAccessFlags.Crowbar,
            LockBy.Code => MissionAccessFlags.SafeCode,
            _ => MissionAccessFlags.None,
        };

        private static void BuildContainers(Vector3[] vents)
        {
            builtContainers.Clear();
            Physics.SyncTransforms();
            var zones = WithOutdoors(LabScatterZones());
            var doors = Object.FindObjectsByType<NetworkDoor>().Select(d => Bounds(d.gameObject).center).ToList();
            var hides = Object.FindObjectsByType<HidingSpot>().Select(h => h.transform.position).ToList();
            if (!forest) hides.AddRange(UpperDuctMouths);
            hides.AddRange(vents); // las salidas de los conductos, despejadas: por ahí entra y sale la criatura
            var notes = Object.FindObjectsByType<Transform>().Where(t => t.name.StartsWith("Nota_")).Select(t => t.position).ToList();
            var reservedBodies = HorrorProps.ReservedBodies;
            var parent = new GameObject("Contenedores").transform;
            parent.SetParent(labDynamic, false);
            var probes = BuildProbes(); // la forma que se ve: muchos decorados no tienen colisión

            foreach (var spec in LabContainers())
            {
                if (!zones.TryGetValue(spec.Zone, out var zone))
                {
                    Debug.LogError($"[PrototypeAssetBuilder] {spec.Name}: no existe la zona {spec.Zone}");
                    continue;
                }
                Vector3 at;
                float yaw;
                if (spec.Yaw is float set)
                {
                    at = spec.Hint;
                    yaw = set;
                    if (spec.Outside && !FindOutdoorSpot(spec, ref at)) { Debug.LogWarning($"[PrototypeAssetBuilder] Sin hueco para {spec.Name} al aire libre"); continue; }
                }
                else if (!FindFurnitureSpot(spec, zone, doors, hides, notes, reservedBodies, out at, out yaw)
                    && !FindFurnitureSpot(spec, zone, doors, hides, notes, reservedBodies, out at, out yaw, 18f)) // si cerca no cabe, en cualquier pared de la sala
                {
                    Debug.LogWarning($"[PrototypeAssetBuilder] Sin hueco para {spec.Name} en {spec.Zone}");
                    continue;
                }
                var container = BuildContainer(spec, at, yaw);
                Debug.Log($"[PrototypeAssetBuilder] Mueble {spec.Name} en ({at.x:0.0}, {at.y:0.0}, {at.z:0.0}) giro {yaw:0} · a {Flat(at - spec.Hint):0.0} m del sitio pensado");
                container.transform.SetParent(parent, true);
                builtContainers.Add((spec, container));
                Physics.SyncTransforms();
                if (!spec.Outside) WarnIfCrossed(spec, at, yaw);
            }
            Object.DestroyImmediate(probes.gameObject);
        }

        /// <summary>Avisa si algún triángulo del decorado entra en el mueble. Encogido 3 cm: la pared de detrás y el suelo no cuentan.</summary>
        private static void WarnIfCrossed(ContainerSpec spec, Vector3 at, float yaw)
        {
            var (size, mount) = FurnitureSize(spec.Kind);
            var center = at + Vector3.up * (mount + size.y * 0.5f);
            foreach (var hit in Physics.OverlapBox(center, size * 0.5f - Vector3.one * 0.03f, Quaternion.Euler(0f, yaw, 0f), 1 << ProbeLayer, QueryTriggerInteraction.Ignore))
                Debug.LogWarning($"[PrototypeAssetBuilder] {spec.Name} se cruza con {hit.name}");
        }

        private static Bounds Bounds(GameObject go)
        {
            var renderers = go.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0) return new Bounds(go.transform.position, Vector3.zero);
            var b = renderers[0].bounds;
            foreach (var r in renderers) b.Encapsulate(r.bounds);
            return b;
        }

        private static bool FindFurnitureSpot(ContainerSpec spec, ScatterZone zone, List<Vector3> doors, List<Vector3> hides, List<Vector3> notes, IReadOnlyList<ReservedFootprint> reservedBodies, out Vector3 at, out float yaw, float range = 5f)
        {
            const int mask = ~((1 << ProbeLayer) | (1 << 1)); // ni sondas ni cristales finos
            var (size, mount) = FurnitureSize(spec.Kind);
            float floor = zone.Floor, best = float.MaxValue, reach = Mathf.Max(size.x, size.z) * 0.5f;
            var halfFootprint = new Vector2(size.x * 0.5f, size.z * 0.5f);
            var frontHalf = new Vector2(size.x * 0.5f + 0.05f, 0.45f);
            at = default;
            yaw = 0f;
            for (float dx = -range; dx <= range; dx += 0.1f)
                for (float dz = -range; dz <= range; dz += 0.1f)
                {
                    var p = new Vector3(spec.Hint.x + dx, floor, spec.Hint.z + dz);
                    if (!zone.Area.Contains(new Vector2(p.x, p.z)) || Carved(zone.Name, p.x, p.z)) continue;
                    float score = dx * dx + dz * dz;
                    if (score >= best) continue;
                    if (doors.Any(d => Mathf.Abs(d.y - floor - 1f) < 1.6f && Flat(d - p) < 1.9f + reach)) continue;
                    if (hides.Any(h => Mathf.Abs(h.y - floor) < 1.5f && Flat(h - p) < 1.1f + reach)) continue;
                    if (notes.Any(n => Mathf.Abs(n.y - floor - 1.4f) < 1.2f && Flat(n - p) < 0.6f + reach)) continue;
                    if (builtContainers.Any(c => Flat(c.container.transform.position - p) < 0.3f + reach + Mathf.Max(FurnitureSize(c.spec.Kind).size.x, FurnitureSize(c.spec.Kind).size.z) * 0.5f)) continue;
                    for (int turn = 0; turn < 4; turn++)
                    {
                        float candidateYaw = turn * 90f;
                        if (ReservedFootprint.OverlapsAny(reservedBodies, p, halfFootprint, candidateYaw, margin: 0.25f)) continue;
                        var rot = Quaternion.Euler(0f, candidateYaw, 0f);
                        Vector3 fwd = rot * Vector3.forward, right = rot * Vector3.right;
                        var center = p + Vector3.up * (mount + size.y * 0.5f + 0.02f);
                        if (Physics.CheckBox(center, size * 0.5f - Vector3.one * 0.02f, rot, mask, QueryTriggerInteraction.Ignore)) continue;
                        // Pared detrás, en todo el ancho (ni a medias delante de un hueco de puerta).
                        bool wall = true;
                        foreach (float side in new[] { -0.42f, 0f, 0.42f })
                        {
                            var from = center + right * (size.x * side);
                            if (!Physics.Raycast(from, -fwd, out var hit, size.z * 0.5f + 0.1f, mask, QueryTriggerInteraction.Ignore) || Mathf.Abs(hit.normal.y) > 0.2f
                                || !IsWall(hit.collider)) { wall = false; break; }
                        }
                        if (!wall) continue;
                        // Sitio delante para abrirlo y estar de pie.
                        var frontFlat = p + fwd * (size.z * 0.5f + 0.5f);
                        if (ReservedFootprint.OverlapsAny(reservedBodies, frontFlat, frontHalf, candidateYaw, margin: 0.05f)) continue;
                        var front = frontFlat + Vector3.up * 1.0f;
                        if (Physics.CheckBox(front, new Vector3(size.x * 0.5f + 0.05f, 0.9f, 0.45f), rot, mask, QueryTriggerInteraction.Ignore)) continue;
                        // Apoya en el suelo.
                        if (mount <= 0f && (!Physics.Raycast(p + Vector3.up * 0.3f, Vector3.down, out var ground, 0.5f, mask, QueryTriggerInteraction.Ignore) || Mathf.Abs(ground.point.y - floor) > 0.03f)) continue;
                        best = score;
                        at = p;
                        yaw = candidateYaw;
                        break;
                    }
                }
            return best < float.MaxValue;
        }

        private static float Flat(Vector3 v) => new Vector2(v.x, v.z).magnitude;

        /// <summary>Un muro de verdad (alto y largo), no el costado de un depósito o de una estantería.</summary>
        private static bool IsWall(Collider c)
        {
            var b = c.bounds.size;
            return b.y > 2.4f && Mathf.Max(b.x, b.z) > 1.8f && Mathf.Min(b.x, b.z) < 0.6f;
        }

        private static NetworkContainer BuildContainer(ContainerSpec spec, Vector3 at, float yaw)
        {
            var (size, mount) = FurnitureSize(spec.Kind);
            float w = size.x, h = size.y, d = size.z;
            var root = Interactive(spec.Name, at + Vector3.up * mount, yaw, out var audio);
            var body = new PropMesh();
            var leaf = new PropMesh();
            var hinge = new GameObject("Hinge").transform;
            hinge.SetParent(root.transform, false);
            Vector3 inside;
            var axis = Vector3.up;
            float open = -105f, t = 0.03f;
            var noise = StimulusType.DoorSlow;
            int sound = 0;
            bool staysOpen = false;
            Material paint = spec.Lock switch
            {
                LockBy.Blue => M.MetalBlue,
                LockBy.Green => M.MetalGreen,
                LockBy.Yellow => M.MetalYellow,
                _ => null,
            };

            void Carcass(Material mat, bool shelf)
            {
                body.Solid(mat, V(0f, h - t * 0.5f, 0f), V(w, t, d), 0.006f);
                body.Solid(mat, V(0f, t * 0.5f, 0f), V(w, t, d), 0.006f);
                body.Solid(mat, V(-w * 0.5f + t * 0.5f, h * 0.5f, 0f), V(t, h, d), 0.006f);
                body.Solid(mat, V(w * 0.5f - t * 0.5f, h * 0.5f, 0f), V(t, h, d), 0.006f);
                body.Solid(mat, V(0f, h * 0.5f, -d * 0.5f + t * 0.5f), V(w, h, t), 0.006f);
                body.Box(M.MetalDark, V(0f, h * 0.5f, -d * 0.5f + t + 0.002f), V(w - 2f * t, h - 2f * t, 0.004f), 0f);
                if (shelf) body.Solid(mat, V(0f, 0.98f, 0f), V(w - 2f * t, 0.02f, d - t), 0.002f);
            }

            // Hoja de puerta lateral: bisagra a la izquierda (vista de frente), la hoja va hacia +x.
            void SideDoor(Material mat, bool glass)
            {
                hinge.localPosition = V(-w * 0.5f, 0f, d * 0.5f + 0.012f);
                if (glass)
                {
                    // Marco y cristal: lo de dentro se ve, pero no se coge sin abrir.
                    leaf.Box(mat, V(0.035f, h * 0.5f, 0f), V(0.07f, h, 0.024f), 0.004f);
                    leaf.Box(mat, V(w - 0.035f, h * 0.5f, 0f), V(0.07f, h, 0.024f), 0.004f);
                    leaf.Box(mat, V(w * 0.5f, 0.06f, 0f), V(w, 0.12f, 0.024f), 0.004f);
                    leaf.Box(mat, V(w * 0.5f, h - 0.05f, 0f), V(w, 0.10f, 0.024f), 0.004f);
                    leaf.Box(mat, V(w * 0.5f, 0.99f, 0f), V(w, 0.04f, 0.024f), 0.004f);
                    leaf.Box(M.Glass, V(w * 0.5f, h * 0.5f, 0f), V(w - 0.14f, h - 0.2f, 0.006f), 0f);
                    leaf.Collider(V(w * 0.5f, h * 0.5f, 0f), V(w, h, 0.024f));
                }
                else leaf.Solid(mat, V(w * 0.5f, h * 0.5f, 0f), V(w, h - 0.01f, 0.024f), 0.004f);
                leaf.Box(M.MetalBare, V(w - 0.06f, Mathf.Min(1.05f, h * 0.55f), 0.03f), V(0.03f, 0.18f, 0.03f), 0.006f);
            }

            switch (spec.Kind)
            {
                case Furniture.Locker:
                {
                    var mat = paint ?? M.MetalGrey;
                    Carcass(mat, shelf: true);
                    SideDoor(mat, glass: false);
                    for (int i = 0; i < 4; i++)
                        leaf.Box(M.MetalDark, V(w * 0.5f, h - 0.18f - i * 0.04f, 0.013f), V(w * 0.55f, 0.012f, 0.004f), 0f);
                    leaf.Box(M.Paper, V(w * 0.5f, h - 0.42f, 0.013f), V(0.12f, 0.05f, 0.002f), 0f);
                    inside = V(0f, 1.0f, 0f);
                    break;
                }
                case Furniture.LowCabinet:
                {
                    var mat = paint ?? M.MetalWhite;
                    Carcass(mat, shelf: false);
                    body.Box(M.Rubber, V(0f, h + 0.004f, 0f), V(w + 0.02f, 0.008f, d + 0.02f), 0.002f);
                    SideDoor(mat, glass: false);
                    inside = V(0f, t + 0.004f, 0f);
                    break;
                }
                case Furniture.Reagents:
                {
                    var mat = paint ?? M.MetalWhite;
                    Carcass(mat, shelf: true);
                    body.Solid(mat, V(0f, 1.45f, 0f), V(w - 2f * t, 0.02f, d - t), 0.002f);
                    for (int i = 0; i < 5; i++) // frascos en la balda de arriba
                    {
                        float bx = -w * 0.5f + 0.12f + i * (w - 0.24f) / 4f, bh = 0.10f + (i % 3) * 0.04f;
                        body.Cylinder(i % 2 == 0 ? M.GlassGreen : M.Glass, V(bx, 1.46f, -0.04f), V(bx, 1.46f + bh, -0.04f), 0.035f, 12);
                        body.Cylinder(M.Rubber, V(bx, 1.46f + bh, -0.04f), V(bx, 1.48f + bh, -0.04f), 0.02f, 10);
                    }
                    SideDoor(mat, glass: true);
                    body.Box(M.MetalRed, V(0f, h - 0.12f, d * 0.5f + 0.005f), V(0.22f, 0.06f, 0.004f), 0f); // aviso de reactivos
                    inside = V(0f, 0.99f, 0f);
                    break;
                }
                case Furniture.Fridge:
                {
                    Carcass(M.MetalWhite, shelf: true);
                    body.Box(M.GlowCyan, V(0f, h - 0.06f, 0f), V(w * 0.5f, 0.012f, 0.04f), 0f);
                    body.Box(M.Glass, V(0f, 1.36f, 0f), V(w - 2f * t, 0.01f, d - t - 0.02f), 0f);
                    for (int i = 0; i < 4; i++) // tubos de muestras viejos en la rejilla de arriba
                        body.Cylinder(M.GlassGreen, V(-0.2f + i * 0.13f, 1.37f, 0.05f), V(-0.2f + i * 0.13f, 1.48f, 0.05f), 0.014f, 10);
                    SideDoor(M.MetalWhite, glass: false);
                    leaf.Box(M.MetalBare, V(w - 0.06f, h * 0.6f, 0.03f), V(0.03f, 0.5f, 0.03f), 0.006f);
                    leaf.Box(M.GlowGreen, V(0.15f, h - 0.15f, 0.014f), V(0.06f, 0.02f, 0.004f), 0f);
                    inside = V(0f, 0.99f, 0f);
                    noise = StimulusType.DoorSlow;
                    break;
                }
                case Furniture.Panel:
                {
                    var mat = paint ?? M.MetalGrey;
                    Carcass(M.MetalGrey, shelf: false);
                    body.Box(M.Copper, V(-0.12f, h * 0.6f, -d * 0.5f + 0.06f), V(0.04f, h * 0.6f, 0.04f), 0.004f);
                    body.Box(M.Copper, V(0.12f, h * 0.6f, -d * 0.5f + 0.06f), V(0.04f, h * 0.6f, 0.04f), 0.004f);
                    body.Box(M.MetalDark, V(0f, h * 0.75f, -d * 0.5f + 0.05f), V(w - 0.12f, 0.1f, 0.06f), 0.004f);
                    body.Pipe(M.Rubber, 0.022f, V(0.18f, h, -0.04f), V(0.18f, h + 0.6f, -0.04f));
                    SideDoor(mat, glass: false);
                    leaf.Box(M.Hazard, V(w * 0.5f, h * 0.78f, 0.013f), V(0.18f, 0.16f, 0.003f), 0f);
                    inside = V(0f, t + 0.004f, 0f);
                    noise = StimulusType.Switch;
                    break;
                }
                case Furniture.Cage:
                {
                    float bar = 0.018f;
                    for (float x = -w * 0.5f; x <= w * 0.5f + 0.01f; x += 0.13f)
                        body.Box(M.MetalBare, V(x, h * 0.5f, -d * 0.5f), V(bar, h, bar), 0f);
                    foreach (float s in new[] { -1f, 1f })
                        for (float z = -d * 0.5f; z <= d * 0.5f + 0.01f; z += 0.13f)
                            body.Box(M.MetalBare, V(s * w * 0.5f, h * 0.5f, z), V(bar, h, bar), 0f);
                    foreach (float y in new[] { 0.05f, h * 0.5f, h - 0.02f })
                    {
                        body.Box(M.MetalDark, V(0f, y, -d * 0.5f), V(w, 0.04f, 0.04f), 0.004f);
                        foreach (float s in new[] { -1f, 1f }) body.Box(M.MetalDark, V(s * w * 0.5f, y, 0f), V(0.04f, 0.04f, d), 0.004f);
                    }
                    body.Box(M.MetalDark, V(0f, h, 0f), V(w, 0.03f, d), 0.004f);
                    body.Collider(V(0f, h * 0.5f, -d * 0.5f), V(w, h, 0.04f));
                    foreach (float s in new[] { -1f, 1f }) body.Collider(V(s * w * 0.5f, h * 0.5f, 0f), V(0.04f, h, d));
                    body.Collider(V(0f, h, 0f), V(w, 0.04f, d));
                    body.Box(M.Cardboard, V(0.25f, 0.2f, -0.2f), V(0.5f, 0.4f, 0.4f), 0.01f); // trastos dentro
                    hinge.localPosition = V(-w * 0.5f, 0f, d * 0.5f);
                    for (float x = 0.06f; x < w; x += 0.13f) leaf.Box(M.MetalBare, V(x, h * 0.5f, 0f), V(bar, h - 0.06f, bar), 0f);
                    foreach (float y in new[] { 0.06f, h * 0.5f, h - 0.06f }) leaf.Box(M.MetalDark, V(w * 0.5f, y, 0f), V(w, 0.04f, 0.04f), 0.004f);
                    leaf.Collider(V(w * 0.5f, h * 0.5f, 0f), V(w, h - 0.04f, 0.04f));
                    inside = V(-0.25f, 0.004f, 0.3f); // junto a la puerta: se alcanza sin entrar
                    open = -100f;
                    noise = StimulusType.DoorFast;
                    staysOpen = true;
                    break;
                }
                case Furniture.Safe:
                    Carcass(M.SafeEnamel, shelf: false);
                    SafeBody(body, w, h, d, t);
                    hinge.localPosition = V(-w * 0.5f, 0f, d * 0.5f + 0.02f);
                    SafeDoor(leaf, w, h);
                    inside = V(0f, t + 0.004f, d * 0.5f - 0.13f); // junto a la puerta: la caja es baja
                    noise = StimulusType.Switch;
                    sound = 2;
                    open = -100f;
                    break;
                case Furniture.Wardrobe:
                case Furniture.Cupboard:
                case Furniture.BearLocker:
                    inside = CampCabinet(spec.Kind, body, leaf, hinge, paint, w, h, d);
                    break;
                case Furniture.Trunk:
                case Furniture.Stump:
                case Furniture.Backpack:
                case Furniture.Cooler:
                case Furniture.TackleBox:
                case Furniture.WoodBox:
                case Furniture.Beehive:
                    inside = CampChest(spec.Kind, body, leaf, hinge, w, h, d);
                    axis = Vector3.right;
                    open = LidGap(spec.Kind) > 0f ? -90f : -100f; // las que van contra la pared, a plomo
                    sound = 1;
                    break;
                default: // Caja de carga: la tapa se levanta
                {
                    var mat = spec.Lock == LockBy.Crowbar ? M.CratePanel : M.MetalTeal;
                    Carcass(mat, shelf: false);
                    body.Box(M.MetalBare, V(0f, h * 0.5f, d * 0.5f - 0.01f), V(w, 0.06f, 0.02f), 0.004f);
                    // La de la caja cerrada no tiene techo propio: lo hace la tapa.
                    hinge.localPosition = V(0f, h, -d * 0.5f);
                    leaf.Solid(mat, V(0f, 0.02f, d * 0.5f), V(w + 0.02f, 0.04f, d + 0.02f), 0.006f);
                    leaf.Box(M.Hazard, V(0f, 0.042f, d * 0.5f), V(w * 0.6f, 0.002f, 0.12f), 0f);
                    axis = Vector3.right;
                    open = forest ? -88f : -100f; // las paredes del bosque son de tabla fina
                    inside = V(0f, t + 0.004f, 0f);
                    noise = spec.Lock == LockBy.Crowbar ? StimulusType.StructureHit : StimulusType.DoorFast;
                    sound = 1;
                    staysOpen = spec.Lock == LockBy.Crowbar;
                    break;
                }
            }

            if (spec.Kind == Furniture.Crate)
            {
                // Sin techo: quitar el de la carcasa (la tapa cierra).
                body = new PropMesh();
                var mat = spec.Lock == LockBy.Crowbar ? M.CratePanel : M.MetalTeal;
                body.Solid(mat, V(0f, t * 0.5f, 0f), V(w, t, d), 0.006f);
                foreach (float s in new[] { -1f, 1f })
                {
                    body.Solid(mat, V(s * (w * 0.5f - t * 0.5f), h * 0.5f, 0f), V(t, h, d), 0.006f);
                    body.Solid(mat, V(0f, h * 0.5f, s * (d * 0.5f - t * 0.5f)), V(w, h, t), 0.006f);
                    body.Box(M.MetalBare, V(s * (w * 0.5f + 0.005f), h * 0.5f, 0f), V(0.012f, h, 0.06f), 0.003f);
                }
                if (spec.Lock == LockBy.Crowbar)
                {
                    foreach (float s in new[] { -0.3f, 0.3f }) // tablas clavadas por encima
                    {
                        leaf.Box(M.WoodWorn, V(s * w, 0.06f, d * 0.5f), V(0.12f, 0.04f, d + 0.06f), 0.006f);
                        foreach (float nz in new[] { 0.05f, d - 0.05f })
                            foreach (float nx in new[] { -0.03f, 0.03f })
                                leaf.Cylinder(M.MetalRust, V(s * w + nx, 0.079f, nz), V(s * w + nx, 0.084f, nz), 0.007f, 8);
                    }
                    // Listones de refuerzo en las esquinas y arriba y abajo, como las cajas de carga del decorado.
                    foreach (float sx in new[] { -1f, 1f })
                        foreach (float sz in new[] { -1f, 1f })
                            body.Box(M.WoodWorn, V(sx * (w * 0.5f - 0.03f), h * 0.5f, sz * (d * 0.5f + 0.004f)), V(0.07f, h, 0.022f), 0.004f);
                    foreach (float sz in new[] { -1f, 1f })
                        foreach (float y in new[] { 0.035f, h - 0.035f })
                            body.Box(M.WoodWorn, V(0f, y, sz * (d * 0.5f + 0.003f)), V(w - 0.13f, 0.06f, 0.018f), 0.004f);
                }
            }

            // Lector de color, cadena o candado: lo que lo cierra se ve.
            var lockedParts = new List<GameObject>();
            var unlockedParts = new List<GameObject>();
            if (spec.Lock is LockBy.Blue or LockBy.Green or LockBy.Yellow)
            {
                var glow = spec.Lock == LockBy.Blue ? M.GlowBlue : spec.Lock == LockBy.Green ? M.GlowGreen : M.GlowAmber;
                float ry = Mathf.Min(1.1f, h * 0.6f);
                leaf.Box(M.MetalDark, V(w - 0.1f, ry + 0.16f, 0.02f), V(0.07f, 0.11f, 0.016f), 0.004f);
                leaf.Box(glow, V(w - 0.1f, ry + 0.18f, 0.029f), V(0.05f, 0.012f, 0.002f), 0f);
                var red = new PropMesh();
                red.Box(M.GlowRed, V(w - 0.1f, ry + 0.135f, 0.03f), V(0.012f, 0.012f, 0.003f), 0f);
                lockedParts.Add(red.Build("Piloto_Cerrado", hinge, labMeshes, isStatic: false));
                var green = new PropMesh();
                green.Box(M.GlowGreen, V(w - 0.1f, ry + 0.135f, 0.03f), V(0.012f, 0.012f, 0.003f), 0f);
                unlockedParts.Add(green.Build("Piloto_Abierto", hinge, labMeshes, isStatic: false));
            }
            else if (spec.Lock == LockBy.BoltCutter)
            {
                var chain = new PropMesh();
                for (int i = 0; i < 9; i++)
                {
                    float y = h * 0.5f - 0.2f + i * 0.045f;
                    chain.Box(M.MetalBare, V(w - 0.02f, y, 0.02f), V(0.05f, 0.03f, 0.008f), 0.004f, Quaternion.Euler(0f, i % 2 == 0 ? 0f : 90f, 0f));
                }
                chain.Box(M.MetalYellow, V(w - 0.02f, h * 0.5f - 0.27f, 0.03f), V(0.07f, 0.08f, 0.03f), 0.008f);
                chain.Cylinder(M.Chrome, V(w - 0.045f, h * 0.5f - 0.23f, 0.03f), V(w + 0.005f, h * 0.5f - 0.23f, 0.03f), 0.008f, 8);
                lockedParts.Add(chain.Build("Cadena", hinge, labMeshes, isStatic: false));
            }

            if (spec.Kind == Furniture.Safe)
            {
                lockedParts.Add(SafeDisplay(M.GlowAmber, w, h).Build("Pantalla_Cerrada", hinge, labMeshes, isStatic: false));
                unlockedParts.Add(SafeDisplay(M.GlowGreen, w, h).Build("Pantalla_Abierta", hinge, labMeshes, isStatic: false));
            }

            body.Fill(root, labMeshes);
            var leafGo = new GameObject("Leaf");
            leafGo.transform.SetParent(hinge, false);
            leaf.Fill(leafGo, labMeshes);

            var container = root.AddComponent<NetworkContainer>();
            SetRef(container, "audioSource", audio);
            SetRef(container, "hinge", hinge);
            SetString(container, "noun", Noun(spec.Kind));
            SetProperty(container, "hingeAxis", p => p.vector3Value = axis);
            SetProperty(container, "insideLocal", p => p.vector3Value = inside);
            SetProperty(container, "bodySize", p => p.vector3Value = size);
            SetFloat(container, "openAngle", open);
            SetBool(container, "startLocked", spec.Lock != LockBy.None);
            SetInt(container, "openStimulus", (int)noise);
            SetInt(container, "sound", sound);
            SetBool(container, "staysOpen", staysOpen);

            switch (spec.Lock)
            {
                case LockBy.Blue: WithLock(container, blueKeyItem, consume: false); break;
                case LockBy.Green: WithLock(container, greenKeyItem, consume: false); break;
                case LockBy.Yellow: WithLock(container, yellowKeyItem, consume: false); break;
                case LockBy.BoltCutter: WithLock(container, boltCutterItem, consume: false); break;
                case LockBy.Crowbar: WithLock(container, crowbarItem, consume: false); break;
                case LockBy.Code: root.AddComponent<CodeLock>(); break;
            }
            if (spec.Kind == Furniture.Safe)
            {
                var wheel = root.AddComponent<SafeWheel>();
                SetRef(wheel, "safe", container);
                SetRef(wheel, "wheel", SafeHandwheel().Build("Volante", hinge, labMeshes, V(w * 0.70f, h * 0.60f, 0.046f), isStatic: false).transform);
            }
            if (lockedParts.Count + unlockedParts.Count > 0)
            {
                var visual = root.AddComponent<LockedVisual>();
                SetRef(visual, "owner", container);
                SetArray(visual, "whileLocked", lockedParts.ToArray());
                SetArray(visual, "whileUnlocked", unlockedParts.ToArray());
            }
            return container;
        }

        private static string Noun(Furniture kind) => kind switch
        {
            Furniture.Locker => "taquilla",
            Furniture.LowCabinet => "armario",
            Furniture.Reagents => "vitrina",
            Furniture.Fridge => "nevera",
            Furniture.Panel => "cuadro eléctrico",
            Furniture.Cage => "jaula",
            Furniture.Safe => "caja fuerte",
            Furniture.Wardrobe => "ropero",
            Furniture.Cupboard => "alacena",
            Furniture.Trunk => "baúl",
            Furniture.Stump => "tocón hueco",
            Furniture.Backpack => "mochila",
            Furniture.Cooler => "hielera",
            Furniture.TackleBox => "caja de pesca",
            Furniture.WoodBox => "leñera",
            Furniture.BearLocker => "despensa contra osos",
            Furniture.Beehive => "colmena",
            _ => "caja",
        };

        /// <summary>Un sitio del reparto dentro de cada mueble construido.</summary>
        private static IEnumerable<ItemScatter.Spot> ContainerSpots(IReadOnlyDictionary<string, ScatterZone> zones)
        {
            var free = R.ColorKeycards | R.BoltCutter | R.Crank | R.CodeNote;
            foreach (var (spec, container) in builtContainers)
            {
                if (container == null || !zones.TryGetValue(spec.Zone, out var zone)) continue;
                var roles = FurnitureRoles(spec.Kind);
                if (spec.Kind is not (Furniture.Fridge or Furniture.Panel or Furniture.Safe)) roles &= zone.AllowedRoles | free;
                if (roles == R.None) continue;
                yield return new ItemScatter.Spot
                {
                    Position = container.Inside,
                    Zone = zone.Name,
                    Locked = zone.Locked || spec.Lock != LockBy.None,
                    NearGenerator = false,
                    Id = spec.Name,
                    Floor = zone.FloorIndex,
                    Surface = FurnitureSurface(spec.Kind),
                    RequiredAccess = zone.RequiredAccess | LockAccess(spec.Lock),
                    AllowedRoles = roles,
                };
            }
        }

        // ---------------- Puertas de color, cadena, persiana y escáner (D-20) ----------------

        private const float ShutterZ = 1.5f, ShutterWidth = 1.6f, ShutterHeight = 2.3f;

        private static void BuildD20Doors()
        {
            // Azul: la sala de Muestras, por el rellano y por el Nido.
            WithLock(LabDoor("Puerta_Alta_Muestras_Rellano", U(SamplesLandingDoorX - 0.6f, 0f), 0f, 1.2f, 100f, locked: true, paint: M.MetalBlue, light: M.GlowBlue), blueKeyItem, consume: false);
            WithLock(LabDoor("Puerta_Alta_Muestras_Nido", U(30f, SamplesNestDoorZ - 0.6f), -90f, 1.2f, 100f, locked: true, paint: M.MetalBlue, light: M.GlowBlue), blueKeyItem, consume: false);
            // Verde: la oficina del Muelle y la caseta del encargado en la entreplanta.
            WithLock(LabDoor("Puerta_Oficina_Muelle", V(40.9f, 0f, 14f), 0f, 1.2f, -100f, locked: true, paint: M.MetalGreen, light: M.GlowGreen), greenKeyItem, consume: false);
            WithLock(LabDoor("Puerta_Alta_Caseta_Entreplanta", U(BoothX, 9.1f), -90f, 1.0f, 100f, locked: true, paint: M.MetalGreen, light: M.GlowGreen), greenKeyItem, consume: false);
            // Persiana de la escalera este al Muelle: atajo con manivela.
            WithLock(Shutter("Persiana_Escalera_Este-Muelle", V(36f, 0f, ShutterZ - ShutterWidth * 0.5f)), crankItem, consume: false);
        }

        /// <summary>Puerta con cadena y candado: se corta con las pinzas y la cadena desaparece.</summary>
        private static void ChainedDoor(NetworkDoor door)
        {
            WithLock(door, boltCutterItem, consume: false);
            var hinge = door.transform.Find("Hinge");
            float w = door.DoorSize.x > 0.5f ? door.DoorSize.x : 1.2f;
            float xLeft = w - 0.44f, xRight = w - 0.02f, xMid = (xLeft + xRight) * 0.5f;
            var chain = new PropMesh();
            // Cadena de eslabones metálicos huecos en doble tramo + soporte atornillado + candado detallado, por ambas caras.
            foreach (float side in new[] { -1f, 1f })
            {
                float z = side * 0.068f;
                // Placa de anclaje atornillada junto al marco y grapa junto al tirador.
                chain.Box(M.MetalDark, V(xRight + 0.01f, 1.08f, z * 0.85f), V(0.065f, 0.20f, 0.018f), 0.004f);
                chain.Cylinder(M.MetalBare, V(xRight + 0.01f, 1.15f, z * 0.95f), V(xRight + 0.01f, 1.15f, z * 1.18f), 0.010f, 8);
                chain.Cylinder(M.MetalBare, V(xRight + 0.01f, 1.01f, z * 0.95f), V(xRight + 0.01f, 1.01f, z * 1.18f), 0.010f, 8);
                chain.Box(M.MetalDark, V(xLeft - 0.02f, 1.08f, z * 0.85f), V(0.055f, 0.14f, 0.018f), 0.004f);

                // Dos tramos de cadena con catenaria: uno tenso superior y otro colgante inferior.
                foreach (var (yBase, sag, links) in new[] { (1.13f, 0.055f, 9), (1.03f, 0.125f, 10) })
                {
                    for (int i = 0; i < links; i++)
                    {
                        float t = i / (float)(links - 1);
                        float x = Mathf.Lerp(xLeft, xRight, t);
                        float y = yBase - Mathf.Sin(t * Mathf.PI) * sag;
                        float slope = -Mathf.Cos(t * Mathf.PI) * sag * Mathf.PI / (xRight - xLeft);
                        float angleZ = Mathf.Atan(slope) * Mathf.Rad2Deg;
                        bool edgeOn = i % 2 == 1;
                        var mat = i % 3 == 0 ? M.MetalRust : M.MetalDark;
                        AddChainLink(chain, mat, V(x, y, z * 1.06f), angleZ, edgeOn);
                    }
                }

                // Candado metálico pesado con arco curvo en U, banda de refuerzo y bocallave.
                float pz = z * 1.32f;
                float py = 0.83f;
                // Arco en U del candado.
                chain.Cylinder(M.Chrome, V(xMid - 0.024f, py + 0.045f, pz), V(xMid - 0.024f, py + 0.105f, pz), 0.0085f, 8);
                chain.Cylinder(M.Chrome, V(xMid + 0.024f, py + 0.045f, pz), V(xMid + 0.024f, py + 0.105f, pz), 0.0085f, 8);
                chain.Cylinder(M.Chrome, V(xMid - 0.024f, py + 0.105f, pz), V(xMid, py + 0.122f, pz), 0.0085f, 8);
                chain.Cylinder(M.Chrome, V(xMid, py + 0.122f, pz), V(xMid + 0.024f, py + 0.105f, pz), 0.0085f, 8);
                // Cuerpo biselado del candado + cincho oscuro + bocallave.
                chain.Box(M.MetalYellow, V(xMid, py, pz), V(0.088f, 0.100f, 0.034f), 0.010f);
                chain.Box(M.MetalDark, V(xMid, py + 0.015f, pz), V(0.092f, 0.022f, 0.036f), 0.003f);
                chain.Box(M.MetalDark, V(xMid, py - 0.018f, pz + side * 0.018f), V(0.014f, 0.028f, 0.004f), 0f);
            }
            var go = chain.Build("Cadena", hinge, labMeshes, isStatic: false);
            var visual = door.gameObject.AddComponent<LockedVisual>();
            SetRef(visual, "owner", door);
            SetArray(visual, "whileLocked", new Object[] { go });
        }

        /// <summary>Eslabón ovalado hueco (4 barras finas) para que la cadena parezca real y no un bloque macizo.</summary>
        private static void AddChainLink(PropMesh m, Material mat, Vector3 center, float angleZ, bool edgeOn)
        {
            const float rx = 0.026f, ry = 0.014f, t = 0.0065f;
            var rot = Quaternion.Euler(edgeOn ? 78f : 12f, 0f, angleZ);
            Vector3 P(float x, float y) => center + rot * new Vector3(x, y, 0f);
            m.Cylinder(mat, P(-rx, ry), P(rx, ry), t, 6);
            m.Cylinder(mat, P(-rx, -ry), P(rx, -ry), t, 6);
            m.Cylinder(mat, P(-rx, -ry), P(-rx, ry), t, 6);
            m.Cylinder(mat, P(rx, -ry), P(rx, ry), t, 6);
        }

        /// <summary>Persiana metálica enrollable: pivote arriba, se recoge en el tambor al abrir. Lenta y ruidosa.</summary>
        private static NetworkDoor Shutter(string name, Vector3 corner)
        {
            // Con giro -90 la x local corre a lo largo del muro (+z del mundo).
            var root = Interactive(name, corner, -90f, out var audio);
            var hinge = new GameObject("Hinge").transform;
            hinge.SetParent(root.transform, false);
            hinge.localPosition = V(0f, ShutterHeight, 0f);
            var m = new PropMesh();
            float w = ShutterWidth - 0.04f, h = ShutterHeight;
            m.Solid(M.MetalGrey, V(w * 0.5f + 0.02f, -h * 0.5f, 0f), V(w, h - 0.02f, 0.05f), 0.004f);
            for (float y = -h + 0.08f; y < -0.05f; y += 0.09f)
                foreach (float s in new[] { -1f, 1f })
                    m.Box(M.MetalBare, V(w * 0.5f + 0.02f, y, s * 0.027f), V(w, 0.03f, 0.006f), 0.002f);
            m.Box(M.Hazard, V(w * 0.5f + 0.02f, -h + 0.06f, 0f), V(w, 0.1f, 0.062f), 0.004f);
            foreach (float s in new[] { -1f, 1f }) m.Box(M.MetalDark, V(w * 0.5f + 0.02f, -h + 0.22f, s * 0.034f), V(0.22f, 0.05f, 0.02f), 0.006f); // asa
            var leaf = new GameObject("Leaf");
            leaf.transform.SetParent(hinge, false);
            m.Fill(leaf, labMeshes);
            // Tambor y guías (fijos).
            var frame = new PropMesh();
            frame.Cylinder(M.MetalDark, V(0f, h + 0.18f, -0.16f), V(ShutterWidth, h + 0.18f, -0.16f), 0.16f, 18);
            foreach (float x in new[] { 0.0f, ShutterWidth })
                frame.Box(M.MetalYellow, V(x, h * 0.5f, -0.07f), V(0.06f, h, 0.08f), 0.004f);
            foreach (float s in new[] { -1f, 1f }) // eje de la manivela, en las dos caras
            {
                frame.Box(M.MetalDark, V(ShutterWidth + 0.25f, 1.15f, s * 0.11f), V(0.16f, 0.22f, 0.06f), 0.01f);
                frame.Box(M.Hazard, V(ShutterWidth + 0.25f, 1.32f, s * 0.11f), V(0.16f, 0.06f, 0.05f), 0.004f);
                frame.Cylinder(M.Chrome, V(ShutterWidth + 0.25f, 1.15f, s * 0.14f), V(ShutterWidth + 0.25f, 1.15f, s * 0.19f), 0.02f, 8);
            }
            frame.Build("Tambor", root.transform, labMeshes, isStatic: false);

            var door = root.AddComponent<NetworkDoor>();
            SetRef(door, "hinge", hinge);
            SetRef(door, "audioSource", audio);
            SetBool(door, "startLocked", true);
            SetBool(door, "rollUp", true);
            SetString(door, "noun", "persiana");
            SetInt(door, "moveStimulus", (int)StimulusType.Machinery);
            SetFloat(door, "swingSeconds", 2.6f);
            SetFloat(door, "slowSwingSeconds", 4.5f);
            SetVector2(door, "doorSize", new Vector2(ShutterWidth, ShutterHeight));
            return door;
        }

        /// <summary>Escáner de muestras de Dirección: sin el vial analizado, el ascensor no responde.</summary>
        private static NetworkScanner BuildScanner(MonoBehaviour upstream)
        {
            Vector3 hint = forest ? V(8.6f, 0f, 9.5f) : U(28.35f, 9.58f);
            var spec = new ContainerSpec("Escaner_Muestras", Furniture.LowCabinet, LockBy.None, "Direccion", hint);
            var zone = LabScatterZones().First(z => z.Name == "Direccion");
            var doors = Object.FindObjectsByType<NetworkDoor>().Select(d => Bounds(d.gameObject).center).ToList();
            var hides = Object.FindObjectsByType<HidingSpot>().Select(h => h.transform.position).ToList();
            var notes = Object.FindObjectsByType<Transform>().Where(t => t.name.StartsWith("Nota_")).Select(t => t.position).ToList();
            Physics.SyncTransforms();
            if (!FindFurnitureSpot(spec, zone, doors, hides, notes, HorrorProps.ReservedBodies, out var at, out float yaw))
            {
                Debug.LogWarning("[PrototypeAssetBuilder] Sin hueco para el escáner en Dirección: va junto a la pared norte.");
                at = hint;
                yaw = 180f;
            }
            var root = Interactive("Escaner_Muestras", at, yaw, out var audio);
            var m = new PropMesh();
            m.Solid(M.MetalWhite, V(0f, 0.45f, 0f), V(0.8f, 0.9f, 0.5f), 0.02f);
            m.Box(M.MetalDark, V(0f, 0.92f, 0f), V(0.82f, 0.04f, 0.52f), 0.01f);
            m.Box(M.MetalWhite, V(0f, 1.1f, -0.12f), V(0.7f, 0.36f, 0.22f), 0.02f, Quaternion.Euler(-20f, 0f, 0f));
            m.Box(M.Visor, V(0f, 1.12f, -0.005f), V(0.5f, 0.24f, 0.01f), 0.004f, Quaternion.Euler(-20f, 0f, 0f));
            m.Cylinder(M.MetalDark, V(0.26f, 0.94f, 0.12f), V(0.26f, 1.04f, 0.12f), 0.045f, 16); // ranura del vial
            m.Cylinder(M.Rubber, V(0.26f, 1.04f, 0.12f), V(0.26f, 1.05f, 0.12f), 0.03f, 14);
            m.Box(M.Hazard, V(0f, 0.6f, 0.252f), V(0.5f, 0.08f, 0.004f), 0f);
            m.Box(M.MetalGrey, V(-0.2f, 0.96f, 0.14f), V(0.24f, 0.04f, 0.14f), 0.01f);
            m.Fill(root, labMeshes);
            var screen = new PropMesh();
            screen.Box(M.GlowAmber, V(0f, 1.125f, 0.0f), V(0.44f, 0.2f, 0.006f), 0f, Quaternion.Euler(-20f, 0f, 0f));
            var screenGo = screen.Build("Pantalla", root.transform, labMeshes, isStatic: false);
            var vial = new PropMesh();
            vial.Cylinder(M.Glass, V(0.26f, 1.0f, 0.12f), V(0.26f, 1.13f, 0.12f), 0.017f, 12);
            vial.Cylinder(M.GlowGreen, V(0.26f, 1.01f, 0.12f), V(0.26f, 1.09f, 0.12f), 0.013f, 12);
            var vialGo = vial.Build("Vial", root.transform, labMeshes, isStatic: false);
            vialGo.SetActive(false);
            PointLight(root.transform, V(0f, 1.3f, 0.35f), new Color(0.4f, 1f, 0.6f), 0.6f, 2.2f);

            var scanner = root.AddComponent<NetworkScanner>();
            SetRef(scanner, "audioSource", audio);
            SetRef(scanner, "upstream", upstream);
            SetRef(scanner, "vialVisual", vialGo);
            SetRef(scanner, "screen", screenGo.GetComponent<Renderer>());
            SetRef(scanner, "settings", GetOrCreate<SampleVialSettings>("Assets/_Project/Data/Items/SampleVialSettings.asset"));
            WithLock(scanner, vialItem, consume: true);
            return scanner;
        }
    }
}
