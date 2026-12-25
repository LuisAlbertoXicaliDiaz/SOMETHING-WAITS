using NUnit.Framework;
using SomethingWaits.Creatures.Core;
using SomethingWaits.Creatures.Swine;
using UnityEngine;

namespace SomethingWaits.Tests.EditMode.Creatures
{
    /// <summary>El Carnicero: no distingue a quien está quieto y a oscuras; lo que se mueve, sí.</summary>
    public class SwineBrainTests
    {
        private const float Dt = 0.02f;
        private static readonly Vector3[] Rooms = { new(0, 0, 0), new(12, 0, 0), new(0, 0, 25) };
        private SwineDefinition d;
        private SwineBrain brain;

        [SetUp]
        public void SetUp()
        {
            d = ScriptableObject.CreateInstance<SwineDefinition>();
            brain = new SwineBrain(d, new CreatureHabitat(Rooms), 5);
            brain.Tick(Dt, default);
        }

        [TearDown] public void TearDown() => Object.DestroyImmediate(d);

        private static Percepts Seen(Vector3 at, bool dark = true) => new() { SeesPrey = true, Certain = true, PreyId = 4, PreyPosition = at, PreyDistance = at.magnitude, PreyInDark = dark };

        /// <summary>Alguien delante que anda de lado a esa velocidad.</summary>
        private void Watch(float seconds, float away, float speed, bool dark = true, CreatureState? until = null)
        {
            for (float t = 0f; t < seconds && brain.State != until; t += Dt) brain.Tick(Dt, Seen(new Vector3(t * speed, 0f, away), dark));
        }

        /// <summary>Alguien quieto a 6 m del origen, con el Carnicero ya a metro y medio.</summary>
        private void Near(float seconds)
        {
            var still = Seen(new Vector3(0f, 0f, 6f));
            still.Self = new Vector3(0f, 0f, 4.5f);
            still.PreyDistance = 1.5f;
            for (float t = 0f; t < seconds; t += Dt) brain.Tick(Dt, still);
        }

        private void LeaveTheFood()
        {
            for (float t = 0f; t < 20f && brain.State != CreatureState.Roam; t += Dt) brain.Tick(Dt, default);
            Assert.AreEqual(CreatureState.Roam, brain.State);
        }

        [Test]
        public void StandingStillInTheDarkItSniffsAndLeaves()
        {
            LeaveTheFood();
            Watch(0.1f, 6f, 0f);
            Assert.AreEqual(CreatureState.Investigate, brain.State, "Se acerca");
            Near(1f); // se acerca él: la persona sigue donde estaba
            Assert.IsTrue(brain.IsSniffing, brain.Reason);
            Assert.AreEqual(0f, brain.Speed);
            Near(d.SniffSeconds);
            Assert.AreEqual(CreatureState.Roam, brain.State, brain.Reason);
            Near(3f);
            Assert.AreEqual(CreatureState.Roam, brain.State, "No vuelve enseguida a por la misma persona");
        }

        [Test]
        public void MovingInFrontOfItsSnoutWakesIt()
        {
            LeaveTheFood();
            Watch(1f, 1.5f, 0f);
            Assert.IsTrue(brain.IsSniffing);
            Watch(1f, 1.5f, 1.4f, until: CreatureState.Alert);
            Assert.AreEqual(CreatureState.Alert, brain.State, brain.Reason);
            Assert.AreEqual(CreatureAction.Screech, brain.TakeAction());
        }

        [Test]
        public void ALightGivesYouAwayEvenStandingStill()
        {
            LeaveTheFood();
            Watch(0.1f, 6f, 0f, dark: false);
            Assert.AreEqual(CreatureState.Alert, brain.State);
        }

        [Test]
        public void StandsUpBeforeChasingAndIsSlowerThanRunning()
        {
            Watch(1f, 8f, 3f, until: CreatureState.Alert);
            Assert.AreEqual(CreatureState.Alert, brain.State);
            float warned = 0f;
            for (; brain.State == CreatureState.Alert && warned < 6f; warned += Dt) { Assert.AreEqual(0f, brain.Speed); brain.Tick(Dt, Seen(Vector3.forward * 8f)); }
            Assert.GreaterOrEqual(warned, d.AlertSeconds - 0.05f);
            Assert.AreEqual(CreatureState.Chase, brain.State);
            Assert.That(d.ChaseSpeed, Is.InRange(3.4f, 4.9f), "Más que andando y menos que corriendo");
        }

        [Test]
        public void RaisesTheHoofBeforeHitting()
        {
            Watch(1f, 8f, 3f, until: CreatureState.Alert);
            for (float t = 0f; t < 6f && brain.State != CreatureState.Attack; t += Dt) { brain.TakeAction(); brain.Tick(Dt, Seen(Vector3.forward * 1.5f)); }
            Assert.AreEqual(CreatureState.Attack, brain.State);
            Assert.AreEqual(CreatureAction.WindUp, brain.TakeAction());
        }

        [Test]
        public void OutOfSightItGivesUp()
        {
            Watch(1f, 8f, 3f, until: CreatureState.Alert);
            for (float t = 0f; t < 40f && brain.State != CreatureState.Roam; t += Dt) brain.Tick(Dt, default);
            Assert.AreEqual(CreatureState.Roam, brain.State, brain.Reason);
        }
    }
}
