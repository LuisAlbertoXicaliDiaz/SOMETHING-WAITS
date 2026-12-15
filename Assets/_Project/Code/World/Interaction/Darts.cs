using System.Collections.Generic;
using UnityEngine;

namespace SomethingWaits.World
{
    /// <summary>Algo que un dardo tranquilizante puede dormir un rato (criaturas y jugadores). Solo lo llama el host.</summary>
    public interface IDartTarget
    {
        /// <summary>Devuelve si el dardo le ha hecho efecto.</summary>
        bool ServerDart(DartSettings settings);
    }

    /// <summary>
    /// Cuerpos sin colisión en el host (los demás jugadores) a los que también puede dar un dardo:
    /// una cápsula de pie de 1,8 m alrededor de su raíz.
    /// </summary>
    public static class DartBodies
    {
        private static readonly List<(IDartTarget target, Transform root)> Bodies = new();
        private const float Radius = 0.38f;

        public static void Add(IDartTarget target, Transform root) { if (!Bodies.Exists(b => b.target == target)) Bodies.Add((target, root)); }
        public static void Remove(IDartTarget target) => Bodies.RemoveAll(b => b.target == target);

        /// <summary>El cuerpo más cercano que cruza el disparo antes de <paramref name="maxDistance"/>, sin contar al que dispara.</summary>
        public static IDartTarget Along(Vector3 origin, Vector3 direction, float maxDistance, Transform shooter, out float distance)
        {
            IDartTarget best = null;
            distance = maxDistance;
            foreach (var (target, root) in Bodies)
            {
                if (root == null || root == shooter) continue;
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

    /// <summary>
    /// Lanzadardos de un solo dardo. Valores de prototipo pedidos por el usuario el 2026-12-14
    /// (criatura 10 s, jugador 15 s); el alcance es provisional.
    /// </summary>
    [CreateAssetMenu(menuName = "SOMETHING WAITS/Lanzadardos", fileName = "DartSettings")]
    public sealed class DartSettings : ScriptableObject
    {
        [Min(0f)] public float CreatureSeconds = 10f;
        [Min(0f)] public float PlayerSeconds = 15f;
        [Min(1f)] public float Range = 25f;

        private static DartSettings defaults;
        public static DartSettings Or(DartSettings s) => s != null ? s : defaults != null ? defaults : defaults = CreateInstance<DartSettings>();
    }
}
