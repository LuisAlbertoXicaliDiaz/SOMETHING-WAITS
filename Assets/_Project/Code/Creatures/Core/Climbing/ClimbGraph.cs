using System;
using System.Collections.Generic;
using UnityEngine;

namespace SomethingWaits.Creatures.Core
{
    /// <summary>Punto de apoyo: lugar y hacia dónde apunta la superficie (arriba en el suelo, abajo en el techo).</summary>
    public readonly struct ClimbNode
    {
        public readonly Vector3 Position, Normal;
        /// <summary>Conecta con el suelo: aquí se pasa a la navegación normal.</summary>
        public readonly bool IsGroundAnchor;
        public ClimbNode(Vector3 position, Vector3 normal, bool isGroundAnchor = false)
        {
            Position = position;
            Normal = normal.normalized;
            IsGroundAnchor = isGroundAnchor;
        }
    }

    /// <summary>Red de Escalada (ADR-0008, prueba técnica): grafo diseñado a mano. C# puro.</summary>
    public sealed class ClimbGraph
    {
        private readonly ClimbNode[] nodes;
        private readonly List<int>[] links;

        public ClimbGraph(IReadOnlyList<ClimbNode> nodes, IEnumerable<(int a, int b)> edges)
        {
            this.nodes = new ClimbNode[nodes.Count];
            links = new List<int>[nodes.Count];
            for (int i = 0; i < nodes.Count; i++)
            {
                this.nodes[i] = nodes[i];
                links[i] = new List<int>();
            }
            foreach (var (a, b) in edges)
            {
                if (a == b || a < 0 || b < 0 || a >= nodes.Count || b >= nodes.Count) throw new ArgumentException($"Tramo no válido: {a}-{b}");
                if (links[a].Contains(b)) continue;
                links[a].Add(b);
                links[b].Add(a);
            }
        }

        public int Count => nodes.Length;
        public ClimbNode this[int i] => nodes[i];
        public IReadOnlyList<int> Links(int i) => links[i];

        /// <summary>Camino más corto entre dos nodos, ambos incluidos, o null si no hay.</summary>
        public List<int> FindPath(int from, int to)
        {
            var cost = new float[nodes.Length];
            var previous = new int[nodes.Length];
            var closed = new bool[nodes.Length];
            Array.Fill(cost, float.PositiveInfinity);
            Array.Fill(previous, -1);
            cost[from] = 0f;
            while (true)
            {
                int best = -1;
                for (int i = 0; i < nodes.Length; i++)
                    if (!closed[i] && !float.IsPositiveInfinity(cost[i]) && (best < 0 || cost[i] < cost[best])) best = i;
                if (best < 0) return null;
                if (best == to) break;
                closed[best] = true;
                foreach (int n in links[best])
                {
                    float c = cost[best] + Vector3.Distance(nodes[best].Position, nodes[n].Position);
                    if (c >= cost[n]) continue;
                    cost[n] = c;
                    previous[n] = best;
                }
            }
            var path = new List<int>();
            for (int i = to; i >= 0; i = previous[i]) path.Insert(0, i);
            return path;
        }

        /// <summary>Problemas de diseño: nodos que no llegan al suelo. Vacío = red válida.</summary>
        public List<string> Validate()
        {
            var problems = new List<string>();
            var reached = new bool[nodes.Length];
            var open = new Stack<int>();
            for (int i = 0; i < nodes.Length; i++)
                if (nodes[i].IsGroundAnchor)
                {
                    reached[i] = true;
                    open.Push(i);
                }
            if (open.Count == 0) problems.Add("La red no tiene ningún anclaje al suelo");
            while (open.Count > 0)
                foreach (int n in links[open.Pop()])
                    if (!reached[n])
                    {
                        reached[n] = true;
                        open.Push(n);
                    }
            for (int i = 0; i < nodes.Length; i++) if (!reached[i]) problems.Add($"El nodo {i} no llega al suelo");
            return problems;
        }
    }

    /// <summary>Recorrido de un tramo: posición y orientación para un progreso 0–1. Mismo resultado en todos los equipos.</summary>
    public static class ClimbPath
    {
        public static float Length(in ClimbNode a, in ClimbNode b)
        {
            if (Vector3.Dot(a.Normal, b.Normal) > 0.999f) return Vector3.Distance(a.Position, b.Position);
            float length = 0f;
            Vector3 last = a.Position;
            for (int i = 1; i <= 8; i++)
            {
                Vector3 p = Point(a, b, i / 8f);
                length += Vector3.Distance(last, p);
                last = p;
            }
            return length;
        }

        public static Pose Evaluate(in ClimbNode a, in ClimbNode b, float t)
        {
            t = Mathf.Clamp01(t);
            Vector3 up = Vector3.Slerp(a.Normal, b.Normal, Mathf.SmoothStep(0f, 1f, t)).normalized;
            Vector3 forward = Point(a, b, Mathf.Min(1f, t + 0.02f)) - Point(a, b, Mathf.Max(0f, t - 0.02f));
            forward = Vector3.ProjectOnPlane(forward, up);
            if (forward.sqrMagnitude < 1e-8f) forward = Vector3.ProjectOnPlane(Mathf.Abs(up.y) < 0.9f ? Vector3.up : Vector3.forward, up);
            return new Pose(Point(a, b, t), Quaternion.LookRotation(forward, up));
        }

        /// <summary>Entre superficies distintas la trayectoria se curva hacia la esquina, sin cortar por el aire.</summary>
        private static Vector3 Point(in ClimbNode a, in ClimbNode b, float t)
        {
            Vector3 straight = Vector3.Lerp(a.Position, b.Position, t);
            if (Vector3.Dot(a.Normal, b.Normal) > 0.999f) return straight;
            // Punto que está a la vez en las dos superficies (exacto si son perpendiculares).
            Vector3 corner = a.Position + b.Normal * Vector3.Dot(b.Position - a.Position, b.Normal);
            corner = Vector3.Lerp((a.Position + b.Position) * 0.5f, corner, 0.75f);
            float u = 1f - t;
            return u * u * a.Position + 2f * u * t * corner + t * t * b.Position;
        }
    }
}
