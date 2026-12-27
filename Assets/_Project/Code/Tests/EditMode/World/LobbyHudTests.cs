using NUnit.Framework;
using SomethingWaits.Players;
using SomethingWaits.UI;
using SomethingWaits.World;
using UnityEngine;

namespace SomethingWaits.Tests.EditMode.World
{
    /// <summary>Sala previa: reparto sin repetir y colocación en pantalla.</summary>
    public class LobbyHudTests
    {
        [Test]
        public void FirstFreeKeepsWhatYouWantIfItIsFreeAndOtherwiseGivesAnother()
        {
            Assert.AreEqual(2, TeamLobby.FirstFree(2, 0b000001, 6));
            Assert.AreEqual(3, TeamLobby.FirstFree(2, 0b000100, 6));
            Assert.AreEqual(0, TeamLobby.FirstFree(5, 0b100000, 6), "Da la vuelta");
            int taken = 0;
            for (int i = 0; i < 6; i++) taken |= 1 << TeamLobby.FirstFree(4, taken, 6);
            Assert.AreEqual(0b111111, taken, "Seis jugadores que quieren el mismo acaban con seis distintos");
        }

        [Test]
        public void NothingOverlapsAtAnyResolutionOrTextSize([Values(TextSizeOption.Normal, TextSizeOption.Grande, TextSizeOption.MuyGrande)] TextSizeOption text, [Values] bool room)
        {
            foreach (var (w, h) in new[] { (1280f, 720f), (1920f, 1080f), (2560f, 1440f), (2560f, 1080f), (1280f, 800f) })
            {
                string at = $"{w}x{h}, {text}, sala={room}";
                float scale = Mathf.Clamp(h / 1080f, 0.70f, 2f);
                var l = new LobbyHud.Layout(w, h, scale, AccessibilityPreferences.TextSizeMultiplierOf(text), room);
                Assert.LessOrEqual(l.Main.xMax, l.Sheet.xMin, at + ": los botones no pisan la hoja");
                if (room)
                {
                    Assert.GreaterOrEqual(l.Tape.yMin, l.Title.yMax, at + ": el casete no pisa el título");
                    Assert.LessOrEqual(l.Tape.xMax, l.Sheet.xMin, at + ": ni la hoja");
                    Assert.Greater(l.Tape.width, 160f * scale, at + ": el código se lee");
                    Assert.LessOrEqual(l.Tape.yMax, l.Copy.yMin, at);
                    Assert.LessOrEqual(l.Copy.yMax, l.NameLabel.yMin, at);
                    Assert.LessOrEqual(l.Copy.xMax, l.Players.xMin, at);
                }
                else Assert.LessOrEqual(l.Help.yMax, l.NameLabel.yMin, at);
                Assert.LessOrEqual(l.NameField.yMax, l.Status.yMin, at);
                Assert.LessOrEqual(l.Status.yMax, l.Main.yMin, at);
                Assert.LessOrEqual(l.Main.yMax, l.Leave.yMin, at);
                Assert.Less(l.Leave.yMax, h - 60f * scale, at + ": los botones no pisan la indicación de abajo");
                Assert.LessOrEqual(l.Help.yMax, l.ReadingItem(0).yMin, at);
                Assert.Less(l.ReadingItem(3).yMax, h - 60f * scale, at + ": con una historia abierta tampoco se pisa la indicación");
                for (int i = 0; i < PlayerAppearance.Count; i++)
                {
                    var r = l.PhotoAt(i);
                    Assert.Greater(r.width, 90f * scale, at + ": la foto se reconoce");
                    Assert.GreaterOrEqual(l.OwnerAt(i).yMin, l.Heading.yMax, at);
                    Assert.LessOrEqual(l.OwnerAt(i).yMax, r.yMin - r.width * 0.035f, at + ": el nombre del jugador va encima de la foto, sin tocarla");
                    Assert.GreaterOrEqual(l.StoryAt(i).yMin, r.yMax + r.width * 0.035f + l.NameHeight * 0.5f, at + ": «Leer historia» va debajo del nombre");
                    Assert.GreaterOrEqual(r.xMin, l.Grid.xMin - 1f, at);
                    Assert.LessOrEqual(r.xMax, l.Grid.xMax + 1f, at);
                    Assert.LessOrEqual(l.StoryAt(i).yMax, i < LobbyHud.Layout.Columns ? l.OwnerAt(i + LobbyHud.Layout.Columns).yMin : l.Sheet.yMax, at + ": los nombres no pisan nada");
                }
            }
        }

        [Test]
        public void NamesAreCleanedBeforeAnyoneSeesThem()
        {
            Assert.AreEqual("Luis D", PlayerIdentity.Clean("  Luis \n  D "));
            Assert.AreEqual("bLuisb", PlayerIdentity.Clean("<b>Luis</b>"), "Sin etiquetas de formato");
            Assert.AreEqual("Ñandú_7", PlayerIdentity.Clean("Ñandú_7"));
            Assert.AreEqual(PlayerIdentity.MaxName, PlayerIdentity.Clean(new string('a', 60)).Length);
            Assert.LessOrEqual(System.Text.Encoding.UTF8.GetByteCount(PlayerIdentity.Clean(new string('漢', 60))), 29, "Cabe en el mensaje de red");
            Assert.AreEqual(string.Empty, PlayerIdentity.Clean("   "));
        }

        [Test]
        public void TheStatusSaysWhoIsMissing()
        {
            Assert.AreEqual("2 de 4 listos.", LobbyHud.StatusFor(2, 4));
            Assert.AreEqual("Todo el equipo está listo.", LobbyHud.StatusFor(4, 4));
            Assert.AreEqual("Estás a solas ahí abajo.", LobbyHud.StatusFor(1, 1));
        }
    }
}
