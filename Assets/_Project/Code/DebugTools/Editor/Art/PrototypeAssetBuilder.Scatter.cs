using System.Collections.Generic;
using System.Linq;
using SomethingWaits.Inventory;
using SomethingWaits.World;
using UnityEngine;
using UnityEngine.AI;

namespace SomethingWaits.DebugTools.Editor
{
    /// <summary>
    /// Calcula los sitios donde pueden aparecer el fusible, la llave y las baterías: superficies de muebles y rincones del suelo
    /// donde el objeto apoya entero, se ve de pie desde al lado y se llega andando.
    /// </summary>
    public static partial class PrototypeAssetBuilder
    {
        private const int ProbeLayer = 31;

        private readonly struct ScatterZone
        {
            public readonly string Name;
            public readonly Rect Area;
            public readonly float Floor;
            public readonly bool Locked, Easy;
            public ScatterZone(string name, float x0, float x1, float z0, float z1, float floor = 0f, bool locked = false, bool easy = false)
            {
                Name = name;
                Area = Rect.MinMaxRect(x0, z0, x1, z1);
                Floor = floor;
                Locked = locked;
                Easy = easy;
            }
        }

        private static void BuildItemScatter(NetworkPickup[] items)
        {
            // Contención y extracción no: sin energía no se puede entrar, y el fusible es lo que la trae.
            var zones = new[]
            {
                new ScatterZone("Seguridad", -5.8f, 5.8f, -20.8f, -14.2f, easy: true), new ScatterZone("Pasillo", -1.8f, 1.8f, -13.8f, 13.8f),
                new ScatterZone("Laboratorio", -19.8f, -2.2f, -5.8f, 4.8f), new ScatterZone("Despacho", -19.8f, -13.2f, 5.2f, 11.8f), new ScatterZone("Almacen", 2.2f, 15.8f, -13.8f, -2.2f),
                new ScatterZone("Generador", 2.2f, 15.8f, -1.8f, 9.8f, easy: true), new ScatterZone("Vestuarios", -19.8f, -6.2f, -23.8f, -15.2f), new ScatterZone("Dormitorios", -19.8f, -6.2f, -14.8f, -6.2f),
                new ScatterZone("Bombas", 16.2f, 29.8f, -13.8f, -1.2f), new ScatterZone("Archivo", 16.2f, 29.8f, -0.8f, 9.8f), new ScatterZone("Invernadero", 16.2f, 29.8f, 10.2f, 23.8f), new ScatterZone("Criogenia", -19.8f, -12.2f, 12.2f, 25.8f),
                new ScatterZone("Recepcion", 12.2f, 19.8f, -23.8f, -14.2f, Upper), new ScatterZone("Quirofano", 20.2f, 29.8f, -23.8f, -14.2f, Upper), new ScatterZone("Deposito", 6.2f, 17.8f, -13.8f, -4.2f, Upper),
                new ScatterZone("Observacion", 6.2f, 17.8f, -3.8f, 9.8f, Upper), new ScatterZone("Nido", 22.2f, 29.8f, -13.8f, -2.2f, Upper), new ScatterZone("Direccion", 22.2f, 29.8f, 3.2f, 9.8f, Upper, locked: true),
            };

            // Las colisiones de los muebles son cajas; para apoyar un objeto hace falta la forma que se ve.
            var probes = new GameObject("Sondas").transform;
            foreach (var filter in labStatic.GetComponentsInChildren<MeshFilter>())
            {
                var go = new GameObject(filter.name) { layer = ProbeLayer };
                go.transform.SetParent(probes, false);
                go.transform.SetPositionAndRotation(filter.transform.position, filter.transform.rotation);
                go.AddComponent<MeshCollider>().sharedMesh = filter.sharedMesh;
            }
            Physics.SyncTransforms();

            var spots = new List<ItemScatter.Spot>();
            foreach (var zone in zones)
            {
                var raised = new List<Vector3>();
                var low = new List<Vector3>();
                for (float x = zone.Area.xMin + 0.2f; x < zone.Area.xMax; x += 0.22f)
                    for (float z = zone.Area.yMin + 0.2f; z < zone.Area.yMax; z += 0.22f)
                        if (Rests(x, z, zone.Floor, out var at)) (at.y - zone.Floor > 0.3f ? raised : low).Add(at);
                var chosen = Spread(raised, 7, 0.9f);
                chosen.AddRange(Spread(low, chosen.Count < 5 ? 5 : 3, 1.6f));
                if (chosen.Count < 3) Debug.LogWarning($"[PrototypeAssetBuilder] Pocos sitios para objetos en {zone.Name}: {chosen.Count}");
                foreach (var p in chosen) spots.Add(new ItemScatter.Spot { Position = p, Zone = zone.Name, Locked = zone.Locked, NearGenerator = zone.Easy });
            }
            Object.DestroyImmediate(probes.gameObject);

            var scatter = new GameObject("Reparto").AddComponent<ItemScatter>();
            SetArray(scatter, "items", items);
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
                }
            });
            Debug.Log($"[PrototypeAssetBuilder] Reparto: {spots.Count} sitios. " + string.Join(", ", spots.GroupBy(s => s.Zone).Select(g => $"{g.Key} {g.Count()}")));
        }

        private static bool Rests(float x, float z, float floor, out Vector3 at)
        {
            const int mask = 1 << ProbeLayer;
            at = default;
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
