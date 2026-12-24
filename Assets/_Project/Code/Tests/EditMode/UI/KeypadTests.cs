using NUnit.Framework;
using SomethingWaits.UI;
using UnityEngine;

namespace SomethingWaits.Tests.EditMode.UI
{
    /// <summary>El teclado de la caja fuerte: cabe en pantalla y la cruceta llega a todas las teclas.</summary>
    public class KeypadTests
    {
        [Test]
        public void ItFitsOnScreen([Values(1280, 1920, 2560)] int w)
        {
            float h = w * 9f / 16f, scale = Mathf.Clamp(h / 1080f, 0.70f, 2f);
            var at = new KeypadHud.Layout(w, h, scale);
            Assert.Greater(at.Plate.y, 0f);
            Assert.Less(at.Plate.yMax, h - 190f * scale, "No tapa los objetos");
            Assert.Less(at.Plate.xMax, w * 0.94f - 560f * scale, "La nota con el código se lee a su lado");
            for (int i = 0; i < KeypadHud.Keys; i++) Assert.IsTrue(at.Pad.Contains(at.Key(i).center));
        }

        [Test]
        public void TheDpadWrapsAround()
        {
            Assert.AreEqual(1, KeypadHud.Move(0, new Vector2Int(1, 0)));
            Assert.AreEqual(2, KeypadHud.Move(0, new Vector2Int(-1, 0)));
            Assert.AreEqual(KeypadHud.Erase, KeypadHud.Move(0, new Vector2Int(0, -1)));
            Assert.AreEqual(KeypadHud.Zero, KeypadHud.Move(7, new Vector2Int(0, 1)));
        }
    }
}
