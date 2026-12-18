using NUnit.Framework;
using SomethingWaits.Inventory;
using SomethingWaits.World;
using UnityEditor;
using UnityEngine;

namespace SomethingWaits.Tests.EditMode.Inventory
{
    /// <summary>Mono de cuerda (2026-12-15): tiempos leídos del ScriptableObject y reparto con semilla.</summary>
    public class DecoyTests
    {
        private const string SettingsPath = "Assets/_Project/Data/Items/DecoySettings.asset";

        [Test]
        public void TheAssetPlaysTwentySecondsAndSlowsDownAtTheEnd()
        {
            var s = AssetDatabase.LoadAssetAtPath<DecoySettings>(SettingsPath);
            Assert.IsNotNull(s, "Existe el asset de ajustes del mono");
            Assert.AreEqual(20f, s.PlaySeconds);
            Assert.That(s.WindDownSeconds, Is.InRange(2f, 3f), "Se para despacio en los últimos 2–3 s");
            Assert.That(s.NoiseInterval, Is.InRange(0.5f, 1f));

            Assert.IsTrue(s.IsPlaying(0f));
            Assert.IsTrue(s.IsPlaying(19.9f));
            Assert.IsFalse(s.IsPlaying(20f), "A los 20 s ya no toca");
            Assert.AreEqual(1f, s.Speed(s.FullSeconds - 0.01f));
            Assert.AreEqual(0.5f, s.Speed(s.FullSeconds + s.WindDownSeconds * 0.5f), 0.01f);
            Assert.AreEqual(0f, s.Speed(20f));
        }

        [Test]
        public void BeatsNeverJumpAndStopAtTheEnd()
        {
            var s = ScriptableObject.CreateInstance<DecoySettings>();
            float previous = 0f;
            for (float t = 0f; t <= 22f; t += 0.01f)
            {
                float b = s.Beats(t);
                Assert.GreaterOrEqual(b, previous - 1e-4f, $"Hacia atrás en {t}");
                Assert.Less(b - previous, s.ClapsPerSecond * 0.011f, $"Salto en {t}");
                previous = b;
            }
            Assert.AreEqual(s.ClapsPerSecond * (s.FullSeconds + s.WindDownSeconds * 0.5f), s.Beats(20f), 1e-3f);
            Assert.AreEqual(s.Beats(20f), s.Beats(25f), "Parado no da más golpes");
            Object.DestroyImmediate(s);
        }

        [Test]
        public void FewerInNightmare()
        {
            var s = AssetDatabase.LoadAssetAtPath<DecoySettings>(SettingsPath);
            Assert.Greater(s.CountFor(false), s.CountFor(true));
            Assert.GreaterOrEqual(s.CountFor(true), 1);
        }

        [Test]
        public void AFavoredZoneAlwaysGetsAMonkey()
        {
            var zones = new[] { "A", "A", "B", "C", "C", "Muelle", "D", "E" };
            for (int seed = 0; seed < 200; seed++)
                CollectionAssert.Contains(System.Array.ConvertAll(DecoyPlan.Choose(zones, 2, seed, new[] { "Muelle" }), i => zones[i]), "Muelle", $"semilla {seed}");
            Assert.IsEmpty(DecoyPlan.Choose(zones, 0, 1, new[] { "Muelle" }));
        }

        [Test]
        public void EachMonkeyGoesToADifferentZoneAndTheSeedRepeatsIt()
        {
            var zones = new[] { "A", "A", "B", "C", "C", "C", "D" };
            var first = DecoyPlan.Choose(zones, 3, 99);
            Assert.AreEqual(3, first.Length);
            CollectionAssert.AllItemsAreUnique(System.Array.ConvertAll(first, i => zones[i]));
            CollectionAssert.AreEqual(first, DecoyPlan.Choose(zones, 3, 99), "Misma semilla, mismo reparto");
            Assert.AreEqual(4, DecoyPlan.Choose(zones, 10, 1).Length, "Como mucho uno por zona");
            Assert.IsEmpty(DecoyPlan.Choose(zones, 0, 1));
        }

        [Test]
        public void TheMonkeyIsAnItemThatTakesASlot()
        {
            var item = AssetDatabase.LoadAssetAtPath<ItemDefinition>("Assets/_Project/Data/Items/Item_Mono.asset");
            Assert.IsNotNull(item);
            Assert.AreEqual(ItemKind.Decoy, item.Kind);
            Assert.IsNotNull(item.Model, "Tiene modelo");
            var catalog = AssetDatabase.LoadAssetAtPath<ItemCatalog>("Assets/_Project/Data/Items/ItemCatalog.asset");
            Assert.Greater(catalog.IdOf(item), 0, "Está en el catálogo");
        }
    }
}
