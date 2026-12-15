using NUnit.Framework;
using SomethingWaits.Creatures.Climber;
using SomethingWaits.Creatures.Core;
using UnityEngine;

namespace SomethingWaits.Tests.EditMode.Creatures
{
    /// <summary>Decisiones del Trepador, sin escena.</summary>
    public class ClimberBrainTests
    {
        private const float Dt = 0.05f;
        private static readonly Vector3[] Rooms = { new(0, 0, 0), new(15, 0, 0), new(0, 0, 30) };
        private ClimberDefinition d;
        private ClimberBrain brain;

        [SetUp]
        public void SetUp()
        {
            d = ScriptableObject.CreateInstance<ClimberDefinition>();
            brain = new ClimberBrain(d, new CreatureHabitat(Rooms), 7);
            brain.Tick(Dt, default);
        }

        [TearDown] public void TearDown() => Object.DestroyImmediate(d);

        private void Run(float seconds, Percepts p)
        {
            for (float t = 0f; t < seconds - 0.001f; t += Dt) brain.Tick(Dt, p);
        }

        private static Percepts Below(float distance, ulong id = 3, bool lit = false) => new()
        {
            SeesPrey = true, Certain = true, PreyId = id, PreyPosition = new Vector3(0, 0, distance), PreyDistance = distance, InLight = lit,
        };

        /// <summary>La lleva hasta que se deja caer. Devuelve los segundos de aviso.</summary>
        private float Drop(ulong id)
        {
            for (float t = 0f; t < 60f && brain.State != CreatureState.Pounce; t += Dt) brain.Tick(Dt, Below(0.4f, id));
            Assert.AreEqual(CreatureState.Pounce, brain.State, brain.Reason);
            Assert.AreEqual(CreatureAction.Coil, brain.TakeAction(), "Avisa antes de caer");
            float warned = 0f;
            CreatureAction action;
            while ((action = brain.TakeAction()) == CreatureAction.None && warned < 5f)
            {
                brain.Tick(Dt, Below(0.4f, id));
                warned += Dt;
            }
            Assert.AreEqual(CreatureAction.Leap, action);
            while ((action = brain.TakeAction()) == CreatureAction.None && brain.SecondsInState < 5f) brain.Tick(Dt, Below(0.4f, id));
            Assert.AreEqual(CreatureAction.Strike, action);
            return warned;
        }

        [Test]
        public void GoesOverTheNoiseAndWaits()
        {
            brain.Tick(Dt, new Percepts { Heard = true, NoisePosition = new Vector3(8, 0, 4), NoiseLoudness = 4f });
            Assert.AreEqual(CreatureState.Investigate, brain.State);
            Assert.AreEqual(new Vector3(8, 0, 4), brain.Goal);
            brain.Tick(Dt, new Percepts { Self = new Vector3(8, 0, 4), Arrived = true });
            Assert.AreEqual(CreatureState.Listen, brain.State);
            Assert.Zero(brain.Speed);
        }

        [Test]
        public void AlwaysWarnsBeforeDropping()
        {
            Assert.GreaterOrEqual(Drop(3), d.WarnSeconds - Dt);
        }

        [Test]
        public void AMissLeavesItOnTheGround()
        {
            Drop(3);
            brain.OnStrikeResolved(false);
            Assert.AreEqual(CreatureState.Recover, brain.State);
            Assert.Zero(brain.Speed);
            Run(d.GroundedSeconds - 0.3f, Below(1f));
            Assert.AreEqual(CreatureState.Recover, brain.State, "Vendido: no ataca desde el suelo");
            Run(0.6f, Below(1f));
            Assert.AreEqual(CreatureState.Retreat, brain.State);
        }

        [Test]
        public void AfterAHitItLeavesAndSparesThatPerson()
        {
            Drop(3);
            brain.OnStrikeResolved(true);
            Assert.AreEqual(CreatureState.Retreat, brain.State, "No remata (D-08)");
            Run(d.RetreatSeconds + 0.5f, default);
            Run(d.AmbushCooldown + 4f, Below(0.4f));
            Assert.AreEqual(CreatureState.Stalk, brain.State, "La sigue, pero no cae dos veces seguidas sobre ella");
            Assert.AreEqual(3ul, brain.Spared);
            Assert.Greater(Drop(8), 0f, "Sobre otra persona sí");
        }

        [Test]
        public void TheRespiteHasAnEndSoPlayingAloneStillWorks()
        {
            Drop(3);
            brain.OnStrikeResolved(true);
            Run(d.SpareSeconds + 1f, default);
            Assert.IsNull(brain.Spared);
            Assert.Greater(Drop(3), 0f);
        }

        [Test]
        public void DirectLightDrivesItAwayEvenAboutToDrop()
        {
            Run(0.3f, Below(5f));
            Assert.AreEqual(CreatureState.Stalk, brain.State);
            // Usuario, 2026-12-15: al primer haz se escabulle a otro trozo de techo y sigue acechando…
            Vector3 before = brain.Goal;
            Run(d.DodgeLightSeconds + 0.05f, Below(5f, lit: true));
            Assert.AreEqual(CreatureState.Stalk, brain.State, "Primero se aparta de la luz");
            Assert.AreEqual(CreatureAction.Screech, brain.TakeAction());
            Assert.Greater(Vector3.Distance(before, brain.Goal), 1f, "A otro sitio del techo");
            // …y si la siguen alumbrando, huye.
            Run(d.LightSeconds + 0.1f, Below(5f, lit: true));
            Assert.AreEqual(CreatureState.Retreat, brain.State);
            Assert.AreEqual(CreatureAction.Screech, brain.TakeAction());

            Run(d.RetreatSeconds + 1f, default);
            for (float t = 0f; t < 30f && brain.State != CreatureState.Pounce; t += Dt) brain.Tick(Dt, Below(0.4f));
            brain.TakeAction();
            Run(d.LightSecondsCoiled + 0.1f, Below(0.4f, lit: true));
            Assert.AreEqual(CreatureState.Retreat, brain.State);
        }

        [Test]
        public void ItDropsWhereYouWereHeading()
        {
            for (float t = 0f; t < 30f && brain.State != CreatureState.Pounce; t += Dt) brain.Tick(Dt, Below(0.4f));
            brain.TakeAction();
            float x = 0f;
            while (brain.TakeAction() != CreatureAction.Leap && brain.SecondsInState < 5f)
            {
                x += 2f * Dt;
                brain.Tick(Dt, new Percepts { Self = new Vector3(x, 0, 0), SeesPrey = true, Certain = true, PreyId = 3, PreyPosition = new Vector3(x, 0, 0), PreyDistance = 0f });
            }
            Assert.Greater(brain.Goal.x - x, 0.3f, "Calcula por delante");
            Assert.LessOrEqual(brain.Goal.x - x, d.MaxLead + 0.01f);
        }

        [Test]
        public void ItDoesNotKnowHideouts() => Assert.Zero(d.HideoutMemorySeconds);
    }
}
