using NUnit.Framework;
using SomethingWaits.Creatures.Core;
using SomethingWaits.Creatures.Guest;
using UnityEngine;

namespace SomethingWaits.Tests.EditMode.Creatures
{
    /// <summary>Decisiones de El Huésped, sin escena.</summary>
    public class GuestBrainTests
    {
        private const float Dt = 0.1f;
        private static readonly Vector3[] Rooms = { new(0, 0, 0), new(10, 0, 0), new(0, 0, 12), new(-12, 0, 5), new(30, 0, 30), new(6, 0, 10) };
        private static readonly Vector3[] Hideouts = { new(8, 0, 8), new(4, 0, 2) };
        private GuestDefinition d;
        private GuestBrain brain;

        [SetUp]
        public void SetUp()
        {
            d = ScriptableObject.CreateInstance<GuestDefinition>();
            brain = new GuestBrain(d, new CreatureHabitat(Rooms, Hideouts), 7);
            brain.Tick(Dt, default);
        }

        [TearDown] public void TearDown() => Object.DestroyImmediate(d);

        private void Run(float seconds, Percepts p)
        {
            for (float t = 0f; t < seconds - 0.001f; t += Dt) brain.Tick(Dt, p);
        }

        private static Percepts Noise(Vector3 at) => new() { Heard = true, NoisePosition = at, NoiseLoudness = 10f };
        private static Percepts Seen(float distance) => new() { SeesPrey = true, Certain = true, PreyId = 3, PreyPosition = new Vector3(0, 0, distance), PreyDistance = distance };

        [Test]
        public void StopsToListenBeforeGoing()
        {
            var at = new Vector3(5, 0, 5);
            brain.Tick(Dt, Noise(at));
            Assert.AreEqual(CreatureState.Listen, brain.State);
            Assert.Zero(brain.Speed);
            Assert.AreEqual(at, brain.Facing);
            Run(d.ListenSeconds + 0.2f, default);
            Assert.AreEqual(CreatureState.Investigate, brain.State);
            Assert.AreEqual(at, brain.Goal);
        }

        [Test]
        public void AfterANoiseItSearchesSeveralPlacesAndGivesUp()
        {
            brain.Tick(Dt, Noise(new Vector3(5, 0, 5)));
            Run(d.ListenSeconds + 0.2f, default);
            brain.Tick(Dt, new Percepts { Arrived = true });
            Assert.That(brain.State, Is.EqualTo(CreatureState.Search).Or.EqualTo(CreatureState.Inspect));
            int places = 0;
            Vector3 last = Vector3.positiveInfinity;
            for (float t = 0f; t < 60f && brain.State != CreatureState.Roam; t += Dt)
            {
                if (brain.Goal != last) { places++; last = brain.Goal; }
                Assert.Less(Vector3.Distance(brain.Goal, new Vector3(5, 0, 5)), d.SearchRadius + 0.1f, "Busca por la zona, no en la otra punta");
                brain.Tick(Dt, new Percepts { Arrived = true, Self = brain.Goal });
            }
            Assert.AreEqual(CreatureState.Roam, brain.State);
            Assert.GreaterOrEqual(places, 3);
        }

        [Test]
        public void AHiddenPlayerIsFoundOnlyWithAClue()
        {
            // Sin pista: se planta delante, huele que hay alguien y aun así pasa de largo.
            brain.Tick(Dt, Noise(new Vector3(4, 0, 9)));
            Run(d.ListenSeconds + 0.2f, default);
            for (float t = 0f; t < 90f && brain.State != CreatureState.Roam; t += Dt)
            {
                brain.Tick(Dt, new Percepts { Arrived = true, Self = brain.Goal, SmellsHidden = true, HiddenId = 3 });
                Assert.AreNotEqual(CreatureState.Attack, brain.State, "No sabe que hay alguien");
            }
            Assert.IsFalse(brain.HasClue(Hideouts[0]));

            // Con un ruido justo al lado, lo abre y puede dar con él.
            var sure = SomethingWaits.World.MatchDifficultySettings.DefaultNormal;
            sure.HideoutFindChance = 1f; // la probabilidad se prueba en HideoutOddsTests
            brain.SetDifficulty(sure);
            brain.Tick(Dt, Noise(Hideouts[0] + Vector3.right * 0.8f));
            Assert.IsTrue(brain.HasClue(Hideouts[0]));
            bool found = false;
            for (float t = 0f; t < 30f && !found; t += Dt)
            {
                brain.Tick(Dt, new Percepts { Arrived = true, Self = brain.Goal, SmellsHidden = (brain.Goal - Hideouts[0]).magnitude < 1f, HiddenId = 3 });
                found = brain.State == CreatureState.Attack;
            }
            Assert.IsTrue(found);
            Assert.AreEqual(3ul, brain.Unmasked);
        }

        [Test]
        public void StaresFromAfarThenComesFasterTheLongerItSeesYou()
        {
            brain.Tick(Dt, Seen(8f));
            Assert.AreEqual(CreatureState.Stalk, brain.State);
            Assert.Zero(brain.Speed, "Primero solo mira");
            Run(d.StareSeconds + d.WarnSeconds + 0.4f, Seen(8f));
            Assert.AreEqual(CreatureState.Chase, brain.State);
            float first = brain.Speed;
            Run(d.AccelerateSeconds, Seen(6f));
            Assert.Greater(brain.Speed, first + 1.5f);
            Assert.Less(brain.Speed, 5.2f, "Corriendo se le puede dejar atrás");
        }

        [Test]
        public void LosingSightItCutsOffInsteadOfStandingWhereYouWere()
        {
            brain.Tick(Dt, Seen(3f));
            Run(d.WarnSeconds + 0.2f, Seen(3f));
            for (int i = 0; i < 20; i++)
                brain.Tick(Dt, new Percepts { SeesPrey = true, Certain = true, PreyId = 3, PreyPosition = new Vector3(0, 0, 3f + i * 0.3f), PreyDistance = 4f });
            Run(d.LoseSightSeconds + 0.2f, default);
            Assert.AreEqual(CreatureState.Search, brain.State);
            Assert.Greater(brain.Goal.z, 9f, "Va a donde cree que saldrá: " + brain.Goal);
        }

        [Test]
        public void AfterDowningSomeoneItLeaves()
        {
            brain.Tick(Dt, Seen(1f));
            Run(d.WarnSeconds + 0.2f, Seen(1f));
            Run(d.WindUpSeconds + 0.2f, Seen(1f));
            Assert.AreEqual(CreatureAction.Strike, brain.TakeAction());
            brain.OnStrikeResolved(true);
            Assert.AreEqual(CreatureState.Retreat, brain.State);
        }
    }
}
