using System.Linq;
using NUnit.Framework;
using SomethingWaits.Players;
using SomethingWaits.Roles;
using SomethingWaits.UI;
using SomethingWaits.World;
using UnityEditor;
using UnityEngine;

namespace SomethingWaits.Tests.EditMode
{
    /// <summary>Roles: lógica pura, ajustes y textos.</summary>
    public class RoleModelTests
    {
        private static RoleSettings Settings => AssetDatabase.LoadAssetAtPath<RoleSettings>("Assets/_Project/Data/Players/RoleSettings.asset");

        [Test]
        public void EachVirtualPlayerKeepsItsOwnNameAndCharacter()
        {
            Assert.AreEqual(string.Empty, LocalProfile.SuffixFor("C:/Proyectos/SOMETHING-WAITS/Assets"), "El editor principal conserva lo guardado");
            string a = LocalProfile.SuffixFor("C:/Proyectos/SOMETHING-WAITS/Library/VP/mppm1a2b/Assets"), b = LocalProfile.SuffixFor(@"C:\Proyectos\SOMETHING-WAITS\Library\VP\mppm9f8e\Assets");
            Assert.AreEqual("@mppm1a2b", a);
            Assert.AreEqual("@mppm9f8e", b);
        }

        [Test]
        public void StaminaFactorsChangeHowLongYouRunAndRest()
        {
            var normal = new StaminaModel(7f, 8f, 0.2f);
            var tired = new StaminaModel(7f, 8f, 0.2f);
            for (int i = 0; i < 100; i++) { normal.Tick(0.02f, true); tired.Tick(0.02f, true, drain: 1.2f); }
            Assert.Less(tired.Value, normal.Value);
            var quick = new StaminaModel(7f, 8f, 0.2f);
            for (int i = 0; i < 100; i++) quick.Tick(0.02f, true);
            for (int i = 0; i < 100; i++) { normal.Tick(0.02f, false); quick.Tick(0.02f, false, recovery: 1.6f); }
            Assert.Greater(quick.Value, normal.Value);
        }

        [Test]
        public void TracksAreFoundOnlyNearRecentAndOnTheSameFloor()
        {
            var tracks = new CreatureTracks(8);
            for (int i = 0; i <= 4; i++) tracks.Step(7, new Vector3(i * 2.5f, 0f, 0f), i, 2f);
            Assert.AreEqual(4, tracks.Count);
            Assert.IsTrue(tracks.TryFind(new Vector3(7f, 0f, 1f), 3f, 5d, 90f, out var found));
            Assert.AreEqual(7ul, found.Creature);
            Assert.AreEqual(Vector3.right, found.Heading);
            Assert.IsFalse(tracks.TryFind(new Vector3(7f, 4f, 1f), 3f, 5d, 90f, out _), "Otra planta");
            Assert.IsFalse(tracks.TryFind(new Vector3(40f, 0f, 1f), 3f, 5d, 90f, out _), "Lejos");
            Assert.IsFalse(tracks.TryFind(new Vector3(7f, 0f, 1f), 3f, 200d, 90f, out _), "Ya borrada");
            tracks.Step(7, new Vector3(60f, 0f, 0f), 6d, 2f);
            Assert.AreEqual(4, tracks.Count, "Un salto no deja huella");
        }

        [Test]
        public void TheTrailShowsTheNewestNearbyStepsInOrder()
        {
            var tracks = new CreatureTracks(64);
            for (int i = 0; i <= 20; i++) tracks.Step(7, new Vector3(i * 2.5f, 0f, 0f), i, 2f);
            var trail = new System.Collections.Generic.List<CreatureTrack>();
            tracks.Collect(new Vector3(10f, 0f, 0f), 6f, 21d, 90f, 48, trail);
            Assert.That(trail.Count, Is.InRange(4, 5), "Solo las cercanas");
            for (int i = 1; i < trail.Count; i++) Assert.Greater(trail[i].Time, trail[i - 1].Time, "De la más vieja a la más nueva");
            tracks.Collect(new Vector3(25f, 0f, 0f), 100f, 21d, 90f, 5, trail);
            Assert.AreEqual(5, trail.Count);
            Assert.AreEqual(20d, trail[4].Time, "Si no caben, se quedan las más nuevas");
            tracks.Collect(new Vector3(10f, 4f, 0f), 6f, 21d, 90f, 48, trail);
            Assert.IsEmpty(trail, "Otra planta");
        }

        [Test]
        public void EveryCreatureLeavesItsOwnPrint()
        {
            var kinds = SomethingWaits.World.MatchSetup.Creatures.Select(x => TrailPrints.KindOf(x.Id)).ToArray();
            CollectionAssert.AllItemsAreUnique(kinds);
            CollectionAssert.DoesNotContain(kinds, TrailPrints.Unknown);
            Assert.AreEqual(TrailPrints.Unknown, TrailPrints.KindOf("otra"));
            CollectionAssert.AllItemsAreUnique(kinds.Select(TrailPrints.Uv).ToArray());
        }

        [Test]
        public void TwoSeparateEvidencesIdentifyACreature()
        {
            var log = new EvidenceLog();
            Assert.AreEqual(EvidenceLog.Result.First, log.Add(1, Vector3.zero, 12f));
            Assert.AreEqual(EvidenceLog.Result.SamePlace, log.Add(1, Vector3.right * 5f, 12f));
            Assert.AreEqual(EvidenceLog.Result.First, log.Add(2, Vector3.right * 30f, 12f), "Cada criatura, sus pruebas");
            Assert.AreEqual(EvidenceLog.Result.Identified, log.Add(1, Vector3.right * 13f, 12f));
            Assert.AreEqual(EvidenceLog.Result.AlreadyKnown, log.Add(1, Vector3.right * 60f, 12f));
        }

        [Test]
        public void EveryRoleHasAnAbilityAnAdvantageAndALimit()
        {
            var s = Settings;
            Assert.IsNotNull(s);
            Assert.IsNotNull(s.Supply, "Logística necesita saber qué deja");
            Assert.AreEqual(PlayerAppearance.Count, s.Roles.Length);
            for (int i = 0; i < PlayerAppearance.Count; i++)
            {
                var look = (PlayerLook)i;
                var role = s.Of(look);
                Assert.AreEqual(PlayerAppearance.NameOf(look), role.Name);
                Assert.Greater(role.Cooldown, 0f, role.Name);
                foreach (string text in new[] { RoleText.Ability(look), RoleText.Active(look, s), RoleText.Passive(look, s), RoleText.Limit(look, s), RoleText.Yours(look, s), RoleText.YourPassive(look, s), RoleText.YourLimit(look) }) Assert.IsNotEmpty(text);
                Assert.That(RoleText.Facts(look, s).Length, Is.InRange(1, 3), "En la ficha caben tres datos por fila");
                var t = role.Traits;
                foreach (float f in new[] { t.Speed, t.StaminaDrain, t.StaminaRecovery, t.StepNoise, t.ReviveTime, t.GeneratorTime, t.GeneratorNoise })
                    Assert.That(f, Is.InRange(0.4f, 2f), $"{role.Name}: ventajas, no poderes");
            }
        }

        [Test]
        public void EveryCharacterHasAnAgeAJobAndAStory()
        {
            var all = Enumerable.Range(0, PlayerAppearance.Count).Select(i => CharacterStories.Of((PlayerLook)i)).ToArray();
            for (int i = 0; i < all.Length; i++)
            {
                Assert.AreEqual(PlayerAppearance.PersonOf((PlayerLook)i), all[i].Name, "La ficha es de quien dice la foto");
                Assert.That(all[i].Age, Is.InRange(18, 80));
                Assert.IsNotEmpty(all[i].Job);
                Assert.Greater(all[i].Text.Length, 150);
            }
            Assert.AreEqual(all.Length, all.Select(s => s.Name + " " + s.Surname).Distinct().Count()); // Vanesa y Andrés comparten apellido: es su nieta
        }
    }
}
