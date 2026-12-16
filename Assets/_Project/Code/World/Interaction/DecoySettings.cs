using UnityEngine;

namespace SomethingWaits.World
{
    /// <summary>
    /// Mono de cuerda con platillos (señuelo de un solo uso). Valores de PROTOTIPO pedidos por el usuario el 2026-12-15:
    /// toca 20 s y se para despacio en los últimos segundos; mientras toca hace ruido sin dueño cada medio segundo largo.
    /// </summary>
    [CreateAssetMenu(menuName = "SOMETHING WAITS/Mono de cuerda", fileName = "DecoySettings")]
    public sealed class DecoySettings : ScriptableObject
    {
        [Header("Dar cuerda y lanzar")]
        [Tooltip("Segundos dando cuerda (clic-clic) antes de que salga de la mano.")]
        [Min(0f)] public float WindSeconds = 0.55f;
        [Tooltip("Velocidad hacia donde se mira.")]
        [Min(0.5f)] public float ThrowSpeed = 6.5f;
        [Tooltip("Velocidad añadida hacia arriba: arco corto.")]
        [Min(0f)] public float ThrowLift = 2.2f;
        [Tooltip("Parte de la velocidad que conserva al rebotar en una pared.")]
        [Range(0f, 1f)] public float Bounce = 0.35f;
        [Tooltip("Radio con el que choca en vuelo (no atraviesa paredes).")]
        [Min(0.02f)] public float Radius = 0.09f;

        [Header("Tocar")]
        [Tooltip("Segundos que toca los platillos, contando la parada.")]
        [Min(1f)] public float PlaySeconds = 20f;
        [Tooltip("Últimos segundos en los que se va parando.")]
        [Min(0f)] public float WindDownSeconds = 2.5f;
        [Tooltip("Golpes de platillo por segundo a plena cuerda.")]
        [Min(0.5f)] public float ClapsPerSecond = 3.2f;
        [Tooltip("Cada cuánto oyen las criaturas el ruido (segundos).")]
        [Min(0.2f)] public float NoiseInterval = 0.75f;

        [Header("Reparto")]
        [Min(0)] public int CountNormal = 2;
        [Min(0)] public int CountNightmare = 1;

        private static DecoySettings defaults;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetDefaults() => defaults = null;

        public static DecoySettings Or(DecoySettings s) => s != null ? s : defaults != null ? defaults : defaults = CreateInstance<DecoySettings>();

        public int CountFor(bool nightmare) => nightmare ? CountNightmare : CountNormal;

        /// <summary>Segundos a plena cuerda, antes de empezar a pararse.</summary>
        public float FullSeconds => Mathf.Max(0f, PlaySeconds - Mathf.Min(WindDownSeconds, PlaySeconds));

        public bool IsPlaying(float elapsed) => elapsed >= 0f && elapsed < PlaySeconds;

        /// <summary>Parte de la velocidad de los platillos (1 a plena cuerda, 0 parado).</summary>
        public float Speed(float elapsed)
        {
            if (elapsed < 0f || elapsed >= PlaySeconds) return 0f;
            float down = Mathf.Min(WindDownSeconds, PlaySeconds);
            if (down <= 0f || elapsed <= FullSeconds) return 1f;
            return 1f - (elapsed - FullSeconds) / down;
        }

        /// <summary>
        /// Golpes de platillo dados desde que empezó a tocar (con decimales). Igual en todos los equipos: depende solo del tiempo.
        /// La velocidad baja en línea recta durante la parada, así que la cuenta es su integral.
        /// </summary>
        public float Beats(float elapsed)
        {
            if (elapsed <= 0f) return 0f;
            float full = FullSeconds, down = Mathf.Min(WindDownSeconds, PlaySeconds);
            float t = Mathf.Min(elapsed, PlaySeconds);
            if (t <= full || down <= 0f) return ClapsPerSecond * t;
            float s = (t - full) / down;
            return ClapsPerSecond * (full + down * (s - 0.5f * s * s));
        }
    }
}
