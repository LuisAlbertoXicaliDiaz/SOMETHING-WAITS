using NUnit.Framework;
using SomethingWaits.UI;
using UnityEngine;

namespace SomethingWaits.Tests.EditMode.UI
{
    /// <summary>Pruebas de confirmación de resolución/pantalla: cuenta atrás de 15 s, confirmación y reversión.</summary>
    public class DisplayConfirmTests
    {
        [Test]
        public void RevertsAutomaticallyAfterFifteenSeconds()
        {
            var confirm = new DisplayConfirmModel();
            confirm.Begin(1920, 1080, FullScreenMode.FullScreenWindow, 4, 0);

            Assert.That(confirm.IsPending, Is.True);
            Assert.That(confirm.Remaining, Is.EqualTo(DisplayConfirmModel.TimeoutSeconds).Within(0.01f));
            Assert.That(confirm.Tick(14.5f), Is.False, "Antes de 15 s aún no debe revertir");
            Assert.That(confirm.IsPending, Is.True);

            Assert.That(confirm.Tick(0.6f), Is.True, "Al cumplir los 15 s debe pedir reversión");
            Assert.That(confirm.IsPending, Is.False);
            Assert.That(confirm.PreviousWidth, Is.EqualTo(1920));
            Assert.That(confirm.PreviousHeight, Is.EqualTo(1080));
            Assert.That(confirm.PreviousMode, Is.EqualTo(FullScreenMode.FullScreenWindow));
            Assert.That(confirm.PreviousResolutionIndex, Is.EqualTo(4));
            Assert.That(confirm.PreviousWindowIndex, Is.EqualTo(0));
        }

        [Test]
        public void ConfirmStopsCountdownAndDoesNotRevert()
        {
            var confirm = new DisplayConfirmModel();
            confirm.Begin(1280, 720, FullScreenMode.Windowed, 1, 2);

            Assert.That(confirm.Tick(5f), Is.False);
            confirm.Confirm();

            Assert.That(confirm.IsPending, Is.False);
            Assert.That(confirm.Tick(20f), Is.False, "Tras confirmar nunca revierte");
            Assert.That(confirm.Cancel(), Is.False);
        }

        [Test]
        public void CancelRevertsImmediately()
        {
            var confirm = new DisplayConfirmModel();
            confirm.Begin(1920, 1080, FullScreenMode.ExclusiveFullScreen, 5, 1);

            Assert.That(confirm.Cancel(), Is.True);
            Assert.That(confirm.IsPending, Is.False);
            Assert.That(confirm.PreviousMode, Is.EqualTo(FullScreenMode.ExclusiveFullScreen));
        }

        [Test]
        public void SecondChangeBeforeConfirmPreservesOriginalSafeState()
        {
            var confirm = new DisplayConfirmModel();
            confirm.Begin(1920, 1080, FullScreenMode.FullScreenWindow, 5, 0);
            confirm.Tick(6f);

            // Si cambia otra vez antes de confirmar, se reinicia el contador pero se conserva el 1920x1080 original.
            confirm.Begin(1280, 720, FullScreenMode.Windowed, 2, 2);

            Assert.That(confirm.Remaining, Is.EqualTo(DisplayConfirmModel.TimeoutSeconds).Within(0.01f));
            Assert.That(confirm.PreviousWidth, Is.EqualTo(1920));
            Assert.That(confirm.PreviousHeight, Is.EqualTo(1080));
            Assert.That(confirm.PreviousResolutionIndex, Is.EqualTo(5));
        }
    }
}
