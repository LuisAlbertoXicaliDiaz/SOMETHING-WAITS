using SomethingWaits.Creatures.Core;
using UnityEngine;

namespace SomethingWaits.Creatures.Swine
{
    /// <summary>
    /// Datos del Carnicero (solo en el bosque). A cuatro patas olfatea y casi no ve: nota lo que se mueve, lo que suena y la luz.
    /// Cuando está seguro chilla, se pone de pie y persigue más rápido que andando y más lento que corriendo.
    /// La criatura la pidió el usuario (2026-12-24); comportamiento y valores, de Claude Code, SIN confirmar.
    /// </summary>
    [CreateAssetMenu(menuName = "SOMETHING WAITS/Criaturas/Carnicero", fileName = "Swine")]
    public sealed class SwineDefinition : CreatureDefinition
    {
        public SwineDefinition()
        {
            ViewDistance = 17f;
            ViewHalfAngle = 60f;
            PeripheralHalfAngle = 110f;
            TouchDistance = 0.9f;
            CertaintySeconds = new Vector2(0.3f, 2.0f);
            HearingThreshold = 1.6f;
            SmellRadius = 0f;
            BloodRadius = 60f;
            BloodSeconds = 180f;
            HideoutMemorySeconds = 16f;
            AttackDistance = 1.9f;
            StrikeReach = 2.4f;
            LungeSpeed = 5.6f;
            DoorSecondsCalm = 2.4f;
            DoorSecondsChasing = 1.0f;
        }

        [Header("Ciego a lo quieto")]
        [Tooltip("Por debajo de esta velocidad (m/s) y sin luz, no distingue a alguien del bosque.")]
        [Min(0f)] public float StillSpeed = 0.45f;
        [Tooltip("Hasta dónde se acerca a olfatear algo que no se mueve.")]
        [Min(0.5f)] public float SniffDistance = 1.7f;
        [Tooltip("Cuánto se queda olfateando antes de irse. Moverse o encender la luz lo levanta.")]
        [Min(0f)] public float SniffSeconds = 4.5f;
        [Tooltip("Después de olfatear a alguien quieto no vuelve a fijarse en él durante esto.")]
        [Min(0f)] public float BoredSeconds = 14f;

        [Header("Hozar")]
        public Vector2 FeedSeconds = new Vector2(7f, 13f);
        [Tooltip("Mientras hoza solo atiende a ruidos así de fuertes.")]
        [Min(0f)] public float FeedHearing = 6f;
        [Tooltip("Tarda en acudir a la sangre de quien ha caído: es el margen para levantarlo.")]
        [Min(0f)] public float BloodDelay = 22f;

        [Header("Velocidad (m/s)")]
        [Min(0f)] public float RoamSpeed = 1.3f;
        [Min(0f)] public float InvestigateSpeed = 2.3f;
        [Tooltip("De pie: más que andando (3,2) y menos que corriendo (5,2).")]
        [Min(0f)] public float ChaseSpeed = 4.1f;
        [Min(0f)] public float RetreatSpeed = 2.6f;

        [Header("Ataque")]
        [Tooltip("Chilla y se levanta antes de echar a andar.")]
        [Min(0f)] public float AlertSeconds = 1.9f;
        [Min(0f)] public float WindUpSeconds = 0.75f;
        [Min(0f)] public float HitRecoverSeconds = 2.0f;
        [Min(0f)] public float MissRecoverSeconds = 1.3f;
        [Min(0f)] public float PostAttackRetreatSeconds = 9f;

        [Header("Escondites")]
        [Min(0f)] public float InspectRadius = 10f;
        [Min(0f)] public float InspectSeconds = 2.8f;

        [Header("Perder el rastro")]
        [Min(0f)] public float LoseSightSeconds = 5f;
        [Min(0f)] public float SearchSeconds = 10f;

        [Header("Sonido a distancia")]
        public Vector2 CallInterval = new Vector2(12f, 24f);

        public override CreatureBrain CreateBrain(CreatureHabitat habitat, int seed) => new SwineBrain(this, habitat, seed);
    }
}
