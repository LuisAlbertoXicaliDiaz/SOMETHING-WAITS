using NUnit.Framework;
using SomethingWaits.UI;
using UnityEngine;

namespace SomethingWaits.Tests.EditMode.UI
{
    /// <summary>Cuándo suenan los menús.</summary>
    public class UiSoundsTests
    {
        [SetUp] public void Clean() => UiSounds.Reset();
        [TearDown] public void Leave() => UiSounds.Reset();

        [Test]
        public void EnteringAnOptionWithTheMouseSoundsOnce()
        {
            UiSounds.Hover(1, new Vector2(100f, 100f));
            Assert.AreEqual(UiSounds.Kind.Move, UiSounds.Last);
            UiSounds.Hover(1, new Vector2(104f, 100f));
            UiSounds.Hover(1, new Vector2(110f, 100f));
            Assert.AreEqual(1, UiSounds.Count, "Moverse dentro de la misma opción no repite");
        }

        [Test]
        public void AScreenChangingUnderAStillMouseIsSilent()
        {
            UiSounds.Hover(1, new Vector2(100f, 100f));
            int before = UiSounds.Count;
            UiSounds.Hover(7, new Vector2(100f, 100f));
            Assert.AreEqual(before, UiSounds.Count);
        }

        [Test]
        public void KeysAndMouseInTheSameFrameSoundOnce()
        {
            UiSounds.Move();
            UiSounds.Hover(3, new Vector2(50f, 50f));
            Assert.AreEqual(1, UiSounds.Count);
        }

        [TestCase("menu_mover_1"), TestCase("menu_mover_2"), TestCase("menu_mover_3"), TestCase("menu_valor"), TestCase("menu_elegir"), TestCase("menu_volver")]
        public void EverySoundExistsAndIsShort(string name)
        {
            var clip = Resources.Load<AudioClip>("Audio/" + name);
            Assert.IsNotNull(clip);
            Assert.LessOrEqual(clip.length, 0.31f, "No se queda sonando al recorrer el menú");
        }
    }
}
