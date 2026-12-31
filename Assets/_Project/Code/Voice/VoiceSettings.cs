using UnityEngine;

namespace SomethingWaits.Voice
{
    /// <summary>Hasta dónde llega la voz y cuánto la tapa una pared. Está en Resources/Audio: no hace falta tocar escenas ni prefabs.</summary>
    [CreateAssetMenu(menuName = "SOMETHING WAITS/Voz")]
    public sealed class VoiceSettings : ScriptableObject
    {
        [Tooltip("Metros a los que aún se oye entera.")]
        [Min(0.1f)] public float ClearDistance = 1.5f;
        [Tooltip("Metros a los que deja de oírse.")]
        [Min(1f)] public float MaxDistance = 20f;
        [Tooltip("Lo deprisa que se pierde al alejarse. 1, como al aire libre.")]
        [Range(0.3f, 2f)] public float Falloff = 0.8f;
        [Tooltip("Justo antes de dejar de oírse solo queda lo que hay por debajo de estos hercios.")]
        [Min(500f)] public float FarCutoff = 1800f;
        [Tooltip("Parte del volumen que queda con una pared o una puerta cerrada en medio.")]
        [Range(0f, 1f)] public float ThroughWalls = 0.45f;
        [Tooltip("Tras una pared solo pasa lo grave: por encima de estos hercios se apaga.")]
        [Min(100f)] public float WallCutoff = 900f;

        private static VoiceSettings current;
        public static VoiceSettings Current => current != null ? current : current = Resources.Load<VoiceSettings>("Audio/VoiceSettings") ?? CreateInstance<VoiceSettings>();
    }
}
