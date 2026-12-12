using System.Collections.Generic;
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
        [Min(0f)] public float WindUpSeconds = 0.5f;
        [Min(0f)] public float RecoverSeconds = 1.3f;
        [Tooltip("Tras derribar se aleja: deja tiempo para reanimar.")]
        [Min(0f)] public float RetreatSeconds = 16f;

        public override CreatureBrain CreateBrain(IReadOnlyList<Vector3> territory, int seed) => new TrackerBrain(this, territory, seed);
    }
}
