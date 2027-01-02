using UnityEngine;

namespace SomethingWaits.World
{
    /// <summary>
    /// Parámetros de balance de las válvulas de vapor (ScriptableObject).
    /// </summary>
    [CreateAssetMenu(menuName = "SOMETHING WAITS/Vapor/Ajustes de válvula de vapor", fileName = "SteamValveSettings")]
    public sealed class SteamValveSettings : ScriptableObject
    {
        [Header("Tiempos")]
        [Tooltip("Segundos que dura la nube de vapor tras abrir la válvula.")]
        [Min(0.5f)] public float CloudDurationSeconds = 7f;
        [Tooltip("Segundos de espera después de disiparse la nube antes de poder volver a abrirla.")]
        [Min(0f)] public float CooldownSeconds = 22f;

        [Header("Bloqueo de visión")]
        [Tooltip("Radio de la nube de vapor (en metros) que corta la línea de visión de las criaturas.")]
        [Min(0.25f)] public float CloudRadius = 2.6f;
        [Tooltip("Distancia muy corta (en metros) por debajo de la cual la criatura sí ve aunque haya vapor.")]
        [Min(0f)] public float ClearSightDistance = 1.6f;

        [Header("Quema (usuario, 2027-01-01: que hagan algo más que echar vapor)")]
        [Tooltip("Segundos que queda en el suelo la criatura a la que pilla el vapor. Una vez por cada apertura. 0 = no quema.")]
        [Min(0f)] public float ScaldSeconds = 5f;
        [Tooltip("Parte del radio de la nube en la que el vapor quema y borra el rastro.")]
        [Range(0.2f, 1f)] public float ScaldShare = 0.9f;

        [Header("Ruido (StimulusType.Machinery)")]
        [Tooltip("Escala sobre StimulusType.Machinery al abrir la válvula.")]
        [Range(0.1f, 2f)] public float OpenNoiseScale = 0.85f;
        [Tooltip("Intervalo en segundos entre pulsos de silbido mientras sale vapor (0 = solo al abrir).")]
        [Min(0f)] public float HissPulseInterval = 2.5f;
        [Tooltip("Escala sobre StimulusType.Machinery para cada pulso de silbido sostenido.")]
        [Range(0.05f, 2f)] public float HissPulseNoiseScale = 0.55f;

        [Header("Visión del jugador")]
        [Tooltip("Opacidad máxima del velo de vapor en pantalla cuando el jugador está dentro (nunca tapa del todo).")]
        [Range(0f, 0.7f)] public float PlayerVeilMaxAlpha = 0.48f;
    }
}
