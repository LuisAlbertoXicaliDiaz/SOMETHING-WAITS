using UnityEngine;

namespace SomethingWaits.World
{
    /// <summary>
    /// Parámetros de balance de las misiones sorpresa (ScriptableObject).
    /// </summary>
    [CreateAssetMenu(menuName = "SOMETHING WAITS/Misión sorpresa/Ajustes", fileName = "SurpriseSettings")]
    public sealed class SurpriseSettings : ScriptableObject
    {
        [Header("La camioneta no arranca")]
        [Tooltip("Segundos manteniendo pulsado para montar cada pieza en la camioneta.")]
        [Min(0.1f)] public float MountSeconds = 4f;
        [Tooltip("Segundos que tarda el cargador de la garita en cargar la batería.")]
        [Min(0.1f)] public float ChargeSeconds = 25f;
        [Tooltip("Segundos entre pulsos de ruido mientras el cargador está funcionando.")]
        [Min(0.5f)] public float ChargerNoiseInterval = 5f;
        [Tooltip("Escala sobre StimulusType.Machinery mientras el cargador zumba.")]
        [Range(0.05f, 2f)] public float ChargerNoiseScale = 0.35f;
        [Tooltip("Segundos entre pulsos de ruido mientras se monta una pieza.")]
        [Min(0.25f)] public float MountNoiseInterval = 1f;
        [Tooltip("Escala sobre StimulusType.DoorSlow mientras se monta una pieza.")]
        [Range(0.05f, 2f)] public float MountNoiseScale = 0.35f;

        [Header("Presión en Criogenia")]
        [Tooltip("Segundos seguidos con la aguja en lo verde para que quede hecho.")]
        [Min(0.5f)] public float PressureHoldSeconds = 8f;
        [Tooltip("Puntos por encima de lo buscado a partir de los que empieza lo rojo.")]
        [Min(1f)] public float PressureRedFrom = 15f;
        [Tooltip("Escala sobre StimulusType.Machinery cuando la línea revienta.")]
        [Range(0.05f, 2f)] public float BurstNoiseScale = 1.2f;
        [Tooltip("Escala sobre StimulusType.DoorSlow al girar una válvula.")]
        [Range(0.05f, 2f)] public float ValveNoiseScale = 0.6f;

        [Header("Pedir auxilio")]
        [Tooltip("Grados por segundo que gira la antena mientras se mantiene un botón.")]
        [Min(1f)] public float AntennaSpeed = 14f;
        [Tooltip("Grados de error con los que la señal ya cuenta como limpia.")]
        [Min(0.5f)] public float AntennaTolerance = 5f;
        [Tooltip("Segundos entre pulsos de ruido de la antena mientras transmite.")]
        [Min(0.5f)] public float AntennaNoiseInterval = 5f;
        [Tooltip("Escala sobre StimulusType.Machinery de la antena al transmitir.")]
        [Range(0.05f, 2f)] public float AntennaNoiseScale = 0.8f;
        [Tooltip("Escala sobre StimulusType.Machinery del interruptor que salta.")]
        [Range(0.05f, 2f)] public float BreakerNoiseScale = 0.45f;

        [Header("El traslado")]
        [Tooltip("Segundos manteniendo pulsado para soltar la cápsula de la pared.")]
        [Min(0.1f)] public float ReleaseSeconds = 4f;
        [Tooltip("Velocidad de quien la lleva (m/s). Andar son 3,2.")]
        [Min(0.5f)] public float CarrySpeed = 2.6f;
        [Tooltip("Segundos en el suelo hasta que se calma.")]
        [Min(0.5f)] public float CalmSeconds = 6f;
        [Tooltip("Metros a los que se oye cada latido: tranquilo, acelerado y desbocado.")]
        public Vector3 HeartRange = new(5f, 10f, 18f);
        [Tooltip("Segundos entre latidos: tranquilo, acelerado y desbocado.")]
        public Vector3 HeartInterval = new(1.3f, 0.8f, 0.45f);
        [Tooltip("Escala sobre StimulusType.Machinery al soltarla de la pared y al caerse.")]
        [Range(0.05f, 2f)] public float CapsuleNoiseScale = 0.5f;

        /// <summary>Lo que cambia con la dificultad.</summary>
        [System.Serializable]
        public struct Level
        {
            [Tooltip("Presión: puntos a cada lado de lo buscado que cuentan como verde. Tiene que coincidir con la franja del manómetro.")]
            [Min(1f)] public float PressureTolerance;
            [Tooltip("Presión: segundos en rojo hasta que revienta.")]
            [Min(1f)] public float PressureRedSeconds;
            [Tooltip("Auxilio: segundos de transmisión.")]
            [Min(5f)] public float TransmitSeconds;
            [Tooltip("Auxilio: veces que se cae la línea.")]
            [Min(0)] public int LineDrops;
            [Tooltip("Traslado: segundos que la lleva la misma persona hasta que se acelera.")]
            [Min(1f)] public float HeartFast;
            [Tooltip("Traslado: y hasta que se desboca.")]
            [Min(1f)] public float HeartWild;
        }

        [Header("Por dificultad: fácil, normal, difícil y pesadilla")]
        public Level Easy = new() { PressureTolerance = 6f, PressureRedSeconds = 10f, TransmitSeconds = 45f, LineDrops = 2, HeartFast = 17f, HeartWild = 35f };
        public Level Normal = new() { PressureTolerance = 4f, PressureRedSeconds = 7f, TransmitSeconds = 60f, LineDrops = 2, HeartFast = 12f, HeartWild = 25f };
        public Level Hard = new() { PressureTolerance = 3f, PressureRedSeconds = 5f, TransmitSeconds = 75f, LineDrops = 3, HeartFast = 10f, HeartWild = 20f };
        public Level Nightmare = new() { PressureTolerance = 2f, PressureRedSeconds = 4f, TransmitSeconds = 90f, LineDrops = 3, HeartFast = 8f, HeartWild = 16f };

        public Level For(MatchDifficulty difficulty) => difficulty switch
        {
            MatchDifficulty.Facil => Easy,
            MatchDifficulty.Dificil => Hard,
            MatchDifficulty.Pesadilla => Nightmare,
            _ => Normal,
        };

        private static SurpriseSettings fallback;
        /// <summary>Sin archivo asignado, los valores de serie.</summary>
        public static SurpriseSettings Or(SurpriseSettings given) => given != null ? given : fallback != null ? fallback : fallback = CreateInstance<SurpriseSettings>();

        [Header("Reparto de piezas")]
        [Tooltip("Distancia mínima (en metros) entre cada pieza y el sitio donde se usa.")]
        [Min(0f)] public float MinPieceDistance = 20f;
    }
}
