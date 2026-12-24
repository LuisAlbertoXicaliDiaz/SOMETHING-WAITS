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
            Run(d.PatienceSeconds - 0.5f, Seen(10f, observed: true));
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
            Run(d.PatienceSeconds - 0.5f, Seen(1.2f, observed: true));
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

        /// <summary>Usuario, 2026-12-23: quedarse sin linterna tiene que ser peligroso.</summary>
        [Test]
        public void StaringAtItWithoutALightOnlyBuysAMoment()
        {
            Run(1f, Seen(9f));
            bool warned = false;
            for (float t = 0f; t < d.PatienceSeconds + 0.3f; t += Dt)
            {
                brain.Tick(Dt, Seen(9f, observed: true));
                warned |= brain.TakeAction() is CreatureAction.Smother or CreatureAction.Coil;
            }
            Assert.IsTrue(warned, "Avisa antes de venir");
            Assert.AreEqual(CreatureState.Stalk, brain.State, "Viene aunque la miren");
            Assert.Greater(brain.Speed, 1f);
            Assert.LessOrEqual(brain.Speed, d.DarkSpeed);
            bool struck = false;
            for (float t = 0f; t < 2f; t += Dt)
            {
                brain.Tick(Dt, Seen(1.2f, observed: true));
                struck |= brain.TakeAction() == CreatureAction.Strike;
            }
            Assert.IsTrue(struck, "Y golpea mirándola a la cara");
        }

        [Test]
        public void ALightStopsItAgainEvenAfterItLostItsPatience()
        {
            Run(1f, Seen(9f));
            Run(d.PatienceSeconds + 0.5f, Seen(9f, observed: true));
            Assert.IsTrue(brain.IsBold);
            brain.Tick(Dt, Seen(6f, observed: true, lit: true));
            Assert.AreEqual(CreatureState.Frozen, brain.State);
            Assert.Zero(brain.Speed);
            Run(d.PatienceSeconds - 0.5f, Seen(6f, observed: true));
            Assert.AreEqual(CreatureState.Frozen, brain.State, "Al apagar vuelve a contar desde cero");
        }

        [Test]
        public void WatchedFromBehindInTheDarkItTurnsOnWhoeverLooks()
        {
            var at = new Vector3(4f, 0f, -7f);
            Run(d.PatienceSeconds + 0.3f, new Percepts { Observed = true, ObserverDistance = 8f, ObserverPosition = at });
            Assert.AreEqual(CreatureState.Stalk, brain.State);
            Assert.AreEqual(at, brain.Goal);
        }

        [Test]
        public void SomeoneHiddenIsNotGivenAwayByLooking()
        {
            Run(d.PatienceSeconds + 0.3f, new Percepts { Observed = true, ObserverDistance = 3f });
            Assert.AreNotEqual(CreatureState.Stalk, brain.State);
            Assert.AreNotEqual(CreatureState.Frozen, brain.State, "Tampoco se queda plantada delante para siempre");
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
            Run(d.FlankAfterSeconds + 0.5f, Seen(8f, observed: true, lit: true));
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
