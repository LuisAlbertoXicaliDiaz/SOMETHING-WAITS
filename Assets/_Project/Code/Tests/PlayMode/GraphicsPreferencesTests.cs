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
            var (scale, shadows, aa) = (GraphicsPreferences.RenderScale, GraphicsPreferences.Shadows, GraphicsPreferences.Antialiasing);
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
                GraphicsPreferences.RenderScale = 0.8f;
                Assert.AreEqual(GraphicsLevel.Custom, GraphicsPreferences.Level);
                GraphicsPreferences.Level = GraphicsLevel.High;
                Assert.AreEqual(1f, active.renderScale);
            }
            finally
            {
                (GraphicsPreferences.RenderScale, GraphicsPreferences.Shadows, GraphicsPreferences.Antialiasing) = (scale, shadows, aa);
            }
        }
    }
}
