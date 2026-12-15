using SomethingWaits.Creatures.Core;
using UnityEngine;

namespace SomethingWaits.Creatures.Goat
{
    /// <summary>
    /// Datos del Cabrío. Come, levanta la cabeza, avisa y embiste en línea recta: no se esquiva corriendo, se esquiva apartándose.
    /// Comportamiento y valores de PROTOTIPO (propuesta de Claude Code, sin aprobar: no figura en DECISIONS.md).
    /// </summary>
    [CreateAssetMenu(menuName = "SOMETHING WAITS/Criaturas/Cabrío", fileName = "Goat")]
    public sealed class GoatDefinition : CreatureDefinition
    {
        public GoatDefinition()
        {
            ViewDistance = 15f;
            ViewHalfAngle = 60f;
            PeripheralHalfAngle = 140f; // ojos a los lados, como las cabras
            CertaintySeconds = new Vector2(0.35f, 2.4f);
            HideoutMemorySeconds = 16f;
            HearingThreshold = 2f;
            SmellRadius = 0f;
            BloodRadius = 45f;
            BloodSeconds = 150f;
            AttackDistance = 1.5f;
            StrikeReach = 1.95f;
            DoorSecondsCalm = 2.2f;
            DoorSecondsChasing = 1.2f;
        }

        [Header("Comer")]
        public Vector2 FeedSeconds = new Vector2(11f, 20f);
        [Tooltip("Mientras come solo atiende a ruidos así de fuertes…")]
        [Min(0f)] public float FeedHearing = 9f;
        [Tooltip("…o a quien se le acerca a esta distancia a la vista.")]
        [Min(0f)] public float FeedNotice = 6f;
        [Tooltip("Tarda en acudir a la sangre de quien ha caído: es el margen para levantarlo.")]
        [Min(0f)] public float BloodDelay = 25f;

        [Header("Velocidad (m/s)")]
        [Min(0f)] public float RoamSpeed = 1.5f;
        [Min(0f)] public float InvestigateSpeed = 2.3f;
        [Tooltip("Buscando sitio para embestir: menos que corriendo.")]
        [Min(0f)] public float ChaseSpeed = 3.7f;
        [Min(0f)] public float ChargeSpeed = 8.5f;
        [Tooltip("Carrera rápida para reposicionarse o retirarse tras un ataque.")]
        [Min(0f)] public float RetreatSpeed = 5.4f;

        [Header("Embestida")]
        [Tooltip("Bala antes de ir a por alguien.")]
        [Min(0f)] public float AlertSeconds = 1.3f;
        [Tooltip("Baja la cabeza y rasca el suelo.")]
        [Min(0f)] public float CoilSeconds = 0.8f;
        [Tooltip("Parte de ese aviso en la que aún corrige la dirección.")]
        [Range(0f, 1f)] public float AimFraction = 0.7f;
        [Min(1f)] public float ChargeRange = 12f;
        [Min(1f)] public float ChargeDistance = 15f;
        [Tooltip("Ancho de la embestida a cada lado: apartarse más que esto la evita.")]
        [Min(0.1f)] public float ChargeHalfWidth = 0.8f;
        [Tooltip("Al fallar, resbala o frena y tarda esto en revolverse. Nunca queda aturdido.")]
        [Min(0f)] public float SkidSeconds = 1.2f;
        [Tooltip("Metros que sigue corriendo tras pasar por donde estaba su presa.")]
        [Min(0f)] public float OvershootDistance = 4f;
        [Min(0f)] public float HitRecoverSeconds = 1.2f;
        [Tooltip("Después de estas embestidas fallidas lo deja.")]
        [Min(1)] public int MaxCharges = 3;

        [Header("Escondites")]
        [Tooltip("Radio en el que revisa escondites con evidencia perceptible cercana.")]
        [Min(0f)] public float InspectRadius = 11f;
        [Min(0f)] public float InspectSeconds = 2.4f;

        [Header("Perder el rastro")]
        [Min(0f)] public float LoseSightSeconds = 4f;
        [Min(0f)] public float SearchSeconds = 8f;
        [Tooltip("Tiempo breve de reposicionamiento corriendo tras atacar antes de volver a acechar.")]
        [Min(0f)] public float PostAttackRetreatSeconds = 6.5f;
        [Tooltip("Cansado tras varias embestidas fallidas, se retira este tiempo.")]
        [Min(0f)] public float RestSeconds = 9f;

        [Header("Sonido a distancia")]
        public Vector2 DemonicCallInterval = new Vector2(16f, 30f);

        public override CreatureBrain CreateBrain(CreatureHabitat habitat, int seed) => new GoatBrain(this, habitat, seed);
    }
}
