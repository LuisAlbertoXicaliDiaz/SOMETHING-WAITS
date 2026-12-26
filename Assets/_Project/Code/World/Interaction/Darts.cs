using System.Collections.Generic;
using UnityEngine;

namespace SomethingWaits.World
{
    /// <summary>Algo que un dardo tranquilizante puede dormir un rato (criaturas y jugadores). Solo lo llama el host.</summary>
    public interface IDartTarget
    {
        /// <summary>Devuelve si el dardo le ha hecho efecto.</summary>
        bool ServerDart(DartSettings settings);
        /// <summary>Aturde o retiene a una criatura durante <paramref name="seconds"/> segundos (cortocircuito, cepo). Los jugadores devuelven false.</summary>
        bool ServerStun(float seconds);
    }

    /// <summary>
    /// Cuerpos sin colisión en el host (los demás jugadores) a los que también puede dar un dardo:
    /// una cápsula de pie de 1,8 m alrededor de su raíz.
    /// </summary>
    public static class DartBodies
    {
        private static readonly List<(IDartTarget target, Transform root)> Bodies = new();
        private const float Radius = 0.38f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset() => Bodies.Clear();

        public static void Add(IDartTarget target, Transform root) { if (target != null && root != null && !Bodies.Exists(b => b.target == target)) Bodies.Add((target, root)); }
        public static void Remove(IDartTarget target) => Bodies.RemoveAll(b => b.target == null || b.target == target || b.root == null);

        /// <summary>El cuerpo más cercano que cruza el disparo antes de <paramref name="maxDistance"/>, sin contar al que dispara.</summary>
        public static IDartTarget Along(Vector3 origin, Vector3 direction, float maxDistance, Transform shooter, out float distance)
        {
            IDartTarget best = null;
            distance = maxDistance;
            for (int b = Bodies.Count - 1; b >= 0; b--)
            {
                var (target, root) = Bodies[b];
                if (target == null || root == null) { Bodies.RemoveAt(b); continue; }
                if (root == shooter) continue;
                for (int i = 0; i <= 16; i++)
                {
                    Vector3 q = root.position + Vector3.up * Mathf.Lerp(0.25f, 1.6f, i / 16f);
                    float t = Vector3.Dot(q - origin, direction);
                    if (t < 0f || t >= distance) continue;
                    if ((origin + direction * t - q).sqrMagnitude <= Radius * Radius)
                    {
                        best = target;
                        distance = t;
                    }
                }
            }
            return best;
        }
    }
}
