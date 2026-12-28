using NUnit.Framework;
using SomethingWaits.UI;
using UnityEngine;

namespace SomethingWaits.Tests.EditMode.UI
{
    /// <summary>Lo que se mantiene pulsado (candado, reanimar), el foco por posición y escribir el nombre con el mando (usuario, 2026-12-27).</summary>
    public class HoldAndMenuTests
    {
        [Test]
        public void TheRemainingSecondsFollowTheRealPaceAndNeverGoUp()
        {
            var pace = new HoldHud.RevivePace();
            int last = 99;
            for (float t = 0f; t < 5f; t += 0.1f) // se tarda 5 s y se esperaban 8
            {
                int now = pace.Seconds(3, t / 5f, 8f, 100f + t);
                Assert.LessOrEqual(now, last);
                last = now;
            }
            Assert.AreEqual(1, last);
            Assert.AreEqual(8, pace.Seconds(4, 0f, 8f, 200f), "Otro compañero empieza de cero");
        }

        [Test]
        public void EveryHoldSaysWhatHappensAndWhatToDo()
        {
            Assert.AreEqual(("Candado blindado", "Te falta su llave"), HoldHud.Say(HoldHud.Kind.LockShut, null, 0));
            Assert.AreEqual(("Abriendo el candado", "No sueltes · 2 s"), HoldHud.Say(HoldHud.Kind.LockTurning, null, 2));
            Assert.AreEqual(("Reanimando a Ana", "Quédate a su lado · 4 s"), HoldHud.Say(HoldHud.Kind.Reviving, "Ana", 4));
            Assert.AreEqual(("Ana te está reanimando", "Aguanta · 4 s"), HoldHud.Say(HoldHud.Kind.BeingRevived, "Ana", 4));
        }

        [Test]
        public void TheFocusGoesToWhatIsReallyOnThatSide()
        {
            // Columna de menú a la izquierda (0, 1, 2) y dos filas de fotos a la derecha (3-6), con la 7 suelta debajo.
            var r = new[]
            {
                new Rect(100, 100, 300, 50), new Rect(100, 200, 300, 50), new Rect(100, 600, 300, 50),
                new Rect(600, 100, 150, 180), new Rect(800, 100, 150, 180), new Rect(600, 320, 150, 180), new Rect(800, 320, 150, 180), new Rect(700, 560, 150, 60),
            };
            int Go(int from, int dx, int dy) => HudSkin.Steer(r, r.Length, from, dx, dy);
            Assert.AreEqual(1, Go(0, 0, 1));
            Assert.AreEqual(2, Go(1, 0, 1), "No salta a las fotos");
            Assert.AreEqual(0, Go(2, 0, 1), "Al final, vuelve arriba");
            Assert.AreEqual(3, Go(1, 1, 0), "A la derecha, la foto de al lado");
            Assert.AreEqual(4, Go(3, 1, 0));
            Assert.AreEqual(4, Go(4, 1, 0), "No hay más");
            Assert.AreEqual(5, Go(3, 0, 1));
            Assert.AreEqual(1, Go(3, -1, 0), "Y a la izquierda, el menú");
            for (int i = 0; i < r.Length; i++)
            {
                bool reached = false;
                for (int from = 0; from < r.Length; from++)
                    if (from != i) reached |= Go(from, 1, 0) == i || Go(from, -1, 0) == i || Go(from, 0, 1) == i || Go(from, 0, -1) == i;
                Assert.IsTrue(reached, $"A la {i} se llega con el mando");
            }
        }

        [Test]
        public void ANameCanBeWrittenWithoutAKeyboard()
        {
            var name = new NameEntry();
            name.Begin("", 14);
            name.Turn(1); // del hueco a la primera letra
            Assert.AreEqual("A", name.Text);
            name.Move(1);
            name.Turn(1);
            name.Turn(1);
            Assert.AreEqual("Ab", name.Text, "Mayúscula solo al empezar");
            name.Move(1);
            name.Erase();
            Assert.AreEqual("A", name.Text);
            name.Begin("Vanesa", 14);
            name.Erase();
            Assert.AreEqual("Vanes", name.Text);
            name.Begin("12345678901234", 14);
            name.Move(1);
            Assert.AreEqual(14, name.Raw.Length, "No pasa del máximo");
        }
    }
}
