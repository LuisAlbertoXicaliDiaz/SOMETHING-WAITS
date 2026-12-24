using System.Linq;
using NUnit.Framework;
using SomethingWaits.Creatures.Core;
using SomethingWaits.UI;
using SomethingWaits.World;
using UnityEditor;

namespace SomethingWaits.Tests.EditMode.UI
{
    /// <summary>El aviso de la linterna dentro de un escondite dice la verdad sobre cada criatura.</summary>
    public class HiddenLightWarningTests
    {
        [TestCase("rastreador", "Tracker")]
        [TestCase("huesped", "Guest")]
        [TestCase("observador", "Observer")]
        [TestCase("trepador", "Climber")]
        [TestCase("residente", "Resident")]
        [TestCase("cabrio", "Goat")]
        public void ReachMatchesTheCreature(string id, string asset)
        {
            var d = AssetDatabase.LoadAssetAtPath<CreatureDefinition>($"Assets/_Project/Data/Creatures/{asset}.asset");
            Assert.IsNotNull(d, asset);
            Assert.AreEqual(d.LeakedLightDistance, MatchSetup.HiddenLightReach.Single(c => c.Id == id).Metres);
        }

        [Test]
        public void EveryCreatureIsNamedOnce()
        {
            string text = string.Join(" ", HidingHud.WhoSeesTheLight());
            Assert.AreEqual(MatchSetup.Creatures.Length, MatchSetup.HiddenLightReach.Length);
            foreach (var c in MatchSetup.Creatures) Assert.AreEqual(2, text.Split(new[] { c.Name }, System.StringSplitOptions.None).Length, c.Name + " en: " + text);
        }
    }
}
