using NUnit.Framework;
using SomethingWaits.UI;

namespace SomethingWaits.Tests.EditMode.UI
{
    /// <summary>Sincronía vertical que se suelta sola en equipos que no llegan.</summary>
    public class AdaptiveVSyncTests
    {
        private static bool Run(AdaptiveVSync vsync, float frame, float seconds)
        {
            for (float t = 0f; t < seconds; t += frame) vsync.Step(frame, 60f, frame);
            return vsync.Sync;
        }

        [Test]
        public void ReleasesWhenTheComputerCannotKeepUp()
        {
            var vsync = new AdaptiveVSync();
            Assert.IsTrue(Run(vsync, 0.022f, 1.5f), "antes de 2 s aguanta");
            Assert.IsFalse(Run(vsync, 0.022f, 1.5f));
        }

        [Test]
        public void IgnoresAnIsolatedHitchAndLoads()
        {
            var vsync = new AdaptiveVSync();
            Run(vsync, 1f / 60f, 2f);
            vsync.Step(0.2f, 60f, 0.2f);
            Assert.IsTrue(Run(vsync, 1f / 60f, 4f));
            for (int i = 0; i < 10; i++) vsync.Step(1f, 60f, 1f);
            Assert.IsTrue(vsync.Sync);
        }

        [Test]
        public void SyncsAgainWhenThereIsRoom()
        {
            var vsync = new AdaptiveVSync();
            Run(vsync, 0.022f, 3f);
            Assert.IsFalse(Run(vsync, 0.010f, 2.5f));
            Assert.IsTrue(Run(vsync, 0.010f, 2f));
        }

        [Test]
        public void BacksOffInsteadOfOscillating()
        {
            var vsync = new AdaptiveVSync();
            int releases = 0;
            float lastRelease = 0f, lastGap = 0f;
            for (float t = 0f; t < 400f;)
            {
                float frame = vsync.Sync ? 1f / 30f : 0.010f;
                bool was = vsync.Sync;
                vsync.Step(frame, 60f, frame);
                t += frame;
                if (!was || vsync.Sync) continue;
                releases++;
                lastGap = t - lastRelease;
                lastRelease = t;
            }
            Assert.LessOrEqual(releases, 12);
            Assert.Greater(lastGap, 60f);
        }
    }
}
