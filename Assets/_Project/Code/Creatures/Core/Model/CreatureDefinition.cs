using UnityEngine;

namespace SomethingWaits.Creatures.Core
{
    /// <summary>Datos comunes de una criatura. Cada criatura añade los suyos y crea su cerebro.</summary>
    public abstract class CreatureDefinition : ScriptableObject
    {
        [Header("Vista")]
        [Min(0f)] public float ViewDistance = 13f;
        [Tooltip("Medio ángulo de visión clara.")]
        [Range(0f, 180f)] public float ViewHalfAngle = 55f;
        [Tooltip("Medio ángulo de visión periférica (más lenta).")]
        [Range(0f, 180f)] public float PeripheralHalfAngle = 95f;
        [Tooltip("A esta distancia nota a alguien aunque no lo mire.")]
        [Min(0f)] public float TouchDistance = 1.8f;
        [Tooltip("Segundos para estar segura: de cerca y al límite de la vista.")]
        public Vector2 CertaintySeconds = new Vector2(0.25f, 2.2f);
        [Tooltip("Atención que pierde por segundo al dejar de ver.")]
        [Min(0f)] public float AttentionDecay = 0.4f;

        [Tooltip("Si vio a alguien hace menos de esto cuando se esconde, sabe dónde está.")]
        [Min(0f)] public float WitnessSeconds = 0.8f;
        [Tooltip("Cuánto recuerda un escondite en el que vio meterse a alguien.")]
        [Min(0f)] public float HideoutMemorySeconds = 14f;

        [Header("Oído")]
        [Tooltip("Intensidad percibida mínima para reaccionar (escala 0–100).")]
        [Min(0f)] public float HearingThreshold = 2f;
        [Tooltip("Parte del ruido que pasa por cada obstáculo.")]
        [Range(0f, 1f)] public float WallTransmission = 0.6f;

        [Header("Olfato")]
        [Min(0f)] public float SmellRadius = 3.2f;

        [Tooltip("Huele la sangre de quien ha caído hasta esta distancia. 0 = no la huele.")]
        [Min(0f)] public float BloodRadius = 0f;
        [Tooltip("Cuánto dura ese olor.")]
        [Min(0f)] public float BloodSeconds = 90f;

        [Header("Golpe")]
        [Tooltip("Entre centros: la cabeza sobresale ~1.4 m, así que más cerca atravesaría al jugador.")]
        [Min(0f)] public float AttackDistance = 2.3f;
        [Tooltip("Alcance real en el momento del golpe: apartarse a tiempo lo evita.")]
        [Min(0f)] public float StrikeReach = 2.9f;
        [Tooltip("Avanza a esta velocidad durante casi todo el aviso: más que correr, así que retroceder no basta para librarse.")]
        [Min(0f)] public float LungeSpeed = 6.2f;
        [Tooltip("Parte del aviso en la que aún avanza y corrige. Después se queda vendida: un margen corto para esquivar de lado.")]
        [Range(0f, 1f)] public float LungeFraction = 0.85f;
        [Tooltip("Máximo que se alarga el aviso para compensar la latencia de la presa (s).")]
        [Min(0f)] public float MaxLatencyGrace = 0.15f;

        [Header("Te mira y se va")]
        [Tooltip("Probabilidad (por minuto) de que, al ver a alguien de lejos mientras ronda, se quede mirándolo y se marche. 0 = nunca.")]
        [Range(0f, 1f)] public float WatchChance;
        [Tooltip("No antes de estos segundos de vida: la primera vez que aparece, caza.")]
        [Min(0f)] public float WatchAfterSeconds = 45f;
        [Tooltip("A qué velocidad se aleja después de mirar (m/s).")]
        [Min(0.1f)] public float WatchLeaveSpeed = 2.2f;

        [Header("Puertas")]
        [Tooltip("Si no, una puerta cerrada la detiene.")]
        public bool OpensDoors = true;
        [Min(0f)] public float DoorSecondsCalm = 2.6f;
        [Min(0f)] public float DoorSecondsChasing = 1.7f;
        [Min(0f)] public float DoorSecondsRetreating = 0.6f;
        [Tooltip("Hasta dónde cierra puertas de golpe. 0 = no sabe hacerlo.")]
        [Min(0f)] public float SealRadius = 0f;

        [Header("Luz")]
        [Tooltip("Ve la luz que se escapa de un escondite hasta esta distancia.")]
        [Min(0f)] public float LeakedLightDistance = 9f;
        [Tooltip("Nota que la alumbran hasta esta distancia.")]
        [Min(0f)] public float LitDistance = 14f;
        [Tooltip("Cuánto más deprisa se fija en quien va sin luz. 1 = igual que con luz.")]
        [Min(0f)] public float DarkAttention = 1f;
        [Min(0f)] public float SmotherRadius = 13f;
        [Min(0f)] public float SmotherSeconds = 7f;

        /// <summary>Acechando no se la nota: ni latido, ni silencio, ni luces que tiemblan.</summary>
        public virtual bool HidesWhileStalking => false;

        [Header("Saberse observada")]
        [Tooltip("Hasta dónde nota que la miran a simple vista. 0 = le da igual.")]
        [Min(0f)] public float ObservedDistance = 0f;
        [Tooltip("Lo mismo con las luces ahogadas. Una linterna que la alumbre cuenta siempre.")]
        [Min(0f)] public float ObservedInDarkDistance = 4.5f;
        [Tooltip("Medio ángulo de la vista de una persona.")]
        [Range(0f, 90f)] public float ObserverHalfAngle = 48f;

        [Header("Adaptación en partida (se olvida al acabar, D-10)")]
        public AdaptationSettings Adaptation = AdaptationSettings.Default;
        [Tooltip("Costumbres de los jugadores: rutas, escondites, esquivas y qué táctica le funciona.")]
        public PatternSettings Patterns = PatternSettings.Default;

        /// <summary>Su cuerpo está donde su cabeza y no sobre el suelo que pisa: así se comprueba si una luz le da (las que van por el techo).</summary>
        public virtual bool BodyFollowsHead => false;

        public abstract CreatureBrain CreateBrain(CreatureHabitat habitat, int seed);
    }
}
