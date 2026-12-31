using NUnit.Framework;
using SomethingWaits.Players;
using SomethingWaits.UI;
using SomethingWaits.World;
using UnityEngine;

namespace SomethingWaits.Tests.EditMode
{
    /// <summary>Frases rápidas (C-07).</summary>
    public sealed class PhraseTests
    {
        [Test]
        public void TheWheelPicksWhatYouPointAtAndNothingInTheMiddle()
        {
            int n = Phrases.All.Length;
            Assert.AreEqual(-1, PhraseWheel.Pick(Vector2.zero, n));
            Assert.AreEqual(-1, PhraseWheel.Pick(Vector2.right * 0.2f, n));
            for (int i = 0; i < n; i++)
                foreach (float off in new[] { -0.4f, 0f, 0.4f })
                {
                    float a = (i + off) * Mathf.PI * 2f / n;
                    Assert.AreEqual(i, PhraseWheel.Pick(new Vector2(Mathf.Sin(a), Mathf.Cos(a)), n), $"{Phrases.All[i]} {off}");
                }
        }

        [Test]
        public void EachPersonHasOnlyTheirLastPhraseAndOldOnesGo()
        {
            var a = new GameObject("a", typeof(PlayerIdentity)).GetComponent<PlayerIdentity>();
            var b = new GameObject("b", typeof(PlayerIdentity)).GetComponent<PlayerIdentity>();
            try
            {
                Phrases.Clear();
                Phrases.Hear(a, 0, 10f);
                Phrases.Hear(b, 1, 11f);
                Phrases.Hear(a, 3, 12f);
                Assert.AreEqual(2, Phrases.Recent.Count);
                Assert.AreEqual((a, Phrases.All[3]), (Phrases.Recent[1].Who, Phrases.Recent[1].Text));
                Phrases.Hear(a, 99, 12f);
                Phrases.Hear(null, 1, 12f);
                Assert.AreEqual(2, Phrases.Recent.Count, "Lo que no existe se ignora");
                Phrases.Hear(b, 2, 30f);
                Assert.AreEqual(1, Phrases.Recent.Count);
            }
            finally
            {
                Phrases.Clear();
                Object.DestroyImmediate(a.gameObject);
                Object.DestroyImmediate(b.gameObject);
            }
        }

        [Test]
        public void EveryPadLayoutHasAnIconForIt()
        {
            int before = GamepadLayouts.Current;
            try
            {
                for (int i = 0; i < GamepadLayouts.All.Length; i++)
                {
                    GamepadLayouts.Current = i;
                    foreach (var pad in new[] { ControlInput.DeviceKind.Xbox, ControlInput.DeviceKind.PlayStation })
                        Assert.IsNotNull(InputPromptIcons.Get("Phrases", pad), $"{GamepadLayouts.All[i].Name} {pad}");
                }
            }
            finally { GamepadLayouts.Current = before; }
        }
    }
}
