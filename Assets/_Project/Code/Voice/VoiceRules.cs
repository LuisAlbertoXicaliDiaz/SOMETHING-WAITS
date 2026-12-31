using UnityEngine;

namespace SomethingWaits.Voice
{
    /// <summary>Silent: no se le oye. Flat: igual desde cualquier sitio. World: desde su cabeza, según la distancia.</summary>
    public enum VoiceRoute { Silent, Flat, World }

    /// <summary>Quién oye a quién. Sin nada de red ni de Unity en marcha, para probarlo.</summary>
    public static class VoiceRules
    {
        /// <param name="together">Sala de espera, cinemática o pantalla final: no hay un sitio en el mapa desde el que hablar.</param>
        public static VoiceRoute Route(bool muted, bool speakerDead, bool listenerDead, bool together)
        {
            if (muted || (speakerDead && !listenerDead)) return VoiceRoute.Silent; // D-16: los muertos no hablan con los vivos
            return together || speakerDead ? VoiceRoute.Flat : VoiceRoute.World;
        }

        /// <summary>
        /// Entera solo al lado; desde ahí cada paso se nota, como al aire libre, y se deshace del todo en la máxima.
        /// Antes caía recto y a media sala aún sonaba casi igual (usuario, 2026-12-30: «no se va perdiendo gradualmente»).
        /// </summary>
        public static float Gain(float metres, VoiceSettings settings)
        {
            if (metres <= settings.ClearDistance) return 1f;
            if (metres >= settings.MaxDistance) return 0f;
            float far = Mathf.InverseLerp(settings.ClearDistance, settings.MaxDistance, metres);
            return Mathf.Pow(settings.ClearDistance / metres, settings.Falloff) * (1f - far * far);
        }

        /// <summary>De lejos se pierde el brillo antes que el volumen: se sabe que hablan, no qué dicen.</summary>
        public static float Cutoff(float metres, VoiceSettings settings) =>
            20000f * Mathf.Pow(settings.FarCutoff / 20000f, Mathf.InverseLerp(settings.ClearDistance, settings.MaxDistance, metres));

        public static bool ShouldSend(bool connected, bool openMicrophone, bool talkHeld, bool typing) => connected && (openMicrophone || (talkHeld && !typing));
    }
}
