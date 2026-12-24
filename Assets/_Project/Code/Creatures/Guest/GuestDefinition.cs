using SomethingWaits.Creatures.Core;
using UnityEngine;

namespace SomethingWaits.Creatures.Guest
{
    /// <summary>
    /// Datos de El Huésped (nombre provisional). Oye muy bien y ve mal de lejos; anda despacio y acelera cuanto más rato te ve.
    /// Valores de PROTOTIPO (Claude Code, provisional).
    /// </summary>
    [CreateAssetMenu(menuName = "SOMETHING WAITS/Criaturas/Huésped", fileName = "Guest")]
    public sealed class GuestDefinition : CreatureDefinition
    {
        public GuestDefinition()
        {
            ViewDistance = 10f;
            ViewHalfAngle = 50f;
            PeripheralHalfAngle = 80f;
            CertaintySeconds = new Vector2(0.35f, 2.8f);
            HearingThreshold = 1.2f;
            WallTransmission = 0.8f;
            SmellRadius = 0f; // no huele: lo suyo es el oído
            AttackDistance = 1.35f;
            StrikeReach = 2.3f;
            LungeSpeed = 5.2f; // lo mismo que corre un jugador: a bocajarro ya no se le echa encima más deprisa que él
            DoorSecondsCalm = 2.2f;
            DoorSecondsChasing = 1.4f;
            SmotherRadius = 0f;
            Adaptation.HideoutEvidenceRadius = 2.2f;
        }

        [Header("Velocidad (m/s)")]
        [Min(0f)] public float RoamSpeed = 1.15f;
        [Min(0f)] public float InvestigateSpeed = 2.3f;
        [Min(0f)] public float SearchSpeed = 1.9f;
        [Tooltip("Al empezar a perseguir y cuando lleva AccelerateSeconds viéndote sin parar. Esconderse de su vista lo devuelve al principio.")]
        public Vector2 ChaseSpeed = new Vector2(2.6f, 4.6f);
        [Min(0.1f)] public float AccelerateSeconds = 7f;
        [Min(0f)] public float LeaveSpeed = 2.2f;

        [Header("Escuchar")]
        [Tooltip("Se queda quieto y escucha antes de ir hacia un ruido.")]
        [Min(0f)] public float ListenSeconds = 1.5f;
        [Tooltip("Cuánto recuerda un ruido.")]
        [Min(0f)] public float NoiseMemorySeconds = 30f;
        [Tooltip("Un ruido a esta distancia de un escondite lo hace sospechoso.")]
        [Min(0f)] public float ClueRadius = 2.2f;

        [Header("Mirar fijamente")]
        [Tooltip("A partir de esta distancia se para y te mira antes de ir a por ti.")]
        [Min(0f)] public float StareFrom = 5f;
        [Min(0f)] public float StareSeconds = 2.4f;
        [Min(0f)] public float WarnSeconds = 0.9f;

        [Header("Registrar")]
        [Min(0f)] public float LoseSightSeconds = 2f;
        [Tooltip("Radio en el que busca salas y escondites.")]
        [Min(0f)] public float SearchRadius = 13f;
        [Min(1)] public int SearchPlaces = 4;
        public Vector2 LookAroundSeconds = new Vector2(1.2f, 2.4f);
        [Min(0f)] public float InspectSeconds = 2.8f;
        [Tooltip("Al perderte, hasta dónde calcula que has podido llegar.")]
        [Min(0f)] public float CutOffDistance = 8f;

        [Header("Golpe y pausa")]
        [Min(0f)] public float WindUpSeconds = 0.45f;
        [Min(0f)] public float RecoverSeconds = 1.8f;
        [Min(0f)] public float LeaveSeconds = 14f;

        [Header("Presión")]
        public Vector2 RoamPause = new Vector2(1.5f, 4f);
        [Tooltip("Durante este tiempo ronda cerca de donde notó actividad por última vez.")]
        [Min(0f)] public float RumorSeconds = 60f;

        public override CreatureBrain CreateBrain(CreatureHabitat habitat, int seed) => new GuestBrain(this, habitat, seed);
    }
}
