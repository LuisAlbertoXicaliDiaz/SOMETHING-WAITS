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
            StrikeReach = 2.7f;
            LungeSpeed = 4.2f;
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
        [Tooltip("Un ruido fuerte cerca de su zona la agranda: veces el umbral de oído que cuenta como fuerte.")]
        [Min(1f)] public float LoudNoiseFactor = 2.5f;
        [Tooltip("Hasta cuántos metros fuera de su zona le afecta un ruido fuerte.")]
        [Min(0f)] public float LoudNoiseReach = 9f;
        [Tooltip("Cuánto crece la zona por cada ruido fuerte, y el máximo que puede crecer así.")]
        [Min(0f)] public float NoiseGrowth = 3f;
        [Min(0f)] public float NoiseGrowthMax = 8f;
        [Tooltip("Metros por segundo que la zona vuelve a su tamaño cuando no hay ruido.")]
        [Min(0f)] public float NoiseGrowthDecay = 0.08f;
        [Tooltip("Cuando la presa sale de su zona, aún la sigue este rato antes de rendirse.")]
        [Min(0f)] public float OutsideChaseSeconds = 2.5f;
        [Tooltip("Sin sentido de vuelta a casa: más allá de esta distancia fuera de su zona se rinde aunque la vea.")]
        [Min(0f)] public float OutsideChaseLimit = 9f;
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
        [Min(0f)] public float WindUpSeconds = 0.75f;
        [Min(0f)] public float HitRecoverSeconds = 1.1f;
        [Tooltip("Al fallar, el puño se le queda clavado.")]
        [Min(0f)] public float MissRecoverSeconds = 2.4f;

        [Header("Dentro de la pared (D-22)")]
        [Tooltip("Apagado: el Residente de siempre, que anda por los pasillos.")]
        public bool LivesInWall = true;
        [Tooltip("Hasta dónde llega el brazo desde la pared.")]
        [Min(0.5f)] public float WallReach = 1.9f;
        [Tooltip("La pared se abomba y cruje antes de que salga.")]
        [Min(0.1f)] public float WallWindUpSeconds = 0.95f;
        [Tooltip("A partir de aquí el brazo ya no corrige.")]
        [Min(0f)] public float WallAimSeconds = 0.6f;
        [Min(0f)] public float WallCooldown = 6f;
        [Tooltip("Sin ruido durante este rato, deja de saber dónde está nadie.")]
        [Min(0f)] public float WallMemorySeconds = 2.5f;
        [Range(0.2f, 1f)] public float WallSpeed = 0.85f;

        [Header("Salida completa (D-22)")]
        [Tooltip("Ruidos fuertes que la sacan entera de la pared, y en cuánto tiempo.")]
        [Min(1)] public int FullExitNoises = 3;
        [Min(1f)] public float FullExitWindow = 40f;
        [Tooltip("Correr o golpear sin parar cuenta como un solo ruido cada este rato.")]
        [Min(0f)] public float FullExitNoiseGap = 4f;
        [Tooltip("La pared revienta poco a poco antes de que salga.")]
        [Min(0.5f)] public float FullExitWarnSeconds = 1.7f;
        [Tooltip("Lo que anda suelta antes de volver a la pared.")]
        [Min(1f)] public float LooseSeconds = 15f;
        [Tooltip("Persiguiendo fuera de la pared: algo más que andando. Más rápido, alcanza siempre a quien agota la estamina.")]
        [Min(0f)] public float LooseSpeed = 3.6f;
        [Min(0f)] public float FullExitCooldown = 180f;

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
