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
            var (scale, shadows, aa, fx, tex) = (GraphicsPreferences.RenderScale, GraphicsPreferences.Shadows,
                GraphicsPreferences.Antialiasing, GraphicsPreferences.Effects, GraphicsPreferences.Textures);
            var project = GraphicsPreferences.ProjectAsset;
            Assert.IsNotNull(project);
            var (projectScale, projectShadows, projectMain, projectCascades, projectFilter) = (project.renderScale,
                project.additionalLightsShadowmapResolution, project.mainLightShadowmapResolution, project.shadowCascadeCount, project.upscalingFilter);
            try
            {
                GraphicsPreferences.Level = GraphicsLevel.VeryLow;
                yield return null;
                var active = (UniversalRenderPipelineAsset)QualitySettings.renderPipeline;
                Assert.AreEqual(GraphicsLevel.VeryLow, GraphicsPreferences.Level);
                Assert.AreEqual(0.5f, active.renderScale, 0.001f);
                Assert.AreEqual(UpscalingFilterSelection.Linear, active.upscalingFilter);
                Assert.AreEqual(2, QualitySettings.globalTextureMipmapLimit);

                GraphicsPreferences.Level = GraphicsLevel.Low;
                yield return null;
                Assert.AreEqual(GraphicsLevel.Low, GraphicsPreferences.Level);
                Assert.AreEqual(0.65f, active.renderScale, 0.001f);
                Assert.AreEqual(UpscalingFilterSelection.Linear, active.upscalingFilter);
                Assert.AreEqual(512, active.additionalLightsShadowmapResolution);
                Assert.AreEqual(1024, active.mainLightShadowmapResolution);
                Assert.AreEqual(1, active.shadowCascadeCount);
                Assert.AreEqual(1, QualitySettings.globalTextureMipmapLimit);
                Assert.AreEqual(AnisotropicFiltering.Disable, QualitySettings.anisotropicFiltering);
                Assert.AreEqual(1.2f, QualitySettings.lodBias, 0.001f);
                Assert.AreEqual(4f, QualitySettings.meshLodThreshold, 0.001f);
                Assert.AreSame(active, SomethingWaits.World.ShadowQuality.Asset);
                Assert.AreEqual(35f, SomethingWaits.World.ShadowQuality.MaxDistance);
                Assert.AreNotSame(project, active);
                Assert.AreEqual(projectScale, project.renderScale);
                Assert.AreEqual(projectShadows, project.additionalLightsShadowmapResolution);
                Assert.AreEqual(projectMain, project.mainLightShadowmapResolution);
                Assert.AreEqual(projectCascades, project.shadowCascadeCount);
                Assert.AreEqual(projectFilter, project.upscalingFilter);
                // Bajo también aligera los efectos del mundo.
                Assert.AreEqual(0, GraphicsPreferences.Effects);
                Assert.AreEqual(0, SomethingWaits.World.EffectsQuality.Level);
                Assert.AreEqual(3, SomethingWaits.World.EffectsQuality.LampShadowBudget(7));
                Assert.IsFalse(SomethingWaits.World.EffectsQuality.BeamDust);
                GraphicsPreferences.RenderScale = 0.8f;
                Assert.AreEqual(GraphicsLevel.Custom, GraphicsPreferences.Level);
                GraphicsPreferences.Level = GraphicsLevel.Medium;
                Assert.AreEqual(UpscalingFilterSelection.FSR, active.upscalingFilter);
                Assert.AreEqual(2, active.shadowCascadeCount);
                Assert.AreEqual(AnisotropicFiltering.Enable, QualitySettings.anisotropicFiltering);
                Assert.AreEqual(1.6f, QualitySettings.lodBias, 0.001f);
                Assert.AreEqual(2f, QualitySettings.meshLodThreshold, 0.001f);
                GraphicsPreferences.Level = GraphicsLevel.High;
                Assert.AreEqual(1f, active.renderScale);
                // En Alto la copia queda como el proyecto.
                Assert.AreEqual(projectScale, active.renderScale);
                Assert.AreEqual(projectShadows, active.additionalLightsShadowmapResolution);
                Assert.AreEqual(projectMain, active.mainLightShadowmapResolution);
                Assert.AreEqual(projectCascades, active.shadowCascadeCount);
                Assert.AreEqual(projectFilter, active.upscalingFilter);
                Assert.AreEqual(AnisotropicFiltering.ForceEnable, QualitySettings.anisotropicFiltering);
                Assert.AreEqual(2f, QualitySettings.lodBias, 0.001f);
                Assert.AreEqual(1f, QualitySettings.meshLodThreshold, 0.001f);
                Assert.AreEqual(2, SomethingWaits.World.EffectsQuality.Level);
                Assert.AreEqual(7, SomethingWaits.World.EffectsQuality.LampShadowBudget(7));
            }
            finally
            {
                (GraphicsPreferences.RenderScale, GraphicsPreferences.Shadows, GraphicsPreferences.Antialiasing,
                    GraphicsPreferences.Effects, GraphicsPreferences.Textures) = (scale, shadows, aa, fx, tex);
            }
        }

        [Test]
        public void ModestComputersStartOnALighterLevel()
        {
            Assert.AreEqual(GraphicsLevel.Low, GraphicsPreferences.Recommended(1024, 8192, 4), "gráfica integrada");
            Assert.AreEqual(GraphicsLevel.Low, GraphicsPreferences.Recommended(4096, 4096, 4), "poca memoria");
            Assert.AreEqual(GraphicsLevel.Medium, GraphicsPreferences.Recommended(3072, 8192, 4));
            Assert.AreEqual(GraphicsLevel.High, GraphicsPreferences.Recommended(8192, 16384, 8));
            Assert.AreEqual(GraphicsLevel.Low, GraphicsPreferences.Recommended(8192, 16384, 8, "Intel(R) UHD Graphics 620"));
            Assert.AreEqual(GraphicsLevel.High, GraphicsPreferences.Recommended(12288, 16384, 12, "NVIDIA GeForce RTX 3060"));
        }

        [TestCase("Intel(R) HD Graphics 520", true)]
        [TestCase("Intel(R) UHD Graphics 620", true)]
        [TestCase("Intel(R) Iris(R) Xe Graphics", true)]
        [TestCase("Intel(R) Arc(TM) Graphics", true)]
        [TestCase("Intel(R) Arc(TM) 140V GPU (16GB)", true)]
        [TestCase("Intel(R) Arc(TM) A380 Graphics", false)]
        [TestCase("Intel(R) Arc(TM) A770 Graphics", false)]
        [TestCase("Intel(R) Arc(TM) B580 Graphics", false)]
        [TestCase("AMD Radeon(TM) Graphics", true)]
        [TestCase("AMD Radeon Graphics", true)]
        [TestCase("AMD Radeon(TM) Vega 8 Graphics", true)]
        [TestCase("AMD Radeon(TM) R5 Graphics", true)]
        [TestCase("AMD Radeon 780M Graphics", true)]
        [TestCase("AMD Radeon(TM) 610M", true)]
        [TestCase("AMD Radeon RX 6600", false)]
        [TestCase("AMD Radeon RX 6800M", false)]
        [TestCase("Radeon RX Vega 56", false)]
        [TestCase("Radeon RX Vega 64", false)]
        [TestCase("Qualcomm(R) Adreno(TM) X1-85 GPU", true)]
        [TestCase("Microsoft Basic Render Driver", true)]
        [TestCase("NVIDIA GeForce RTX 3060", false)]
        [TestCase("NVIDIA GeForce 840M", false)]
        [TestCase("", false)]
        public void IntegratedGraphicsAreRecognisedByName(string gpu, bool integrated) =>
            Assert.AreEqual(integrated, GraphicsPreferences.IsIntegrated(gpu));
    }
}
