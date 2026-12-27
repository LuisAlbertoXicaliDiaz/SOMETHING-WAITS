using System;
using System.Collections.Generic;
using SomethingWaits.World;
using UnityEngine;

namespace SomethingWaits.Inventory
{
    /// <summary>
    /// Punto preparado en el mapa (mesa, estante, caja) con su zona, piso, requisitos de acceso y roles permitidos.
    /// </summary>
    [Serializable]
    public struct SpotCandidate
    {
        public string Id;
        public string Zone;
        public int Floor;
        public string Surface;
        public Vector3 Position;
        public MissionAccessFlags RequiredAccess;
        public MissionItemRole AllowedRoles;
        public bool NearFuseSocket;

        public SpotCandidate(
            string id,
            string zone,
            int floor,
            string surface,
            Vector3 position,
            MissionAccessFlags requiredAccess,
            MissionItemRole allowedRoles,
            bool nearFuseSocket = false)
        {
            Id = id ?? string.Empty;
            Zone = zone ?? string.Empty;
            Floor = floor;
            Surface = surface ?? string.Empty;
            Position = position;
            RequiredAccess = requiredAccess;
            AllowedRoles = allowedRoles;
            NearFuseSocket = nearFuseSocket;
        }
    }

    /// <summary>
    /// Objeto que se desea colocar en la partida, su papel y qué acceso desbloquea al obtenerse.
    /// </summary>
    public readonly struct MissionItemSpec
    {
        public readonly int ItemIndex;
        public readonly MissionItemRole Role;
        public readonly bool Mandatory;
        public readonly MissionAccessFlags GrantsAccess;
        /// <summary>Solo en sitios cuya superficie empieza así (p. ej. «Contenedor», «Nevera»). Vacío = cualquiera (D-20).</summary>
        public readonly string Surface;

        public MissionItemSpec(int itemIndex, MissionItemRole role, bool mandatory, MissionAccessFlags grantsAccess, string surface = null)
        {
            ItemIndex = itemIndex;
            Role = role;
            Mandatory = mandatory;
            GrantsAccess = grantsAccess;
            Surface = surface ?? string.Empty;
        }

        public bool Fits(in SpotCandidate spot) =>
            (spot.AllowedRoles & Role) != 0 && (Surface.Length == 0 || (spot.Surface ?? string.Empty).StartsWith(Surface, StringComparison.OrdinalIgnoreCase));

        public static MissionAccessFlags DefaultGrants(MissionItemRole role) => role switch
        {
            MissionItemRole.RedKeycard => MissionAccessFlags.RedKeycard,
            MissionItemRole.Screwdriver => MissionAccessFlags.Screwdriver,
            MissionItemRole.Crowbar => MissionAccessFlags.Crowbar,
            MissionItemRole.BlackKeycard => MissionAccessFlags.BlackKeycard,
            MissionItemRole.Credential => MissionAccessFlags.Credential,
            MissionItemRole.Fuse => MissionAccessFlags.FuseInstalled,
            MissionItemRole.BlueKeycard => MissionAccessFlags.BlueKeycard,
            MissionItemRole.GreenKeycard => MissionAccessFlags.GreenKeycard,
            MissionItemRole.YellowKeycard => MissionAccessFlags.YellowKeycard,
            MissionItemRole.BoltCutter => MissionAccessFlags.BoltCutter,
            MissionItemRole.CodeNote => MissionAccessFlags.SafeCode,
            MissionItemRole.Crank => MissionAccessFlags.Crank,
            MissionItemRole.CellKey => MissionAccessFlags.CellKey,
            _ => MissionAccessFlags.None,
        };
    }

    /// <summary>
    /// Reglas de balance y seguridad para el reparto variable (provienen de un ScriptableObject).
    /// </summary>
    public struct MissionLayoutRules
    {
        public int RequiredGenerators;
        public int MaxAttempts;
        public bool RequireDistinctMandatoryZones;
        public bool RequireDistinctGeneratorZones;
        public bool PreferMultiFloorGenerators;
        public bool RequireDistinctCredentialZones;
        public bool RequireFuseInFinalZone;
        /// <summary>Cuántas pilas van seguro a sitios que no piden tarjeta ni herramienta.</summary>
        public int FreeBatteries;
        /// <summary>Zonas grandes que no deben quedarse vacías: cada una recibe al menos un objeto opcional si hay sitio libre.</summary>
        public string[] FavoredZones;

        public static MissionLayoutRules Default => new()
        {
            RequiredGenerators = 3,
            MaxAttempts = 32,
            RequireDistinctMandatoryZones = true,
            RequireDistinctGeneratorZones = true,
            PreferMultiFloorGenerators = true,
            RequireDistinctCredentialZones = true,
            RequireFuseInFinalZone = true,
            FreeBatteries = 4,
        };
    }

    /// <summary>
    /// Distribución de respaldo predefinida. <see cref="ActiveGeneratorIndices"/> usa los índices originales del arreglo de Unity.
    /// </summary>
    public readonly struct FallbackLayoutSpec
    {
        public readonly int[] ItemSpotIndices;
        public readonly int[] ActiveGeneratorIndices;

        public FallbackLayoutSpec(int[] itemSpotIndices, int[] activeGeneratorIndices)
        {
            ItemSpotIndices = itemSpotIndices;
            ActiveGeneratorIndices = activeGeneratorIndices;
        }
    }

    /// <summary>
    /// Resultado determinista y validado de la colocación de objetos y generadores de una partida.
    /// <see cref="ActiveGeneratorIndices"/> y <see cref="ActiveGeneratorMask"/> usan siempre los índices originales
    /// declarados en <see cref="GeneratorCandidateInfo.Index"/> (inmune a entradas nulas en el arreglo de Unity).
    /// </summary>
    public readonly struct MissionLayoutResult
    {
        public readonly bool IsValid;
        public readonly bool UsedFallback;
        public readonly int Seed;
        public readonly int EffectiveSeed;
        public readonly int AttemptsUsed;
        public readonly int[] ItemSpotIndices;
        public readonly int[] ActiveGeneratorIndices;
        public readonly int ActiveGeneratorMask;
        public readonly string ErrorMessage;

        public MissionLayoutResult(
            bool isValid,
            bool usedFallback,
            int seed,
            int effectiveSeed,
            int attemptsUsed,
            int[] itemSpotIndices,
            int[] activeGeneratorIndices,
            int activeGeneratorMask,
            string errorMessage)
        {
            IsValid = isValid;
            UsedFallback = usedFallback;
            Seed = seed;
            EffectiveSeed = effectiveSeed;
            AttemptsUsed = attemptsUsed;
            ItemSpotIndices = itemSpotIndices ?? Array.Empty<int>();
            ActiveGeneratorIndices = activeGeneratorIndices ?? Array.Empty<int>();
            ActiveGeneratorMask = activeGeneratorMask;
            ErrorMessage = errorMessage ?? string.Empty;
        }

        public static MissionLayoutResult Failure(int seed, int attempts, string error) =>
            new(false, false, seed, seed, attempts, Array.Empty<int>(), Array.Empty<int>(), 0, error);
    }

    /// <summary>
    /// Planificador y validador puro en C# para la misión variable del laboratorio.
    /// Determinista a partir de la semilla del host: sortea objetos y generadores, y verifica
    /// mediante punto fijo que no exista ningún bloqueo ni ciclo de dependencias.
    /// </summary>
    public static class MissionLayoutPlan
    {
        public const int MaxGeneratorBitIndex = 30;

        public static MissionLayoutResult Generate(
            IReadOnlyList<MissionItemSpec> items,
            IReadOnlyList<SpotCandidate> spots,
            IReadOnlyList<GeneratorCandidateInfo> generators,
            in MissionLayoutRules rules,
            int seed,
            FallbackLayoutSpec? fallback = null)
        {
            if (items == null) return MissionLayoutResult.Failure(seed, 0, "Lista de objetos nula.");
            if (spots == null || spots.Count == 0) return MissionLayoutResult.Failure(seed, 0, "No hay puntos candidatos para colocar objetos.");
            if (rules.RequiredGenerators < 0) return MissionLayoutResult.Failure(seed, 0, "Número de generadores requeridos inválido.");
            if (rules.RequiredGenerators > 0)
            {
                if (generators == null || generators.Count < rules.RequiredGenerators)
                    return MissionLayoutResult.Failure(seed, 0, $"Faltan generadores candidatos: se requieren {rules.RequiredGenerators}, hay {generators?.Count ?? 0}.");
                if (!ValidateGeneratorMetadata(generators, out string genMetaError))
                    return MissionLayoutResult.Failure(seed, 0, genMetaError);
            }

            int maxAttempts = Math.Max(1, rules.MaxAttempts);
            bool hasFinalZoneSpots = HasAnySpotWithAccess(spots, MissionAccessFlags.FinalZone);
            string lastError = "No se encontró una distribución alcanzable.";

            for (int attempt = 0; attempt < maxAttempts; attempt++)
            {
                int attemptSeed = DeriveAttemptSeed(seed, attempt);
                var rng = new System.Random(attemptSeed);

                int[] assignedSpots = AssignItems(items, spots, rules, hasFinalZoneSpots, rng);
                int[] chosenOriginalIndices = SelectGenerators(generators, rules, rng);

                if (ValidateReachability(items, spots, assignedSpots, generators, chosenOriginalIndices, rules, hasFinalZoneSpots, out string error))
                {
                    int mask = BuildGeneratorMask(chosenOriginalIndices);
                    return new MissionLayoutResult(true, false, seed, attemptSeed, attempt + 1, assignedSpots, chosenOriginalIndices, mask, string.Empty);
                }

                lastError = error;
            }

            if (fallback.HasValue)
            {
                var fb = fallback.Value;
                if (ValidateReachability(items, spots, fb.ItemSpotIndices, generators, fb.ActiveGeneratorIndices, rules, hasFinalZoneSpots, out string fbError))
                {
                    int mask = BuildGeneratorMask(fb.ActiveGeneratorIndices);
                    return new MissionLayoutResult(
                        true,
                        true,
                        seed,
                        seed,
                        maxAttempts,
                        (int[])fb.ItemSpotIndices.Clone(),
                        (int[])fb.ActiveGeneratorIndices.Clone(),
                        mask,
                        $"Se aplicó la distribución de respaldo tras {maxAttempts} intentos fallidos ({lastError}).");
                }
                lastError = $"Sin distribución válida tras {maxAttempts} intentos ({lastError}) y respaldo inválido ({fbError}).";
            }

            return MissionLayoutResult.Failure(seed, maxAttempts, lastError);
        }

        /// <summary>
        /// Valida de forma determinista que la distribución no tiene bloqueos, ciclos de llaves/herramientas,
        /// puntos repetidos, incompatibilidades de rol ni generadores inalcanzables o mal indexados.
        /// </summary>
        public static bool ValidateReachability(
            IReadOnlyList<MissionItemSpec> items,
            IReadOnlyList<SpotCandidate> spots,
            IReadOnlyList<int> assignedSpots,
            IReadOnlyList<GeneratorCandidateInfo> generators,
            IReadOnlyList<int> chosenOriginalGeneratorIndices,
            in MissionLayoutRules rules,
            bool hasFinalZoneSpots,
            out string error)
        {
            error = string.Empty;
            if (assignedSpots == null || assignedSpots.Count != items.Count)
            {
                error = "La cantidad de asignaciones no coincide con los objetos.";
                return false;
            }

            var usedSpotIndices = new HashSet<int>();
            var usedMandatoryZones = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            string blackKeyZone = null;
            string credentialZone = null;

            for (int i = 0; i < items.Count; i++)
            {
                var item = items[i];
                int spotIndex = assignedSpots[i];
                if (spotIndex < 0 || spotIndex >= spots.Count)
                {
                    if (item.Mandatory)
                    {
                        error = $"El objeto obligatorio {item.Role} no recibió un punto válido.";
                        return false;
                    }
                    continue;
                }

                if (!usedSpotIndices.Add(spotIndex))
                {
                    error = $"Punto repetido ({spots[spotIndex].Id}) asignado a más de un objeto.";
                    return false;
                }

                var spot = spots[spotIndex];
                if (!item.Fits(spot))
                {
                    error = $"El punto {spot.Id} ({spot.Surface}) no admite el rol {item.Role}.";
                    return false;
                }

                if (item.Role == MissionItemRole.Fuse && item.Surface.Length == 0)
                {
                    if (spot.NearFuseSocket)
                    {
                        error = "El fusible no puede aparecer junto al propio zócalo del fusible.";
                        return false;
                    }
                    if (item.Mandatory && rules.RequireFuseInFinalZone && hasFinalZoneSpots && (spot.RequiredAccess & MissionAccessFlags.FinalZone) != MissionAccessFlags.FinalZone)
                    {
                        error = "El fusible debe aparecer dentro de la zona final protegida por tarjeta negra y credencial.";
                        return false;
                    }
                }

                if (item.GrantsAccess != MissionAccessFlags.None && (spot.RequiredAccess & item.GrantsAccess) == item.GrantsAccess)
                {
                    error = $"Ciclo directo: {item.Role} está encerrado detrás de su propio acceso ({item.GrantsAccess}).";
                    return false;
                }

                if (item.Mandatory && rules.RequireDistinctMandatoryZones && !string.IsNullOrEmpty(spot.Zone))
                {
                    if (!usedMandatoryZones.Add(spot.Zone))
                    {
                        error = $"Dos objetos obligatorios comparten la misma zona ({spot.Zone}).";
                        return false;
                    }
                }

                if (item.Role == MissionItemRole.BlackKeycard) blackKeyZone = spot.Zone;
                if (item.Role == MissionItemRole.Credential) credentialZone = spot.Zone;
            }

            if (rules.RequireDistinctCredentialZones &&
                !string.IsNullOrEmpty(blackKeyZone) &&
                !string.IsNullOrEmpty(credentialZone) &&
                string.Equals(blackKeyZone, credentialZone, StringComparison.OrdinalIgnoreCase))
            {
                error = $"La tarjeta negra y la credencial no pueden compartir la misma zona ({blackKeyZone}).";
                return false;
            }

            // Simulación iterativa de punto fijo desde acceso None (detecta cualquier ciclo indirecto A->B->A).
            MissionAccessFlags reachable = MissionAccessFlags.None;
            bool progressed = true;
            while (progressed)
            {
                progressed = false;
                for (int i = 0; i < items.Count; i++)
                {
                    int spotIndex = assignedSpots[i];
                    if (spotIndex < 0) continue;
                    var spot = spots[spotIndex];
                    if ((spot.RequiredAccess & reachable) != spot.RequiredAccess) continue;

                    var grant = items[i].GrantsAccess;
                    if (grant != MissionAccessFlags.None && (reachable & grant) != grant)
                    {
                        reachable |= grant;
                        progressed = true;
                    }
                }
            }

            for (int i = 0; i < items.Count; i++)
            {
                if (!items[i].Mandatory) continue;
                int spotIndex = assignedSpots[i];
                var spot = spots[spotIndex];
                if ((spot.RequiredAccess & reachable) != spot.RequiredAccess)
                {
                    error = $"Bloqueo detectado: el objeto obligatorio {items[i].Role} en {spot.Zone} requiere {spot.RequiredAccess}, pero solo se alcanza {reachable}.";
                    return false;
                }
            }

            if (rules.RequiredGenerators > 0)
            {
                if (generators == null || !ValidateGeneratorMetadata(generators, out error))
                    return false;

                if (chosenOriginalGeneratorIndices == null || chosenOriginalGeneratorIndices.Count != rules.RequiredGenerators)
                {
                    error = $"Se esperaban {rules.RequiredGenerators} generadores activos y se eligieron {chosenOriginalGeneratorIndices?.Count ?? 0}.";
                    return false;
                }

                var byOriginalIndex = new Dictionary<int, GeneratorCandidateInfo>(generators.Count);
                var availableFloors = new HashSet<int>();
                for (int g = 0; g < generators.Count; g++)
                {
                    var cand = generators[g];
                    byOriginalIndex[cand.Index] = cand;
                    if ((cand.RequiredAccess & (reachable | MissionAccessFlags.FuseInstalled)) == cand.RequiredAccess)
                        availableFloors.Add(cand.Floor);
                }

                var usedOriginalIndices = new HashSet<int>();
                var usedGenZones = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                var chosenFloors = new HashSet<int>();

                for (int i = 0; i < chosenOriginalGeneratorIndices.Count; i++)
                {
                    int originalIdx = chosenOriginalGeneratorIndices[i];
                    if (!byOriginalIndex.TryGetValue(originalIdx, out var gen))
                    {
                        error = $"El índice de generador {originalIdx} no corresponde a ningún candidato válido (posible hueco nulo).";
                        return false;
                    }
                    if (!usedOriginalIndices.Add(originalIdx))
                    {
                        error = $"Generador repetido (índice original {originalIdx}).";
                        return false;
                    }

                    if (rules.RequireDistinctGeneratorZones && !string.IsNullOrEmpty(gen.Zone) && !usedGenZones.Add(gen.Zone))
                    {
                        error = $"Dos generadores comparten la misma zona ({gen.Zone}).";
                        return false;
                    }

                    if ((gen.RequiredAccess & reachable) != gen.RequiredAccess)
                    {
                        error = $"El generador {gen.Id} en {gen.Zone} requiere {gen.RequiredAccess}, pero solo se alcanza {reachable}.";
                        return false;
                    }
                    chosenFloors.Add(gen.Floor);
                }

                if (rules.PreferMultiFloorGenerators && availableFloors.Count >= 2 && rules.RequiredGenerators >= 2 && chosenFloors.Count < 2)
                {
                    error = "Todos los generadores quedaron en el mismo piso habiendo candidatos alcanzables en varios pisos.";
                    return false;
                }
            }

            return true;
        }

        public static bool ValidateGeneratorMetadata(IReadOnlyList<GeneratorCandidateInfo> generators, out string error)
        {
            error = string.Empty;
            var seen = new HashSet<int>();
            for (int i = 0; i < generators.Count; i++)
            {
                int originalIdx = generators[i].Index;
                if (originalIdx < 0 || originalIdx > MaxGeneratorBitIndex)
                {
                    error = $"Índice original de generador fuera de rango ({originalIdx}); máximo permitido {MaxGeneratorBitIndex}.";
                    return false;
                }
                if (!seen.Add(originalIdx))
                {
                    error = $"Índice original de generador duplicado ({originalIdx}).";
                    return false;
                }
            }
            return true;
        }

        public static int DeriveAttemptSeed(int baseSeed, int attempt)
        {
            unchecked
            {
                uint h = (uint)baseSeed ^ ((uint)(attempt + 1) * 0x9E3779B9u);
                h ^= h >> 16;
                h *= 0x85EBCA6Bu;
                h ^= h >> 13;
                h *= 0xC2B2AE35u;
                h ^= h >> 16;
                return (int)h;
            }
        }

        /// <summary>Construye la máscara usando los índices originales del arreglo de generadores de Unity.</summary>
        public static int BuildGeneratorMask(IReadOnlyList<int> activeOriginalGeneratorIndices)
        {
            int mask = 0;
            if (activeOriginalGeneratorIndices == null) return 0;
            for (int i = 0; i < activeOriginalGeneratorIndices.Count; i++)
            {
                int idx = activeOriginalGeneratorIndices[i];
                if (idx >= 0 && idx <= MaxGeneratorBitIndex) mask |= 1 << idx;
            }
            return mask;
        }

        private static int[] AssignItems(
            IReadOnlyList<MissionItemSpec> items,
            IReadOnlyList<SpotCandidate> spots,
            in MissionLayoutRules rules,
            bool hasFinalZoneSpots,
            System.Random rng)
        {
            var result = new int[items.Count];
            for (int i = 0; i < result.Length; i++) result[i] = -1;

            var usedSpots = new HashSet<int>();
            var usedMandatoryZones = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            var mandatoryOrder = new List<int>();
            var optionalOrder = new List<int>();
            for (int i = 0; i < items.Count; i++)
            {
                if (items[i].Mandatory) mandatoryOrder.Add(i);
                else optionalOrder.Add(i);
            }
            mandatoryOrder.Sort((a, b) =>
            {
                int pa = PlacementPriority(items[a]);
                int pb = PlacementPriority(items[b]);
                return pa != pb ? pa.CompareTo(pb) : a.CompareTo(b);
            });

            MissionAccessFlags unlockedSoFar = MissionAccessFlags.None;
            var remainingMandatory = new List<int>(mandatoryOrder);

            bool placedAny = true;
            while (placedAny && remainingMandatory.Count > 0)
            {
                placedAny = false;
                for (int idx = 0; idx < remainingMandatory.Count; idx++)
                {
                    int i = remainingMandatory[idx];
                    if (!TryPickSpot(items[i], spots, rules, hasFinalZoneSpots, unlockedSoFar, usedSpots, usedMandatoryZones, rng, out int pickedSpot))
                        continue;

                    result[i] = pickedSpot;
                    usedSpots.Add(pickedSpot);
                    if (!string.IsNullOrEmpty(spots[pickedSpot].Zone))
                        usedMandatoryZones.Add(spots[pickedSpot].Zone);
                    unlockedSoFar |= items[i].GrantsAccess;
                    remainingMandatory.RemoveAt(idx);
                    idx--;
                    placedAny = true;
                }
            }

            PlaceBatteries(items, spots, optionalOrder, rules, usedSpots, result, rng);

            // Zonas favorecidas: un objeto opcional (p. ej. una batería) en cada una, sin cambiar cuántos hay en total.
            if (rules.FavoredZones != null)
                foreach (string zone in rules.FavoredZones)
                {
                    if (string.IsNullOrEmpty(zone)) continue;
                    bool covered = false;
                    for (int i = 0; i < result.Length && !covered; i++)
                        covered = result[i] >= 0 && string.Equals(spots[result[i]].Zone, zone, StringComparison.OrdinalIgnoreCase);
                    if (covered) continue;
                    foreach (int i in optionalOrder)
                    {
                        if (result[i] >= 0) continue;
                        var free = new List<int>();
                        for (int s = 0; s < spots.Count; s++)
                            if (!usedSpots.Contains(s) && string.Equals(spots[s].Zone, zone, StringComparison.OrdinalIgnoreCase)
                                && items[i].Fits(spots[s]) && (spots[s].RequiredAccess & ~unlockedSoFar) == MissionAccessFlags.None)
                                free.Add(s);
                        if (free.Count == 0) continue;
                        result[i] = free[rng.Next(free.Count)];
                        usedSpots.Add(result[i]);
                        break;
                    }
                }

            foreach (int i in optionalOrder)
            {
                if (result[i] >= 0) continue;
                if (!TryPickSpot(items[i], spots, rules, hasFinalZoneSpots, unlockedSoFar, usedSpots, usedMandatoryZones, rng, out int pickedSpot))
                    continue;
                result[i] = pickedSpot;
                usedSpots.Add(pickedSpot);
            }

            return result;
        }

        /// <summary>
        /// Las pilas, antes que el resto de opcionales: las primeras en sitios libres y cada una en una zona distinta.
        /// Una zona favorecida que siga vacía tiene preferencia.
        /// </summary>
        private static void PlaceBatteries(
            IReadOnlyList<MissionItemSpec> items,
            IReadOnlyList<SpotCandidate> spots,
            List<int> optionalOrder,
            in MissionLayoutRules rules,
            HashSet<int> usedSpots,
            int[] result,
            System.Random rng)
        {
            var batteryZones = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var emptyFavored = new HashSet<string>(rules.FavoredZones ?? Array.Empty<string>(), StringComparer.OrdinalIgnoreCase);
            foreach (int s in usedSpots) emptyFavored.Remove(spots[s].Zone);
            int free = 0;

            foreach (int i in optionalOrder)
            {
                if (items[i].Role != MissionItemRole.Battery) continue;
                var candidates = new List<int>();
                for (int s = 0; s < spots.Count; s++)
                    if (!usedSpots.Contains(s) && items[i].Fits(spots[s])) candidates.Add(s);

                if (free < rules.FreeBatteries) Prefer(s => spots[s].RequiredAccess == MissionAccessFlags.None);
                Prefer(s => !batteryZones.Contains(spots[s].Zone));
                Prefer(s => emptyFavored.Contains(spots[s].Zone));
                if (candidates.Count == 0) continue;

                // Primero la zona y luego el punto, como el resto: una sala con muchos sitios no acapara.
                var zones = new List<string>();
                foreach (int s in candidates)
                    if (!zones.Contains(spots[s].Zone)) zones.Add(spots[s].Zone);
                string zone = zones[rng.Next(zones.Count)];
                Prefer(s => spots[s].Zone == zone);

                int picked = candidates[rng.Next(candidates.Count)];
                result[i] = picked;
                usedSpots.Add(picked);
                batteryZones.Add(spots[picked].Zone);
                emptyFavored.Remove(spots[picked].Zone);
                if (spots[picked].RequiredAccess == MissionAccessFlags.None) free++;

                // Se queda con los que cumplen; si no cumple ninguno, deja la lista como estaba.
                void Prefer(Predicate<int> wanted)
                {
                    if (candidates.Exists(wanted)) candidates.RemoveAll(s => !wanted(s));
                }
            }
        }

        private static bool TryPickSpot(
            in MissionItemSpec item,
            IReadOnlyList<SpotCandidate> spots,
            in MissionLayoutRules rules,
            bool hasFinalZoneSpots,
            MissionAccessFlags unlockedSoFar,
            HashSet<int> usedSpots,
            HashSet<string> usedMandatoryZones,
            System.Random rng,
            out int pickedSpot)
        {
            pickedSpot = -1;
            var byZone = new SortedDictionary<string, List<int>>(StringComparer.OrdinalIgnoreCase);

            for (int s = 0; s < spots.Count; s++)
            {
                if (usedSpots.Contains(s)) continue;
                var spot = spots[s];
                if (!item.Fits(spot)) continue;
                if (item.Mandatory && rules.RequireDistinctMandatoryZones && !string.IsNullOrEmpty(spot.Zone) && usedMandatoryZones.Contains(spot.Zone))
                    continue;

                if (item.Mandatory && (spot.RequiredAccess & unlockedSoFar) != spot.RequiredAccess)
                    continue;

                if (item.GrantsAccess != MissionAccessFlags.None && (spot.RequiredAccess & item.GrantsAccess) == item.GrantsAccess)
                    continue;

                if (item.Role == MissionItemRole.Fuse && item.Surface.Length == 0)
                {
                    if (spot.NearFuseSocket) continue;
                    if (item.Mandatory && rules.RequireFuseInFinalZone && hasFinalZoneSpots && (spot.RequiredAccess & MissionAccessFlags.FinalZone) != MissionAccessFlags.FinalZone)
                        continue;
                }

                string zoneKey = string.IsNullOrEmpty(spot.Zone) ? $"__spot_{s}" : spot.Zone;
                if (!byZone.TryGetValue(zoneKey, out var list))
                    byZone[zoneKey] = list = new List<int>();
                list.Add(s);
            }

            if (byZone.Count == 0) return false;

            var preferredKeys = new List<string>();
            if (item.Role is MissionItemRole.BlackKeycard or MissionItemRole.Credential)
            {
                foreach (var kv in byZone)
                {
                    bool anyProtected = false;
                    foreach (int idx in kv.Value)
                        if (spots[idx].RequiredAccess != MissionAccessFlags.None) { anyProtected = true; break; }
                    if (anyProtected) preferredKeys.Add(kv.Key);
                }
            }

            var keys = preferredKeys.Count > 0 ? preferredKeys : new List<string>(byZone.Keys);
            string pickedZone = keys[rng.Next(keys.Count)];
            var candidatesInZone = byZone[pickedZone];
            pickedSpot = candidatesInZone[rng.Next(candidatesInZone.Count)];
            return true;
        }

        /// <summary>Devuelve los índices ORIGINALES (<see cref="GeneratorCandidateInfo.Index"/>) de los generadores elegidos.</summary>
        /// <summary>
        /// Baraja las zonas y, dentro de cada una, sus sitios. Primero va un sitio de cada zona y después el resto:
        /// así una zona con una sola consola sale tanto como otra con dos.
        /// </summary>
        private static List<int> ShuffleByZone(IReadOnlyList<GeneratorCandidateInfo> generators, System.Random rng)
        {
            var shuffled = new List<int>(generators.Count);
            for (int i = 0; i < generators.Count; i++) shuffled.Add(i);
            Shuffle(shuffled);

            var first = new List<int>();
            var rest = new List<int>();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (int i in shuffled)
                (string.IsNullOrEmpty(generators[i].Zone) || seen.Add(generators[i].Zone) ? first : rest).Add(i);
            Shuffle(first); // el orden anterior favorecía a las zonas con más sitios
            first.AddRange(rest);
            return first;

            void Shuffle(List<int> list)
            {
                for (int i = list.Count - 1; i > 0; i--)
                {
                    int j = rng.Next(i + 1);
                    (list[i], list[j]) = (list[j], list[i]);
                }
            }
        }

        private static int[] SelectGenerators(
            IReadOnlyList<GeneratorCandidateInfo> generators,
            in MissionLayoutRules rules,
            System.Random rng)
        {
            if (rules.RequiredGenerators <= 0 || generators == null || generators.Count == 0)
                return Array.Empty<int>();

            var pool = ShuffleByZone(generators, rng);

            var chosenOriginalIndices = new List<int>(rules.RequiredGenerators);
            var usedZones = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            if (rules.PreferMultiFloorGenerators)
            {
                var usedFloors = new HashSet<int>();
                foreach (int pos in pool)
                {
                    // Dos plantas distintas bastan: con una por planta, el Sótano saldría en todas las partidas.
                    if (chosenOriginalIndices.Count >= rules.RequiredGenerators || usedFloors.Count >= 2) break;
                    var g = generators[pos];
                    if (usedFloors.Contains(g.Floor)) continue;
                    if (rules.RequireDistinctGeneratorZones && !string.IsNullOrEmpty(g.Zone) && usedZones.Contains(g.Zone)) continue;
                    chosenOriginalIndices.Add(g.Index);
                    usedFloors.Add(g.Floor);
                    if (!string.IsNullOrEmpty(g.Zone)) usedZones.Add(g.Zone);
                }
            }

            foreach (int pos in pool)
            {
                if (chosenOriginalIndices.Count >= rules.RequiredGenerators) break;
                var g = generators[pos];
                if (chosenOriginalIndices.Contains(g.Index)) continue;
                if (rules.RequireDistinctGeneratorZones && !string.IsNullOrEmpty(g.Zone) && usedZones.Contains(g.Zone)) continue;
                chosenOriginalIndices.Add(g.Index);
                if (!string.IsNullOrEmpty(g.Zone)) usedZones.Add(g.Zone);
            }

            chosenOriginalIndices.Sort();
            return chosenOriginalIndices.ToArray();
        }

        private static bool HasAnySpotWithAccess(IReadOnlyList<SpotCandidate> spots, MissionAccessFlags required)
        {
            for (int i = 0; i < spots.Count; i++)
                if ((spots[i].RequiredAccess & required) == required) return true;
            return false;
        }

        private static int PlacementPriority(in MissionItemSpec item)
        {
            if (!item.Mandatory) return 50;
            return item.Role switch
            {
                MissionItemRole.RedKeycard => 0,
                MissionItemRole.BlueKeycard => 1,
                MissionItemRole.Screwdriver => 2,
                MissionItemRole.Crowbar => 3,
                MissionItemRole.BoltCutter => 4,
                MissionItemRole.GreenKeycard => 5,
                MissionItemRole.CodeNote => 6,
                MissionItemRole.YellowKeycard => 7,
                MissionItemRole.BlackKeycard => 8,
                MissionItemRole.CellKey => 9,
                MissionItemRole.Credential => 10,
                MissionItemRole.Fuse => 11,
                MissionItemRole.Vial => 12,
                _ => 20,
            };
        }
    }
}
