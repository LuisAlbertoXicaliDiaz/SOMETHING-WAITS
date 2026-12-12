using NUnit.Framework;
using SomethingWaits.Creatures.Core;
using SomethingWaits.Creatures.Tracker;
using UnityEngine;

namespace SomethingWaits.Tests.EditMode.Creatures
{
    /// <summary>Decisiones del Rastreador, sin escena: percepciones a mano y tiempo simulado.</summary>
    public class TrackerBrainTests
    {
        private const float Dt = 0.1f;
        private static readonly Vector3[] Territory = { new(0, 0, 0), new(10, 0, 0), new(0, 0, 20), new(-15, 0, 5) };

        private TrackerDefinition d;
        private TrackerBrain brain;

        [SetUp]
        public void SetUp()
        {
            d = ScriptableObject.CreateInstance<TrackerDefinition>();
            brain = new TrackerBrain(d, Territory, 7);
            brain.Tick(Dt, default);
        }

        [TearDown] public void TearDown() => Object.DestroyImmediate(d);

        private void Run(float seconds, Percepts p)
        {
            for (float t = 0f; t < seconds - 0.001f; t += Dt) brain.Tick(Dt, p);
        }

        private static Percepts Seen(float distance, bool certain = true) => new()
        {
            SeesPrey = true, Certain = certain, PreyId = 3, PreyPosition = new Vector3(0, 0, distance), PreyDistance = distance,
        };

        [Test]
        public void RoamsBetweenPlacesWithPauses()
        {
            Assert.AreEqual(CreatureState.Roam, brain.State);
            Vector3 first = brain.Goal;
            Assert.AreEqual(d.RoamSpeed, brain.Speed);
            brain.Tick(Dt, new Percepts { Arrived = true });
            Assert.Zero(brain.Speed, "Se detiene al llegar");
            Run(d.RoamPause.y + 0.5f, new Percepts { Arrived = true });
            Assert.AreNotEqual(first, brain.Goal);
        }

        [Test]
        public void SameSeedMakesTheSameDecisions()
        {
            var twin = new TrackerBrain(d, Territory, 7);
            twin.Tick(Dt, default);
            for (int i = 0; i < 400; i++)
            {
                var p = new Percepts { Arrived = i % 9 == 0 };
                brain.Tick(Dt, p);
                twin.Tick(Dt, p);
                Assert.AreEqual(brain.Goal, twin.Goal);
            }
        }

        [Test]
        public void ANoiseIsInvestigatedWhereItHappened()
        {
            var at = new Vector3(4, 0, 4);
            brain.Tick(Dt, new Percepts { Heard = true, NoisePosition = at, NoiseLoudness = 12f });
            Assert.AreEqual(CreatureState.Investigate, brain.State);
            Assert.AreEqual(at, brain.Goal);
            brain.Tick(Dt, new Percepts { Arrived = true });
            Assert.AreEqual(CreatureState.Search, brain.State);
            Run(d.SearchSeconds + 0.5f, default);
            Assert.AreEqual(CreatureState.Roam, brain.State, "Sin más pistas vuelve a rondar");
        }

        [Test]
        public void ATrailIsFollowedMarkByMark()
        {
            brain.Tick(Dt, new Percepts { SmellsTrail = true, TrailScent = 5, TrailTime = 10, TrailPosition = new Vector3(0, 0, 3) });
            Assert.AreEqual(CreatureState.Track, brain.State);
            Assert.AreEqual(5ul, brain.TrailScent);
            brain.Tick(Dt, new Percepts { Self = new Vector3(0, 0, 2.5f), SmellsTrail = true, TrailScent = 5, TrailTime = 10, TrailPosition = new Vector3(0, 0, 3) });
            Assert.AreEqual(10, brain.TrailCursor, "Marca alcanzada: busca la siguiente");
            brain.Tick(Dt, new Percepts { Self = new Vector3(0, 0, 2.5f), SmellsTrail = true, TrailScent = 5, TrailTime = 11, TrailPosition = new Vector3(0, 0, 5) });
            Assert.AreEqual(new Vector3(0, 0, 5), brain.Goal);
            Run(d.TrackGiveUpSeconds + 0.2f, default);
            Assert.AreEqual(CreatureState.Search, brain.State, "Sin marcas nuevas (agua) pierde el rastro");
            Assert.AreEqual(10, brain.TrailCursor, "No vuelve a recorrer lo ya olido");
        }

        [Test]
        public void WarnsBeforeChasing()
        {
            brain.Tick(Dt, Seen(8f));
            Assert.AreEqual(CreatureState.Alert, brain.State);
            Assert.AreEqual(CreatureAction.Screech, brain.TakeAction());
            Assert.Zero(brain.Speed);
            Run(d.AlertSeconds - 0.2f, Seen(8f));
            Assert.AreEqual(CreatureState.Alert, brain.State, "El aviso da tiempo a reaccionar");
            Run(0.4f, Seen(8f));
            Assert.AreEqual(CreatureState.Chase, brain.State);
            Assert.AreEqual(d.ChaseSpeed, brain.Speed);
        }

        [Test]
        public void AGlimpseIsCheckedWithoutChasing()
        {
            brain.Tick(Dt, Seen(10f, certain: false));
            Assert.AreEqual(CreatureState.Investigate, brain.State);
            Assert.AreEqual(CreatureAction.None, brain.TakeAction());
        }

        [Test]
        public void AttacksInReachAndRetreatsAfterDowning()
        {
            Chase();
            brain.Tick(Dt, Seen(1.2f));
            Assert.AreEqual(CreatureState.Attack, brain.State);
            Assert.AreEqual(CreatureAction.WindUp, brain.TakeAction());
            Run(d.WindUpSeconds + 0.1f, Seen(1.2f));
            Assert.AreEqual(CreatureAction.Strike, brain.TakeAction());
            brain.OnStrikeResolved(true);
            Assert.AreEqual(CreatureState.Retreat, brain.State);
            brain.Tick(Dt, Seen(2f));
            Assert.AreEqual(CreatureState.Retreat, brain.State, "No remata ni encadena otra presa");
            Run(d.RetreatSeconds + 0.2f, default);
            Assert.AreEqual(CreatureState.Roam, brain.State);
        }

        [Test]
        public void AMissLetsThePreyGetAwayForAMoment()
        {
            Chase();
            brain.Tick(Dt, Seen(1.2f));
            Run(d.WindUpSeconds + 0.1f, Seen(3f));
            brain.TakeAction();
            brain.OnStrikeResolved(false);
            Assert.AreEqual(CreatureState.Recover, brain.State);
            Assert.Zero(brain.Speed);
            Run(d.RecoverSeconds + 0.1f, Seen(5f));
            Assert.AreEqual(CreatureState.Chase, brain.State);
        }

        [Test]
        public void LosingSightFollowsTheTrailOrSearches()
        {
            Chase();
            Run(d.LoseSightSeconds + 0.1f, new Percepts { SmellsTrail = true, TrailScent = 3, TrailTime = 1, TrailPosition = Vector3.right });
            Assert.AreEqual(CreatureState.Track, brain.State);
            Chase();
            Run(d.LoseSightSeconds + 0.1f, new Percepts { Arrived = true });
            Assert.AreEqual(CreatureState.Search, brain.State);
        }

        private void Chase()
        {
            brain.Tick(Dt, Seen(8f));
            Run(d.AlertSeconds + 0.2f, Seen(8f));
            Assert.AreEqual(CreatureState.Chase, brain.State);
            brain.TakeAction();
        }
    }
}
