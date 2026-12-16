using System.Collections;
using NUnit.Framework;
using SomethingWaits.UI;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.TestTools;

namespace SomethingWaits.Tests.PlayMode
{
    public class GraphicsPreferencesTests
    {
        [UnityTest]
        public IEnumerator PresetsApplyWithoutTouchingTheProjectAsset()
        {
            // Son los ajustes reales de quien ejecuta las pruebas: se devuelven al terminar.
            var (scale, shadows, aa, fx) = (GraphicsPreferences.RenderScale, GraphicsPreferences.Shadows, GraphicsPreferences.Antialiasing, GraphicsPreferences.Effects);
            var project = (UniversalRenderPipelineAsset)QualitySettings.GetRenderPipelineAssetAt(QualitySettings.GetQualityLevel());
            float projectScale = project.renderScale;
            int projectShadows = project.additionalLightsShadowmapResolution;
            try
            {
                GraphicsPreferences.Level = GraphicsLevel.Low;
                yield return null;
                Assert.AreEqual(GraphicsLevel.Low, GraphicsPreferences.Level);
                var active = (UniversalRenderPipelineAsset)QualitySettings.renderPipeline;
                Assert.AreEqual(0.65f, active.renderScale, 0.001f);
                Assert.AreEqual(512, active.additionalLightsShadowmapResolution);
                Assert.AreNotSame(project, active);
                Assert.AreEqual(projectScale, project.renderScale);
                Assert.AreEqual(projectShadows, project.additionalLightsShadowmapResolution);
                // Bajo también aligera los efectos del mundo.
                Assert.AreEqual(0, GraphicsPreferences.Effects);
                Assert.AreEqual(0, SomethingWaits.World.EffectsQuality.Level);
                Assert.AreEqual(3, SomethingWaits.World.EffectsQuality.LampShadowBudget(7));
                Assert.IsFalse(SomethingWaits.World.EffectsQuality.BeamDust);
                GraphicsPreferences.RenderScale = 0.8f;
                Assert.AreEqual(GraphicsLevel.Custom, GraphicsPreferences.Level);
                GraphicsPreferences.Level = GraphicsLevel.High;
                Assert.AreEqual(1f, active.renderScale);
                Assert.AreEqual(2, SomethingWaits.World.EffectsQuality.Level);
                Assert.AreEqual(7, SomethingWaits.World.EffectsQuality.LampShadowBudget(7));
            }
            finally
            {
                (GraphicsPreferences.RenderScale, GraphicsPreferences.Shadows, GraphicsPreferences.Antialiasing, GraphicsPreferences.Effects) = (scale, shadows, aa, fx);
            }
        }

        [Test]
        public void ModestComputersStartOnALighterLevel()
        {
            Assert.AreEqual(GraphicsLevel.Low, GraphicsPreferences.Recommended(1024, 8192, 4), "gráfica integrada");
            Assert.AreEqual(GraphicsLevel.Low, GraphicsPreferences.Recommended(4096, 4096, 4), "poca memoria");
            Assert.AreEqual(GraphicsLevel.Medium, GraphicsPreferences.Recommended(3072, 8192, 4));
            Assert.AreEqual(GraphicsLevel.High, GraphicsPreferences.Recommended(8192, 16384, 8));
        }
    }
}
