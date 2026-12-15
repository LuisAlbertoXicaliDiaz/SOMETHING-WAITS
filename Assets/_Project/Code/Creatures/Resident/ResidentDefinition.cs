using SomethingWaits.Creatures.Core;
using UnityEngine;

namespace SomethingWaits.Creatures.Resident
{
    /// <summary>
    /// Datos del Residente (CREATURES.md §2). Es dueño de un trozo del edificio: dentro lo nota todo, fuera os deja ir.
    /// Valores de PROTOTIPO (Claude Code, provisional).
    /// </summary>
    [CreateAssetMenu(menuName = "SOMETHING WAITS/Criaturas/Residente", fileName = "Resident")]
    public sealed class ResidentDefinition : CreatureDefinition
    {
        public ResidentDefinition()
        {
            ViewDistance = 11f;
            ViewHalfAngle = 50f;
            PeripheralHalfAngle = 85f;
            CertaintySeconds = new Vector2(0.4f, 2.2f);
            HideoutMemorySeconds = 0f;
            HearingThreshold = 1.0f;
            WallTransmission = 0.92f; // está conectado a las paredes
            SmellRadius = 0f;
            AttackDistance = 1.95f;
            StrikeReach = 2.35f;
            LungeSpeed = 2.2f;
            DoorSecondsCalm = 1.4f; // en su casa las puertas ceden
            DoorSecondsChasing = 1.1f;
            DoorSecondsRetreating = 0.5f;
            LeakedLightDistance = 6f;
            SmotherRadius = 12f;
            SmotherSeconds = 4f;
            SealRadius = 9f;
        }

        [Header("Su zona (m)")]
        [Min(1f)] public float StartRadius = 10f;
        [Min(1f)] public float GrownRadius = 20f;
        [Tooltip("Segundos sin energía que tarda en crecer del todo.")]
        [Min(1f)] public float GrowSeconds = 420f;
        [Tooltip("Con la energía restaurada su zona encoge a esta parte.")]
        [Range(0.2f, 1f)] public float PoweredShare = 0.6f;
        [Tooltip("Persigue hasta esta distancia fuera de su zona.")]
        [Min(0f)] public float Leash = 5f;
        [Tooltip("A quien tiene a esta distancia no lo deja pasar, aunque esté justo fuera de su zona.")]
        [Min(0f)] public float PersonalSpace = 6.5f;
        [Tooltip("Sin notar a nadie, se muda a otra parte del edificio.")]
        [Min(10f)] public float MoveHouseSeconds = 110f;

        [Header("Velocidad (m/s)")]
        [Min(0f)] public float RoamSpeed = 1.15f;
        [Min(0f)] public float InvestigateSpeed = 2.4f;
        [Tooltip("Dentro de su zona: más que andando, menos que corriendo.")]
        [Min(0f)] public float ChaseSpeed = 4.25f;
        [Min(0f)] public float OutsideSpeed = 3.3f;
        [Tooltip("Con energía va más despacio.")]
        [Range(0.2f, 1f)] public float PoweredSpeed = 0.82f;

        [Header("Golpe con el brazo grande")]
        [Min(0f)] public float WindUpSeconds = 0.95f;
        [Min(0f)] public float HitRecoverSeconds = 1.1f;
        [Tooltip("Al fallar, el puño se le queda clavado.")]
        [Min(0f)] public float MissRecoverSeconds = 2.4f;

        [Header("Esperas")]
        [Tooltip("Ruge antes de ir a por alguien.")]
        [Min(0f)] public float AlertSeconds = 1.25f;
        [Tooltip("Cada cuánto mira hacia otro lado mientras está quieto.")]
        public Vector2 LookSeconds = new Vector2(2.5f, 5f);
        public Vector2 DormantSeconds = new Vector2(9f, 18f);
        [Min(0f)] public float LoseSightSeconds = 3.5f;
        [Min(0f)] public float SearchSeconds = 7f;
        [Min(0f)] public float SealCooldown = 16f;

        public override CreatureBrain CreateBrain(CreatureHabitat habitat, int seed) => new ResidentBrain(this, habitat, seed);
    }
}
