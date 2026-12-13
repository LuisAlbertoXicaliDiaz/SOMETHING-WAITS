using NUnit.Framework;
using SomethingWaits.Creatures.Core;
using SomethingWaits.Creatures.Goat;
using UnityEngine;

namespace SomethingWaits.Tests.EditMode.Creatures
{
    /// <summary>Decisiones del Cabrío, sin escena.</summary>
    public class GoatBrainTests
    {
        private const float Dt = 0.02f;
        private static readonly Vector3[] Rooms = { new(0, 0, 0), new(12, 0, 0), new(0, 0, 25) };
        private GoatDefinition d;
        private GoatBrain brain;

        [SetUp]
        public void SetUp()
        {
            d = ScriptableObject.CreateInstance<GoatDefinition>();
            brain = new GoatBrain(d, new CreatureHabitat(Rooms), 5);
            brain.Tick(Dt, default);
        }

        [TearDown] public void TearDown() => Object.DestroyImmediate(d);

        private void Run(float seconds, Percepts p)
        {
            for (float t = 0f; t < seconds - 0.001f; t += Dt) brain.Tick(Dt, p);
        }

        private void Until(CreatureState state, Percepts p, float seconds = 10f)
        {
            for (float t = 0f; t < seconds && brain.State != state; t += Dt) brain.Tick(Dt, p);
            Assert.AreEqual(state, brain.State, brain.Reason);
        }

        private static Percepts Seen(Vector3 at, Vector3 self = default) => new()
        {
            Self = self, SeesPrey = true, Certain = true, PreyId = 4, PreyPosition = at, PreyDistance = Vector3.Distance(at, self),
        };

        [Test]
        public void EatingItBarelyNotices()
        {
            Assert.AreEqual(CreatureState.Feed, brain.State);
            brain.Tick(Dt, new Percepts { Heard = true, NoisePosition = Vector3.forward * 5f, NoiseLoudness = d.FeedHearing - 1f });
            brain.Tick(Dt, Seen(Vector3.forward * (d.FeedNotice * 1.5f + 1f)));
            Assert.AreEqual(CreatureState.Feed, brain.State);
            brain.Tick(Dt, new Percepts { Heard = true, NoisePosition = Vector3.forward * 5f, NoiseLoudness = d.FeedHearing + 1f });
            Assert.AreEqual(CreatureState.Investigate, brain.State);
        }

        [Test]
        public void BleatsThenScrapesThenCharges()
        {
            var p = Seen(Vector3.forward * 6f);
            brain.Tick(Dt, p);
            Assert.AreEqual(CreatureState.Alert, brain.State);
            Assert.AreEqual(CreatureAction.Screech, brain.TakeAction());
            float warned = 0f;
            for (; brain.State != CreatureState.Pounce && warned < 9f; warned += Dt)
            {
                brain.Tick(Dt, p);
                if (brain.State != CreatureState.Pounce) Assert.IsNull(brain.Rush);
            }
            Assert.GreaterOrEqual(warned, d.AlertSeconds + d.CoilSeconds - 0.05f, "Avisa dos veces antes de moverse");
            Assert.AreEqual(Vector3.forward, brain.Rush.Value);
            Assert.AreEqual(d.ChargeSpeed, brain.Speed);
        }

        [Test]
        public void SteppingAsideOnceItAimsAvoidsTheCharge()
        {
            Until(CreatureState.Attack, Seen(Vector3.forward * 6f));
            Run(d.CoilSeconds * d.AimFraction + 0.02f, Seen(Vector3.forward * 6f));
            var aside = new Vector3(1.4f, 0f, 6f);
            Until(CreatureState.Pounce, Seen(aside));
            brain.TakeAction();
            for (float z = 0f; z < 10f; z += d.ChargeSpeed * Dt)
            {
                brain.Tick(Dt, Seen(aside, Vector3.forward * z));
                Assert.AreNotEqual(CreatureAction.Strike, brain.TakeAction(), $"Pasa de largo (z={z:0.0})");
                Assert.AreEqual(Vector3.forward, brain.Rush.Value, "No corrige");
            }
        }

        [Test]
        public void StayingInFrontGetsHitAndItLeaves()
        {
            Until(CreatureState.Pounce, Seen(Vector3.forward * 6f));
            brain.TakeAction();
            brain.Tick(Dt, Seen(Vector3.forward * 6f, Vector3.forward * 4.8f));
            Assert.AreEqual(CreatureAction.Strike, brain.TakeAction());
            Assert.AreEqual(4UL, brain.TargetId);
            brain.OnStrikeResolved(true);
            Run(d.HitRecoverSeconds + 0.1f, Seen(Vector3.forward * 3f));
            Assert.AreEqual(CreatureState.Retreat, brain.State, "No remata (D-08)");
            Run(2f, Seen(Vector3.forward * 3f));
            Assert.AreEqual(CreatureState.Retreat, brain.State);
        }

        [Test]
        public void CrashingLeavesItStunned()
        {
            Until(CreatureState.Pounce, Seen(Vector3.forward * 6f));
            brain.TakeAction();
            brain.Tick(Dt, new Percepts { Blocked = true });
            Assert.AreEqual(CreatureAction.Crash, brain.TakeAction());
            Assert.IsNull(brain.Rush);
            Run(d.StunSeconds - 0.1f, Seen(Vector3.forward * 2f));
            Assert.AreEqual(CreatureState.Recover, brain.State);
            Assert.Zero(brain.Speed);
        }

        [Test]
        public void GivesUpAfterSeveralMisses()
        {
            var p = Seen(Vector3.forward * 8f);
            for (int i = 0; i < d.MaxCharges; i++)
            {
                Until(CreatureState.Pounce, p);
                brain.Tick(Dt, new Percepts { Blocked = true });
                Assert.AreEqual(CreatureState.Recover, brain.State);
            }
            Run(d.StunSeconds + 0.1f, p);
            Assert.AreEqual(CreatureState.Retreat, brain.State);
        }

        [Test]
        public void BloodAttractsItButLate()
        {
            var blood = new Vector3(7f, 0f, 7f);
            var p = new Percepts { SmellsBlood = true, BloodPosition = blood, Arrived = true };
            for (float t = 0f; t < d.BloodDelay - 1f; t += Dt)
            {
                brain.Tick(Dt, p);
                Assert.AreNotEqual(blood, brain.Goal, "Da margen para levantar a quien ha caído");
            }
            for (float t = 0f; t < 40f && brain.Goal != blood; t += Dt) brain.Tick(Dt, p);
            Assert.AreEqual(blood, brain.Goal);
        }
    }
}
