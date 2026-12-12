using UnityEngine;

namespace SomethingWaits.Players
{
    /// <summary>Derribo y reanimación. Valores de PROTOTIPO (Claude Code, provisional).</summary>
    [CreateAssetMenu(menuName = "SOMETHING WAITS/Ajustes de derribo", fileName = "VitalsSettings")]
    public sealed class VitalsSettings : ScriptableObject
    {
        [Tooltip("Segundos que tarda un compañero en reanimar.")]
        [Min(0.1f)] public float ReviveSeconds = 4f;
        [Tooltip("Distancia máxima del compañero mientras reanima.")]
        [Min(0.5f)] public float ReviveRange = 2.4f;
        [Tooltip("Segundos a salvo tras levantarse.")]
        [Min(0f)] public float ProtectedSeconds = 5f;
        [Tooltip("Parte de la velocidad agachado al arrastrarse.")]
        [Range(0.05f, 1f)] public float CrawlFactor = 0.35f;

        [Tooltip("Jugando en solitario: segundos que tarda en levantarse por su cuenta, una vez por partida. 0 = sin segunda oportunidad.")]
        [Min(0f)] public float SecondWindSeconds = 5f;

        [Header("Visibilidad para las criaturas")]
        [Min(0f)] public float FlashlightVisibility = 1.5f;
        [Min(0f)] public float CrouchVisibility = 0.6f;
    }
}
