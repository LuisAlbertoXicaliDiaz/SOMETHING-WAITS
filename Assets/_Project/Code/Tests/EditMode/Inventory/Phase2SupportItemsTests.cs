using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SomethingWaits.Inventory;
using SomethingWaits.World;
using UnityEditor;
using UnityEngine;

namespace SomethingWaits.Tests.EditMode.Inventory
{
    /// <summary>Encargo 011 Fase 2: tiempos, reparto (500 semillas por dificultad) y reglas de bengala, jeringa y cuña.</summary>
    public class Phase2SupportItemsTests
    {
        private const string FlareSettingsPath = "Assets/_Project/Data/Items/FlareSettings.asset";
        private const string SyringeSettingsPath = "Assets/_Project/Data/Items/SyringeSettings.asset";
        private const string DoorWedgeSettingsPath = "Assets/_Project/Data/Items/DoorWedgeSettings.asset";
        private const string SupportSettingsPath = "Assets/_Project/Data/Items/SupportItemsSettings.asset";
        private const string CatalogPath = "Assets/_Project/Data/Items/ItemCatalog.asset";

        [Test]
        public void FlareBurnsThirtySecondsAndFadesSmoothly()
        {
            var s = AssetDatabase.LoadAssetAtPath<FlareSettings>(FlareSettingsPath) ?? ScriptableObject.CreateInstance<FlareSettings>();
            Assert.AreEqual(30f, s.BurnSeconds, 0.01f);
            Assert.That(s.LightRadius, Is.InRange(5f, 7f));
            Assert.IsTrue(s.IsBurning(0f));
            Assert.IsTrue(s.IsBurning(29.9f));
            Assert.IsFalse(s.IsBurning(30f), "A los 30 s se apaga");
            Assert.AreEqual(1f, s.Intensity(0f), 0.001f);
            Assert.AreEqual(1f, s.Intensity(s.FullSeconds - 0.01f), 0.001f);
            Assert.Less(s.Intensity(s.FullSeconds + s.FadeSeconds * 0.5f), 1f);
            Assert.Greater(s.Intensity(s.FullSeconds + s.FadeSeconds * 0.5f), 0f);
            Assert.AreEqual(0f, s.Intensity(30f), 0.001f);
        }

        [Test]
        public void SupportItemsDistribution500SeedsPerDifficultyNeverTouchesMandatoryAndRespectsSoloRule()
        {
            var s = AssetDatabase.LoadAssetAtPath<SupportItemsSettings>(SupportSettingsPath) ?? ScriptableObject.CreateInstance<SupportItemsSettings>();

            // Simula 24 sitios libres (tras descontar los obligatorios y las pilas) repartidos en 8 zonas.
            var freeZones = new[]
            {
                "Laboratorio", "Laboratorio", "Laboratorio",
                "Almacen", "Almacen", "Almacen",
                "Muelle", "Muelle", "Muelle",
                "Bioterio", "Bioterio", "Bioterio",
                "Sotano", "Sotano", "Sotano",
                "Direccion", "Direccion", "Direccion",
                "Enfermeria", "Enfermeria", "Enfermeria",
                "PlantaAlta", "PlantaAlta", "PlantaAlta",
            };
            var favored = new[] { "Muelle", "Bioterio", "Sotano" };

            var difficulties = new[] { MatchDifficulty.Facil, MatchDifficulty.Normal, MatchDifficulty.Dificil, MatchDifficulty.Pesadilla };
            foreach (var diff in difficulties)
            {
                var coop = s.CountsFor(diff, playerCount: 2);
                var solo = s.CountsFor(diff, playerCount: 1);
                Assert.AreEqual(0, solo.Syringes, $"En solitario ({diff}) no debe salir ninguna jeringa");
                Assert.AreEqual(coop.Wedges + coop.Syringes, solo.Wedges, $"En solitario ({diff}) la jeringa pasa a cuña");
                Assert.AreEqual(coop.Flares, solo.Flares);
                Assert.AreEqual(coop.DartGuns, solo.DartGuns);
                Assert.GreaterOrEqual(coop.DartGuns, 1, $"{diff}: hay más lanzadardos que el de Seguridad");

                for (int seed = 1; seed <= 500; seed++)
                {
                    var coopPlan = SupportItemPlan.Choose(freeZones, coop.Flares, coop.Syringes, coop.Wedges, seed, favored, coop.DartGuns);
                    Assert.AreEqual(coop.Flares + coop.Syringes + coop.Wedges + coop.DartGuns, coopPlan.Length, $"Coop {diff} semilla {seed}");
                    Assert.AreEqual(coop.Flares, coopPlan.Count(a => a.Kind == ItemKind.Flare));
                    Assert.AreEqual(coop.Syringes, coopPlan.Count(a => a.Kind == ItemKind.Syringe));
                    Assert.AreEqual(coop.Wedges, coopPlan.Count(a => a.Kind == ItemKind.DoorWedge));
                    var guns = coopPlan.Where(a => a.Kind == ItemKind.DartGun).Select(a => freeZones[a.SpotIndex]).ToArray();
                    Assert.AreEqual(coop.DartGuns, guns.Length);
                    if (coopPlan.Length <= 8) CollectionAssert.AllItemsAreUnique(guns, "Un lanzadardos por zona mientras haya zonas");
                    CollectionAssert.AllItemsAreUnique(coopPlan.Select(a => a.SpotIndex).ToArray(), "Nunca repite sitio");

                    // Determinismo.
                    var repeat = SupportItemPlan.Choose(freeZones, coop.Flares, coop.Syringes, coop.Wedges, seed, favored, coop.DartGuns);
                    CollectionAssert.AreEqual(coopPlan.Select(a => a.SpotIndex).ToArray(), repeat.Select(a => a.SpotIndex).ToArray());

                    // Solitario.
                    var soloPlan = SupportItemPlan.Choose(freeZones, solo.Flares, solo.Syringes, solo.Wedges, seed, favored);
                    Assert.AreEqual(0, soloPlan.Count(a => a.Kind == ItemKind.Syringe), $"Solitario {diff} semilla {seed}: 0 jeringas");
                    Assert.AreEqual(solo.Wedges, soloPlan.Count(a => a.Kind == ItemKind.DoorWedge));
                    CollectionAssert.AllItemsAreUnique(soloPlan.Select(a => a.SpotIndex).ToArray());
                }
            }
        }

        /// <summary>Una escopeta por partida, en un sitio distinto cada vez, y dos recargas; en Pesadilla, solo los cartuchos que trae puestos.</summary>
        [Test]
        public void OneShotgunPerMatchWithItsShells()
        {
            var s = AssetDatabase.LoadAssetAtPath<SupportItemsSettings>("Assets/_Project/Data/Items/SupportItemsSettings.asset");
            var zones = Enumerable.Range(0, 24).Select(i => "Zona" + i / 3).ToArray();
            foreach (var diff in new[] { MatchDifficulty.Facil, MatchDifficulty.Normal, MatchDifficulty.Dificil, MatchDifficulty.Pesadilla })
            {
                var c = s.CountsFor(diff, 2);
                Assert.AreEqual(1, c.Shotguns);
                Assert.AreEqual(diff == MatchDifficulty.Pesadilla ? 0 : 2, c.Shells);
                var where = new System.Collections.Generic.HashSet<int>();
                for (int seed = 1; seed <= 200; seed++)
                {
                    var plan = SupportItemPlan.Choose(zones, c.Flares, c.Syringes, c.Wedges, seed, null, c.DartGuns, c.Shotguns, c.Shells);
                    Assert.AreEqual(c.Shells, plan.Count(a => a.Kind == ItemKind.Shells));
                    where.Add(plan.Single(a => a.Kind == ItemKind.Shotgun).SpotIndex);
                    CollectionAssert.AllItemsAreUnique(plan.Select(a => a.SpotIndex).ToArray());
                }
                Assert.Greater(where.Count, 12, "Cada partida en otro sitio");
                Assert.AreEqual(ItemKind.Shotgun, SupportItemPlan.Choose(new[] { "A" }, 2, 2, 2, 7, null, 3, 1, 2).Single().Kind, "Con un solo hueco, la escopeta");
            }
        }

        [Test]
        public void PelletsStayInsideTheConeAndTheCreatureGetsTenSeconds()
        {
            var s = AssetDatabase.LoadAssetAtPath<ShotgunSettings>("Assets/_Project/Data/Items/ShotgunSettings.asset");
            Assert.IsNotNull(s);
            Assert.GreaterOrEqual(s.CreatureSeconds, 10f, "Al menos 10 s para poder huir (usuario, 2026-12-31)");
            foreach (var forward in new[] { Vector3.forward, Vector3.right, Vector3.up, Vector3.down, new Vector3(1f, -1f, 0.3f).normalized })
                for (int i = 0; i < ShotgunSettings.Pellets; i++)
                {
                    var p = ShotgunSettings.Pellet(i, forward, s.Spread);
                    Assert.AreEqual(1f, p.magnitude, 0.001f);
                    Assert.LessOrEqual(Vector3.Angle(forward, p), s.Spread + 0.1f);
                }
        }

        [Test]
        public void SyringeRulesEnforceDistanceSightDownedOnlyAndSingleReviver()
        {
            var s = AssetDatabase.LoadAssetAtPath<SyringeSettings>(SyringeSettingsPath) ?? ScriptableObject.CreateInstance<SyringeSettings>();
            Assert.AreEqual(1f, s.ReviveSeconds, 0.01f);

            Assert.IsTrue(SyringeRules.CanStart(true, false, false, false, true, false, false, 1.5f, s.Range, true));
            Assert.IsFalse(SyringeRules.CanStart(false, false, false, false, true, false, false, 1.5f, s.Range, true), "Sin jeringa");
            Assert.IsFalse(SyringeRules.CanStart(true, false, false, true, true, false, false, 0.5f, s.Range, true), "No sirve para uno mismo");
            Assert.IsFalse(SyringeRules.CanStart(true, false, false, false, false, false, false, 1.5f, s.Range, true), "No sirve en alguien en pie");
            Assert.IsFalse(SyringeRules.CanStart(true, false, false, false, true, true, false, 1.5f, s.Range, true), "No revive a un muerto (D-09)");
            Assert.IsFalse(SyringeRules.CanStart(true, false, false, false, true, false, true, 1.5f, s.Range, true), "Dos a la vez no inician doble");
            Assert.IsFalse(SyringeRules.CanStart(true, false, false, false, true, false, false, s.Range + 0.5f, s.Range, true), "Demasiado lejos");
            Assert.IsFalse(SyringeRules.CanStart(true, false, false, false, true, false, false, 1.5f, s.Range, false), "Sin línea de visión");
        }

        [Test]
        public void DoorWedgeRulesOnlyAllowClosedHingedDoorsAndAddFiveSeconds()
        {
            var s = AssetDatabase.LoadAssetAtPath<DoorWedgeSettings>(DoorWedgeSettingsPath) ?? ScriptableObject.CreateInstance<DoorWedgeSettings>();
            Assert.AreEqual(5f, s.ExtraForceSeconds, 0.01f);
            Assert.AreEqual(1f, s.RemoveSeconds, 0.01f);

            Assert.IsTrue(DoorWedgeRules.CanPlace(isHingedDoor: true, isOpen: false, isLocked: false, hasPower: true, isRemoteControlled: false, alreadyWedged: false));
            Assert.IsFalse(DoorWedgeRules.CanPlace(isHingedDoor: false, isOpen: false, isLocked: false, hasPower: true, isRemoteControlled: false, alreadyWedged: false), "No en correderas/persianas");
            Assert.IsFalse(DoorWedgeRules.CanPlace(isHingedDoor: true, isOpen: true, isLocked: false, hasPower: true, isRemoteControlled: false, alreadyWedged: false), "No si está abierta");
            Assert.IsFalse(DoorWedgeRules.CanPlace(isHingedDoor: true, isOpen: false, isLocked: false, hasPower: true, isRemoteControlled: true, alreadyWedged: false), "No en puertas remotas/ascensor");
            Assert.IsFalse(DoorWedgeRules.CanPlace(isHingedDoor: true, isOpen: false, isLocked: false, hasPower: true, isRemoteControlled: false, alreadyWedged: true), "No duplicar cuña");

            Assert.AreEqual(7.5f, DoorWedgeRules.ForceDuration(2.5f, true, s.ExtraForceSeconds), 0.01f);
            Assert.AreEqual(2.5f, DoorWedgeRules.ForceDuration(2.5f, false, s.ExtraForceSeconds), 0.01f);
        }

        [Test]
        public void CatalogHasNewItemsAtTheEndWithoutChangingExistingIds()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<ItemCatalog>(CatalogPath);
            Assert.IsNotNull(catalog);
            Assert.GreaterOrEqual(catalog.Count, 20);
            Assert.AreEqual(ItemKind.Flashlight, catalog.Get(1).Kind);
            Assert.AreEqual(ItemKind.Battery, catalog.Get(2).Kind);
            Assert.AreEqual(ItemKind.Decoy, catalog.Get(10).Kind);

            var flare = catalog.Get(18);
            var syringe = catalog.Get(19);
            var wedge = catalog.Get(20);
            Assert.AreEqual(ItemKind.Flare, flare.Kind);
            Assert.AreEqual(ItemKind.Syringe, syringe.Kind);
            Assert.AreEqual(ItemKind.DoorWedge, wedge.Kind);
            Assert.AreEqual(MissionItemRole.None, flare.EffectiveRole);
            Assert.AreEqual(MissionItemRole.None, syringe.EffectiveRole);
            Assert.AreEqual(MissionItemRole.None, wedge.EffectiveRole);
            Assert.IsNotNull(flare.Model, "La bengala tiene modelo");
            Assert.IsNotNull(syringe.Model, "La jeringa tiene modelo");
            Assert.IsNotNull(wedge.Model, "La cuña tiene modelo");
        }
    }
}
