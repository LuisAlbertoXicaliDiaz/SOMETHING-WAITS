using SomethingWaits.Creatures.Core;
using UnityEngine;

namespace SomethingWaits.Creatures.Tracker
{
    /// <summary>
    /// Rastreador: sigue rastros. Valores de PROTOTIPO (Claude Code, provisional). Más rápido que andar (3.2)
    /// y algo más lento que correr (5.2): huir funciona mientras dure la resistencia.
    /// </summary>
    [CreateAssetMenu(menuName = "SOMETHING WAITS/Criaturas/Rastreador", fileName = "Tracker")]
    public sealed class TrackerDefinition : CreatureDefinition
    {
        public TrackerDefinition() => DarkAttention = 1.6f; // se fija antes en quien va sin luz (usuario, 2026-12-23)

        [Header("Velocidades (m/s)")]
        [Min(0f)] public float RoamSpeed = 1.5f;
        [Min(0f)] public float InvestigateSpeed = 2.7f;
        [Min(0f)] public float TrackSpeed = 3.0f;
        [Min(0f)] public float ChaseSpeed = 4.6f;
        [Min(0f)] public float RetreatSpeed = 3.4f;

        [Header("Tiempos (s)")]
        public Vector2 RoamPause = new Vector2(2f, 5f);
        [Tooltip("Aviso antes de lanzarse: margen de reacción del jugador.")]
        [Min(0f)] public float AlertSeconds = 1.1f;
        [Tooltip("Sigue hacia donde vio a la presa antes de pasar al rastro.")]
        [Min(0f)] public float LoseSightSeconds = 1.5f;
        [Min(0f)] public float SearchSeconds = 7f;
        [Min(0f)] public float TrackGiveUpSeconds = 3f;
        [Min(0f)] public float WindUpSeconds = 0.45f;
        [Min(0f)] public float RecoverSeconds = 1.3f;
        [Tooltip("Tras derribar se aleja: deja tiempo para reanimar.")]
        [Min(0f)] public float RetreatSeconds = 16f;

        [Header("Acecho")]
        [Min(0f)] public float StalkSpeed = 1.9f;
        [Tooltip("Solo acecha si la presa está más lejos de esto; más cerca, avisa y persigue.")]
        [Min(0f)] public float StalkFrom = 8.5f;
        [Tooltip("Al llegar a esta distancia deja de disimular.")]
        [Min(0f)] public float StalkUntil = 5f;
        [Min(0f)] public float StalkSeconds = 14f;
        [Tooltip("Probabilidad de acechar en vez de avisar, y cuánto sube por nivel.")]
        [Range(0f, 1f)] public float StalkChance = 0.55f;
        [Range(0f, 1f)] public float StalkChancePerLevel = 0.15f;

        [Header("Salto")]
        public Vector2 PounceRange = new Vector2(3.6f, 6.2f);
        [Tooltip("Se encoge antes de saltar: tiempo para apartarse.")]
        [Min(0f)] public float CoilSeconds = 0.6f;
        [Min(0f)] public float LeapSeconds = 0.65f;
        [Min(0f)] public float LeapSpeed = 9.5f;
        [Min(0f)] public float PounceCooldown = 9f;
        [Tooltip("Un salto fallado la deja vendida más tiempo que un zarpazo.")]
        [Min(0f)] public float PounceRecoverSeconds = 2.0f;

        [Header("Escondites")]
        [Tooltip("Solo registra los que estén a menos de esto de donde perdió a la presa.")]
        [Min(0f)] public float InspectRadius = 8f;
        [Min(0f)] public float InspectSeconds = 3.4f;
        [Tooltip("Probabilidad de dar con alguien a oscuras la primera vez, y cuánto sube cada vez que se le escapan.")]
        [Range(0f, 1f)] public float FindChance = 0.10f;
        [Range(0f, 1f)] public float FindChancePerEscape = 0.18f;
        [Range(0f, 1f)] public float FindChanceMax = 0.65f;

        [Header("Conductos")]
        [Min(0.5f)] public float DuctSpeed = 5.5f;
        [Tooltip("Se la oye en la rejilla de salida este tiempo antes de asomar.")]
        [Min(0f)] public float DuctWarningSeconds = 2.4f;
        [Min(0f)] public float DuctCooldown = 55f;

        [Header("Apagón")]
        [Min(0f)] public float SmotherCooldown = 60f;

        [Header("Aprende durante la partida (se olvida al acabar, D-10)")]
        [Tooltip("Sube un nivel cada tanto tiempo y cada vez que se le escapan.")]
        [Min(1f)] public float SecondsPerLevel = 170f;
        [Min(0)] public int MaxLevel = 3;
        [Min(0f)] public float ChaseSpeedPerLevel = 0.13f;

        public override CreatureBrain CreateBrain(CreatureHabitat habitat, int seed) => new TrackerBrain(this, habitat, seed);
    }
}
