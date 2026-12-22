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
        /// <summary>Más cerca que esto, la lámpara se apaga del todo: al avanzar la criatura, caen una tras otra hacia ti.</summary>
        public const float CutRadius = 5.5f;
        private const float CutEdge = 0.9f;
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

        /// <summary>Distancia a la criatura (otra planta cuenta como lejos); infinito si no hay ninguna fuera de los conductos.</summary>
        private static float Apart(Vector3 position)
        {
            if (Time.time - sourceAt > 0.3f) return float.PositiveInfinity;
            Vector3 d = position - source;
            d.y *= 2.2f;
            return d.magnitude;
        }

        /// <summary>La lámpara de este punto está apagada por la cercanía de algo (no por falta de energía).</summary>
        public static bool IsCut(Vector3 position) => Apart(position) < CutRadius - CutEdge * 0.5f;

        /// <summary>Factor de una luz del edificio.</summary>
        public static float LampFactor(Vector3 position, float seed)
        {
            float factor = 1f, near = Near(position), apart = Apart(position);
            bool calm = AccessibilityPreferences.ReduceFlicker;
            if (apart < CutRadius - CutEdge) factor = 0.03f; // apagada del todo
            else if (apart < CutRadius)
                factor = calm
                    ? Mathf.Lerp(0.14f, 0.68f, 0.5f + 0.5f * Mathf.Sin(Time.time * 1.8f + seed))
                    : (Mathf.PerlinNoise(Time.time * 24f, seed) < 0.6f ? 0.03f : 0.7f);
            else if (near > 0f)
                factor = calm
                    ? Mathf.Lerp(1f - near * 0.45f, 1f, 0.5f + 0.5f * Mathf.Sin(Time.time * 1.5f + seed))
                    : (Mathf.PerlinNoise(Time.time * 13f, seed) < 0.22f + near * 0.30f ? 0.22f : 1f);
            if (Time.time - coverAt < 0.3f) factor *= Mathf.Lerp(0.05f, 1f, Mathf.SmoothStep(0f, 1f, Vector3.Distance(position, cover) / CoverRadius - 0.35f));
            if (!IsSmothering) return factor;
            Vector3 d = position - center;
            d.y *= 2.2f;
            if (d.magnitude > radius) return factor;
            float age = Time.time - from, left = until - Time.time;
            float dark = Mathf.Min(Mathf.Clamp01(age / 0.7f), Mathf.Clamp01(left / 0.9f));
            float stutter = calm
                ? 1f
                : (dark < 1f && Mathf.PerlinNoise(Time.time * 19f, seed + 5f) < 0.5f ? 0.4f : 1f);
            return factor * Mathf.Lerp(1f, 0.03f, dark) * stutter;
        }

        /// <summary>Factor de una linterna: titubea, pero nunca deja a nadie a ciegas del todo.</summary>
        public static float TorchFactor(Vector3 position, float seed)
        {
            float near = Near(position);
            if (near <= 0.12f) return 1f;
            if (AccessibilityPreferences.ReduceFlicker)
                return Mathf.Lerp(0.55f, 1f - near * 0.22f, 0.5f + 0.5f * Mathf.Sin(Time.time * 1.7f + seed));
            return Mathf.PerlinNoise(Time.time * 11f, seed + 31f) < 0.16f + near * 0.22f ? 0.28f : 1f - near * 0.18f;
        }

        /// <summary>Chasquido del relé al morir una lámpara: suena aunque el resto del edificio calle.</summary>
        public static void Clunk(Vector3 position)
        {
            if (Time.time - lastClunk < 0.12f) return; // varias a la vez: uno basta
            lastClunk = Time.time;
            AudioSource.PlayClipAtPoint(ProceduralSounds.LampCut, position, 0.6f);
        }

        private static float lastClunk = -10f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset() => sourceAt = coverAt = from = until = -10f;
    }
}
