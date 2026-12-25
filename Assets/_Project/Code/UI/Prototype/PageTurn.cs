using System;
using SomethingWaits.World;
using UnityEngine;

namespace SomethingWaits.UI
{
    /// <summary>
    /// Paso de los expedientes de criaturas a la elección de personaje: la luz falla, se va, y vuelve en la otra pantalla.
    /// A oscuras se crea la partida, así que el tirón de cargar no se ve. Con «Reducir parpadeo» es un fundido liso.
    /// </summary>
    internal static class PageTurn
    {
        internal const float OutSeconds = 0.42f, InSeconds = 0.60f, HoldSeconds = 2f;
        private enum Phase { None, Out, Hold, In }

        private static Phase phase;
        private static float t;
        private static float speed = 1f;
        private static bool drawnBlack;
        private static Func<bool> atBlack;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() { phase = Phase.None; atBlack = null; }

        /// <summary>Se está yendo la luz: ya no se puede pulsar nada de la pantalla anterior.</summary>
        public static bool Leaving => phase is Phase.Out or Phase.Hold;

        /// <summary>Apaga la luz y, ya a oscuras, hace el cambio. Si devuelve falso, vuelve la luz donde estaba.</summary>
        public static void Leave(Func<bool> change)
        {
            if (Leaving) return;
            Go(Phase.Out);
            speed = 1f;
            drawnBlack = false;
            atBlack = change;
        }

        /// <summary>De una página a otra del menú: el mismo apagón, más corto, y la luz vuelve sola.</summary>
        public static void Flip(Action change)
        {
            if (Leaving) return;
            Leave(() => { change(); return false; });
            speed = 1.9f;
        }

        /// <summary>La pantalla nueva ya está: vuelve la luz.</summary>
        public static void Arrive()
        {
            atBlack = null;
            if (phase is Phase.None or Phase.In) speed = 1f;
            Go(Phase.In);
        }

        private static void Go(Phase next) { phase = next; t = 0f; }

        public static void Tick(float seconds)
        {
            if (phase == Phase.None) return;
            t += Mathf.Min(seconds, 0.05f) * speed; // el fotograma largo de crear la partida no se come la entrada
            if (phase == Phase.Out && t >= OutSeconds && (drawnBlack || t > OutSeconds + 0.5f))
            {
                Go(Phase.Hold);
                var change = atBlack;
                atBlack = null;
                if (change != null && !change()) Arrive();
            }
            else if (phase == Phase.Hold && t >= HoldSeconds) Arrive(); // nadie ha avisado: nunca quedarse a oscuras
            else if (phase == Phase.In && t >= InSeconds) phase = Phase.None;
        }

        public static float Darkness => phase switch
        {
            Phase.Out => Out(t / OutSeconds, AccessibilityPreferences.ReduceFlicker),
            Phase.Hold => 1f,
            Phase.In => In(t / InSeconds, AccessibilityPreferences.ReduceFlicker),
            _ => 0f,
        };

        /// <summary>Un bajón, vuelve a medias y se apaga.</summary>
        internal static float Out(float k, bool smooth)
        {
            k = Mathf.Clamp01(k);
            if (smooth) return Mathf.SmoothStep(0f, 1f, k);
            if (k < 0.22f) return Mathf.Lerp(0f, 0.72f, k / 0.22f);
            if (k < 0.45f) return Mathf.Lerp(0.72f, 0.30f, (k - 0.22f) / 0.23f);
            return Mathf.SmoothStep(0.30f, 1f, (k - 0.45f) / 0.50f);
        }

        /// <summary>Prende, flaquea una vez y se queda.</summary>
        internal static float In(float k, bool smooth)
        {
            k = Mathf.Clamp01(k);
            if (smooth) return Mathf.SmoothStep(1f, 0f, k);
            if (k < 0.12f) return 1f;
            if (k < 0.30f) return Mathf.Lerp(1f, 0.35f, (k - 0.12f) / 0.18f);
            if (k < 0.48f) return Mathf.Lerp(0.35f, 0.70f, (k - 0.30f) / 0.18f);
            return Mathf.SmoothStep(0.70f, 0f, (k - 0.48f) / 0.52f);
        }

        /// <summary>Encima de todo, al final.</summary>
        public static void Draw()
        {
            float dark = Darkness;
            if (dark <= 0f || Event.current.type != EventType.Repaint) return;
            HudSkin.Rect(new Rect(0f, 0f, Screen.width, Screen.height), new Color(0.004f, 0.005f, 0.006f, dark));
            if (dark >= 0.99f) drawnBlack = true;
        }
    }
}
