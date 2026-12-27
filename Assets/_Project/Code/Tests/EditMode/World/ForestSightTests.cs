using NUnit.Framework;
using SomethingWaits.World;

namespace SomethingWaits.Tests.EditMode
{
    public class ForestSightTests
    {
        private const float Outside = 0.086f;

        [Test]
        public void VisibleRadiusFollowsTheFog()
        {
            Assert.That(ForestSight.VisibleRadius(Outside), Is.InRange(26f, 32f));
            Assert.Greater(ForestSight.VisibleRadius(Outside * 0.36f), ForestSight.VisibleRadius(Outside), "Desde la torre se ve más lejos");
            Assert.IsTrue(float.IsPositiveInfinity(ForestSight.VisibleRadius(0.001f)), "Sin apenas niebla se muestra todo");
            Assert.IsTrue(float.IsPositiveInfinity(ForestSight.VisibleRadius(0f)));
        }

        [Test]
        public void OnlyShadowCastersReachFurther()
        {
            Assert.AreEqual(30f, ForestSight.HideDistance(30f, false, 10f, 1.1f), 1e-4f);
            Assert.AreEqual(41f, ForestSight.HideDistance(30f, true, 10f, 1.1f), 1e-4f);
            Assert.AreEqual(55f, ForestSight.HideDistance(30f, true, 100f, 1.1f), 1e-4f, "La sombra cuenta como mucho 25 m");
        }

        [Test]
        public void MovableThingsDoNotFlickerAtTheEdge()
        {
            Assert.IsFalse(ForestSight.Beyond(31f * 31f, 30f, 0f, false), "Visible: aguanta el margen");
            Assert.IsTrue(ForestSight.Beyond(31f * 31f, 30f, 0f, true), "Oculto: no vuelve hasta entrar en el radio");
            Assert.IsTrue(ForestSight.Beyond(33f * 33f, 30f, 0f, false));
            Assert.IsFalse(ForestSight.Beyond(33f * 33f, 30f, 11f, false), "Con sombra llega más lejos");
            Assert.IsFalse(ForestSight.Beyond(1e8f, float.PositiveInfinity, 0f, false), "Sin niebla se muestra todo");
        }

        [Test]
        public void ShadowDistanceStaysWithinLimits()
        {
            Assert.AreEqual(23f, ForestSight.ShadowDistance(Outside, 50f), 0.5f);
            Assert.AreEqual(18f, ForestSight.ShadowDistance(Outside, 18f), 1e-4f);
            Assert.AreEqual(12f, ForestSight.ShadowDistance(0.5f, 50f), 1e-4f);
            Assert.AreEqual(50f, ForestSight.ShadowDistance(0f, 50f), 1e-4f);
            Assert.AreEqual(50f, ForestSight.ShadowDistance(0.001f, 50f), 1e-4f);
        }
    }
}
