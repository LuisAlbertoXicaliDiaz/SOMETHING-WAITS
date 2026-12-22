using System;
using System.Collections.Generic;
using NUnit.Framework;
using SomethingWaits.World;

namespace SomethingWaits.Tests.EditMode.World
{
    public class MatchVariationPlanTests
    {
        private static (MapTopologySpec topology, List<VariationCandidate> candidates) BuildLabLikeScenario()
        {
            var zones = new[]
            {
                "Vestibulo", "PasilloCentral", "Almacen", "Taller", "Laboratorio",
                "Muelle", "Bioterio", "Sotano", "Direccion", "Extraccion",
            };
            var goals = new[] { "Direccion", "Extraccion" };

            var edges = new[]
            {
                // Accesos principales y protegidos por D-19
                new PassageEdge("Main_Vestibulo_Pasillo", "Vestibulo", "PasilloCentral", MissionAccessFlags.None, isMainAccess: true),
                new PassageEdge("Main_Pasillo_Lab", "PasilloCentral", "Laboratorio", MissionAccessFlags.None, isMainAccess: true),
                new PassageEdge("Main_Pasillo_Muelle", "PasilloCentral", "Muelle", MissionAccessFlags.None, isMainAccess: true),
                new PassageEdge("Main_Lab_Direccion", "Laboratorio", "Direccion", MissionAccessFlags.BlackKeycard | MissionAccessFlags.Credential, isMainAccess: true),
                new PassageEdge("Main_Vestibulo_Extraccion", "Vestibulo", "Extraccion", MissionAccessFlags.FuseInstalled, isMainAccess: true),
                new PassageEdge("Bioterio_Entrada3", "PasilloCentral", "Bioterio", MissionAccessFlags.None, isProtectedD19: true),
                new PassageEdge("Sotano_Escalera_Norte", "Laboratorio", "Sotano", MissionAccessFlags.None, isProtectedD19: true),
                new PassageEdge("Sotano_Escalera_Sur", "Muelle", "Sotano", MissionAccessFlags.None, isProtectedD19: true),

                // Salas secundarias con acceso principal + atajos/rejillas opcionales
                new PassageEdge("Puerta_Pasillo_Almacen", "PasilloCentral", "Almacen", MissionAccessFlags.None),
                new PassageEdge("Puerta_Pasillo_Taller", "PasilloCentral", "Taller", MissionAccessFlags.None),
                new PassageEdge("Atajo_Almacen_Muelle", "Almacen", "Muelle", MissionAccessFlags.None),
                new PassageEdge("Atajo_Taller_Lab", "Taller", "Laboratorio", MissionAccessFlags.None),
                new PassageEdge("Atajo_Bioterio_Lab", "Bioterio", "Laboratorio", MissionAccessFlags.None),
                new PassageEdge("Rejilla_Almacen_Taller", "Almacen", "Taller", MissionAccessFlags.None),
                new PassageEdge("Rejilla_Lab_Sotano", "Laboratorio", "Sotano", MissionAccessFlags.None),
                new PassageEdge("Rejilla_Muelle_Bioterio", "Muelle", "Bioterio", MissionAccessFlags.None),
            };

            var mandatoryItems = new[]
            {
                new MandatoryItemPlacement("Cizalla", "Almacen", MissionAccessFlags.BoltCutter),
                new MandatoryItemPlacement("Destornillador", "Taller", MissionAccessFlags.Screwdriver),
                new MandatoryItemPlacement("TarjetaNegra", "Bioterio", MissionAccessFlags.BlackKeycard),
                new MandatoryItemPlacement("Credencial", "Sotano", MissionAccessFlags.Credential),
                new MandatoryItemPlacement("Fusible", "Direccion", MissionAccessFlags.FuseInstalled),
            };

            var candidates = new List<VariationCandidate>
            {
                // Candidatos protegidos introducidos a propósito: NUNCA deben poder elegirse
                new("Prot_Bioterio_E3", VariationKind.ChainedShortcut, "Bioterio_Entrada3", "Bioterio", isProtected: true),
                new("Prot_Sotano_EscN", VariationKind.ChainedShortcut, "Sotano_Escalera_Norte", "Sotano"),
                new("Prot_Sotano_EscS", VariationKind.BoltedGrate, "Sotano_Escalera_Sur", "Sotano"),
                new("Prot_Main_Pasillo", VariationKind.ChainedShortcut, "Main_Vestibulo_Pasillo", "Vestibulo"),

                // Candidatos reales (incluyendo puertas que, si se cerraran mal, causarían softlock)
                new("Atajo_Almacen_Muelle", VariationKind.ChainedShortcut, "Atajo_Almacen_Muelle", "Almacen"),
                new("Atajo_Taller_Lab", VariationKind.ChainedShortcut, "Atajo_Taller_Lab", "Taller"),
                new("Atajo_Bioterio_Lab", VariationKind.ChainedShortcut, "Atajo_Bioterio_Lab", "Bioterio"),
                new("Puerta_Pasillo_Almacen_Cand", VariationKind.ChainedShortcut, "Puerta_Pasillo_Almacen", "Almacen"),

                new("Rejilla_Almacen_Taller", VariationKind.BoltedGrate, "Rejilla_Almacen_Taller", "Almacen"),
                new("Rejilla_Lab_Sotano", VariationKind.BoltedGrate, "Rejilla_Lab_Sotano", "Laboratorio"),
                new("Rejilla_Muelle_Bioterio", VariationKind.BoltedGrate, "Rejilla_Muelle_Bioterio", "Muelle"),
                new("Puerta_Pasillo_Taller_Rej", VariationKind.BoltedGrate, "Puerta_Pasillo_Taller", "Taller"),

                new("Luz_Pasillo_1", VariationKind.DeadLight, string.Empty, "PasilloCentral"),
                new("Luz_Almacen_1", VariationKind.DeadLight, string.Empty, "Almacen"),
                new("Luz_Lab_1", VariationKind.DeadLight, string.Empty, "Laboratorio"),
                new("Luz_Muelle_1", VariationKind.DeadLight, string.Empty, "Muelle"),
                new("Luz_Bioterio_1", VariationKind.DeadLight, string.Empty, "Bioterio"),
                new("Luz_Sotano_1", VariationKind.DeadLight, string.Empty, "Sotano"),
            };

            return (new MapTopologySpec("Vestibulo", zones, goals, edges, mandatoryItems), candidates);
        }

        [Test]
        public void SameSeedAlwaysProducesExactSameVariation()
        {
            var (topology, candidates) = BuildLabLikeScenario();
            var rules = MatchVariationRules.Default;

            var first = MatchVariationPlan.Resolve(123456, in topology, candidates, in rules);
            var second = MatchVariationPlan.Resolve(123456, in topology, candidates, in rules);

            Assert.IsTrue(first.IsValid);
            Assert.IsFalse(first.UsedFallback);
            CollectionAssert.AreEqual(first.ChainedShortcutIds, second.ChainedShortcutIds);
            CollectionAssert.AreEqual(first.BoltedGrateIds, second.BoltedGrateIds);
            CollectionAssert.AreEqual(first.DeadLightIds, second.DeadLightIds);
        }

        [Test]
        public void NeverLocksMandatoryItemBehindItsOwnToolAndFallsBackIfImpossible()
        {
            // Una sola entrada a la sala donde está la cizalla: encadenarla atraparía la cizalla tras sí misma.
            var topology = new MapTopologySpec(
                startZone: "Inicio",
                allZones: new[] { "Inicio", "CuartoCizalla" },
                missionGoalZones: new[] { "CuartoCizalla" },
                edges: new[] { new PassageEdge("UnicaEntrada", "Inicio", "CuartoCizalla") },
                mandatoryItems: new[] { new MandatoryItemPlacement("Cizalla", "CuartoCizalla", MissionAccessFlags.BoltCutter) });

            var candidates = new[]
            {
                new VariationCandidate("Cadena_Unica", VariationKind.ChainedShortcut, "UnicaEntrada", "CuartoCizalla"),
            };
            var rules = new MatchVariationRules(minChainedShortcuts: 1, maxChainedShortcuts: 1, 0, 0, 0, 0, maxAttempts: 16);

            var result = MatchVariationPlan.Resolve(42, in topology, candidates, in rules);
            Assert.IsTrue(result.IsValid);
            Assert.IsTrue(result.UsedFallback, "Si ninguna combinación es válida, debe dejar todo como está");
            CollectionAssert.IsEmpty(result.ChainedShortcutIds);
            CollectionAssert.IsEmpty(result.BoltedGrateIds);
            CollectionAssert.IsEmpty(result.DeadLightIds);
        }

        [Test]
        public void SixHundredSeedsAlwaysProduceValidSoftlockFreeAndD19SafePlans()
        {
            var (topology, candidates) = BuildLabLikeScenario();
            var rules = MatchVariationRules.Default;

            var byId = new Dictionary<string, VariationCandidate>(StringComparer.OrdinalIgnoreCase);
            foreach (var c in candidates) byId[c.Id] = c;

            var forbidden = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "Prot_Bioterio_E3", "Prot_Sotano_EscN", "Prot_Sotano_EscS", "Prot_Main_Pasillo",
            };

            var distinctSignatures = new HashSet<string>();

            for (int seed = 1; seed <= 600; seed++)
            {
                var result = MatchVariationPlan.Resolve(seed, in topology, candidates, in rules);
                Assert.IsTrue(result.IsValid, $"Semilla {seed} produjo resultado inválido: {result.Diagnostic}");
                Assert.IsFalse(result.UsedFallback, $"Semilla {seed} no debería caer en respaldo en el mapa completo");

                var activeAccess = new List<VariationCandidate>();
                foreach (var id in result.ChainedShortcutIds)
                {
                    Assert.IsFalse(forbidden.Contains(id), $"Semilla {seed} eligió un acceso protegido: {id}");
                    activeAccess.Add(byId[id]);
                }
                foreach (var id in result.BoltedGrateIds)
                {
                    Assert.IsFalse(forbidden.Contains(id), $"Semilla {seed} eligió un acceso protegido: {id}");
                    activeAccess.Add(byId[id]);
                }

                Assert.IsTrue(MatchVariationPlan.Validate(in topology, activeAccess, out string err),
                    $"Semilla {seed} falló la validación independiente: {err}");

                // Verifica también que la misma semilla sea repetible en una muestra
                if (seed % 50 == 0)
                {
                    var repeat = MatchVariationPlan.Resolve(seed, in topology, candidates, in rules);
                    CollectionAssert.AreEqual(result.ChainedShortcutIds, repeat.ChainedShortcutIds);
                    CollectionAssert.AreEqual(result.BoltedGrateIds, repeat.BoltedGrateIds);
                    CollectionAssert.AreEqual(result.DeadLightIds, repeat.DeadLightIds);
                }

                distinctSignatures.Add(string.Join(",", result.ChainedShortcutIds) + "|" + string.Join(",", result.BoltedGrateIds) + "|" + string.Join(",", result.DeadLightIds));
            }

            Assert.Greater(distinctSignatures.Count, 20, "Las 600 semillas deben producir variedad real");
        }
    }
}
