using System;
using System.Collections.Generic;

namespace SomethingWaits.World
{
    public enum VariationKind : byte
    {
        ChainedShortcut = 0,
        BoltedGrate = 1,
        DeadLight = 2,
    }

    /// <summary>
    /// Conexión navegable entre dos salas/zonas del mapa.
    /// Los accesos principales y los protegidos por D-19 (Entrada 3 del Bioterio y las dos escaleras del Sótano)
    /// jamás pueden ser modificados por variaciones.
    /// </summary>
    public readonly struct PassageEdge
    {
        public readonly string Id;
        public readonly string FromZone;
        public readonly string ToZone;
        public readonly MissionAccessFlags BaseRequiredAccess;
        public readonly bool IsMainAccess;
        public readonly bool IsProtectedD19;

        public PassageEdge(
            string id,
            string fromZone,
            string toZone,
            MissionAccessFlags baseRequiredAccess = MissionAccessFlags.None,
            bool isMainAccess = false,
            bool isProtectedD19 = false)
        {
            Id = id ?? string.Empty;
            FromZone = fromZone ?? string.Empty;
            ToZone = toZone ?? string.Empty;
            BaseRequiredAccess = baseRequiredAccess;
            IsMainAccess = isMainAccess;
            IsProtectedD19 = isProtectedD19;
        }

        public bool IsProtected => IsMainAccess || IsProtectedD19;
    }

    /// <summary>
    /// Candidato a variación de partida (atajo encadenable, rejilla atornillable o luz fundible).
    /// </summary>
    public readonly struct VariationCandidate
    {
        public readonly string Id;
        public readonly VariationKind Kind;
        /// <summary>Para atajos y rejillas: identificador del <see cref="PassageEdge"/> afectado.</summary>
        public readonly string EdgeId;
        public readonly string Zone;
        public readonly MissionAccessFlags AddedAccess;
        /// <summary>Si es cierto (p. ej. acceso principal, Entrada 3 del Bioterio o escaleras del Sótano), nunca es elegible.</summary>
        public readonly bool IsProtected;

        public VariationCandidate(
            string id,
            VariationKind kind,
            string edgeId,
            string zone,
            MissionAccessFlags? addedAccess = null,
            bool isProtected = false)
        {
            Id = id ?? string.Empty;
            Kind = kind;
            EdgeId = edgeId ?? string.Empty;
            Zone = zone ?? string.Empty;
            AddedAccess = addedAccess ?? DefaultAccessFor(kind);
            IsProtected = isProtected;
        }

        public static MissionAccessFlags DefaultAccessFor(VariationKind kind) => kind switch
        {
            VariationKind.ChainedShortcut => MissionAccessFlags.BoltCutter,
            VariationKind.BoltedGrate => MissionAccessFlags.Screwdriver,
            _ => MissionAccessFlags.None,
        };
    }

    /// <summary>
    /// Ubicación de un objeto obligatorio en la partida y el acceso que otorga al recogerlo.
    /// </summary>
    public readonly struct MandatoryItemPlacement
    {
        public readonly string ItemId;
        public readonly string Zone;
        public readonly MissionAccessFlags ExtraRequiredAccess;
        public readonly MissionAccessFlags GrantsAccess;

        public MandatoryItemPlacement(
            string itemId,
            string zone,
            MissionAccessFlags grantsAccess,
            MissionAccessFlags extraRequiredAccess = MissionAccessFlags.None)
        {
            ItemId = itemId ?? string.Empty;
            Zone = zone ?? string.Empty;
            GrantsAccess = grantsAccess;
            ExtraRequiredAccess = extraRequiredAccess;
        }
    }

    /// <summary>
    /// Descripción topológica del mapa y de la misión para validar que ninguna variación produzca bloqueos.
    /// </summary>
    public readonly struct MapTopologySpec
    {
        public readonly string StartZone;
        public readonly IReadOnlyList<string> AllZones;
        public readonly IReadOnlyList<string> MissionGoalZones;
        public readonly IReadOnlyList<PassageEdge> Edges;
        public readonly IReadOnlyList<MandatoryItemPlacement> MandatoryItems;
        public readonly MissionAccessFlags StartingAccess;

        public MapTopologySpec(
            string startZone,
            IReadOnlyList<string> allZones,
            IReadOnlyList<string> missionGoalZones,
            IReadOnlyList<PassageEdge> edges,
            IReadOnlyList<MandatoryItemPlacement> mandatoryItems,
            MissionAccessFlags startingAccess = MissionAccessFlags.None)
        {
            StartZone = startZone ?? string.Empty;
            AllZones = allZones ?? Array.Empty<string>();
            MissionGoalZones = missionGoalZones ?? Array.Empty<string>();
            Edges = edges ?? Array.Empty<PassageEdge>();
            MandatoryItems = mandatoryItems ?? Array.Empty<MandatoryItemPlacement>();
            StartingAccess = startingAccess;
        }
    }

    /// <summary>
    /// Cantidades y límite de intentos (copiados desde <see cref="MatchVariationConfig"/>).
    /// </summary>
    public readonly struct MatchVariationRules
    {
        public readonly int MinChainedShortcuts;
        public readonly int MaxChainedShortcuts;
        public readonly int MinBoltedGrates;
        public readonly int MaxBoltedGrates;
        public readonly int MinDeadLights;
        public readonly int MaxDeadLights;
        public readonly int MaxAttempts;

        public MatchVariationRules(
            int minChainedShortcuts,
            int maxChainedShortcuts,
            int minBoltedGrates,
            int maxBoltedGrates,
            int minDeadLights,
            int maxDeadLights,
            int maxAttempts = 48)
        {
            MinChainedShortcuts = Math.Max(0, minChainedShortcuts);
            MaxChainedShortcuts = Math.Max(MinChainedShortcuts, maxChainedShortcuts);
            MinBoltedGrates = Math.Max(0, minBoltedGrates);
            MaxBoltedGrates = Math.Max(MinBoltedGrates, maxBoltedGrates);
            MinDeadLights = Math.Max(0, minDeadLights);
            MaxDeadLights = Math.Max(MinDeadLights, maxDeadLights);
            MaxAttempts = Math.Max(1, maxAttempts);
        }

        public static MatchVariationRules Default => new(1, 2, 1, 2, 2, 4, 48);
    }

    /// <summary>
    /// Resultado determinista de las variaciones de una partida.
    /// Si <see cref="UsedFallback"/> es cierto, no se aplica ninguna variación y todo queda como está.
    /// </summary>
    public readonly struct MatchVariationResult
    {
        public readonly bool IsValid;
        public readonly bool UsedFallback;
        public readonly int Seed;
        public readonly int AttemptsUsed;
        public readonly string[] ChainedShortcutIds;
        public readonly string[] BoltedGrateIds;
        public readonly string[] DeadLightIds;
        public readonly string Diagnostic;

        public MatchVariationResult(
            bool isValid,
            bool usedFallback,
            int seed,
            int attemptsUsed,
            string[] chainedShortcutIds,
            string[] boltedGrateIds,
            string[] deadLightIds,
            string diagnostic)
        {
            IsValid = isValid;
            UsedFallback = usedFallback;
            Seed = seed;
            AttemptsUsed = attemptsUsed;
            ChainedShortcutIds = chainedShortcutIds ?? Array.Empty<string>();
            BoltedGrateIds = boltedGrateIds ?? Array.Empty<string>();
            DeadLightIds = deadLightIds ?? Array.Empty<string>();
            Diagnostic = diagnostic ?? string.Empty;
        }

        public static MatchVariationResult Fallback(int seed, int attemptsUsed, string diagnostic) =>
            new(true, true, seed, attemptsUsed, Array.Empty<string>(), Array.Empty<string>(), Array.Empty<string>(), diagnostic);
    }

    /// <summary>
    /// Resolutor puro y determinista de variaciones por partida (atajos encadenados, rejillas atornilladas
    /// y luces fundidas). Garantiza que la misión siempre es completable, ninguna sala queda aislada,
    /// ningún objeto obligatorio queda encerrado tras su propia herramienta y los accesos protegidos (D-19)
    /// jamás se seleccionan.
    /// </summary>
    public static class MatchVariationPlan
    {
        public static MatchVariationResult Resolve(
            int seed,
            in MapTopologySpec topology,
            IReadOnlyList<VariationCandidate> candidates,
            in MatchVariationRules rules)
        {
            if (string.IsNullOrEmpty(topology.StartZone) || topology.Edges == null || topology.Edges.Count == 0)
                return MatchVariationResult.Fallback(seed, 0, "Topología vacía: se deja el mapa sin variaciones.");

            var edgeById = new Dictionary<string, PassageEdge>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < topology.Edges.Count; i++)
            {
                var edge = topology.Edges[i];
                if (!string.IsNullOrEmpty(edge.Id) && !edgeById.ContainsKey(edge.Id))
                    edgeById.Add(edge.Id, edge);
            }

            // Verifica que el mapa base (sin variaciones) ya sea válido antes de intentar restringirlo.
            if (!Validate(in topology, Array.Empty<VariationCandidate>(), out string baseError))
                return MatchVariationResult.Fallback(seed, 0, $"Mapa base inválido ({baseError}): se deja todo sin cambios.");

            var eligibleShortcuts = new List<VariationCandidate>();
            var eligibleGrates = new List<VariationCandidate>();
            var eligibleLights = new List<VariationCandidate>();
            var seenIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            if (candidates != null)
            {
                for (int i = 0; i < candidates.Count; i++)
                {
                    var c = candidates[i];
                    if (string.IsNullOrEmpty(c.Id) || !seenIds.Add(c.Id)) continue;
                    if (!IsEligible(in c, edgeById)) continue;

                    switch (c.Kind)
                    {
                        case VariationKind.ChainedShortcut: eligibleShortcuts.Add(c); break;
                        case VariationKind.BoltedGrate: eligibleGrates.Add(c); break;
                        case VariationKind.DeadLight: eligibleLights.Add(c); break;
                    }
                }
            }

            var chosen = new List<VariationCandidate>(eligibleShortcuts.Count + eligibleGrates.Count);
            var pickedShortcuts = new List<VariationCandidate>();
            var pickedGrates = new List<VariationCandidate>();
            var pickedLights = new List<VariationCandidate>();

            for (int attempt = 0; attempt < rules.MaxAttempts; attempt++)
            {
                var rng = new DeterministicRng(MixSeed(seed, attempt));

                int shortcutCount = PickCount(ref rng, rules.MinChainedShortcuts, rules.MaxChainedShortcuts, eligibleShortcuts.Count);
                int grateCount = PickCount(ref rng, rules.MinBoltedGrates, rules.MaxBoltedGrates, eligibleGrates.Count);
                int lightCount = PickCount(ref rng, rules.MinDeadLights, rules.MaxDeadLights, eligibleLights.Count);

                PickSubset(ref rng, eligibleShortcuts, shortcutCount, pickedShortcuts);
                PickSubset(ref rng, eligibleGrates, grateCount, pickedGrates);

                chosen.Clear();
                chosen.AddRange(pickedShortcuts);
                chosen.AddRange(pickedGrates);

                if (!Validate(in topology, chosen, out _)) continue;

                PickSubset(ref rng, eligibleLights, lightCount, pickedLights);

                return new MatchVariationResult(
                    isValid: true,
                    usedFallback: false,
                    seed: seed,
                    attemptsUsed: attempt + 1,
                    chainedShortcutIds: ExtractIds(pickedShortcuts),
                    boltedGrateIds: ExtractIds(pickedGrates),
                    deadLightIds: ExtractIds(pickedLights),
                    diagnostic: "OK");
            }

            return MatchVariationResult.Fallback(seed, rules.MaxAttempts, "Ninguna combinación fue válida: se deja todo como está.");
        }

        /// <summary>
        /// Comprueba si un candidato puede elegirse. Rechaza accesos principales y protegidos por D-19
        /// (Entrada 3 del Bioterio, las dos escaleras del Sótano, etc.).
        /// </summary>
        public static bool IsEligible(in VariationCandidate candidate, IReadOnlyDictionary<string, PassageEdge> edgeById)
        {
            if (candidate.IsProtected) return false;
            if (candidate.Kind == VariationKind.DeadLight) return true;
            if (string.IsNullOrEmpty(candidate.EdgeId)) return false;
            if (!edgeById.TryGetValue(candidate.EdgeId, out var edge)) return false;
            return !edge.IsProtected;
        }

        /// <summary>
        /// Valida por progresión monótona (punto fijo BFS) que, aplicando las variaciones elegidas:
        /// 1) todos los objetos obligatorios se pueden recoger sin requerir la herramienta que ellos mismos dan,
        /// 2) todas las salas del mapa siguen siendo accesibles, y
        /// 3) todas las zonas objetivo de la misión son alcanzables.
        /// </summary>
        public static bool Validate(
            in MapTopologySpec topology,
            IReadOnlyList<VariationCandidate> activeAccessVariations,
            out string failureReason)
        {
            failureReason = string.Empty;
            if (string.IsNullOrEmpty(topology.StartZone))
            {
                failureReason = "StartZone vacío.";
                return false;
            }

            var extraByEdge = new Dictionary<string, MissionAccessFlags>(StringComparer.OrdinalIgnoreCase);
            if (activeAccessVariations != null)
            {
                for (int i = 0; i < activeAccessVariations.Count; i++)
                {
                    var v = activeAccessVariations[i];
                    if (v.Kind == VariationKind.DeadLight || string.IsNullOrEmpty(v.EdgeId)) continue;
                    extraByEdge.TryGetValue(v.EdgeId, out var prev);
                    extraByEdge[v.EdgeId] = prev | v.AddedAccess;
                }
            }

            // Adyacencia no dirigida con requisitos efectivos por arista.
            var adjacency = new Dictionary<string, List<(string neighbor, MissionAccessFlags req)>>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < topology.Edges.Count; i++)
            {
                var e = topology.Edges[i];
                if (string.IsNullOrEmpty(e.FromZone) || string.IsNullOrEmpty(e.ToZone)) continue;
                var req = e.BaseRequiredAccess;
                if (extraByEdge.TryGetValue(e.Id, out var added)) req |= added;

                AddEdge(adjacency, e.FromZone, e.ToZone, req);
                AddEdge(adjacency, e.ToZone, e.FromZone, req);
            }

            MissionAccessFlags owned = topology.StartingAccess;
            int itemCount = topology.MandatoryItems?.Count ?? 0;
            bool[] collected = itemCount > 0 ? new bool[itemCount] : Array.Empty<bool>();
            var reachable = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var queue = new Queue<string>();

            bool progressed = true;
            while (progressed)
            {
                progressed = false;
                ComputeReachable(topology.StartZone, owned, adjacency, reachable, queue);

                for (int i = 0; i < itemCount; i++)
                {
                    if (collected[i]) continue;
                    var item = topology.MandatoryItems[i];
                    if (!reachable.Contains(item.Zone)) continue;
                    if ((item.ExtraRequiredAccess & owned) != item.ExtraRequiredAccess) continue;

                    collected[i] = true;
                    MissionAccessFlags nextOwned = owned | item.GrantsAccess;
                    if (nextOwned != owned)
                    {
                        owned = nextOwned;
                        progressed = true;
                    }
                }
            }

            // Recalcula alcanzables con todos los accesos obtenidos.
            ComputeReachable(topology.StartZone, owned, adjacency, reachable, queue);

            for (int i = 0; i < itemCount; i++)
            {
                if (!collected[i])
                {
                    failureReason = $"Objeto obligatorio inalcanzable o atrapado tras su propia herramienta: {topology.MandatoryItems[i].ItemId}.";
                    return false;
                }
            }

            if (topology.AllZones != null)
            {
                for (int i = 0; i < topology.AllZones.Count; i++)
                {
                    string zone = topology.AllZones[i];
                    if (!string.IsNullOrEmpty(zone) && !reachable.Contains(zone))
                    {
                        failureReason = $"Sala sin acceso: {zone}.";
                        return false;
                    }
                }
            }

            if (topology.MissionGoalZones != null)
            {
                for (int i = 0; i < topology.MissionGoalZones.Count; i++)
                {
                    string goal = topology.MissionGoalZones[i];
                    if (!string.IsNullOrEmpty(goal) && !reachable.Contains(goal))
                    {
                        failureReason = $"Zona objetivo de misión inalcanzable: {goal}.";
                        return false;
                    }
                }
            }

            return true;
        }

        private static void AddEdge(
            Dictionary<string, List<(string neighbor, MissionAccessFlags req)>> adjacency,
            string from,
            string to,
            MissionAccessFlags req)
        {
            if (!adjacency.TryGetValue(from, out var list))
            {
                list = new List<(string, MissionAccessFlags)>();
                adjacency[from] = list;
            }
            list.Add((to, req));
        }

        private static void ComputeReachable(
            string startZone,
            MissionAccessFlags owned,
            Dictionary<string, List<(string neighbor, MissionAccessFlags req)>> adjacency,
            HashSet<string> reachable,
            Queue<string> queue)
        {
            reachable.Clear();
            queue.Clear();
            reachable.Add(startZone);
            queue.Enqueue(startZone);

            while (queue.Count > 0)
            {
                string current = queue.Dequeue();
                if (!adjacency.TryGetValue(current, out var edges)) continue;
                for (int i = 0; i < edges.Count; i++)
                {
                    var (neighbor, req) = edges[i];
                    if ((req & owned) != req) continue;
                    if (reachable.Add(neighbor)) queue.Enqueue(neighbor);
                }
            }
        }

        private static int PickCount(ref DeterministicRng rng, int min, int max, int available)
        {
            if (available <= 0 || max <= 0) return 0;
            int hi = Math.Min(max, available);
            int lo = Math.Min(min, hi);
            return lo == hi ? lo : rng.NextInt(lo, hi + 1);
        }

        private static void PickSubset(
            ref DeterministicRng rng,
            List<VariationCandidate> pool,
            int count,
            List<VariationCandidate> output)
        {
            output.Clear();
            if (count <= 0 || pool.Count == 0) return;

            var scratch = new List<VariationCandidate>(pool);
            int n = Math.Min(count, scratch.Count);
            for (int i = 0; i < n; i++)
            {
                int j = rng.NextInt(i, scratch.Count);
                (scratch[i], scratch[j]) = (scratch[j], scratch[i]);
                output.Add(scratch[i]);
            }
        }

        private static string[] ExtractIds(List<VariationCandidate> list)
        {
            if (list.Count == 0) return Array.Empty<string>();
            var ids = new string[list.Count];
            for (int i = 0; i < list.Count; i++) ids[i] = list[i].Id;
            return ids;
        }

        private static uint MixSeed(int seed, int attempt)
        {
            unchecked
            {
                uint h = (uint)seed ^ 0x9E3779B9u;
                h += (uint)attempt * 0x85EBCA6Bu;
                h ^= h >> 16;
                h *= 0x7FEB352Du;
                h ^= h >> 15;
                h *= 0x846CA68Bu;
                h ^= h >> 16;
                return h == 0u ? 0x6D2B79F5u : h;
            }
        }

        private struct DeterministicRng
        {
            private uint state;

            public DeterministicRng(uint seed) => state = seed == 0u ? 0x6D2B79F5u : seed;

            private uint NextUInt()
            {
                unchecked
                {
                    uint z = state += 0x9E3779B9u;
                    z = (z ^ (z >> 16)) * 0x85EBCA6Bu;
                    z = (z ^ (z >> 13)) * 0xC2B2AE35u;
                    return z ^ (z >> 16);
                }
            }

            public int NextInt(int minInclusive, int maxExclusive)
            {
                if (maxExclusive <= minInclusive) return minInclusive;
                uint range = (uint)(maxExclusive - minInclusive);
                return minInclusive + (int)(NextUInt() % range);
            }
        }
    }
}
