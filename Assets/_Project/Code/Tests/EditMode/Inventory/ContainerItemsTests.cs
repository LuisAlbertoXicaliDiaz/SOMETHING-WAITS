using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SomethingWaits.Inventory;
using SomethingWaits.Missions;
using SomethingWaits.World;
using UnityEngine;
using R = SomethingWaits.World.MissionItemRole;
using A = SomethingWaits.World.MissionAccessFlags;

namespace SomethingWaits.Tests.EditMode.Inventory
{
    /// <summary>
    /// D-20 (usuario, 2026-12-17): tarjetas de color dentro de muebles, segundo fusible en un cuadro eléctrico,
    /// vial en una nevera y, en Difícil, tarjeta negra en la caja fuerte con la nota del código.
    /// </summary>
    public class ContainerItemsTests
    {
        private static readonly R[] LabRoles =
        {
            R.Fuse, R.RedKeycard, R.Screwdriver, R.Crowbar, R.BlackKeycard, R.Credential, R.Battery, R.Battery, R.Battery,
            R.Fuse, R.BlueKeycard, R.GreenKeycard, R.YellowKeycard, R.BoltCutter, R.Vial, R.Crank, R.CodeNote,
        };

        private static MissionLayoutConfig.DifficultyItems Rules(MatchDifficulty d) => MissionLayoutConfig.DefaultItems(d);

        [Test]
        public void EachDifficultyAsksForWhatWasAgreed()
        {
            var easy = ItemScatter.SpecsFor(LabRoles, Rules(MatchDifficulty.Facil), out int easyFuses);
            Assert.AreEqual(1, easyFuses, "Fácil: un fusible");
            Assert.IsFalse(easy.First(s => s.Role == R.YellowKeycard).Mandatory, "Fácil: la amarilla sobra");
            Assert.AreEqual(1, easy.Count(s => s.Role == R.Fuse && s.Mandatory));
            Assert.IsTrue(easy.First(s => s.Role == R.CodeNote).Mandatory, "Las cajas fuertes siempre guardan algo: el código tiene que estar");

            var normal = ItemScatter.SpecsFor(LabRoles, Rules(MatchDifficulty.Normal), out int normalFuses);
            Assert.AreEqual(2, normalFuses);
            Assert.AreEqual(2, normal.Count(s => s.Role == R.Fuse && s.Mandatory));
            Assert.AreEqual(ItemScatter.SurfacePanel, normal.Where(s => s.Role == R.Fuse).ElementAt(1).Surface, "El segundo fusible va en un cuadro");
            Assert.AreEqual("", normal.First(s => s.Role == R.Fuse).Surface, "El primero, como siempre, en la zona final");
            Assert.IsTrue(normal.First(s => s.Role == R.YellowKeycard).Mandatory);
            Assert.AreEqual("", normal.First(s => s.Role == R.BlackKeycard).Surface);

            var hard = ItemScatter.SpecsFor(LabRoles, Rules(MatchDifficulty.Dificil), out _);
            Assert.AreEqual(ItemScatter.SurfaceSafe, hard.First(s => s.Role == R.BlackKeycard).Surface, "Difícil: la negra, en la caja fuerte");
            Assert.IsTrue(hard.First(s => s.Role == R.CodeNote).Mandatory);

            foreach (var spec in normal.Where(s => (s.Role & R.ColorKeycards) != 0))
                Assert.AreEqual(ItemScatter.SurfaceContainer, spec.Surface, $"{spec.Role}: siempre dentro de un mueble");
            Assert.AreEqual(ItemScatter.SurfaceFridge, normal.First(s => s.Role == R.Vial).Surface);
            Assert.AreEqual(A.SafeCode, MissionItemSpec.DefaultGrants(R.CodeNote));
        }

        [Test]
        public void TheSurfaceDecidesWhereAnItemFits()
        {
            var card = new MissionItemSpec(0, R.BlueKeycard, true, A.BlueKeycard, ItemScatter.SurfaceContainer);
            var anyRoles = (R)~0u;
            Assert.IsTrue(card.Fits(new SpotCandidate("a", "Z", 0, "Contenedor/Locker", Vector3.zero, A.None, anyRoles)));
            Assert.IsTrue(card.Fits(new SpotCandidate("a", "Z", 0, "Contenedor/Nevera", Vector3.zero, A.None, anyRoles)));
            Assert.IsFalse(card.Fits(new SpotCandidate("a", "Z", 0, "Mueble/Estante", Vector3.zero, A.None, anyRoles)), "Una tarjeta de color no aparece tirada");
            Assert.IsFalse(card.Fits(new SpotCandidate("a", "Z", 0, "Contenedor/Locker", Vector3.zero, A.None, R.Battery)), "Ni donde el sitio no la admite");
            var free = new MissionItemSpec(1, R.RedKeycard, true, A.RedKeycard);
            Assert.IsTrue(free.Fits(new SpotCandidate("a", "Z", 0, "Mueble/Estante", Vector3.zero, A.None, R.RedKeycard)));
        }

        /// <summary>Un laboratorio de juguete con la misma forma de cerraduras que el real.</summary>
        private static List<SpotCandidate> ToyLab()
        {
            var t0 = R.RedKeycard | R.AnyTool | R.Battery;
            var t1 = R.AnyTool | R.BlackKeycard | R.Credential | R.Battery;
            var box = R.ColorKeycards | R.RedKeycard | R.Screwdriver | R.Crank | R.CodeNote | R.Battery | R.BoltCutter | R.Crowbar;
            var spots = new List<SpotCandidate>();
            void Add(string id, string zone, string surface, A access, R roles) => spots.Add(new SpotCandidate(id, zone, 0, surface, new Vector3(spots.Count, 0f, 0f), access, roles));

            foreach (var z in new[] { "Seguridad", "Almacen", "Taller", "Vestuarios", "Archivo", "Muelle", "Recepcion", "Deposito" })
            {
                Add(z + "_mesa", z, "Mueble/Estante", A.None, t0);
                Add(z + "_mueble", z, "Contenedor/Locker", A.None, box);
            }
            Add("Laboratorio_azul", "Laboratorio", "Contenedor/Reagents", A.BlueKeycard, box);
            Add("Muestras_mesa", "Muestras", "Mueble/Estante", A.BlueKeycard, t0);
            Add("Muestras_vitrina", "Muestras", "Contenedor/Reagents", A.BlueKeycard, box);
            Add("Muestras_nevera", "Muestras", ItemScatter.SurfaceFridge, A.BlueKeycard, R.Vial);
            Add("Criogenia_nevera", "Criogenia", ItemScatter.SurfaceFridge, A.RedKeycard | A.Crowbar, R.Vial);
            Add("Dormitorios_verde", "Dormitorios", "Contenedor/Locker", A.GreenKeycard, box | R.BlackKeycard);
            Add("Muelle_jaula", "Muelle", "Contenedor/Cage", A.BoltCutter, box);
            Add("Muelle_caja", "Muelle", "Contenedor/Crate", A.Crowbar, box);
            Add("Oficina_mesa", "OficinaMuelle", "Mueble/Estante", A.GreenKeycard, t0);
            Add("Oficina_caja", "OficinaMuelle", ItemScatter.SurfaceSafe, A.GreenKeycard | A.SafeCode, R.BlackKeycard | R.Battery);
            Add("Despacho_caja", "Despacho", ItemScatter.SurfaceSafe, A.Crowbar | A.SafeCode, R.BlackKeycard | R.Battery);
            Add("Despacho_mesa", "Despacho", "Mueble/Estante", A.Crowbar, t1);
            foreach (var (z, access) in new[] { ("Taller", A.None), ("Bombas", A.None), ("Subestacion", A.RedKeycard), ("CasetaEntreplanta", A.GreenKeycard) })
                Add(z + "_cuadro", z, ItemScatter.SurfacePanel, access | A.YellowKeycard, R.Fuse);
            Add("Observacion_mesa", "Observacion", "Mueble/Estante", A.RedKeycard, t1);
            Add("Invernadero_mesa", "Invernadero", "Mueble/Estante", A.Screwdriver, t1);
            Add("Criogenia_mesa", "Criogenia", "Mueble/Estante", A.RedKeycard | A.Crowbar, t1);
            Add("Direccion_mesa", "Direccion", "Mueble/Estante", A.FinalZone, R.Fuse | R.Battery);
            Add("Direccion_estante", "Direccion", "Mueble/Estante", A.FinalZone, R.Fuse | R.Battery);
            return spots;
        }

        [Test]
        public void EveryDifficultyHasAReachableLayoutWithItemsInTheirFurniture()
        {
            var spots = ToyLab();
            var rules = MissionLayoutRules.Default;
            rules.RequiredGenerators = 0;
            foreach (var difficulty in new[] { MatchDifficulty.Facil, MatchDifficulty.Normal, MatchDifficulty.Dificil })
            {
                var specs = ItemScatter.SpecsFor(LabRoles, Rules(difficulty), out _);
                for (int seed = 0; seed < 150; seed++)
                {
                    var result = MissionLayoutPlan.Generate(specs, spots, new List<GeneratorCandidateInfo>(), rules, seed);
                    Assert.IsTrue(result.IsValid, $"{difficulty}, semilla {seed}: {result.ErrorMessage}");
                    for (int i = 0; i < specs.Length; i++)
                    {
                        int at = result.ItemSpotIndices[i];
                        if (at < 0) { Assert.IsFalse(specs[i].Mandatory, $"{difficulty}/{seed}: {specs[i].Role} obligatorio sin sitio"); continue; }
                        var spot = spots[at];
                        Assert.IsTrue(specs[i].Fits(spot), $"{specs[i].Role} en {spot.Id}");
                        Assert.AreEqual(A.None, spot.RequiredAccess & MissionItemSpec.DefaultGrants(specs[i].Role), $"{specs[i].Role} encerrado tras su propia llave en {spot.Id}");
                    }
                    Assert.IsTrue(spots[result.ItemSpotIndices[System.Array.IndexOf(LabRoles, R.Vial)]].Surface.Contains("Nevera"));
                    if (difficulty == MatchDifficulty.Dificil)
                        Assert.IsTrue(spots[result.ItemSpotIndices[System.Array.IndexOf(LabRoles, R.BlackKeycard)]].Surface.Contains("CajaFuerte"));
                }
            }
        }

        [Test]
        public void SixBatteriesAlwaysFitInDifferentZonesAndFourNeedNothing()
        {
            var spots = ToyLab();
            var roles = LabRoles.Concat(new[] { R.Battery, R.Battery, R.Battery }).ToArray();
            var rules = MissionLayoutRules.Default;
            rules.RequiredGenerators = 0;
            rules.FavoredZones = new[] { "Muelle" };
            foreach (MatchDifficulty difficulty in System.Enum.GetValues(typeof(MatchDifficulty)))
            {
                var specs = ItemScatter.SpecsFor(roles, Rules(difficulty), out _);
                for (int seed = 0; seed < 500; seed++)
                {
                    var result = MissionLayoutPlan.Generate(specs, spots, new List<GeneratorCandidateInfo>(), rules, seed);
                    Assert.IsTrue(result.IsValid, $"{difficulty}, semilla {seed}: {result.ErrorMessage}");
                    var used = result.ItemSpotIndices.Where(i => i >= 0).ToArray();
                    Assert.AreEqual(used.Length, used.Distinct().Count(), $"{difficulty}/{seed}: sitio repetido");
                    var batteries = Enumerable.Range(0, roles.Length).Where(i => roles[i] == R.Battery).Select(i => result.ItemSpotIndices[i]).ToArray();
                    Assert.AreEqual(6, batteries.Count(i => i >= 0), $"{difficulty}/{seed}: falta una pila");
                    Assert.AreEqual(6, batteries.Select(i => spots[i].Zone).Distinct().Count(), $"{difficulty}/{seed}: dos pilas en la misma zona");
                    Assert.GreaterOrEqual(batteries.Count(i => spots[i].RequiredAccess == A.None), 4, $"{difficulty}/{seed}: pocas pilas a mano");
                    Assert.IsTrue(used.Any(i => spots[i].Zone == "Muelle"), $"{difficulty}/{seed}: nada en el muelle");
                }
            }
        }

        [Test]
        public void TheSafeCodeHasFourDigitsAndChangesWithTheMatch()
        {
            var codes = new HashSet<int>();
            for (int seed = -500; seed < 500; seed++)
            {
                int code = SafeCombination.CodeFor(seed);
                Assert.That(code, Is.InRange(1000, 9999));
                Assert.AreEqual(code, SafeCombination.CodeFor(seed), "Igual en todos los equipos");
                codes.Add(code);
            }
            Assert.Greater(codes.Count, 850, "Casi cada partida tiene su código");
            Assert.AreEqual("4 0 7 1", SafeCombination.Spaced(4071));
        }

        [Test]
        public void WithTheLightBackTheSampleStillHasToBeScanned()
        {
            var f = new MissionFacts
            {
                Started = true, UseVariableFlow = true, FuseInstalled = true, RequiredGenerators = 3, ActiveGeneratorsRunning = 3,
                RedKeycardAcquired = true, BlackKeycardAcquired = true, CredentialAcquired = true, SampleMissing = true,
            };
            Assert.AreEqual(MissionStage.ScanSample, MissionModel.Evaluate(f));
            f.SampleMissing = false;
            Assert.AreEqual(MissionStage.ActivateExtraction, MissionModel.Evaluate(f));
            f.SampleMissing = true;
            f.ExtractionActivated = true;
            Assert.AreEqual(MissionStage.WaitForElevator, MissionModel.Evaluate(f), "Ya llamado, el vial no vuelve atrás");
        }
    }
}
