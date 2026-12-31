using SomethingWaits.Creatures.Core;
using UnityEngine;

namespace SomethingWaits.Creatures.Observer
{
    /// <summary>
    /// Datos del Observador (adaptación propuesta del de CREATURES.md §4). Ve de muy lejos, solo avanza cuando nadie lo mira
    /// y la luz sostenida lo echa. Valores de PROTOTIPO (Claude Code, provisional).
    /// </summary>
    [CreateAssetMenu(menuName = "SOMETHING WAITS/Criaturas/Observador", fileName = "Observer")]
    public sealed class ObserverDefinition : CreatureDefinition
    {
        public ObserverDefinition()
        {
            ViewDistance = 22f;
            ViewHalfAngle = 70f;
            PeripheralHalfAngle = 110f;
            CertaintySeconds = new Vector2(0.4f, 1.8f);
            AttentionDecay = 0.25f;
            HearingThreshold = 4f;
            WallTransmission = 0.66f; // con 0,6 el escáner no le llegaba desde el pasillo de su planta
            SmellRadius = 0f;
            AttackDistance = 1.5f;
            StrikeReach = 2.35f;
            DoorSecondsCalm = DoorSecondsChasing = 2.4f;
            LitDistance = 15f;
            ObservedDistance = 17f;
            SmotherRadius = 11f;
            SmotherSeconds = 5f;
        }

        [Header("Velocidad (m/s)")]
        [Min(0f)] public float RoamSpeed = 1.6f;
        [Min(0f)] public float InvestigateSpeed = 2.4f;
        [Tooltip("Al acercarse: cuando acaba de elegirte y cuando lleva HungerSeconds detrás de ti.")]
        public Vector2 ApproachSpeed = new Vector2(2.2f, 4.2f);
        [Min(1f)] public float HungerSeconds = 60f;
        [Tooltip("Los últimos metros los recorre despacio: da tiempo a volverse.")]
        [Min(0f)] public float CloseDistance = 4f;
        [Min(0f)] public float CloseSpeed = 1.9f;
        [Min(0f)] public float FleeSpeed = 4.8f;

        [Header("Mirada")]
        [Tooltip("Desde que dejas de mirarlo hasta que se mueve.")]
        [Min(0f)] public float ReleaseSeconds = 0.35f;
        [Tooltip("Mirarlo sin alumbrarlo lo detiene solo estos segundos. Después ahoga las luces y viene aunque lo miren: solo lo para una luz.")]
        [Min(0f)] public float PatienceSeconds = 3f;
        [Tooltip("A qué velocidad viene cuando lo miran sin luz: menos que andar, así que retroceder sirve y quedarse quieto no.")]
        [Min(0f)] public float DarkSpeed = 2.6f;
        [Min(0f)] public float SmotherCooldown = 24f;
        [Tooltip("Si lo han mirado al menos esto seguido, al apartar la vista se cambia de sitio: a la espalda de quien miraba.")]
        [Min(0f)] public float FlankAfterSeconds = 3.5f;
        [Min(0f)] public float FlankSpeed = 6.2f;
        [Tooltip("A cuántos metros por detrás de quien miraba se planta.")]
        [Min(0f)] public float FlankDistance = 2.2f;
        [Min(0f)] public float FlankSeconds = 2.5f;

        [Header("Luz")]
        [Tooltip("Alumbrarlo a menos de esta distancia lo va quemando.")]
        [Min(0f)] public float BurnDistance = 9f;
        [Min(0.1f)] public float BurnSeconds = 4.5f;
        [Tooltip("Cada vez que lo echan aguanta esta parte más.")]
        [Min(0f)] public float BurnResistance = 0.3f;

        [Header("Golpe y pausa")]
        [Min(0f)] public float WindUpSeconds = 0.45f;
        [Min(0f)] public float RecoverSeconds = 1.6f;
        [Min(0f)] public float FleeSeconds = 18f;
        [Min(0f)] public float SearchSeconds = 12f;
        public Vector2 RoamPause = new Vector2(4f, 9f);

        public override CreatureBrain CreateBrain(CreatureHabitat habitat, int seed) => new ObserverBrain(this, habitat, seed);
    }
}
