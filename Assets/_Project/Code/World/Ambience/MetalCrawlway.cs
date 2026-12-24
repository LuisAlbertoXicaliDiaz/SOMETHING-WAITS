using System.Collections.Generic;
using UnityEngine;

namespace SomethingWaits.World
{
    /// <summary>
    /// Tramo de conducto de chapa por el que se pasa agachado: los pasos de quien va por dentro suenan a metal (solo sonido,
    /// no es un estímulo). Las criaturas también entran (usuario, 2026-12-15): dentro van más lentas y reptan.
    /// </summary>
    public sealed class MetalCrawlway : MonoBehaviour
    {
        private static readonly List<MetalCrawlway> Active = new();

        [SerializeField] private Bounds inside;

        /// <summary>Navegación: el interior es la zona «gatear», más cara para que no lo usen de paso sin motivo.</summary>
        public const int NavArea = 3;
        public const float NavCost = 2.5f;

        /// <summary>Espacio que ocupa, en coordenadas del mundo (se coloca sin giro).</summary>
        public Bounds WorldBounds => new Bounds(transform.TransformPoint(inside.center), Vector3.Scale(inside.size, transform.lossyScale));

        // Revisión de Antigravity (2026-12-15, punto 7): sin recarga de dominio la lista sobreviviría entre partidas.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetActive() => Active.Clear();

        private void OnEnable() => Active.Add(this);
        private void OnDisable() => Active.Remove(this);

        /// <summary>
        /// Las bocas de cada conducto por parejas (los tramos que se tocan cuentan como uno; con tres bocas, tres parejas), un poco por fuera. Es el edificio:
        /// sirve a las criaturas para saber por dónde se sale, no dice si hay nadie dentro.
        /// </summary>
        public static List<(Vector3 a, Vector3 b)> Mouths(float outside = 1.1f)
        {
            var boxes = new List<Bounds>();
            foreach (var c in Active) if (c != null) boxes.Add(c.WorldBounds);
            var group = new int[boxes.Count];
            for (int i = 0; i < group.Length; i++) group[i] = i;
            int Root(int i) { while (group[i] != i) i = group[i]; return i; }
            for (int i = 0; i < boxes.Count; i++)
                for (int j = i + 1; j < boxes.Count; j++)
                {
                    var grown = boxes[i];
                    grown.Expand(0.3f);
                    if (grown.Intersects(boxes[j])) group[Root(j)] = Root(i);
                }

            var ends = new Dictionary<int, List<Vector3>>();
            for (int i = 0; i < boxes.Count; i++)
            {
                var b = boxes[i];
                Vector3 axis = b.size.x >= b.size.z ? Vector3.right : Vector3.forward;
                float half = Vector3.Dot(b.extents, axis);
                foreach (float side in new[] { -1f, 1f })
                {
                    Vector3 end = b.center + axis * side * (half + outside);
                    end.y = b.min.y;
                    // No es boca si sigue en otro tramo: de frente, o porque acaba dentro de él (codos y cruces).
                    Vector3 inner = b.center + axis * side * Mathf.Max(0f, half - 0.6f);
                    bool joined = false;
                    for (int j = 0; j < boxes.Count && !joined; j++)
                        joined = j != i && (boxes[j].Contains(new Vector3(end.x, boxes[j].center.y, end.z)) || boxes[j].Contains(new Vector3(inner.x, boxes[j].center.y, inner.z)));
                    if (joined) continue;
                    int r = Root(i);
                    if (!ends.TryGetValue(r, out var list)) ends[r] = list = new List<Vector3>();
                    list.Add(end);
                }
            }
            var mouths = new List<(Vector3, Vector3)>();
            foreach (var list in ends.Values)
                for (int i = 0; i < list.Count; i++)
                    for (int j = i + 1; j < list.Count; j++) mouths.Add((list[i], list[j]));
            return mouths;
        }

        public static bool Covers(Vector3 feet)
        {
            foreach (var c in Active) if (c != null && c.inside.Contains(c.transform.InverseTransformPoint(feet + Vector3.up * 0.3f))) return true;
            return false;
        }
    }
}
