using System.Collections.Generic;
using System.Linq;
using SomethingWaits.Inventory;
using SomethingWaits.World;
using UnityEngine;

namespace SomethingWaits.DebugTools.Editor
{
    /// <summary>
    /// Busca dónde caben las consolas de generador: con la espalda en una pared lisa, sin tocar muebles, tuberías ni puertas,
    /// y con sitio delante para usarlas. La partida elige tres de entre todas (nunca dos en la misma sala).
    /// </summary>
    public static partial class PrototypeAssetBuilder
    {
        private const int ConsolesPerRoom = 2;

        /// <summary>La máscara de la partida tiene 31 bits: con dos en cada sala nueva no cabrían.</summary>
        private static int ConsolesIn(string zone) => zone is "Bioterio" or "Sotano" ? 1 : ConsolesPerRoom;

        private static Object[] BuildGeneratorCandidates()
        {
            const MissionAccessFlags fuse = MissionAccessFlags.FuseInstalled;
            var rooms = new (string zone, Rect area, float floor, MissionAccessFlags access)[] // las nuevas, al final: el índice es el bit de la máscara
            {
                ("Generador", Rect.MinMaxRect(2f, -2f, 16f, 10f), 0f, fuse),
                ("Bombas", Rect.MinMaxRect(16f, -14f, 30f, -1f), 0f, fuse),
                ("Criogenia", Rect.MinMaxRect(-20f, 12f, -12f, 26f), 0f, fuse | MissionAccessFlags.RedKeycard | MissionAccessFlags.Crowbar),
                ("Almacen", Rect.MinMaxRect(2f, -14f, 16f, -2f), 0f, fuse),
                ("Laboratorio", Rect.MinMaxRect(-20f, -6f, -2f, 5f), 0f, fuse),
                ("Vestuarios", Rect.MinMaxRect(-20f, -24f, -6f, -15f), 0f, fuse),
                ("Dormitorios", Rect.MinMaxRect(-20f, -15f, -6f, -6f), 0f, fuse),
                ("Archivo", Rect.MinMaxRect(16f, -1f, 30f, 10f), 0f, fuse),
                ("Taller", Rect.MinMaxRect(12f, -22f, 22f, -14f), 0f, fuse),
                ("Muelle", Rect.MinMaxRect(DockX0, DockZ0, DockX1, DockZ1), 0f, fuse),
                ("Recepcion", Rect.MinMaxRect(12f, -24f, 20f, -14f), Upper, fuse),
                ("Quirofano", Rect.MinMaxRect(20f, -24f, 30f, -14f), Upper, fuse),
                ("Observacion", Rect.MinMaxRect(6f, -4f, 18f, 10f), Upper, fuse | MissionAccessFlags.RedKeycard),
                ("Subestacion", Rect.MinMaxRect(-4f, 2f, 6f, 15f), Upper, fuse | MissionAccessFlags.RedKeycard),
                ("Deposito", Rect.MinMaxRect(6f, -14f, 18f, -4f), Upper, fuse),
                // Corrales: se llega sin llaves por el Muelle y tiene cuatro salidas.
                ("Bioterio", Rect.MinMaxRect(4f, 46f, 24f, VivZ1), 0f, fuse),
                // Taller de mantenimiento: seco, aunque el resto esté inundado.
                ("Sotano", Rect.MinMaxRect(BaseX0, BaseZ0, -4f, -6f), BaseY, fuse),
            };

            var probes = BuildProbes();
            var found = new List<(string name, Vector3 at, float yaw, string zone, int floor, MissionAccessFlags access)>();
            foreach (var room in rooms)
            {
                var fits = new Dictionary<Vector3, float>();
                for (int side = 0; side < 4; side++)
                {
                    float yaw = side * 90f;
                    Vector3 back = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward, along = new Vector3(back.z, 0f, -back.x);
                    var center = new Vector3(room.area.center.x, room.floor, room.area.center.y);
                    float length = Mathf.Abs(Vector3.Dot(along, new Vector3(room.area.width, 0f, room.area.height))) * 0.5f;
                    float depth = Mathf.Abs(Vector3.Dot(back, new Vector3(room.area.width, 0f, room.area.height))) * 0.5f;
                    for (float t = -length + 0.7f; t <= length - 0.7f; t += 0.2f)
                        if (ConsoleFits(center + along * t + back * depth, yaw, out var at) && !Carved(room.zone, at.x, at.z)) fits[at] = yaw; // D-20: no en la oficina verde
                }
                var chosen = Spread(fits.Keys.ToList(), ConsolesIn(room.zone), 2.5f);
                if (chosen.Count == 0) Debug.LogWarning($"[PrototypeAssetBuilder] Ninguna pared libre para una consola en {room.zone}");
                for (int i = 0; i < chosen.Count; i++)
                    found.Add(($"Gen_{room.zone}_{i + 1}", chosen[i], fits[chosen[i]], room.zone, room.floor > 1f ? 1 : room.floor < -1f ? -1 : 0, room.access));
            }
            Object.DestroyImmediate(probes.gameObject);
            if (found.Count > MissionLayoutPlan.MaxGeneratorBitIndex + 1) Debug.LogError($"[PrototypeAssetBuilder] Demasiadas consolas ({found.Count}): la máscara admite {MissionLayoutPlan.MaxGeneratorBitIndex + 1}.");
            Debug.Log($"[PrototypeAssetBuilder] Consolas de generador: {found.Count} sitios. " + string.Join(", ", found.Select(f => $"{f.name} {f.at} {f.yaw}")));
            return found.Select(f => (Object)BuildCandidateGenerator(f.name, f.at, f.yaw, f.zone, f.floor, f.access)).ToArray();
        }

        /// <summary><paramref name="wall"/>: punto del suelo en el eje de la pared. Devuelve el centro de la consola, pegada a la cara de la pared.</summary>
        private static bool ConsoleFits(Vector3 wall, float yaw, out Vector3 at)
        {
            const int probe = 1 << ProbeLayer;
            at = default;
            var turn = Quaternion.Euler(0f, yaw, 0f);
            Vector3 back = turn * Vector3.forward, side = turn * Vector3.right;
            // Pared lisa en toda la espalda: ni huecos de puerta, ni marcos, ni carteles ni tuberías.
            float face = 0f;
            for (int i = 0; i < 20; i++)
            {
                Vector3 from = wall - back * 1.1f + side * (-0.5f + i % 5 * 0.25f) + Vector3.up * (0.35f + i / 5 * 0.55f);
                if (!Physics.Raycast(from, back, out var hit, 1.4f, probe) || Vector3.Dot(hit.normal, -back) < 0.98f) return false;
                if (i == 0) face = hit.distance;
                else if (Mathf.Abs(hit.distance - face) > 0.006f) return false; // tampoco un plano o un cartel
            }
            at = wall - back * (1.1f - face + 0.30f);
            // El cuerpo, con un dedo de holgura, y el sitio de quien la usa.
            if (Touches(at + Vector3.up * 0.80f - back * 0.02f, new Vector3(0.45f, 0.74f, 0.29f))) return false;
            if (Touches(at - back * 0.95f + Vector3.up * 1.0f, new Vector3(0.45f, 0.92f, 0.62f))) return false;
            foreach (var door in Object.FindObjectsByType<NetworkDoor>())
            {
                Vector3 to = door.transform.position - at;
                if (Mathf.Abs(to.y) < 2f && new Vector2(to.x, to.z).magnitude < 1.9f) return false; // la hoja al abrirse
            }
            return true;

            bool Touches(Vector3 center, Vector3 half) => Physics.CheckBox(center, half, turn, ~0, QueryTriggerInteraction.Collide);
        }

        /// <summary>Las colisiones de los muebles son cajas; estas copias tienen la forma que se ve.</summary>
        private static Transform BuildProbes()
        {
            var probes = new GameObject("Sondas").transform;
            foreach (var filter in labStatic.GetComponentsInChildren<MeshFilter>())
            {
                var go = new GameObject(filter.name) { layer = ProbeLayer };
                go.transform.SetParent(probes, false);
                go.transform.SetPositionAndRotation(filter.transform.position, filter.transform.rotation);
                go.AddComponent<MeshCollider>().sharedMesh = filter.sharedMesh;
            }
            Physics.SyncTransforms();
            return probes;
        }
    }
}
