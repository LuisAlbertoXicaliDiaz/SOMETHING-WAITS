using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SomethingWaits.Inventory;

namespace SomethingWaits.Tests.EditMode.Inventory
{
    public class ScatterPlanTests
    {
        private static readonly ItemKind[] Items = { ItemKind.Battery, ItemKind.Objective, ItemKind.Key, ItemKind.Battery };

        private static List<ScatterPlan.Place> Places()
        {
            var places = new List<ScatterPlan.Place>();
            foreach (string zone in new[] { "B", "C", "D", "E", "H", "I", "J", "Office" })
                for (int i = 0; i < 4; i++) places.Add(new ScatterPlan.Place(zone, zone == "Office", zone == "E"));
            return places;
        }

        [Test]
        public void NothingBreaksTheMissionWhateverTheSeed()
        {
            var places = Places();
            for (int seed = 0; seed < 500; seed++)
            {
                var chosen = ScatterPlan.Assign(Items, places, seed);
                Assert.IsTrue(chosen.All(c => c >= 0));
                Assert.AreEqual(Items.Length, chosen.Select(c => places[c].Zone).Distinct().Count(), "Cada objeto en una sala distinta");
                Assert.IsFalse(places[chosen[1]].NearGenerator, "El fusible no aparece junto al generador");
                Assert.IsFalse(places[chosen[2]].Locked, "La llave nunca queda detrás de su propia puerta");
            }
        }

        [Test]
        public void EveryMatchIsDifferentButTheSameSeedRepeats()
        {
            var places = Places();
            Assert.AreEqual(ScatterPlan.Assign(Items, places, 9), ScatterPlan.Assign(Items, places, 9));
            Assert.Greater(Enumerable.Range(0, 60).Select(s => places[ScatterPlan.Assign(Items, places, s)[1]].Zone).Distinct().Count(), 5, "El fusible sale en muchas salas");
        }
    }
}
