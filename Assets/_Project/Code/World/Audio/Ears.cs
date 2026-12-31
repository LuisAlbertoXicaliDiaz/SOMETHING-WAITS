using UnityEngine;

namespace SomethingWaits.World
{
    /// <summary>
    /// El oído de este equipo. FindAnyObjectByType no sirve: también devuelve los apagados, y cada compañero y la cámara general llevan uno.
    /// El invitado medía desde la cabeza del otro: su voz sonaba a 0 m en todo el mapa (2026-12-30).
    /// </summary>
    public static class Ears
    {
        /// <summary>El que está encendido, o null. Se puede guardar y pasar aquí en cada fotograma: solo busca si deja de valer.</summary>
        public static AudioListener Current(AudioListener known = null)
        {
            if (known != null && known.isActiveAndEnabled) return known;
            foreach (var ear in Object.FindObjectsByType<AudioListener>())
                if (ear.isActiveAndEnabled) return ear;
            return null;
        }
    }
}
