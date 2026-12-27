using System.Linq;
using NUnit.Framework;
using SomethingWaits.UI;
using SomethingWaits.World;
using UnityEngine;

namespace SomethingWaits.Tests.EditMode.UI
{
    /// <summary>El expediente de criaturas de «Crear partida»: todo cabe, cada criatura tiene su ficha y su foto, y dice qué va a salir.</summary>
    public class HostSetupTests
    {
        [SetUp] public void SetUp() => MatchSetup.Reset();
        [TearDown] public void TearDown() => MatchSetup.Reset();

        [Test]
        public void EverythingFitsOnScreen([Values(1280, 1920, 2560)] int w, [Values(1f, 1.15f, 1.3f)] float text, [Values] MatchMap map)
        {
            float h = w * 9f / 16f;
            var at = new HostSetupHud.Layout(w, h, Mathf.Clamp(h / 1080f, 0.70f, 2f), text, HostSetupHud.PhotosIn(map));
            Assert.Less(at.Status.yMax, h - 40f, "La columna no llega al pie");
            Assert.Less(at.Main.xMax, at.Sheet.x);
            Assert.GreaterOrEqual(at.Map.height, 50f, "Las fotos de los mapas se ven");
            Assert.LessOrEqual(at.Map.yMax, at.LevelLabel.y);
            Assert.Less(at.ReadingItem(3).yMax, h - 40f);
            Assert.Greater(at.Photo.x, w * 0.055f, "Las fotos se ven");
            for (int i = 0; i < HostSetupHud.PhotosIn(map); i++)
            {
                var r = at.PhotoAt(i);
                Assert.GreaterOrEqual(r.y, at.Random.yMax);
                Assert.LessOrEqual(r.yMax + r.width * 0.035f + at.NameHeight + at.StoryHeight, at.Detail.y, "Los nombres no pisan la ficha");
                Assert.Less(r.xMax, at.Sheet.xMax);
            }
        }

        [Test]
        public void EveryCreatureHasItsFileAndPhoto()
        {
            Assert.AreEqual(MatchSetup.Creatures.Length, CreatureStories.Count);
            var all = Enumerable.Range(0, CreatureStories.Count).Select(CreatureStories.Of).ToArray();
            Assert.IsTrue(all.All(s => s.Origin.Length > 0 && s.Looks.Length > 0 && s.Text.Length > 0));
            Assert.AreEqual(all.Length, all.Select(s => s.Text).Distinct().Count());
            foreach (var (id, _) in MatchSetup.Creatures) Assert.IsNotNull(Resources.Load<Texture2D>("UI/Expediente/criatura_" + id), id);
            Assert.IsNotNull(Resources.Load<Texture2D>("UI/Expediente/marca_roja"));
        }

        /// <summary>Usuario, 2026-12-26: Dogdi sale en la lista para leer su historia, aunque no se elija.</summary>
        [Test]
        public void DogdiIsInTheLabFileButCannotBeChosen()
        {
            Assert.AreEqual(7, HostSetupHud.PhotosIn(MatchMap.Laboratorio));
            Assert.AreEqual(7, HostSetupHud.PhotosIn(MatchMap.Bosque));
            Assert.AreEqual((MatchSetup.HoundId, MatchSetup.HoundName), HostSetupHud.FileAt(6));
            Assert.IsTrue(HostSetupHud.AlwaysThere(6));
            Assert.IsFalse(HostSetupHud.AlwaysThere(5));
            Assert.AreEqual(CreatureStories.Hound.Text, HostSetupHud.StoryAt(6).Text);
            Assert.IsNotEmpty(CreatureStories.Hound.Looks);
            StringAssert.DoesNotContain("Dogdi", CreatureStories.Hound.Origin + CreatureStories.Hound.Looks + CreatureStories.Hound.Text, "Su nombre se descubre en el diario");
            Assert.IsNotNull(Resources.Load<Texture2D>("UI/Expediente/criatura_" + MatchSetup.HoundId));
            MatchSetup.Map = MatchMap.Bosque;
            Assert.AreEqual(MatchSetup.ForestOnly, HostSetupHud.FileAt(6).Id, "En el bosque, el séptimo es el Carnicero");
            Assert.IsFalse(HostSetupHud.AlwaysThere(6));
        }

        [Test]
        public void TheHeadingSaysWhatIsComing()
        {
            Assert.AreEqual("Nadie sabe cuál ha despertado", HostSetupHud.Summary());
            MatchSetup.Toggle("huesped");
            Assert.AreEqual("Ha despertado The Guest", HostSetupHud.Summary());
            MatchSetup.Toggle("cabrio");
            Assert.AreEqual("Han despertado The Guest y The Ram", HostSetupHud.Summary());
            MatchSetup.SetDifficulty(MatchDifficulty.Pesadilla);
            Assert.AreEqual("Han despertado las seis", HostSetupHud.Summary());
            MatchSetup.Map = MatchMap.Bosque;
            Assert.AreEqual("Han despertado las siete", HostSetupHud.Summary());
        }
    }
}
