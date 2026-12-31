using System.Collections.Generic;

namespace SomethingWaits.Net
{
    /// <summary>Off: sin sala. Unavailable: la sala funciona, pero sin voz.</summary>
    public enum VoiceLineState { Off, Connecting, On, Unavailable }

    /// <summary>
    /// La voz de la sala en la que se está. En el juego es la de Epic (<see cref="EpicVoice"/>); en las pruebas, una fingida.
    /// Solo lleva y trae sonido: quién oye a quién y desde dónde lo decide el módulo Voice (ADR-0006). No guarda audio.
    /// </summary>
    public interface IVoiceLine
    {
        VoiceLineState State { get; }
        /// <summary>El micrófono está abierto hacia los demás. Empieza cerrado.</summary>
        bool Sending { get; set; }
        /// <summary>Epic oye hablar a este equipo ahora mismo.</summary>
        bool HearsMe { get; }
        /// <summary>Lo más fuerte que ha salido de este micrófono hacia los demás desde la última vez que se preguntó, 0–1.</summary>
        float TakeSent() => 0f;
        /// <summary>El micrófono elegido no funciona o no está enchufado.</summary>
        bool MicrophoneFailed { get; }
        /// <summary>Nombre del micrófono elegido; vacío, el del sistema.</summary>
        string Microphone { get; set; }
        /// <summary>Los que conoce el servicio; vacío mientras no lo haya preguntado.</summary>
        IReadOnlyList<string> Microphones { get; }
        /// <summary>Lo que va llegando de esa persona, o null si no está en la voz.</summary>
        VoiceBuffer From(string voiceId);
        /// <summary>Una vez por fotograma: reintenta si se cayó.</summary>
        void Tick(double now);
    }
}
