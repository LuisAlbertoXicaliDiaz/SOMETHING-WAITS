using System.Collections.Generic;
using System.Linq;
using SomethingWaits.Inventory;
using SomethingWaits.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;

namespace SomethingWaits.DebugTools.Editor
{
    /// <summary>
    /// Calcula los sitios donde pueden aparecer los objetos de la misión variable y baterías: superficies de muebles
    /// y rincones del suelo donde el objeto apoya entero, se ve de pie desde al lado y se llega andando.
    /// Declara zona, piso, superficie, acceso requerido y roles admitidos para la validación anti-bloqueo del host.
    /// </summary>
    public static partial class PrototypeAssetBuilder
    {
        private const int ProbeLayer = 31;
        public const string MissionLayoutConfigPath = "Assets/_Project/Data/World/MissionLayoutConfig_Lab01.asset";

        private readonly struct ScatterZone
        {
            public readonly string Name;
            public readonly Rect Area;
            public readonly float Floor;
            public readonly int FloorIndex;
            public readonly bool Locked, Easy;
            public readonly MissionAccessFlags RequiredAccess;
            public readonly MissionItemRole AllowedRoles;

            public ScatterZone(
                string name,
                float x0,
                float x1,
                float z0,
                float z1,
                float floor = 0f,
                bool locked = false,
                bool easy = false,
                MissionAccessFlags requiredAccess = MissionAccessFlags.None,
                MissionItemRole allowedRoles = MissionItemRole.Battery)
            {
                Name = name;
                Area = Rect.MinMaxRect(x0, z0, x1, z1);
                Floor = floor;
                FloorIndex = floor > 1f ? 1 : floor < -1f ? -1 : 0;
                Locked = locked || requiredAccess != MissionAccessFlags.None;
                Easy = easy;
                RequiredAccess = requiredAccess;
                AllowedRoles = allowedRoles;
            }
        }

        private static ScatterZone[] LabScatterZones()
        {
            if (forest) return ForestZones();
            var t0Roles = MissionItemRole.RedKeycard | MissionItemRole.AnyTool | MissionItemRole.BoltCutter | MissionItemRole.Battery;
            var t1SecurityRoles = MissionItemRole.AnyTool | MissionItemRole.BlackKeycard | MissionItemRole.Battery;
            var t1ToolRoles = MissionItemRole.BlackKeycard | MissionItemRole.Battery; // la credencial, solo en la celda de Dogdi
            var finalRoles = MissionItemRole.Fuse | MissionItemRole.Battery;

            // Extracción no: sin energía no se puede entrar. Contención y Criogenia, sí (usuario, 2027-01-01).
            return new[]
            {
                // Planta baja - Tier 0
                new ScatterZone("Seguridad", -5.8f, 5.8f, -20.8f, -14.2f, easy: true, requiredAccess: MissionAccessFlags.None, allowedRoles: t0Roles),
                new ScatterZone("Pasillo", -1.8f, 1.8f, -13.8f, 13.8f, requiredAccess: MissionAccessFlags.None, allowedRoles: MissionItemRole.Battery),
                new ScatterZone("Laboratorio", -19.8f, -2.2f, -5.8f, 4.8f, requiredAccess: MissionAccessFlags.None, allowedRoles: t0Roles),
                new ScatterZone("Almacen", 2.2f, 15.8f, -13.8f, -2.2f, requiredAccess: MissionAccessFlags.None, allowedRoles: t0Roles),
                new ScatterZone("Generador", 2.2f, 15.8f, -1.8f, 9.8f, easy: true, requiredAccess: MissionAccessFlags.None, allowedRoles: MissionItemRole.Battery),
                new ScatterZone("Taller", 12.2f, 21.8f, -21.8f, -14.2f, requiredAccess: MissionAccessFlags.None, allowedRoles: t0Roles),
                new ScatterZone("Vestuarios", -19.8f, -6.2f, -23.8f, -15.2f, requiredAccess: MissionAccessFlags.None, allowedRoles: t0Roles),
                new ScatterZone("Dormitorios", -19.8f, -6.2f, -14.8f, -6.2f, requiredAccess: MissionAccessFlags.None, allowedRoles: t0Roles),
                new ScatterZone("Bombas", 16.2f, 29.8f, -13.8f, -1.2f, requiredAccess: MissionAccessFlags.None, allowedRoles: t0Roles),
                new ScatterZone("Archivo", 16.2f, 29.8f, -0.8f, 9.8f, requiredAccess: MissionAccessFlags.None, allowedRoles: t0Roles),
                new ScatterZone("Muelle", DockX0 + 0.2f, DockX1 - 0.2f, DockZ0 + 0.2f, DockZ1 - 0.2f, requiredAccess: MissionAccessFlags.None, allowedRoles: t0Roles),
                new ScatterZone("Bioterio", VivX0 + 0.2f, VivX1 - 0.2f, VivZ0 + 0.2f, VivZ1 - 0.2f, requiredAccess: MissionAccessFlags.None, allowedRoles: t0Roles),
                new ScatterZone("Sotano", BaseX0 + 0.2f, BaseX1 - 0.2f, BaseZ0 + 0.2f, BaseZ1 - 0.2f, floor: BaseY, requiredAccess: MissionAccessFlags.None, allowedRoles: t0Roles),

                // Planta baja - Tier 1 (cerraduras por tarjeta roja / herramientas)
                new ScatterZone("Despacho", -19.8f, -13.2f, 5.2f, 11.8f, locked: true, requiredAccess: MissionAccessFlags.Crowbar, allowedRoles: t1ToolRoles),
                new ScatterZone("Invernadero", 16.2f, 29.8f, 10.2f, 23.8f, locked: true, requiredAccess: MissionAccessFlags.Screwdriver, allowedRoles: t1ToolRoles),
                new ScatterZone("Contencion", -11.6f, 5.6f, 14.3f, 25.6f, requiredAccess: MissionAccessFlags.None, allowedRoles: t0Roles),
                new ScatterZone("Criogenia", -19.8f, -12.2f, 12.2f, 25.8f, requiredAccess: MissionAccessFlags.None, allowedRoles: t0Roles),

                // Planta alta - Tier 0
                new ScatterZone("Recepcion", 12.2f, 19.8f, -23.8f, -14.2f, Upper, requiredAccess: MissionAccessFlags.None, allowedRoles: t0Roles),
                new ScatterZone("Quirofano", 20.2f, 29.8f, -23.8f, -14.2f, Upper, requiredAccess: MissionAccessFlags.None, allowedRoles: t0Roles),
                new ScatterZone("Deposito", 6.2f, 17.8f, -13.8f, -4.2f, Upper, requiredAccess: MissionAccessFlags.None, allowedRoles: t0Roles),
                new ScatterZone("Nido", 22.2f, 29.8f, -13.8f, -2.2f, Upper, requiredAccess: MissionAccessFlags.None, allowedRoles: MissionItemRole.AnyTool | MissionItemRole.Battery),

                // Ala oeste: se entra desde Depósito sin llave.
                new ScatterZone("Celdas", WestX0 + 0.2f, WestHallX - 0.2f, WestSplitZ + 0.2f, WestZ1 - 0.2f, Upper, requiredAccess: MissionAccessFlags.None, allowedRoles: t0Roles),
                new ScatterZone("Terapia", WestX0 + 0.2f, WestHallX - 0.2f, WestZ0 + 0.2f, WestSplitZ - 0.2f, Upper, requiredAccess: MissionAccessFlags.None, allowedRoles: t0Roles),
                new ScatterZone("ArchivoMedico", WestHallX1 + 0.2f, RecordsX1 - 0.2f, WestZ0 + 0.2f, WestSplitZ - 0.2f, Upper, requiredAccess: MissionAccessFlags.None, allowedRoles: t0Roles),
                new ScatterZone("PasilloOeste", WestHallX + 0.2f, WestHallX1 - 0.2f, WestZ0 + 0.2f, WestZ1 - 0.2f, Upper, requiredAccess: MissionAccessFlags.None, allowedRoles: MissionItemRole.Battery),

                // Planta alta - Tier 1 (Tarjeta roja) y Zona final (Tarjeta negra + Credencial)
                new ScatterZone("Observacion", 6.2f, 17.8f, -3.8f, 9.8f, Upper, locked: true, requiredAccess: MissionAccessFlags.RedKeycard, allowedRoles: t1SecurityRoles),
                new ScatterZone("Subestacion", -3.8f, 5.8f, 2.2f, 14.8f, Upper, locked: true, requiredAccess: MissionAccessFlags.RedKeycard, allowedRoles: t1SecurityRoles),
                new ScatterZone("Muestras", 30.2f, SamplesEastX - 0.2f, SamplesZ0 + 0.2f, -0.2f, Upper, locked: true, requiredAccess: MissionAccessFlags.BlueKeycard, allowedRoles: t0Roles), // D-20: tarjeta azul
                new ScatterZone("Entreplanta", DockX0 + 0.2f, MezzX1 - 0.2f, MezzZ0 + 0.2f, MezzZ1 - 0.2f, Upper, requiredAccess: MissionAccessFlags.None, allowedRoles: t0Roles),
                new ScatterZone("Direccion", 22.2f, 29.8f, 3.2f, 9.8f, Upper, locked: true, requiredAccess: MissionAccessFlags.FinalZone, allowedRoles: finalRoles),

                // D-20: salas con puerta de tarjeta de color (recortadas de la zona que las rodea).
                new ScatterZone("OficinaMuelle", DockX0 + 0.2f, 43.8f, 14.2f, DockZ1 - 0.2f, locked: true, requiredAccess: MissionAccessFlags.GreenKeycard, allowedRoles: t0Roles),
                new ScatterZone("CasetaEntreplanta", DockX0 + 0.2f, BoothX - 0.2f, BoothZ + 0.2f, MezzZ1 - 0.2f, Upper, locked: true, requiredAccess: MissionAccessFlags.GreenKeycard, allowedRoles: t0Roles),
            };
        }

        /// <summary>Partes de una zona que son otra sala con su propia puerta (D-20).</summary>
        private static bool Carved(string zone, float x, float z) => !forest && zone switch
        {
            "Muelle" => x < 44f && z > 14f,
            "Entreplanta" => x < BoothX && z > BoothZ,
            "Celdas" => SealedCells.Any(c => c.Contains(new Vector2(x, z))),
            "Deposito" => x < 7.1f && z < -12.6f, // rincón de 90 cm entre los nichos y la pared: no se cabe a cogerlo
            "Bioterio" => HoundCell.Contains(new Vector2(x, z)),
            "Sotano" => x > 22.8f && z > 2.0f && z < 8.0f,
            _ => false,
        };

        private static void BuildItemScatter(NetworkPickup[] items)
        {
            var zones = LabScatterZones();

            // Las colisiones de los muebles son cajas; para apoyar un objeto hace falta la forma que se ve.
            var probes = BuildProbes();

            var spots = new List<ItemScatter.Spot>();
            foreach (var zone in zones)
            {
                var raised = new List<Vector3>();
                var low = new List<Vector3>();
                for (float x = zone.Area.xMin + 0.2f; x < zone.Area.xMax; x += 0.22f)
                    for (float z = zone.Area.yMin + 0.2f; z < zone.Area.yMax; z += 0.22f)
                        if (!Carved(zone.Name, x, z) && Rests(x, z, zone.Floor, out var at)) (at.y - zone.Floor > 0.3f ? raised : low).Add(at);
                var chosen = Spread(raised, 7, 0.9f);
                chosen.AddRange(Spread(low, chosen.Count < 5 ? 5 : 3, 1.6f));
                if (zone.Name == "Muelle")
                {
                    bool InCargo(Vector3 p) => p.x > CargoX0 && p.x < CargoX1 && Mathf.Abs(p.z - CargoZ) < CargoWidth * 0.5f;
                    if (!chosen.Any(InCargo))
                    {
                        var cargoSpot = raised.Concat(low).FirstOrDefault(InCargo);
                        if (cargoSpot != default) chosen.Add(cargoSpot);
                        else Debug.LogWarning("[PrototypeAssetBuilder] No se encontró punto de objeto dentro del contenedor del Muelle.");
                    }
                }
                if (chosen.Count < 3) Debug.LogWarning($"[PrototypeAssetBuilder] Pocos sitios para objetos en {zone.Name}: {chosen.Count}");
                int localIdx = 0;
                foreach (var p in chosen)
                {
                    bool elevated = p.y - zone.Floor > 0.3f;
                    spots.Add(new ItemScatter.Spot
                    {
                        Position = p,
                        Zone = zone.Name,
                        Locked = zone.Locked,
                        NearGenerator = zone.Easy,
                        Id = $"{zone.Name}_{localIdx++:00}",
                        Floor = zone.FloorIndex,
                        Surface = elevated ? "Mueble/Estante" : "Suelo/Caja",
                        RequiredAccess = zone.RequiredAccess,
                        AllowedRoles = zone.AllowedRoles,
                    });
                }
            }
            if (!forest) AddCellSpots(spots, zones);
            Object.DestroyImmediate(probes.gameObject);
            spots.AddRange(ContainerSpots(WithOutdoors(zones)));

            var layoutConfig = GetOrCreate<MissionLayoutConfig>(forest ? ForestLayoutConfigPath : MissionLayoutConfigPath);
            EditorUtility.SetDirty(layoutConfig);

            var scatter = new GameObject("Reparto").AddComponent<ItemScatter>();
            SetArray(scatter, "items", items);
            SetStrings(scatter, "favoredZones", forest ? new[] { "Comedor", "Calderas", "Embarcadero" } : new[] { "Muelle", "Bioterio", "Sotano" }); // D-19: las alas grandes siempre tienen algo que encontrar
            SetRef(scatter, "layoutConfig", layoutConfig);
            SetProperty(scatter, "spots", p =>
            {
                p.arraySize = spots.Count;
                for (int i = 0; i < spots.Count; i++)
                {
                    var s = p.GetArrayElementAtIndex(i);
                    s.FindPropertyRelative("Position").vector3Value = spots[i].Position;
                    s.FindPropertyRelative("Zone").stringValue = spots[i].Zone;
                    s.FindPropertyRelative("Locked").boolValue = spots[i].Locked;
                    s.FindPropertyRelative("NearGenerator").boolValue = spots[i].NearGenerator;
                    s.FindPropertyRelative("Id").stringValue = spots[i].Id;
                    s.FindPropertyRelative("Floor").intValue = spots[i].Floor;
                    s.FindPropertyRelative("Surface").stringValue = spots[i].Surface;
                    s.FindPropertyRelative("RequiredAccess").intValue = (int)spots[i].RequiredAccess;
                    s.FindPropertyRelative("AllowedRoles").intValue = (int)spots[i].AllowedRoles;
                }
            });
            Debug.Log($"[PrototypeAssetBuilder] Reparto variable: {spots.Count} sitios. " + string.Join(", ", spots.GroupBy(s => s.Zone).Select(g => $"{g.Key} {g.Count()}")));
        }

        private static bool Rests(float x, float z, float floor, out Vector3 at)
        {
            const int mask = 1 << ProbeLayer;
            at = default;
            // Tras los barrotes de una celda cerrada se ve, pero no se llega.
            foreach (var cell in HorrorProps.ReservedBodies)
                if (cell.Kind == "CeldaCerrada" && cell.Overlaps(new Vector3(x, floor, z), Vector2.one * 0.05f, 0f)) return false;
            if (!Physics.Raycast(new Vector3(x, floor + 1.7f, z), Vector3.down, out var hit, 1.9f, mask)) return false;
            float height = hit.point.y - floor;
            bool onFloor = Mathf.Abs(height) < 0.012f;
            if (hit.normal.y < 0.98f || !onFloor && height is < 0.35f or > 1.25f) return false;
            at = hit.point + Vector3.up * 0.004f;
            // Apoya entero.
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.PI / 4f;
                var from = at + new Vector3(Mathf.Cos(a) * 0.13f, 0.3f, Mathf.Sin(a) * 0.13f);
                if (!Physics.Raycast(from, Vector3.down, out var side, 0.4f, mask) || Mathf.Abs(side.point.y - hit.point.y) > 0.015f) return false;
            }
            if (Physics.CheckBox(at + Vector3.up * 0.20f, new Vector3(0.15f, 0.17f, 0.15f), Quaternion.identity, mask)) return false;
            foreach (var c in Physics.OverlapSphere(at + Vector3.up * 0.2f, onFloor ? 0.45f : 0.3f, ~mask, QueryTriggerInteraction.Collide))
                if (c.GetComponentInParent<NetworkInteractable>() != null && c.GetComponentInParent<NetworkPickup>() == null) return false;
            // En el suelo, solo junto a algo: en medio del paso se vería desde lejos.
            if (onFloor && !Physics.CheckSphere(at + Vector3.up * 0.5f, 0.42f, mask)) return false;

            if (!NavMesh.SamplePosition(new Vector3(x, floor, z), out var stand, 1.05f, NavMesh.AllAreas) || Mathf.Abs(stand.position.y - floor) > 0.25f) return false;
            Vector3 eye = stand.position + Vector3.up * 1.6f, to = at + Vector3.up * 0.08f - eye;
            if (Physics.Raycast(eye, to, to.magnitude - 0.03f, mask)) return false;
            // Ni dentro de un tanque o una campana: aunque se vea a través del cristal, la mano no llega.
            foreach (float lift in new[] { 0.10f, 0.22f })
            {
                Vector3 aim = at + Vector3.up * lift - eye;
                foreach (var block in Physics.SphereCastAll(eye, 0.04f, aim, aim.magnitude - 0.06f, ~0, QueryTriggerInteraction.Ignore))
                    if (block.collider.GetComponentInParent<NetworkPickup>() == null) return false;
            }
            return true;
        }

        /// <summary>Elige hasta <paramref name="count"/> puntos lo más separados posible.</summary>
        private static List<Vector3> Spread(List<Vector3> from, int count, float minimum)
        {
            var result = new List<Vector3>();
            while (result.Count < count && from.Count > 0)
            {
                Vector3 best = from[from.Count / 2];
                float far = float.PositiveInfinity;
                if (result.Count > 0)
                {
                    far = -1f;
                    foreach (var p in from)
                    {
                        float d = result.Min(r => Vector3.Distance(r, p));
                        if (d <= far) continue;
                        far = d;
                        best = p;
                    }
                }
                if (far < minimum) break;
                result.Add(best);
            }
            return result;
        }
    }
}
