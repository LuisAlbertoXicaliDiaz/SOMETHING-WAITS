using NUnit.Framework;
using SomethingWaits.Players;
using SomethingWaits.UI;
using SomethingWaits.World;
using UnityEngine;

namespace SomethingWaits.Tests.EditMode.World
{
    /// <summary>La pantalla de derrota cabe sin pisarse con cualquier número de jugadores, resolución y tamaño de letra.</summary>
    public class DefeatHudTests
    {
        [Test]
        public void NothingOverlapsWithAnyTeamSizeResolutionOrTextSize(
            [Values(1, 2, 3, 4, 5, 6)] int members,
            [Values(TextSizeOption.Normal, TextSizeOption.Grande, TextSizeOption.MuyGrande)] TextSizeOption text)
        {
            foreach (var (w, h) in new[] { (1280f, 720f), (1920f, 1080f), (2560f, 1440f), (2560f, 1080f), (1280f, 800f) })
            {
                string at = $"{w}x{h}, {members} jugadores, {text}";
                float scale = Mathf.Clamp(h / 1080f, 0.70f, 2f);
                var l = new DefeatHud.Layout(w, h, scale, AccessibilityPreferences.TextSizeMultiplierOf(text), members);

                Assert.GreaterOrEqual(l.Sheet.yMin, 0f, at);
                Assert.LessOrEqual(l.Sheet.xMax, w, at);
                Assert.LessOrEqual(l.Sheet.yMax, h, at);
                Assert.Greater(l.Title.width, 200f * scale, at);
                Assert.LessOrEqual(l.Title.xMax, l.Sheet.xMin, at + ": el título no pisa la hoja");
                Assert.LessOrEqual(l.Button.xMax, l.Sheet.xMin, at + ": el botón no pisa la hoja");
                Assert.LessOrEqual(l.Reason.yMax, l.Button.yMin, at);
                Assert.Less(l.Button.yMax, h - 60f * scale, at + ": el botón no pisa la indicación de abajo");

                Assert.GreaterOrEqual(l.Photos.yMin, l.Heading.yMax, at + ": las fotos no pisan el título de la hoja");
                Assert.LessOrEqual(l.Names.yMax, l.Rows.yMin - 8f * scale, at + ": los nombres no pisan el informe");
                Assert.LessOrEqual(l.PhotoAt(members - 1).xMax, l.Rows.xMax + 0.5f, at + ": las fotos caben en la hoja");
                Assert.Greater(l.Photo.x, 60f * scale, at + ": la foto se reconoce");
                Assert.Less(l.Rows.yMax, l.Sheet.yMax, at);
            }
        }

        [Test]
        public void EveryCharacterHasAFileAndTheReasonFitsTheTeam()
        {
            for (int i = 0; i < PlayerAppearance.Count; i++)
                Assert.IsNotNull(Resources.Load<Texture2D>("UI/Expediente/ficha_" + ((PlayerLook)i).ToString().ToLowerInvariant()), ((PlayerLook)i).ToString());
            Assert.IsNotNull(Resources.Load<Texture2D>("UI/Expediente/hoja"));
            foreach (string extra in new[] { "sello", "sello_listo", "hoja_limpia" }) Assert.IsNotNull(Resources.Load<Texture2D>("UI/Expediente/" + extra), extra);
            Assert.IsNotNull(Resources.Load<AudioClip>("Audio/sello_golpe"));
            StringAssert.StartsWith("Caíste", DefeatHud.ReasonFor(1));
            StringAssert.StartsWith("Todo el equipo", DefeatHud.ReasonFor(4));
        }

        /// <summary>La pantalla de quien sale usa la misma colocación: aquí, lo que dice según quién haya vuelto y por dónde.</summary>
        [Test]
        public void TheReturnScreenSaysWhoCameBack()
        {
            Assert.IsNotNull(Resources.Load<Texture2D>("UI/Expediente/sello_regreso"));
            Assert.AreEqual("HAS\nSALIDO", ReturnHud.TitleFor(1, 1));
            Assert.AreEqual("TODOS\nHAN SALIDO", ReturnHud.TitleFor(4, 4));
            Assert.AreEqual("NO TODOS\nHAN SALIDO", ReturnHud.TitleFor(3, 4));
            Assert.AreEqual("La camioneta arrancó a tiempo. Estuviste 4:11 en el bosque.", ReturnHud.ReasonFor(1, 1, 251f, true));
            Assert.AreEqual("El ascensor llegó arriba. Estuvieron 12:05 en el laboratorio.", ReturnHud.ReasonFor(3, 3, 725f, false));
            Assert.AreEqual("Salieron 3 de 4 después de 4:11 en el bosque. Alguien sigue allí.", ReturnHud.ReasonFor(3, 4, 251f, true));
            Assert.AreEqual("Salió 1 de 4 después de 4:11 en el bosque. Los demás siguen allí.", ReturnHud.ReasonFor(1, 4, 251f, true));
        }
    }
}
