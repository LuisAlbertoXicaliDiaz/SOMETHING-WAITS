using NUnit.Framework;
using SomethingWaits.World;
using UnityEngine;

namespace SomethingWaits.Tests.EditMode.Creatures
{
    public class TrailFieldTests
    {
        private const double Any = double.NegativeInfinity;

        [Test]
        public void FindsTheFreshestMarkInRange()
        {
            var f = new TrailField(10);
            f.Add(1, new Vector3(0, 0, 1), 1);
            f.Add(2, new Vector3(0, 0, 2), 2);
            f.Add(1, new Vector3(0, 0, 50), 3);
            Assert.IsTrue(f.TryFind(Vector3.zero, 3f, 4, 30f, Any, null, out var m));
            Assert.AreEqual(2, m.Time);
        }

        [Test]
        public void FollowingATrailReturnsTheNextMarkNotTheNewest()
        {
            var f = new TrailField(10);
            for (int i = 0; i < 5; i++) f.Add(1, new Vector3(0, 0, i), i);
            f.Add(2, Vector3.zero, 2.5);
            Assert.IsTrue(f.TryFind(Vector3.zero, 10f, 5, 30f, 1, 1ul, out var m));
            Assert.AreEqual(2, m.Time);
            Assert.IsFalse(f.TryFind(Vector3.zero, 10f, 5, 30f, 4, 1ul, out _), "No hay nada más nuevo que la última marca");
        }

        [Test]
        public void MarksFadeWithTime()
        {
            var f = new TrailField(10);
            f.Add(1, Vector3.zero, 0);
            Assert.IsTrue(f.TryFind(Vector3.zero, 3f, 39, 40f, Any, null, out _));
            Assert.IsFalse(f.TryFind(Vector3.zero, 3f, 41, 40f, Any, null, out _));
        }

        [Test]
        public void SteamWipesOnlyTheMarksItCovers()
        {
            var f = new TrailField(10);
            f.Add(1, new Vector3(0, 0, 0), 1);
            f.Add(1, new Vector3(0, 0, 1), 2);
            f.Add(1, new Vector3(0, 0, 9), 3);
            f.Erase(new Vector3(0, 1f, 0), 2.5f);
            Assert.IsFalse(f.TryFind(Vector3.zero, 3f, 4, 40f, Any, null, out _), "El rastro bajo la nube desaparece");
            Assert.IsTrue(f.TryFind(new Vector3(0, 0, 9), 3f, 4, 40f, Any, null, out _), "El de más allá sigue ahí");
        }

        [Test]
        public void OldestMarksAreOverwrittenWhenFull()
        {
            var f = new TrailField(3);
            for (int i = 0; i < 5; i++) f.Add(1, new Vector3(i * 10, 0, 0), i);
            Assert.AreEqual(3, f.Count);
            Assert.IsFalse(f.TryFind(Vector3.zero, 3f, 5, 40f, Any, null, out _));
            Assert.IsTrue(f.TryFind(new Vector3(40, 0, 0), 3f, 5, 40f, Any, null, out _));
        }
    }
}
