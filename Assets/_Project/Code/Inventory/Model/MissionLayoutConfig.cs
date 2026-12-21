using System;
using SomethingWaits.World;
using UnityEngine;

namespace SomethingWaits.Inventory
{
    /// <summary>
    /// Reglas de balance y respaldo para el reparto variable del laboratorio.
    /// Vive en un ScriptableObject para ajustar límites, intentos y distribución segura sin constantes dispersas.
    /// </summary>
    [CreateAssetMenu(menuName = "SOMETHING WAITS/Misión/Configuración de reparto", fileName = "MissionLayoutConfig")]
    public sealed class MissionLayoutConfig : ScriptableObject
    {
        [Header("Generadores")]
        [Tooltip("Número exacto de generadores activos que deben encenderse tras colocar el fusible.")]
        [SerializeField, Min(1)] private int requiredGenerators = 3;
        [Tooltip("Evita que dos generadores activos queden en la misma sala/zona.")]
        [SerializeField] private bool requireDistinctGeneratorZones = true;
        [Tooltip("Reparte los generadores entre los pisos disponibles cuando haya candidatos en varios pisos.")]
        [SerializeField] private bool preferMultiFloorGenerators = true;

        [Header("Objetos obligatorios y validación anti-bloqueo")]
        [Tooltip("Número máximo de intentos deterministas antes de usar respaldo o informar error al host.")]
        [SerializeField, Min(1)] private int maxAttempts = 32;
        [Tooltip("Evita agrupar objetos obligatorios en la misma zona.")]
        [SerializeField] private bool requireDistinctMandatoryZones = true;
        [Tooltip("Tarjeta negra y credencial deben aparecer en zonas distintas.")]
        [SerializeField] private bool requireDistinctCredentialZones = true;
        [Tooltip("El fusible debe aparecer dentro de la zona final (tarjeta negra + credencial) si existen puntos allí.")]
        [SerializeField] private bool requireFuseInFinalZone = true;

        [Header("Pilas")]
        [Tooltip("Cuántas pilas van seguro a sitios que no piden tarjeta ni herramienta.")]
        [SerializeField, Min(0)] private int freeBatteries = 4;

        [Serializable]
        private struct ZoneRequirement
        {
            public string Zone;
            public MissionAccessFlags Access;
        }

        [Header("Accesos que no se ven en la propia puerta")]
        [Tooltip("Lo que hace falta para llegar a una zona además de lo que declaran sus puntos. Ej.: a Criogenia se entra por el Despacho, que pide palanca.")]
        [SerializeField] private ZoneRequirement[] zoneRequirements = Array.Empty<ZoneRequirement>();

        [Tooltip("Puntos que no se usan: quedan detrás de algo y el objeto no se alcanza con la mano.")]
        [SerializeField] private string[] unusedSpots = Array.Empty<string>();

        public bool IsUnused(string spotId) => Array.IndexOf(unusedSpots, spotId) >= 0;

        /// <summary>Acceso real de una zona: lo declarado en la escena más lo que exige el camino.</summary>
        public MissionAccessFlags AccessOf(string zone, MissionAccessFlags declared)
        {
            foreach (var z in zoneRequirements)
                if (string.Equals(z.Zone, zone, StringComparison.OrdinalIgnoreCase)) declared |= z.Access;
            return declared;
        }

        /// <summary>Lo que pide cada dificultad (D-20). Índice = <see cref="MatchDifficulty"/>.</summary>
        [Serializable]
        public struct DifficultyItems
        {
            [Tooltip("Fusibles que pide el panel central. El segundo aparece en un cuadro eléctrico (tarjeta amarilla).")]
            [Min(1)] public int Fuses;
            [Tooltip("La tarjeta amarilla es obligatoria. Sin ella solo hace falta un fusible.")]
            public bool YellowRequired;
            [Tooltip("La tarjeta negra está en la caja fuerte: hace falta la nota con el código.")]
            public bool BlackKeyInSafe;
        }

        [Header("Objetos según la dificultad (D-20): Fácil, Normal, Difícil, Pesadilla")]
        [SerializeField] private DifficultyItems[] byDifficulty =
        {
            new() { Fuses = 1, YellowRequired = false, BlackKeyInSafe = false },
            new() { Fuses = 2, YellowRequired = true, BlackKeyInSafe = false },
            new() { Fuses = 2, YellowRequired = true, BlackKeyInSafe = true },
            new() { Fuses = 2, YellowRequired = true, BlackKeyInSafe = true },
        };

        public static DifficultyItems DefaultItems(MatchDifficulty difficulty) => difficulty switch
        {
            MatchDifficulty.Facil => new DifficultyItems { Fuses = 1 },
            MatchDifficulty.Normal => new DifficultyItems { Fuses = 2, YellowRequired = true },
            _ => new DifficultyItems { Fuses = 2, YellowRequired = true, BlackKeyInSafe = true },
        };

        public DifficultyItems ItemsFor(MatchDifficulty difficulty) =>
            byDifficulty != null && (int)difficulty < byDifficulty.Length ? byDifficulty[(int)difficulty] : DefaultItems(difficulty);

        [Header("Distribución de respaldo (opcional)")]
        [Tooltip("Índices de punto de respaldo por objeto (mismo orden que ItemScatter.items). Vacío = sin respaldo.")]
        [SerializeField] private int[] fallbackItemSpotIndices = Array.Empty<int>();
        [Tooltip("Índices ORIGINALES de generadores de respaldo en LabMission.generatorCandidates.")]
        [SerializeField] private int[] fallbackGeneratorIndices = Array.Empty<int>();

        public int RequiredGenerators => requiredGenerators;
        public int MaxAttempts => maxAttempts;

        public MissionLayoutRules ToRules() => new()
        {
            RequiredGenerators = requiredGenerators,
            MaxAttempts = maxAttempts,
            RequireDistinctMandatoryZones = requireDistinctMandatoryZones,
            RequireDistinctGeneratorZones = requireDistinctGeneratorZones,
            PreferMultiFloorGenerators = preferMultiFloorGenerators,
            RequireDistinctCredentialZones = requireDistinctCredentialZones,
            RequireFuseInFinalZone = requireFuseInFinalZone,
            FreeBatteries = freeBatteries,
        };

        public FallbackLayoutSpec? ToFallback()
        {
            if ((fallbackItemSpotIndices == null || fallbackItemSpotIndices.Length == 0) &&
                (fallbackGeneratorIndices == null || fallbackGeneratorIndices.Length == 0))
                return null;
            return new FallbackLayoutSpec(fallbackItemSpotIndices, fallbackGeneratorIndices);
        }
    }
}
