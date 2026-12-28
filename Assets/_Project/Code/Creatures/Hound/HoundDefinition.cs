using SomethingWaits.Creatures.Core;
using UnityEngine;

namespace SomethingWaits.Creatures.Hound
{
    /// <summary>
    /// Datos de Dogdi, The Hound. Diseño aprobado por el usuario (2026-12-26, Docs/design/DOGDI.md); los números se ajustan en pruebas.
    /// Las listas van por dificultad: Fácil, Normal, Difícil, Pesadilla.
    /// </summary>
    [CreateAssetMenu(menuName = "SOMETHING WAITS/Criaturas/The Hound", fileName = "Hound")]
    public sealed class HoundDefinition : CreatureDefinition
    {
        public HoundDefinition()
        {
            ViewDistance = 14f;
            ViewHalfAngle = 80f;
            PeripheralHalfAngle = 130f;
            TouchDistance = 1.2f;
            CertaintySeconds = new Vector2(0.2f, 1.2f);
            HearingThreshold = 2f;
            SmellRadius = 0f;
            HideoutMemorySeconds = 0f;
            AttackDistance = 1.7f;
            StrikeReach = 2.2f;
            LungeSpeed = 5.6f;
            OpensDoors = false;
        }

        [Header("Acecho")]
        [Tooltip("Descanso entre ataques (s).")]
        public float[] RestSeconds = { 45f, 30f, 20f, 14f };
        [Tooltip("Cuánto persigue (s).")]
        public float[] ChaseSeconds = { 4f, 5f, 6f, 7f };
        [Tooltip("Se tienen que haber visto sus ojos este tiempo seguido antes de que ladre.")]
        [Min(0f)] public float EyesBeforeLeap = 1.5f;
        [Tooltip("Desde cuándo salta. Más cerca, se echa a correr directamente.")]
        public Vector2 LeapFrom = new(4f, 7f);
        [Tooltip("El ladrido avisa con este margen.")]
        [Min(0f)] public float BarkLead = 0.7f;
        [Tooltip("Luz seguida en la cara que lo hace desistir cuando ya ha saltado (s). Mientras ladra no cuenta.")]
        public float[] DriveOffSeconds = { 1f, 1.5f, 2f, 2.5f };
        [Tooltip("Si lo echan con la luz a mitad de un ataque, descansa solo esta parte.")]
        [Range(0f, 1f)] public float DrivenOffRestFactor = 0.5f;
        [Tooltip("Alumbrado con alguien a menos de esto, se planta y ataca en vez de irse.")]
        [Min(0f)] public float StandGroundDistance = 9f;
        [Tooltip("Lo que aguanta una luz sin ver a quién la lleva: se vuelve a mirar.")]
        [Min(0f)] public float LightPatience = 0.6f;
        [Tooltip("Si lo echan con la luz de su rincón, no ataca durante esto.")]
        [Min(0f)] public float RelocateRestSeconds = 3f;
        [Tooltip("Con este tiempo en un rincón, un ruido lo lleva a otro más cercano a él.")]
        [Min(0f)] public float RelocateSeconds = 25f;

        [Header("La celda")]
        [Tooltip("A menos de esto de la puerta, la primera vez solo avisa.")]
        [Min(0f)] public float WarnDistance = 6f;
        [Tooltip("Cuánto sigue de guardia desde la última señal de que hay alguien dentro.")]
        [Min(0f)] public float GuardSeconds = 12f;
        [Tooltip("Sin nada que guardar, descansa esto de más.")]
        [Min(1f)] public float LootedRestFactor = 2f;
        [Min(0f)] public float HowlSeconds = 4.5f;

        [Header("Velocidad (m/s): el jugador corre a 5,2")]
        [Min(0f)] public float LeapSpeed = 7f;
        [Min(0f)] public float ChaseSpeed = 5.6f;
        [Min(0f)] public float RetreatSpeed = 5f;
        [Min(0f)] public float GuardSpeed = 3f;

        [Header("Mordisco")]
        [Min(0f)] public float WindUpSeconds = 0.4f;

        public float Rest(int difficulty) => RestSeconds[Mathf.Clamp(difficulty, 0, RestSeconds.Length - 1)];
        public float Chase(int difficulty) => ChaseSeconds[Mathf.Clamp(difficulty, 0, ChaseSeconds.Length - 1)];

        public float DriveOff(int difficulty) => DriveOffSeconds[Mathf.Clamp(difficulty, 0, DriveOffSeconds.Length - 1)];

        /// <summary>De él solo se ven los ojos: ni latido ni luces que tiemblan.</summary>
        public override bool HidesWhileStalking => true;

        /// <summary>Quien lo hace aparecer es <see cref="HoundHome"/>, que sabe dónde vive.</summary>
        public override CreatureBrain CreateBrain(CreatureHabitat habitat, int seed) => new HoundBrain(this, HoundHome.Current, HoundHome.Difficulty, seed);
    }
}
