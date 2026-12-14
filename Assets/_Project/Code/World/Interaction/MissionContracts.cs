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
        AnyTool = Screwdriver | Crowbar,
        MandatoryRoles = RedKeycard | Screwdriver | Crowbar | BlackKeycard | Credential | Fuse,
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

        bool ServerEnsureLayout(IReadOnlyList<GeneratorCandidateInfo> generators, int? seedOverride = null);
    }
}
