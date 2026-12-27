using NUnit.Framework;
using SomethingWaits.Net;
using SomethingWaits.UI;
using SomethingWaits.World;
using UnityEngine;

namespace SomethingWaits.Tests.EditMode.UI
{
    /// <summary>«Unirse con código»: nada se pisa y cada error tiene su sello dibujado.</summary>
    public class JoinRoomHudTests
    {
        [Test]
        public void NothingOverlapsAtAnyResolutionOrTextSize([Values(TextSizeOption.Normal, TextSizeOption.Grande, TextSizeOption.MuyGrande)] TextSizeOption text)
        {
            foreach (var (w, h) in new[] { (1280f, 720f), (1920f, 1080f), (2560f, 1440f), (2560f, 1080f), (3440f, 1440f), (1280f, 800f) })
            {
                string at = $"{w}x{h}, {text}";
                float scale = Mathf.Clamp(h / 1080f, 0.70f, 2f);
                var l = new JoinRoomHud.Layout(w, h, scale, AccessibilityPreferences.TextSizeMultiplierOf(text));
                Assert.LessOrEqual(l.Title.yMax, l.Help.yMin, at);
                Assert.LessOrEqual(l.Help.yMax, l.Status.yMin, at);
                Assert.LessOrEqual(l.Status.yMax, l.Item(0).yMin, at);
                Assert.LessOrEqual(l.Item(0).yMax, l.Item(1).yMin, at);
                Assert.Less(l.Item(2).yMax, h - 60f * scale, at + ": los botones no pisan la indicación de abajo");
                Assert.LessOrEqual(l.Item(0).xMax, l.Tape.xMin, at + ": ni el casete");
                Assert.LessOrEqual(l.Tape.xMax, w, at);
                Assert.Greater(l.Tape.width, w * 0.32f, at + ": las casillas son grandes");
                for (int i = 0; i < RoomCode.Length; i++)
                {
                    var box = CassetteHud.BoxAt(l.Tape, i);
                    Assert.GreaterOrEqual(box.xMin, i == 0 ? l.Tape.xMin : CassetteHud.BoxAt(l.Tape, i - 1).xMax, at);
                    Assert.LessOrEqual(box.xMax, l.Tape.xMax, at);
                }
            }
        }

        [Test]
        public void EveryErrorFitsWholeAboveTheButtons([Values(TextSizeOption.Normal, TextSizeOption.Grande, TextSizeOption.MuyGrande)] TextSizeOption text)
        {
            foreach (var (w, h) in new[] { (1280f, 720f), (1920f, 1080f), (2560f, 1440f), (2560f, 1080f), (3440f, 1440f), (1280f, 800f) })
            {
                float scale = Mathf.Clamp(h / 1080f, 0.70f, 2f), ts = scale * AccessibilityPreferences.TextSizeMultiplierOf(text);
                var l = new JoinRoomHud.Layout(w, h, scale, AccessibilityPreferences.TextSizeMultiplierOf(text));
                int perLine = Mathf.FloorToInt(l.Status.width / (10.8f * ts)); // letra de ancho fijo a 18
                foreach (RoomError e in System.Enum.GetValues(typeof(RoomError)))
                {
                    var (what, fix) = RoomFlow.Explain(e);
                    Assert.LessOrEqual((Lines(what, perLine) + Lines(fix, perLine)) * 25f * ts, l.Status.height, $"{w}x{h}, {text}, {e}: el aviso no se corta");
                }
            }
        }

        private static int Lines(string text, int perLine)
        {
            int lines = 1, used = 0;
            foreach (string word in text.Split(' '))
            {
                if (used > 0 && used + 1 + word.Length > perLine) { lines++; used = 0; }
                used += (used > 0 ? 1 : 0) + word.Length;
            }
            return lines;
        }

        [Test]
        public void EveryPictureOfTheTapeExists()
        {
            foreach (string name in new[] { "cinta_cara", "cinta_giro", "signos" }) Assert.IsNotNull(CassetteHud.Load(name), name);
            foreach (RoomError e in System.Enum.GetValues(typeof(RoomError)))
                if (e != RoomError.None) Assert.IsNotNull(CassetteHud.Load(CassetteHud.StampOf(e)), e.ToString());
        }

        [Test]
        public void TheScreenSaysWhatIsMissing()
        {
            Assert.AreEqual("Escribe el código.", JoinRoomHud.StatusFor(RoomState.Idle, 6));
            Assert.AreEqual("Faltan 2.", JoinRoomHud.StatusFor(RoomState.Idle, 2));
            Assert.AreEqual("Falta 1.", JoinRoomHud.StatusFor(RoomState.Failed, 1));
            Assert.AreEqual("Buscando la sala…", JoinRoomHud.StatusFor(RoomState.Searching, 0));
            Assert.AreEqual("Entrando…", JoinRoomHud.StatusFor(RoomState.Entering, 0));
        }
    }
}
