using System.Linq;
using NUnit.Framework;
using SomethingWaits.Creatures.Core;
using UnityEngine;

namespace SomethingWaits.Tests.EditMode.Creatures
{
    public class ClimbGraphTests
    {
        // Suelo → pared oeste (x = 0) → techo (y = 3).
        private static readonly ClimbNode[] Nodes =
        {
            new(new Vector3(1, 0, 0), Vector3.up, true), new(new Vector3(0, 1, 0), Vector3.right), new(new Vector3(0, 2.2f, 0), Vector3.right),
            new(new Vector3(0.9f, 3, 0), Vector3.down), new(new Vector3(4, 3, 0), Vector3.down),
        };

        private static ClimbGraph Chain() => new(Nodes, new[] { (0, 1), (1, 2), (2, 3), (3, 4) });

        [Test]
        public void FindsTheShortestWayUp()
        {
            CollectionAssert.AreEqual(new[] { 0, 1, 2, 3, 4 }, Chain().FindPath(0, 4));
            CollectionAssert.AreEqual(new[] { 3 }, Chain().FindPath(3, 3));
            var direct = new ClimbGraph(Nodes, new[] { (0, 1), (1, 2), (2, 3), (3, 4), (0, 4) });
            CollectionAssert.AreEqual(new[] { 0, 4 }, direct.FindPath(0, 4));
        }

        [Test]
        public void DetectsNodesWithoutAWayToTheGround()
        {
            Assert.IsEmpty(Chain().Validate());
            var broken = new ClimbGraph(Nodes, new[] { (0, 1), (1, 2), (3, 4) });
            Assert.AreEqual(2, broken.Validate().Count);
            Assert.IsNull(broken.FindPath(0, 4));
        }

        [Test]
        public void EveryStretchIsContinuousAndEndsOnItsSurfaces()
        {
            var g = Chain();
            for (int i = 0; i < 4; i++)
            {
                Pose last = ClimbPath.Evaluate(g[i], g[i + 1], 0f);
                Assert.Less(Vector3.Distance(last.position, g[i].Position), 0.001f);
                Assert.Less(Vector3.Angle(last.up, g[i].Normal), 0.5f);
                for (int k = 1; k <= 60; k++)
                {
                    var p = ClimbPath.Evaluate(g[i], g[i + 1], k / 60f);
                    Assert.Less(Vector3.Distance(p.position, last.position), 0.12f, "Sin saltos");
                    Assert.Less(Quaternion.Angle(p.rotation, last.rotation), 9f, "Sin giros bruscos");
                    Assert.GreaterOrEqual(p.position.x, -0.001f, "No atraviesa la pared");
                    Assert.LessOrEqual(p.position.y, 3.001f, "No atraviesa el techo");
                    last = p;
                }
                Assert.Less(Vector3.Angle(last.up, g[i + 1].Normal), 0.5f);
            }
        }

        [Test]
        public void TheReplicatedSegmentIsEnoughToRebuildThePosition()
        {
            var g = Chain();
            var s = new ClimbSegment { From = 3, To = 4, Speed = 2f, StartTime = 100 };
            var p = ClimbAgent.Evaluate(g, s, 100.5, out float progress);
            Assert.AreEqual(1f / 3.1f, progress, 0.001f);
            Assert.AreEqual(1.9f, p.position.x, 0.001f);
            Assert.Less(Vector3.Angle(Vector3.down, p.up), 0.1f);
            ClimbAgent.Evaluate(g, s, 500, out progress);
            Assert.AreEqual(1f, progress, "Quien entra tarde lo ve ya al final del tramo");
            Assert.AreEqual(16, System.Runtime.InteropServices.Marshal.SizeOf<ClimbSegment>());
        }
    }
}
