using SomethingWaits.Creatures.Core;
using UnityEngine;

namespace SomethingWaits.Creatures.Climber
{
    /// <summary>
    /// Datos del Trepador (CREATURES.md §1). Va por el techo, nota las vibraciones y se deja caer. La luz directa lo echa.
    /// Valores de PROTOTIPO (Claude Code, provisional).
    /// </summary>
    [CreateAssetMenu(menuName = "SOMETHING WAITS/Criaturas/Trepador", fileName = "Climber")]
    public sealed class ClimberDefinition : CreatureDefinition
    {
        public ClimberDefinition()
        {
            ViewDistance = 9f;
            ViewHalfAngle = 120f; // desde arriba lo ve casi todo
            PeripheralHalfAngle = 180f;
            CertaintySeconds = new Vector2(0.3f, 1.8f);
            HideoutMemorySeconds = 0f; // no registra escondites
            LeakedLightDistance = 0f;
            HearingThreshold = 1.4f;
            WallTransmission = 0.85f; // las vibraciones viajan por la estructura
            SmellRadius = 0f;
            StrikeReach = 1.25f;
            MaxLatencyGrace = 0.25f;
            DoorSecondsCalm = 2.4f;
            DoorSecondsChasing = 1.8f;
            LitDistance = 12f;
            SmotherRadius = 0f;
        }

        public override bool BodyFollowsHead => true;

        [Header("Velocidad (m/s)")]
        [Min(0f)] public float RoamSpeed = 1.7f;
        [Min(0f)] public float InvestigateSpeed = 3.0f;
        [Tooltip("Por encima de alguien: más que andando, menos que corriendo.")]
        [Min(0f)] public float StalkSpeed = 3.8f;
        [Min(0f)] public float RetreatSpeed = 4.4f;

        [Header("Emboscada")]
        [Tooltip("A esta distancia en planta ya está encima.")]
        [Min(0f)] public float OverheadDistance = 1.1f;
        [Tooltip("Polvo, chasquidos y sombra antes de caer. La latencia se suma aparte.")]
        [Min(0f)] public float WarnSeconds = 1.25f;
        [Tooltip("Parte del aviso en la que aún corrige. Después calcula dónde estarás: cambiar de dirección o echar a correr lo evita.")]
        [Range(0f, 1f)] public float AimFraction = 0.6f;
        [Min(0.05f)] public float FallSeconds = 0.36f;
        [Min(0f)] public float MaxLead = 1.9f;
        [Tooltip("Tirado en el suelo tras fallar.")]
        [Min(0f)] public float GroundedSeconds = 3.0f;
        [Min(0f)] public float AmbushCooldown = 9f;
        [Tooltip("Nunca dos veces seguidas a la misma persona: durante este tiempo la sigue, pero no cae.")]
        [Min(0f)] public float SpareSeconds = 45f;
        [Min(0f)] public float SpareDistance = 3.5f;

        [Header("Luz")]
        [Min(0f)] public float LightSeconds = 1.5f;
        [Tooltip("Ya colgado y a punto de caer aguanta menos.")]
        [Min(0f)] public float LightSecondsCoiled = 0.55f;
        [Tooltip("Alumbrado este rato, antes de huir, se escabulle a otro trozo de techo fuera del haz.")]
        [Min(0f)] public float DodgeLightSeconds = 0.5f;
        [Min(0f)] public float DodgeDistance = 3.5f;
        [Min(0f)] public float DodgeCooldown = 4f;
        [Tooltip("Acechando, se adelanta a donde va la presa: segundos de ventaja.")]
        [Min(0f)] public float StalkLeadSeconds = 0.8f;

        [Header("Esperas")]
        public Vector2 PerchSeconds = new Vector2(7f, 14f);
        [Min(0f)] public float LoseSightSeconds = 2.5f;
        [Min(0f)] public float RetreatSeconds = 9f;
        [Tooltip("Durante este tiempo ronda cerca de donde notó actividad.")]
        [Min(0f)] public float RumorSeconds = 70f;

        [Header("Conductos")]
        [Min(0f)] public float DuctCooldown = 55f;
        [Min(0f)] public float DuctWarningSeconds = 2.2f;
        [Min(0.1f)] public float DuctSpeed = 4f;

        public override CreatureBrain CreateBrain(CreatureHabitat habitat, int seed) => new ClimberBrain(this, habitat, seed);
    }
}
