using System;
using System.Collections.Generic;
using UnityEngine;

namespace SomethingWaits.World
{
    /// <summary>
    /// Accesos o requisitos de progresión del laboratorio. Se combinan como máscara de bits
    /// para validar rutas sin bloqueos (softlocks) de forma determinista.
    /// </summary>
    [Flags]
    public enum MissionAccessFlags : uint
    {
        None = 0,
        RedKeycard = 1u << 0,
        Screwdriver = 1u << 1,
        Crowbar = 1u << 2,
        BlackKeycard = 1u << 3,
        Credential = 1u << 4,
        FinalZone = BlackKeycard | Credential,
        FuseInstalled = 1u << 5,
        PowerRestored = 1u << 6,
        // D-20 (usuario, 2026-12-17): tarjetas de colores, cizalla y caja fuerte.
        BlueKeycard = 1u << 7,
        GreenKeycard = 1u << 8,
        YellowKeycard = 1u << 9,
        BoltCutter = 1u << 10,
        SafeCode = 1u << 11,
        /// <summary>Persiana del Muelle: atajo, nunca la única ruta.</summary>
        Crank = 1u << 12,
        /// <summary>Llave del candado de la celda de Dogdi, en el Bioterio.</summary>
        CellKey = 1u << 13,
    }

    /// <summary>
    /// Papel funcional de un objeto dentro de la misión variable del laboratorio.
    /// Permite que cada punto de aparición declare qué tipos de objeto admite.
    /// </summary>
    [Flags]
    public enum MissionItemRole : uint
    {
        None = 0,
        RedKeycard = 1u << 0,
        Screwdriver = 1u << 1,
        Crowbar = 1u << 2,
        BlackKeycard = 1u << 3,
        Credential = 1u << 4,
        Fuse = 1u << 5,
        Battery = 1u << 6,
        // D-20 (usuario, 2026-12-17).
        BlueKeycard = 1u << 7,
        GreenKeycard = 1u << 8,
        YellowKeycard = 1u << 9,
        BoltCutter = 1u << 10,
        /// <summary>Vial de muestra: se analiza en el escáner de Dirección y sin él el ascensor no arranca.</summary>
        Vial = 1u << 11,
        /// <summary>Manivela de la persiana del muelle: atajo opcional.</summary>
        Crank = 1u << 12,
        /// <summary>Nota con el código de la caja fuerte (cambia en cada partida).</summary>
        CodeNote = 1u << 13,
        /// <summary>Llave de anilla: abre el candado de la celda del Bioterio, donde está la credencial.</summary>
        CellKey = 1u << 14,
        AnyTool = Screwdriver | Crowbar,
        ColorKeycards = BlueKeycard | GreenKeycard | YellowKeycard,
        MandatoryRoles = RedKeycard | Screwdriver | Crowbar | BlackKeycard | Credential | Fuse | ColorKeycards | BoltCutter | Vial | CellKey,
    }

    /// <summary>
    /// Algo que se cierra con llave: puertas, contenedores, escáner. Lo usan las cerraduras de Inventario
    /// sin que World dependa de Inventario.
    /// </summary>
    public interface ILockable
    {
        bool IsLocked { get; }
        /// <summary>Solo host.</summary>
        void ServerSetLocked(bool locked);
    }

    /// <summary>
    /// Código de la caja fuerte de esta partida (D-20). Sale de la semilla que el host replica, así que todos los equipos
    /// ven el mismo número sin mandarlo aparte. Solo se ve al leer la nota.
    /// </summary>
    public static class SafeCombination
    {
        private static int seed;
        private static bool known;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() { seed = 0; known = false; }

        /// <summary>Lo llama la misión en cada equipo cuando llega la semilla.</summary>
        public static void SetSeed(int matchSeed) { seed = matchSeed; known = true; }

        public static bool Known => known;
        public static int Code => CodeFor(seed);

        /// <summary>Cuatro cifras (1000–9999) a partir de la semilla; nunca empieza por cero para leerse bien.</summary>
        public static int CodeFor(int matchSeed)
        {
            unchecked
            {
                uint h = (uint)matchSeed * 0x9E3779B1u;
                h ^= h >> 15;
                h *= 0x85EBCA77u;
                h ^= h >> 13;
                return 1000 + (int)(h % 9000u);
            }
        }

        public static string Spaced(int code) => string.Join(" ", code.ToString().ToCharArray());
    }

    /// <summary>
    /// Permite a Misiones consultar qué roles de misión lleva un jugador sin depender del módulo Inventory.
    /// </summary>
    public interface IMissionItemCarrier
    {
        MissionItemRole CarriedRoles { get; }
    }

    /// <summary>
    /// Descripción pura de un generador candidato para la selección variable del host.
    /// <see cref="Index"/> conserva SIEMPRE el índice original del arreglo en Unity (aun si existen huecos nulos).
    /// </summary>
    public readonly struct GeneratorCandidateInfo
    {
        public readonly int Index;
        public readonly string Id;
        public readonly string Zone;
        public readonly int Floor;
        public readonly Vector3 Position;
        public readonly MissionAccessFlags RequiredAccess;

        public GeneratorCandidateInfo(int index, string id, string zone, int floor, Vector3 position, MissionAccessFlags requiredAccess)
        {
            Index = index;
            Id = id ?? string.Empty;
            Zone = zone ?? string.Empty;
            Floor = floor;
            Position = position;
            RequiredAccess = requiredAccess;
        }
    }

    /// <summary>
    /// Puente entre Inventario (reparto) y Misiones (host): el host genera y valida una sola distribución
    /// por partida y Misiones lee el resultado sin crear dependencias prohibidas entre módulos.
    /// </summary>
    public interface IMissionLayoutProvider
    {
        bool UsesVariableLayout { get; }
        bool LayoutValid { get; }
        bool UsedFallback { get; }
        int ActiveSeed { get; }
        int ActiveGeneratorMask { get; }
        int RequiredGeneratorCount { get; }
        string LastLayoutError { get; }
        /// <summary>Fusibles que pide el panel central en esta partida (D-20: según la dificultad).</summary>
        int RequiredFuses { get; }

        bool ServerEnsureLayout(IReadOnlyList<GeneratorCandidateInfo> generators, int? seedOverride = null);
    }

    /// <summary>
    /// Puente entre Misiones e Inventario para aplicar variaciones de partida con la misma semilla
    /// del reparto tras colocar los objetos, sin acoplar Misiones con Inventory.
    /// </summary>
    public interface IMatchVariationApplier
    {
        bool ServerApplyVariations(int seed);
    }
}
