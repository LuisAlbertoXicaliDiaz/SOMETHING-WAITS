using UnityEngine;

namespace SomethingWaits.Players
{
    /// <summary>Derribo y reanimación. Valores de PROTOTIPO (Claude Code, provisional).</summary>
    [CreateAssetMenu(menuName = "SOMETHING WAITS/Ajustes de derribo", fileName = "VitalsSettings")]
    public sealed class VitalsSettings : ScriptableObject
    {
        [Header("Derribo y muerte (handoff 004 §3)")]
        [Tooltip("Veces que se puede caer y ser levantado. La siguiente captura mata.")]
        [Min(0)] public int RecoverableDowns = 2;
        [Tooltip("Segundos para que alguien lo levante antes de morir. Se detienen mientras lo levantan. 0 = sin límite.")]
        [Min(0f)] public float BleedOutSeconds = 60f;

        [Header("Reanimar")]
        [Tooltip("Segundos que tarda un compañero en reanimar.")]
        [Min(0.1f)] public float ReviveSeconds = 4f;
        [Tooltip("Distancia máxima del compañero mientras reanima.")]
        [Min(0.5f)] public float ReviveRange = 2.4f;
        [Tooltip("Si quien ayuda se mueve más que esto de donde empezó, se interrumpe.")]
        [Min(0.1f)] public float ReviveStandStill = 0.8f;
        [Tooltip("Lo justo para terminar de ponerse en pie, no una ventaja.")]
        [Min(0f)] public float ProtectedSeconds = 1.5f;
        [Tooltip("Parte de la velocidad agachado al arrastrarse.")]
        [Range(0.05f, 1f)] public float CrawlFactor = 0.35f;

        [Tooltip("Jugando en solitario: segundos que tarda en levantarse por su cuenta, una vez por partida. 0 = sin segunda oportunidad.")]
        [Min(0f)] public float SecondWindSeconds = 5f;

        [Header("Visibilidad para las criaturas")]
        [Min(0f)] public float FlashlightVisibility = 1.5f;
        [Min(0f)] public float CrouchVisibility = 0.6f;
    }
}
