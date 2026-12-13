using UnityEngine;

namespace SomethingWaits.World
{
    /// <summary>
    /// Lo que la cercanía de una criatura hace a las luces. Presentación local: cada equipo lo calcula con lo que ya se
    /// replica. No cambia la batería, ni la energía, ni lo que la criatura percibe.
    /// </summary>
    public static class Dread
    {
        private const float AuraRadius = 8.5f;
        private static Vector3 source, center;
        private static float sourceAt = -10f, radius, from = -10f, until = -10f;

        /// <summary>Hay algo aquí ahora mismo (se repite en cada fotograma).</summary>
        public static void Report(Vector3 position)
        {
            source = position;
            sourceAt = Time.time;
        }

        /// <summary>Las luces de alrededor ceden durante unos segundos.</summary>
        public static void Smother(Vector3 position, float reach, float seconds)
        {
            center = position;
            radius = reach;
            from = Time.time;
            until = Time.time + seconds;
        }

        private static Vector3 cover;
        private static float coverAt = -10f;
        private const float CoverRadius = 2.0f;

        /// <summary>Algo está agarrado al techo justo aquí: la lámpara de al lado se queda sin luz. Es la pista para mirar arriba.</summary>
        public static void Cover(Vector3 position)
        {
            cover = position;
            coverAt = Time.time;
        }

        public static bool IsSmothering => Time.time < until;

        /// <summary>Lo cerca que está de este punto, 0–1.</summary>
        public static float Near(Vector3 position)
        {
            if (Time.time - sourceAt > 0.3f) return 0f;
            Vector3 d = position - source;
            d.y *= 2.2f; // otra planta no cuenta como cerca
            return 1f - Mathf.Clamp01(d.magnitude / AuraRadius);
        }

        /// <summary>Factor de una luz del edificio.</summary>
        public static float LampFactor(Vector3 position, float seed)
        {
            float factor = 1f, near = Near(position);
            if (near > 0f && Mathf.PerlinNoise(Time.time * 13f, seed) < 0.22f + near * 0.30f) factor = 0.22f;
            if (Time.time - coverAt < 0.3f) factor *= Mathf.Lerp(0.05f, 1f, Mathf.SmoothStep(0f, 1f, Vector3.Distance(position, cover) / CoverRadius - 0.35f));
            if (!IsSmothering) return factor;
            Vector3 d = position - center;
            d.y *= 2.2f;
            if (d.magnitude > radius) return factor;
            float age = Time.time - from, left = until - Time.time;
            float dark = Mathf.Min(Mathf.Clamp01(age / 0.7f), Mathf.Clamp01(left / 0.9f));
            float stutter = dark < 1f && Mathf.PerlinNoise(Time.time * 19f, seed + 5f) < 0.5f ? 0.4f : 1f;
            return factor * Mathf.Lerp(1f, 0.03f, dark) * stutter;
        }

        /// <summary>Factor de una linterna: titubea, pero nunca deja a nadie a ciegas del todo.</summary>
        public static float TorchFactor(Vector3 position, float seed)
        {
            float near = Near(position);
            if (near <= 0.12f) return 1f;
            return Mathf.PerlinNoise(Time.time * 11f, seed + 31f) < 0.16f + near * 0.22f ? 0.28f : 1f - near * 0.18f;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset() => sourceAt = coverAt = from = until = -10f;
    }
}
