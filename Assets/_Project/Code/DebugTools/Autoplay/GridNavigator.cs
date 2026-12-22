using System.Collections.Generic;
using SomethingWaits.World;
using Unity.Netcode;
using UnityEngine;

namespace SomethingWaits.DebugTools
{
    /// <summary>
    /// Navegación en cuadrícula sobre la colisión real del mapa, para pruebas: comprueba que se puede llegar a
    /// todas partes y guía a los jugadores automáticos. No es la navegación de las criaturas.
    /// </summary>
    public sealed class GridNavigator
    {
        public enum Passage { Blocked, Crouched, Standing }

        private const float Cell = 0.2f;
        private const float Radius = 0.38f;
        private static readonly Collider[] Buffer = new Collider[32];

        private readonly Vector2 origin;
        private readonly float floor;
        private readonly int width, height;
        /// <summary>Escalón que se sube andando (el jugador sube 0,3 m) y plataforma más alta que se considera de la misma planta.</summary>
        private const float MaxStep = 0.25f, MaxRise = 0.35f;

        private readonly Passage[] cells;
        private readonly float[] rise;

        /// <param name="doorIsPassable">Qué puertas se consideran franqueables. Por defecto, todas.</param>
        /// <param name="floor">Altura del suelo que se recorre: una cuadrícula por planta.</param>
        public GridNavigator(Rect area, System.Func<NetworkDoor, bool> doorIsPassable = null, float floor = 0f)
        {
            this.floor = floor;
            origin = area.min;
            width = Mathf.CeilToInt(area.width / Cell);
            height = Mathf.CeilToInt(area.height / Cell);
            cells = new Passage[width * height];
            rise = new float[width * height];
            Physics.SyncTransforms();
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                {
                    Vector3 p = Point(x + y * width);
                    if (!Physics.Raycast(p + Vector3.up * 0.6f, Vector3.down, out var ground, 1f, ~0, QueryTriggerInteraction.Ignore)) continue;
                    // Suelo elevado y firme (rampas y plataformas secas del sótano): se mide desde él. Los objetos sueltos no cuentan.
                    float up = ground.point.y - floor;
                    if (up > 0.02f && up <= MaxRise && ground.collider.GetComponentInParent<NetworkObject>() == null) rise[x + y * width] = up;
                    p.y += rise[x + y * width];
                    cells[x + y * width] = Free(p, 1.8f, doorIsPassable) ? Passage.Standing : Free(p, 1.1f, doorIsPassable) ? Passage.Crouched : Passage.Blocked;
                }
        }

        private static bool Free(Vector3 feet, float bodyHeight, System.Func<NetworkDoor, bool> doorIsPassable)
        {
            int n = Physics.OverlapCapsuleNonAlloc(feet + Vector3.up * (Radius + 0.06f), feet + Vector3.up * (bodyHeight + 0.03f - Radius), Radius, Buffer, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                var c = Buffer[i];
                if (c.GetComponentInParent<NetworkElevator>() != null) continue;
                var door = c.GetComponentInParent<NetworkDoor>();
                // Cerrada: se puede abrir. Abierta: la hoja girada es un obstáculo más.
                if (door != null && !door.IsOpen && (doorIsPassable == null || doorIsPassable(door))) continue;
                // Los jugadores se mueven; los objetos del suelo se pisan.
                var net = c.GetComponentInParent<NetworkObject>();
                if (door == null && net != null && (net.IsPlayerObject || c.GetComponentInParent<NetworkConsole>() == null && c.bounds.size.y < 0.35f)) continue;
                return false;
            }
            return true;
        }

        private Vector3 Point(int i) => new Vector3(origin.x + (i % width + 0.5f) * Cell, floor, origin.y + (i / width + 0.5f) * Cell);

        private int Index(Vector3 p)
        {
            int x = Mathf.Clamp(Mathf.FloorToInt((p.x - origin.x) / Cell), 0, width - 1), y = Mathf.Clamp(Mathf.FloorToInt((p.z - origin.y) / Cell), 0, height - 1);
            return x + y * width;
        }

        /// <summary>Casilla libre más cercana a un punto, o -1.</summary>
        private int NearestFree(Vector3 p, float maxDistance)
        {
            int center = Index(p), best = -1, r = Mathf.CeilToInt(maxDistance / Cell);
            float bestDistance = float.MaxValue;
            for (int dy = -r; dy <= r; dy++)
                for (int dx = -r; dx <= r; dx++)
                {
                    int x = center % width + dx, y = center / width + dy;
                    if (x < 0 || y < 0 || x >= width || y >= height || cells[x + y * width] == Passage.Blocked) continue;
                    float d = dx * dx + dy * dy;
                    if (d < bestDistance) { bestDistance = d; best = x + y * width; }
                }
            return best;
        }

        public bool CanReach(Vector3 from, Vector3 to, float tolerance = 1.2f) => FindPath(from, to, tolerance) != null;

        /// <summary>Camino más corto (Dijkstra en 8 direcciones). Null si no hay.</summary>
        public List<(Vector3 point, bool crouch)> FindPath(Vector3 from, Vector3 to, float tolerance = 1.2f)
        {
            int start = NearestFree(from, 1.2f), goal = NearestFree(to, tolerance);
            if (start < 0 || goal < 0) return null;
            var cost = new float[cells.Length];
            var previous = new int[cells.Length];
            System.Array.Fill(cost, float.MaxValue);
            var queue = new SortedSet<(float cost, int cell)> { (0f, start) };
            cost[start] = 0f;
            previous[start] = -1;
            while (queue.Count > 0)
            {
                var current = queue.Min;
                queue.Remove(current);
                int i = current.cell;
                if (i == goal) break;
                int cx = i % width, cy = i / width;
                for (int dy = -1; dy <= 1; dy++)
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        int x = cx + dx, y = cy + dy, j = x + y * width;
                        if ((dx | dy) == 0 || x < 0 || y < 0 || x >= width || y >= height || cells[j] == Passage.Blocked || Mathf.Abs(rise[j] - rise[i]) > MaxStep) continue;
                        if (dx != 0 && dy != 0 && (cells[cx + dx + cy * width] == Passage.Blocked || cells[cx + (cy + dy) * width] == Passage.Blocked)) continue;
                        float c = current.cost + (dx != 0 && dy != 0 ? 1.414f : 1f) * (cells[j] == Passage.Crouched ? 2f : 1f) * (NearWall(x, y) ? 1.8f : 1f);
                        if (c >= cost[j]) continue;
                        queue.Remove((cost[j], j));
                        cost[j] = c;
                        previous[j] = i;
                        queue.Add((c, j));
                    }
            }
            if (cost[goal] == float.MaxValue) return null;
            var path = new List<(Vector3, bool)>();
            for (int i = goal; i >= 0; i = previous[i]) path.Add((Point(i), cells[i] == Passage.Crouched));
            path.Reverse();
            return path;
        }

        private bool NearWall(int x, int y) =>
            x == 0 || y == 0 || x == width - 1 || y == height - 1 || cells[x - 1 + y * width] == Passage.Blocked || cells[x + 1 + y * width] == Passage.Blocked
            || cells[x + (y - 1) * width] == Passage.Blocked || cells[x + (y + 1) * width] == Passage.Blocked;
    }
}
