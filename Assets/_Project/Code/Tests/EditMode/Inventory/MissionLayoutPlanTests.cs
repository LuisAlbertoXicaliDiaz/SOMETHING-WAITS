using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SomethingWaits.Inventory;
using SomethingWaits.Missions;
using SomethingWaits.World;
using UnityEngine;

namespace SomethingWaits.Tests.EditMode.Inventory
{
    /// <summary>
    /// Pruebas deterministas puras del reparto variable del laboratorio, validación anti-bloqueo
    /// y correspondencia exacta de índices de generadores ante huecos nulos en Unity.
    /// </summary>
    public class MissionLayoutPlanTests
    {
        private static List<MissionItemSpec> StandardItems() => new()
        {
            new MissionItemSpec(0, MissionItemRole.RedKeycard, true, MissionAccessFlags.RedKeycard),
            new MissionItemSpec(1, MissionItemRole.Screwdriver, true, MissionAccessFlags.Screwdriver),
            new MissionItemSpec(2, MissionItemRole.Crowbar, true, MissionAccessFlags.Crowbar),
            new MissionItemSpec(3, MissionItemRole.BlackKeycard, true, MissionAccessFlags.BlackKeycard),
            new MissionItemSpec(4, MissionItemRole.Credential, true, MissionAccessFlags.Credential),
            new MissionItemSpec(5, MissionItemRole.Fuse, true, MissionAccessFlags.FuseInstalled),
            new MissionItemSpec(6, MissionItemRole.Battery, false, MissionAccessFlags.None),
            new MissionItemSpec(7, MissionItemRole.Battery, false, MissionAccessFlags.None),
        };

        private static List<SpotCandidate> StandardSpots()
        {
            var spots = new List<SpotCandidate>();
            var t0Roles = MissionItemRole.RedKeycard | MissionItemRole.AnyTool | MissionItemRole.Battery;
            var t1Roles = MissionItemRole.AnyTool | MissionItemRole.BlackKeycard | MissionItemRole.Credential | MissionItemRole.Battery;
            var finalRoles = MissionItemRole.Fuse | MissionItemRole.Battery;

            // Planta baja - Tier 0
            spots.Add(new SpotCandidate("seg_mesa", "Seguridad", 0, "Mesa", new Vector3(0, 0.8f, -16), MissionAccessFlags.None, t0Roles));
            spots.Add(new SpotCandidate("vest_banco", "Vestuarios", 0, "Banco", new Vector3(-12, 0.5f, -18), MissionAccessFlags.None, t0Roles));
            spots.Add(new SpotCandidate("dorm_mesilla", "Dormitorios", 0, "Mesilla", new Vector3(-14, 0.7f, -10), MissionAccessFlags.None, t0Roles));
            spots.Add(new SpotCandidate("alm_estante", "Almacen", 0, "Estante", new Vector3(8, 1.0f, -8), MissionAccessFlags.None, t0Roles));

            // Planta baja y alta - Tier 1
            spots.Add(new SpotCandidate("lab_mesa", "Laboratorio", 0, "Mesa", new Vector3(-10, 0.9f, 0), MissionAccessFlags.RedKeycard, t1Roles));
            spots.Add(new SpotCandidate("arch_estante", "Archivo", 0, "Estante", new Vector3(20, 1.1f, 4), MissionAccessFlags.RedKeycard, t1Roles));
            spots.Add(new SpotCandidate("bombas_caja", "Bombas", 0, "Caja", new Vector3(22, 0.7f, -6), MissionAccessFlags.RedKeycard | MissionAccessFlags.Screwdriver, t1Roles));
            spots.Add(new SpotCandidate("crio_carro", "Criogenia", 0, "Carro", new Vector3(-16, 0.8f, 18), MissionAccessFlags.RedKeycard | MissionAccessFlags.Crowbar, t1Roles));
            spots.Add(new SpotCandidate("quir_mesa", "Quirofano", 1, "Mesa", new Vector3(24, 4.8f, -18), MissionAccessFlags.RedKeycard, t1Roles));
            spots.Add(new SpotCandidate("obs_escritorio", "Observacion", 1, "Escritorio", new Vector3(12, 4.8f, 3), MissionAccessFlags.RedKeycard | MissionAccessFlags.Screwdriver, t1Roles));

            // Zona final
            spots.Add(new SpotCandidate("dir_caja", "Direccion", 1, "Caja fuerte", new Vector3(25, 4.8f, 6), MissionAccessFlags.FinalZone, finalRoles));
            spots.Add(new SpotCandidate("dir_mesa", "Direccion", 1, "Mesa técnica", new Vector3(27, 4.8f, 8), MissionAccessFlags.FinalZone, finalRoles));
            spots.Add(new SpotCandidate("cont_estante", "Contencion", 0, "Estante", new Vector3(0, 0.9f, 16), MissionAccessFlags.FinalZone, finalRoles));

            return spots;
        }

        private static List<GeneratorCandidateInfo> StandardGenerators() => new()
        {
            new GeneratorCandidateInfo(0, "Gen_SalaGen", "Generador", 0, new Vector3(8, 0, 4), MissionAccessFlags.FuseInstalled),
            new GeneratorCandidateInfo(1, "Gen_Bombas", "Bombas", 0, new Vector3(24, 0, -8), MissionAccessFlags.FuseInstalled | MissionAccessFlags.RedKeycard),
            new GeneratorCandidateInfo(2, "Gen_Criogenia", "Criogenia", 0, new Vector3(-16, 0, 20), MissionAccessFlags.FuseInstalled | MissionAccessFlags.RedKeycard),
            new GeneratorCandidateInfo(3, "Gen_Recepcion", "Recepcion", 1, new Vector3(15, 4, -18), MissionAccessFlags.FuseInstalled),
            new GeneratorCandidateInfo(4, "Gen_Observacion", "Observacion", 1, new Vector3(10, 4, 4), MissionAccessFlags.FuseInstalled | MissionAccessFlags.RedKeycard),
            new GeneratorCandidateInfo(5, "Gen_Deposito", "Deposito", 1, new Vector3(12, 4, -9), MissionAccessFlags.FuseInstalled | MissionAccessFlags.Screwdriver),
        };

        [Test]
        public void AFavoredZoneAlwaysGetsAnOptionalItemWithoutAddingMore()
        {
            var items = StandardItems();
            var spots = StandardSpots();
            var t0Roles = MissionItemRole.RedKeycard | MissionItemRole.AnyTool | MissionItemRole.Battery;
            spots.Add(new SpotCandidate("muelle_1", "Muelle", 0, "Palé", new Vector3(50, 0.2f, -5), MissionAccessFlags.None, t0Roles));
            spots.Add(new SpotCandidate("muelle_2", "Muelle", 0, "Mesa", new Vector3(40, 0.8f, 18), MissionAccessFlags.None, t0Roles));
            var rules = MissionLayoutRules.Default;
            rules.FavoredZones = new[] { "Muelle" };
            for (int seed = 0; seed < 200; seed++)
            {
                var result = MissionLayoutPlan.Generate(items, spots, StandardGenerators(), rules, seed);
                Assert.IsTrue(result.IsValid, $"semilla {seed}: {result.ErrorMessage}");
                Assert.IsTrue(System.Array.Exists(result.ItemSpotIndices, i => i >= 0 && spots[i].Zone == "Muelle"), $"semilla {seed}: nada en el muelle");
                Assert.AreEqual(items.Count, System.Array.FindAll(result.ItemSpotIndices, i => i >= 0).Length, "Ni uno más ni uno menos");
            }
        }

        [Test]
        public void RedKeycardToolsCredentialsFuseAndGeneratorsAlwaysReachableAcrossManySeeds()
        {
            var items = StandardItems();
            var spots = StandardSpots();
            var gens = StandardGenerators();
            var rules = MissionLayoutRules.Default;

            for (int seed = 1; seed <= 80; seed++)
            {
                var res = MissionLayoutPlan.Generate(items, spots, gens, rules, seed);
                Assert.IsTrue(res.IsValid, $"Semilla {seed} falló: {res.ErrorMessage}");
                Assert.IsFalse(res.UsedFallback);

                Assert.AreEqual(MissionAccessFlags.None, spots[res.ItemSpotIndices[0]].RequiredAccess, $"Semilla {seed}: tarjeta roja bloqueada");
                Assert.AreNotEqual(spots[res.ItemSpotIndices[3]].Zone, spots[res.ItemSpotIndices[4]].Zone, $"Semilla {seed}: credenciales en la misma zona");
                Assert.AreEqual(MissionAccessFlags.FinalZone, spots[res.ItemSpotIndices[5]].RequiredAccess & MissionAccessFlags.FinalZone);

                Assert.AreEqual(3, res.ActiveGeneratorIndices.Length);
                Assert.AreEqual(3, res.ActiveGeneratorIndices.Distinct().Count());
                var floors = res.ActiveGeneratorIndices.Select(origIdx => gens.First(g => g.Index == origIdx).Floor).Distinct().Count();
                Assert.GreaterOrEqual(floors, 2, $"Semilla {seed}: los generadores deben repartirse entre pisos");
                Assert.AreEqual(MissionLayoutPlan.BuildGeneratorMask(res.ActiveGeneratorIndices), res.ActiveGeneratorMask);

                var assigned = res.ItemSpotIndices.Where(i => i >= 0).ToList();
                Assert.AreEqual(assigned.Count, assigned.Distinct().Count(), $"Semilla {seed}: punto repetido");
            }
        }

        [Test]
        public void AZoneWithOneConsoleComesUpAsOftenAsTheRestAndTheBasementIsNotAlwaysChosen()
        {
            // Como en el laboratorio: zonas con dos consolas y otras (Bioterio, Sótano) con una sola.
            var gens = new List<GeneratorCandidateInfo>();
            void Add(string zone, int floor, int count)
            {
                for (int i = 0; i < count; i++)
                    gens.Add(new GeneratorCandidateInfo(gens.Count, $"Gen_{zone}_{i}", zone, floor, Vector3.zero, MissionAccessFlags.FuseInstalled));
            }
            foreach (var z in new[] { "Generador", "Bombas", "Almacen", "Laboratorio", "Archivo", "Muelle" }) Add(z, 0, 2);
            foreach (var z in new[] { "Recepcion", "Quirofano", "Deposito" }) Add(z, 1, 2);
            Add("Bioterio", 0, 1);
            Add("Sotano", -1, 1);

            var items = StandardItems();
            var spots = StandardSpots();
            const int matches = 1000;
            var times = new Dictionary<string, int>();
            for (int seed = 1; seed <= matches; seed++)
            {
                var res = MissionLayoutPlan.Generate(items, spots, gens, MissionLayoutRules.Default, seed);
                Assert.IsTrue(res.IsValid, $"Semilla {seed}: {res.ErrorMessage}");
                var chosen = res.ActiveGeneratorIndices.Select(i => gens[i]).ToList();
                Assert.AreEqual(3, chosen.Select(g => g.Zone).Distinct().Count(), $"Semilla {seed}: zona repetida");
                Assert.GreaterOrEqual(chosen.Select(g => g.Floor).Distinct().Count(), 2, $"Semilla {seed}: todo en una planta");
                foreach (var g in chosen) times[g.Zone] = times.TryGetValue(g.Zone, out int n) ? n + 1 : 1;
            }
            Assert.That(times["Sotano"], Is.InRange(matches * 15 / 100, matches * 55 / 100), "El Sótano sale a veces, no siempre");
            Assert.That(times["Bioterio"], Is.InRange(times["Muelle"] * 7 / 10, times["Muelle"] * 13 / 10), "Una consola o dos: la zona sale lo mismo");
        }

        [Test]
        public void GeneratorMaskUsesOriginalUnityIndicesWhenCandidatesContainNullGaps()
        {
            var created = new List<GameObject>();
            try
            {
                NetworkGenerator MakeGen(string name)
                {
                    var go = new GameObject(name);
                    created.Add(go);
                    return go.AddComponent<NetworkGenerator>();
                }

                // Arreglo con huecos nulos en los índices 1 y 3: [Gen0, null, Gen2, null, Gen4, Gen5].
                var unityArray = new[]
                {
                    MakeGen("Gen0"),
                    null,
                    MakeGen("Gen2"),
                    null,
                    MakeGen("Gen4"),
                    MakeGen("Gen5"),
                };

                var collected = LabMission.CollectGeneratorCandidates(unityArray, out int nullCount);
                Assert.AreEqual(2, nullCount);
                CollectionAssert.AreEqual(new[] { 0, 2, 4, 5 }, collected.Select(c => c.Index).ToArray());

                // Simula pisos y zonas sobre esos mismos índices originales (0, 2, 4, 5).
                var candidatesWithGaps = new List<GeneratorCandidateInfo>
                {
                    new(0, "Gen0", "Generador", 0, Vector3.zero, MissionAccessFlags.FuseInstalled),
                    new(2, "Gen2", "Bombas", 0, Vector3.right, MissionAccessFlags.FuseInstalled),
                    new(4, "Gen4", "Recepcion", 1, Vector3.up * 4f, MissionAccessFlags.FuseInstalled),
                    new(5, "Gen5", "Observacion", 1, Vector3.up * 4f + Vector3.right, MissionAccessFlags.FuseInstalled),
                };

                var items = StandardItems();
                var spots = StandardSpots();
                var rules = MissionLayoutRules.Default;

                for (int seed = 1; seed <= 40; seed++)
                {
                    var res = MissionLayoutPlan.Generate(items, spots, candidatesWithGaps, rules, seed);
                    Assert.IsTrue(res.IsValid, $"Semilla {seed} falló: {res.ErrorMessage}");
                    Assert.AreEqual(3, res.ActiveGeneratorIndices.Length);

                    // Los bits 1 y 3 (huecos nulos) JAMÁS deben quedar activos.
                    Assert.AreEqual(0, res.ActiveGeneratorMask & (1 << 1), "No debe activarse el hueco nulo 1");
                    Assert.AreEqual(0, res.ActiveGeneratorMask & (1 << 3), "No debe activarse el hueco nulo 3");
                    Assert.IsTrue(LabMission.MaskMatchesNonNullCandidates(unityArray, res.ActiveGeneratorMask, 3),
                        "La máscara debe activar exactamente 3 generadores no nulos en sus índices originales");
                }

                // Un respaldo que apunte al hueco nulo (índice 1) debe ser rechazado.
                bool badFallbackValid = MissionLayoutPlan.ValidateReachability(
                    items,
                    spots,
                    new[] { 0, 1, 2, 4, 5, 10, 3, 6 },
                    candidatesWithGaps,
                    new[] { 0, 1, 4 },
                    rules,
                    true,
                    out string error);
                Assert.IsFalse(badFallbackValid);
                Assert.IsNotEmpty(error);
            }
            finally
            {
                foreach (var go in created) Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void RejectsDuplicateOrOutOfRangeGeneratorCandidateIndices()
        {
            var items = StandardItems();
            var spots = StandardSpots();
            var rules = MissionLayoutRules.Default;
            rules.RequiredGenerators = 2;
            rules.PreferMultiFloorGenerators = false;

            var duplicateIdx = new List<GeneratorCandidateInfo>
            {
                new(2, "G1", "ZonaA", 0, Vector3.zero, MissionAccessFlags.FuseInstalled),
                new(2, "G2", "ZonaB", 0, Vector3.right, MissionAccessFlags.FuseInstalled),
            };
            var resDup = MissionLayoutPlan.Generate(items, spots, duplicateIdx, rules, 7);
            Assert.IsFalse(resDup.IsValid);
            Assert.IsNotEmpty(resDup.ErrorMessage);

            var outOfRange = new List<GeneratorCandidateInfo>
            {
                new(0, "G1", "ZonaA", 0, Vector3.zero, MissionAccessFlags.FuseInstalled),
                new(31, "G2", "ZonaB", 0, Vector3.right, MissionAccessFlags.FuseInstalled),
            };
            var resRange = MissionLayoutPlan.Generate(items, spots, outOfRange, rules, 7);
            Assert.IsFalse(resRange.IsValid);
            Assert.IsNotEmpty(resRange.ErrorMessage);
        }

        [Test]
        public void SameSeedIsReproducibleAndDifferentSeedsVaryPerceptibly()
        {
            var items = StandardItems();
            var spots = StandardSpots();
            var gens = StandardGenerators();
            var rules = MissionLayoutRules.Default;

            var a = MissionLayoutPlan.Generate(items, spots, gens, rules, 4242);
            var b = MissionLayoutPlan.Generate(items, spots, gens, rules, 4242);
            Assert.IsTrue(a.IsValid);
            CollectionAssert.AreEqual(a.ItemSpotIndices, b.ItemSpotIndices);
            CollectionAssert.AreEqual(a.ActiveGeneratorIndices, b.ActiveGeneratorIndices);
            Assert.AreEqual(a.ActiveGeneratorMask, b.ActiveGeneratorMask);

            var uniqueRedZones = new HashSet<string>();
            var uniqueGenMasks = new HashSet<int>();
            for (int seed = 1; seed <= 40; seed++)
            {
                var r = MissionLayoutPlan.Generate(items, spots, gens, rules, seed);
                Assert.IsTrue(r.IsValid);
                uniqueRedZones.Add(spots[r.ItemSpotIndices[0]].Zone);
                uniqueGenMasks.Add(r.ActiveGeneratorMask);
            }
            Assert.GreaterOrEqual(uniqueRedZones.Count, 3, "La tarjeta roja debe variar entre salas");
            Assert.GreaterOrEqual(uniqueGenMasks.Count, 5, "La combinación de generadores debe variar entre partidas");
        }

        [Test]
        public void ValidatorRejectsDirectSelfLockAndIndirectToolCycles()
        {
            var items = new List<MissionItemSpec>
            {
                new(0, MissionItemRole.Screwdriver, true, MissionAccessFlags.Screwdriver),
                new(1, MissionItemRole.Crowbar, true, MissionAccessFlags.Crowbar),
            };
            var spots = new List<SpotCandidate>
            {
                new("s0", "ZonaA", 0, "Mesa", Vector3.zero, MissionAccessFlags.Crowbar, MissionItemRole.Screwdriver),
                new("s1", "ZonaB", 0, "Mesa", Vector3.right, MissionAccessFlags.Screwdriver, MissionItemRole.Crowbar),
            };
            var rules = MissionLayoutRules.Default;
            rules.RequiredGenerators = 0;

            bool valid = MissionLayoutPlan.ValidateReachability(
                items, spots, new[] { 0, 1 }, new List<GeneratorCandidateInfo>(), new int[0], rules, false, out string error);
            Assert.IsFalse(valid);
            Assert.IsNotEmpty(error);

            var generated = MissionLayoutPlan.Generate(items, spots, new List<GeneratorCandidateInfo>(), rules, 10);
            Assert.IsFalse(generated.IsValid, "No debe arrancar una partida con ciclo de herramientas");
            Assert.IsNotEmpty(generated.ErrorMessage);
        }

        [Test]
        public void ValidatorRejectsDuplicateSpotsAndIncompatibleItemRoles()
        {
            var items = new List<MissionItemSpec>
            {
                new(0, MissionItemRole.RedKeycard, true, MissionAccessFlags.RedKeycard),
                new(1, MissionItemRole.Battery, false, MissionAccessFlags.None),
            };
            var spots = new List<SpotCandidate>
            {
                new("s0", "Seguridad", 0, "Mesa", Vector3.zero, MissionAccessFlags.None, MissionItemRole.RedKeycard | MissionItemRole.Battery),
                new("s1", "Almacen", 0, "Estante", Vector3.right, MissionAccessFlags.None, MissionItemRole.Battery),
            };
            var rules = MissionLayoutRules.Default;
            rules.RequiredGenerators = 0;

            Assert.IsFalse(MissionLayoutPlan.ValidateReachability(
                items, spots, new[] { 0, 0 }, new List<GeneratorCandidateInfo>(), new int[0], rules, false, out _));
            Assert.IsFalse(MissionLayoutPlan.ValidateReachability(
                items, spots, new[] { 1, 0 }, new List<GeneratorCandidateInfo>(), new int[0], rules, false, out _));
        }

        [Test]
        public void FallsBackToValidatedSafeLayoutOrReturnsHostErrorIfImpossible()
        {
            var items = new List<MissionItemSpec>
            {
                new(0, MissionItemRole.RedKeycard, true, MissionAccessFlags.RedKeycard),
                new(1, MissionItemRole.Fuse, true, MissionAccessFlags.FuseInstalled),
            };
            var spots = new List<SpotCandidate>
            {
                new("s0", "Seguridad", 0, "Mesa", Vector3.zero, MissionAccessFlags.None, MissionItemRole.RedKeycard),
                new("s1", "Seguridad", 0, "Estante", Vector3.right, MissionAccessFlags.RedKeycard, MissionItemRole.Fuse),
            };
            var gens = new List<GeneratorCandidateInfo>
            {
                new(0, "G0", "Gen0", 0, Vector3.zero, MissionAccessFlags.FuseInstalled),
            };

            var strictRules = MissionLayoutRules.Default;
            strictRules.RequiredGenerators = 1;
            strictRules.MaxAttempts = 4;
            strictRules.RequireDistinctMandatoryZones = true;
            strictRules.PreferMultiFloorGenerators = false;

            var impossible = MissionLayoutPlan.Generate(items, spots, gens, strictRules, 5);
            Assert.IsFalse(impossible.IsValid);
            Assert.AreEqual(4, impossible.AttemptsUsed);
            Assert.IsNotEmpty(impossible.ErrorMessage);
        }

        // ---------------- La celda de Dogdi (2026-12-26) ----------------

        /// <summary>El laboratorio en pequeño: la credencial solo cabe en la celda y su llave, en cuatro salas del Bioterio.</summary>
        private static List<SpotCandidate> SpotsWithACell()
        {
            var open = MissionItemRole.RedKeycard | MissionItemRole.AnyTool | MissionItemRole.BoltCutter | MissionItemRole.Battery;
            var inside = MissionItemRole.ColorKeycards | MissionItemRole.CodeNote | MissionItemRole.BoltCutter | MissionItemRole.Battery;
            var spots = new List<SpotCandidate>();
            foreach (string zone in new[] { "Seguridad", "Laboratorio", "Almacen", "Taller", "Vestuarios", "Dormitorios", "Bombas", "Archivo", "Muelle", "Sotano" })
            {
                spots.Add(new SpotCandidate(zone + "_mesa", zone, 0, "Mesa", Vector3.zero, MissionAccessFlags.None, open));
                spots.Add(new SpotCandidate(zone + "_taquilla", zone, 0, "Contenedor/Locker", Vector3.zero, MissionAccessFlags.None, inside));
            }
            foreach (string room in new[] { "Recepcion", "Cuidador", "Lavado", "Quirofano" })
                spots.Add(new SpotCandidate("Bioterio_" + room, "Bioterio", 0, "Mesa", Vector3.zero, MissionAccessFlags.None, open | MissionItemRole.CellKey));
            spots.Add(new SpotCandidate("CeldaDogdi", "CeldaDogdi", 0, "Suelo", Vector3.zero, MissionAccessFlags.CellKey, MissionItemRole.Credential));
            foreach (string zone in new[] { "Observacion", "Subestacion" })
            {
                spots.Add(new SpotCandidate(zone + "_mesa", zone, 1, "Mesa", Vector3.zero, MissionAccessFlags.RedKeycard, MissionItemRole.BlackKeycard | MissionItemRole.Battery));
                spots.Add(new SpotCandidate(zone + "_caja", zone, 1, "Contenedor/CajaFuerte", Vector3.zero, MissionAccessFlags.RedKeycard | MissionAccessFlags.SafeCode, MissionItemRole.BlackKeycard | MissionItemRole.Battery));
            }
            spots.Add(new SpotCandidate("Nevera", "Muestras", 1, "Contenedor/Nevera", Vector3.zero, MissionAccessFlags.BlueKeycard, MissionItemRole.Vial));
            spots.Add(new SpotCandidate("Cuadro", "Entreplanta", 1, "Contenedor/Cuadro", Vector3.zero, MissionAccessFlags.YellowKeycard, MissionItemRole.Fuse));
            spots.Add(new SpotCandidate("Direccion", "Direccion", 1, "Mesa", Vector3.zero, MissionAccessFlags.FinalZone, MissionItemRole.Fuse | MissionItemRole.Battery));
            return spots;
        }

        private static readonly MissionItemRole[] LabRoles =
        {
            MissionItemRole.Fuse, MissionItemRole.RedKeycard, MissionItemRole.Screwdriver, MissionItemRole.Crowbar, MissionItemRole.BlackKeycard, MissionItemRole.Credential,
            MissionItemRole.Fuse, MissionItemRole.BlueKeycard, MissionItemRole.GreenKeycard, MissionItemRole.YellowKeycard, MissionItemRole.BoltCutter, MissionItemRole.Vial,
            MissionItemRole.CodeNote, MissionItemRole.CellKey,
        };

        [Test]
        public void TheCredentialIsAlwaysInTheCellAndItsKeyNever([Values] MatchDifficulty difficulty)
        {
            var specs = ItemScatter.SpecsFor(LabRoles, MissionLayoutConfig.DefaultItems(difficulty), out _);
            var spots = SpotsWithACell();
            int credential = System.Array.IndexOf(LabRoles, MissionItemRole.Credential), cellKey = System.Array.IndexOf(LabRoles, MissionItemRole.CellKey);
            var keySpotsUsed = new HashSet<string>();
            for (int seed = 1; seed <= 2000; seed++)
            {
                var result = MissionLayoutPlan.Generate(specs, spots, StandardGenerators(), MissionLayoutRules.Default, seed);
                Assert.IsTrue(result.IsValid, $"{difficulty}, semilla {seed}: {result.ErrorMessage}");
                Assert.IsFalse(result.UsedFallback);
                Assert.AreEqual("CeldaDogdi", spots[result.ItemSpotIndices[credential]].Zone);
                Assert.AreEqual("Bioterio", spots[result.ItemSpotIndices[cellKey]].Zone);
                keySpotsUsed.Add(spots[result.ItemSpotIndices[cellKey]].Id);
            }
            Assert.AreEqual(4, keySpotsUsed.Count, "La llave sale en las cuatro salas");
        }

        [Test]
        public void ValidatorRejectsTheKeyLockedInsideItsOwnCell()
        {
            var items = new List<MissionItemSpec>
            {
                new(0, MissionItemRole.CellKey, true, MissionItemSpec.DefaultGrants(MissionItemRole.CellKey)),
            };
            var spots = new List<SpotCandidate> { new("celda", "CeldaDogdi", 0, "Suelo", Vector3.zero, MissionAccessFlags.CellKey, MissionItemRole.CellKey) };
            var rules = MissionLayoutRules.Default;
            rules.RequiredGenerators = 0;
            Assert.AreEqual(MissionAccessFlags.CellKey, items[0].GrantsAccess, "Tener la llave da acceso a la celda");
            Assert.IsFalse(MissionLayoutPlan.Generate(items, spots, new List<GeneratorCandidateInfo>(), rules, 3).IsValid);
        }

        [Test]
        public void CompoundKeyLockRequiresAllKeysTogether()
        {
            var held = new HashSet<int> { 10 };
            var compound = new[] { 10, 11 };

            Assert.IsFalse(KeyLock.HasAllRequired(held.Contains, compound), "No debe abrir con solo una credencial");
            held.Add(11);
            Assert.IsTrue(KeyLock.HasAllRequired(held.Contains, compound), "Debe abrir al llevar ambas credenciales");
            Assert.IsFalse(KeyLock.HasAllRequired(held.Contains, new[] { 10, InventoryModel.Empty }));
        }
    }
}
