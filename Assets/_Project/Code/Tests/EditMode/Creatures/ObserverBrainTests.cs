using NUnit.Framework;
using SomethingWaits.Creatures.Core;
using SomethingWaits.Creatures.Observer;
using UnityEngine;

namespace SomethingWaits.Tests.EditMode.Creatures
{
    /// <summary>Decisiones del Observador, sin escena.</summary>
    public class ObserverBrainTests
    {
        private const float Dt = 0.1f;
        private static readonly Vector3[] Rooms = { new(0, 0, 0), new(15, 0, 0), new(0, 0, 30) };
        private ObserverDefinition d;
        private ObserverBrain brain;

        [SetUp]
        public void SetUp()
        {
            d = ScriptableObject.CreateInstance<ObserverDefinition>();
            brain = new ObserverBrain(d, new CreatureHabitat(Rooms), 7);
            brain.Tick(Dt, default);
        }

        [TearDown] public void TearDown() => Object.DestroyImmediate(d);

        private void Run(float seconds, Percepts p)
        {
            for (float t = 0f; t < seconds - 0.001f; t += Dt) brain.Tick(Dt, p);
        }

        private static Percepts Seen(float distance, bool observed = false, bool lit = false) => new()
        {
            SeesPrey = true, Certain = true, PreyId = 3, PreyPosition = new Vector3(0, 0, distance), PreyDistance = distance,
            Observed = observed, ObserverDistance = distance, InLight = lit,
        };

        [Test]
        public void MovesOnlyWhileNobodyLooks()
        {
            Run(1f, Seen(12f));
            Assert.AreEqual(CreatureState.Stalk, brain.State);
            Assert.Greater(brain.Speed, 1f);
            brain.Tick(0.01f, Seen(10f, observed: true));
            Assert.AreEqual(CreatureState.Frozen, brain.State, "En cuanto lo miran");
            Assert.Zero(brain.Speed);
            Assert.IsNull(brain.Facing, "Ni siquiera se gira");
            Run(3f, Seen(10f, observed: true));
            Assert.Zero(brain.Speed);
            Run(d.ReleaseSeconds + 0.2f, Seen(10f));
            Assert.AreEqual(CreatureState.Stalk, brain.State);
            Assert.Greater(brain.Speed, 1f);
        }

        [Test]
        public void LookingAtItWhileItRaisesItsArmsStopsTheBlow()
        {
            for (int i = 0; i < 10 && brain.State != CreatureState.Attack; i++) brain.Tick(Dt, Seen(1.2f));
            Assert.AreEqual(CreatureState.Attack, brain.State);
            brain.TakeAction();
            brain.Tick(Dt, Seen(1.2f, observed: true));
            Assert.AreEqual(CreatureState.Frozen, brain.State);
            Run(3f, Seen(1.2f, observed: true));
            Assert.AreEqual(CreatureAction.None, brain.TakeAction());
        }

        [Test]
        public void SustainedLightDrivesItAwayAndItHardens()
        {
            Run(1f, Seen(8f));
            Run(d.BurnSeconds + 0.3f, Seen(6f, observed: true, lit: true));
            Assert.AreEqual(CreatureState.Retreat, brain.State);
            Assert.AreEqual(CreatureAction.Screech, brain.TakeAction());
            Assert.AreEqual(1, brain.Banished);
            Run(d.FleeSeconds + 0.5f, default);
            Run(1f, Seen(8f));
            Run(d.BurnSeconds + 0.3f, Seen(6f, observed: true, lit: true));
            Assert.AreEqual(CreatureState.Frozen, brain.State, "La segunda vez aguanta más");
            Run(d.BurnSeconds * d.BurnResistance + 0.3f, Seen(6f, observed: true, lit: true));
            Assert.AreEqual(CreatureState.Retreat, brain.State);
        }

        [Test]
        public void ItNeverFleesPastWhoeverHoldsTheLight()
        {
            Run(1f, Seen(8f));
            Run(d.BurnSeconds + 0.3f, Seen(6f, observed: true, lit: true));
            Assert.AreEqual(CreatureState.Retreat, brain.State);
            Assert.Less(brain.Goal.z, 1f, "La sala más lejana está detrás del jugador: no va por ahí");
        }

        [Test]
        public void FromFarTheTorchDoesNotBurn()
        {
            Run(1f, Seen(13f));
            Run(d.BurnSeconds * 2f, Seen(13f, observed: true, lit: true));
            Assert.AreEqual(CreatureState.Frozen, brain.State);
            Assert.Zero(brain.Burn01);
        }

        [Test]
        public void WatchedInTheDarkItEndsUpTakingTheLight()
        {
            Run(d.SmotherCooldown, Seen(12f));
            Assert.IsFalse(brain.IsVeiled);
            bool smothered = false;
            for (float t = 0f; t < d.PatienceSeconds + 1f; t += Dt)
            {
                brain.Tick(Dt, Seen(10f, observed: true));
                smothered |= brain.TakeAction() == CreatureAction.Smother;
            }
            Assert.IsTrue(smothered);
            Run(d.SmotherSeconds + 0.5f, Seen(10f));
            Assert.IsFalse(brain.IsVeiled, "La oscuridad dura poco");
        }

        [Test]
        public void TheLastMetresAreSlow()
        {
            Run(d.HungerSeconds, Seen(10f));
            Assert.Greater(brain.Speed, d.CloseSpeed + 1f);
            brain.Tick(Dt, Seen(3f));
            Assert.AreEqual(d.CloseSpeed, brain.Speed);
        }

        /// <summary>Usuario, 2026-12-15: si lo has mirado mucho rato, al apartar la vista te rodea y se planta a tu espalda.</summary>
        [Test]
        public void AfterALongStareItGoesRoundBehindYou()
        {
            Run(1f, Seen(8f));
            Run(d.FlankAfterSeconds + 0.5f, Seen(8f, observed: true));
            Assert.AreEqual(CreatureState.Frozen, brain.State);
            Run(d.ReleaseSeconds + 0.2f, Seen(8f));
            Assert.AreEqual(CreatureState.Stalk, brain.State);
            Assert.Greater(brain.Goal.z, 8.5f, "Detrás de quien miraba, no de frente");
            Assert.AreEqual(d.FlankSpeed, brain.Speed, 1e-3f, "Deprisa");
        }

        [Test]
        public void AfterAGlanceItJustComesStraight()
        {
            Run(1f, Seen(8f));
            Run(1f, Seen(8f, observed: true));
            Run(d.ReleaseSeconds + 0.2f, Seen(8f));
            Assert.AreEqual(CreatureState.Stalk, brain.State);
            Assert.LessOrEqual(brain.Goal.z, 8.01f, "De frente, hacia donde la vio");
        }
    }
}
