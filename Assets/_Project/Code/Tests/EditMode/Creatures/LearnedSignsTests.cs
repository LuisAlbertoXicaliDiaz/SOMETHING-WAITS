using NUnit.Framework;
using SomethingWaits.Creatures.Core;
using SomethingWaits.Creatures.Observer;
using SomethingWaits.Creatures.Tracker;
using SomethingWaits.World;
using UnityEngine;

namespace SomethingWaits.Tests.EditMode.Creatures
{
    /// <summary>Lo que aprenden se nota: arañan los escondites que conocen, dejan huellas al emboscar y saben qué es una linterna.</summary>
    public class LearnedSignsTests
    {
        private const float Dt = 0.1f;
        private static readonly Vector3[] Rooms = { new(0, 0, 0), new(12, 0, 0), new(0, 0, 16) };
        private static readonly Vector3 Spot = new(5, 0, 0);
        private CreatureDefinition d;

        [TearDown] public void TearDown() => Object.DestroyImmediate(d);

        private TrackerBrain Tracker()
        {
            var t = ScriptableObject.CreateInstance<TrackerDefinition>();
            d = t;
            var brain = new TrackerBrain(t, new CreatureHabitat(Rooms, new[] { Spot }), 7);
            brain.Tick(Dt, default);
            return brain;
        }

        private static void Run(CreatureBrain brain, float seconds, Percepts p)
        {
            for (float t = 0f; t < seconds - 0.001f; t += Dt) brain.Tick(Dt, p);
        }

        private static Percepts Seen(float distance, bool lit = false, bool dark = false) => new()
        {
            SeesPrey = true, Certain = true, PreyId = 3, PreyPosition = new Vector3(0, 0, distance), PreyDistance = distance, InLight = lit, PreyInDark = dark,
        };

        /// <summary>Tres destellos separados, sin que vea a nadie.</summary>
        private static void TeachTheTorch(PreyPatterns mind)
        {
            for (int i = 0; i < 3; i++)
            {
                for (float t = 0f; t < 1f; t += Dt) mind.Observe(Dt, new Percepts { InLight = true });
                for (float t = 0f; t < 5f; t += Dt) mind.Observe(Dt, default);
            }
        }

        [Test]
        public void TheTorchIsLearnedFromRepeatingItAndForgotten()
        {
            var mind = new PreyPatterns(PatternSettings.Default, new CreatureHabitat(Rooms), 1);
            for (float t = 0f; t < 30f; t += Dt) mind.Observe(Dt, new Percepts { InLight = true });
            Assert.IsFalse(mind.KnowsTheTorch, "Un solo encuentro largo no es una costumbre");
            TeachTheTorch(mind);
            Assert.IsTrue(mind.KnowsTheTorch);
            for (float t = 0f; t < 240f; t += Dt) mind.Observe(Dt, default);
            Assert.IsFalse(mind.KnowsTheTorch, "Si dejan de hacerlo, se le olvida");
            TeachTheTorch(mind);
            mind.Reset();
            Assert.IsFalse(mind.KnowsTheTorch, "D-10");
        }

        [Test]
        public void TheTrackerStepsOutOfTheBeamOnceItKnowsIt()
        {
            var brain = Tracker();
            TeachTheTorch(brain.Patterns);
            brain.Tick(Dt, Seen(12f, lit: true));
            Assert.AreEqual(CreatureState.Stalk, brain.State);
            Assert.IsTrue(brain.IsSteppingAside);
            Assert.AreNotEqual(CreatureAction.Screech, brain.TakeAction());
            Assert.Greater(Mathf.Abs(brain.Goal.x), 3f, "Hacia un lado, no de frente");
            Run(brain, 2.4f, Seen(12f, dark: true));
            Assert.AreEqual(CreatureState.Stalk, brain.State);
            Assert.IsFalse(brain.IsSteppingAside, "Fuera del haz vuelve a acercarse");
            brain.Tick(Dt, Seen(11f, lit: true));
            Assert.AreEqual(CreatureState.Alert, brain.State, "Solo se aparta una vez: alumbrarla sigue delatándola");
        }

        [Test]
        public void UpCloseTheTorchStillGivesTheTrackerAway()
        {
            var brain = Tracker();
            TeachTheTorch(brain.Patterns);
            brain.Tick(Dt, Seen(4f, lit: true));
            Assert.AreEqual(CreatureState.Alert, brain.State);
        }

        [Test]
        public void TheWatcherWaitsAtTheEdgeOfTheLightAndComesWhenItGoesOut()
        {
            var w = ScriptableObject.CreateInstance<ObserverDefinition>();
            d = w;
            var brain = new ObserverBrain(w, new CreatureHabitat(Rooms), 7);
            brain.Tick(Dt, default);
            Run(brain, 0.5f, Seen(10f));
            Assert.Greater(brain.Speed, 0f, "Sin haber aprendido, se acerca");
            TeachTheTorch(brain.Patterns);
            Run(brain, 3f, Seen(10f));
            Assert.IsTrue(brain.IsWaitingForTheDark);
            Assert.Zero(brain.Speed);
            brain.Tick(Dt, Seen(10f, dark: true));
            Assert.IsFalse(brain.IsWaitingForTheDark);
            Assert.Greater(brain.Speed, 0f, "Han apagado la linterna");
        }

        [Test]
        public void TheWatcherDoesNotWaitForever()
        {
            var w = ScriptableObject.CreateInstance<ObserverDefinition>();
            d = w;
            var brain = new ObserverBrain(w, new CreatureHabitat(Rooms), 7);
            brain.Tick(Dt, default);
            Run(brain, 0.5f, Seen(10f));
            TeachTheTorch(brain.Patterns);
            Run(brain, 15f, Seen(10f));
            Assert.IsFalse(brain.IsWaitingForTheDark);
            Assert.Greater(brain.Speed, 0f, "Da la vuelta");
        }

        /// <summary>Ronda andando de verdad hacia donde quiere ir; devuelve si ha arañado.</summary>
        private static bool Walk(CreatureBrain brain, float seconds, ref Vector3 at, Percepts extra = default)
        {
            for (float t = 0f; t < seconds; t += Dt)
            {
                at = Vector3.MoveTowards(at, brain.Goal, brain.Speed * Dt);
                extra.Self = at;
                extra.Arrived = (at - brain.Goal).sqrMagnitude < 0.25f;
                brain.Tick(Dt, extra);
                if (brain.TakeAction() == CreatureAction.Scratch) return true;
            }
            return false;
        }

        [Test]
        public void ItScratchesTheHideoutItKnowsOnce()
        {
            var brain = Tracker();
            Vector3 at = Vector3.zero;
            Assert.IsFalse(Walk(brain, 60f, ref at), "Sin haber visto a nadie esconderse, no araña nada");
            brain.Patterns.NoteHidden(Spot);
            brain.Patterns.NoteHidden(Spot);
            Assert.IsTrue(Walk(brain, 60f, ref at));
            Assert.IsTrue(brain.IsScratching);
            Assert.Less(Vector3.Distance(at, Spot), 1.2f);
            Assert.AreEqual(CreatureState.Roam, brain.State, "Es un aviso, no un ataque");
            Assert.IsTrue(brain.Patterns.IsMarked(Spot));
            Assert.IsFalse(Walk(brain, 120f, ref at), "Una vez por escondite");
            Assert.IsFalse(brain.IsScratching, "Sigue su ronda");
        }

        [Test]
        public void ANoiseInterruptsIt()
        {
            var brain = Tracker();
            Vector3 at = Vector3.zero;
            brain.Patterns.NoteHidden(Spot);
            brain.Patterns.NoteHidden(Spot);
            Assert.IsTrue(Walk(brain, 80f, ref at));
            brain.Tick(Dt, new Percepts { Self = at, Heard = true, NoisePosition = new Vector3(0, 0, 9), NoiseLoudness = 14f });
            Assert.IsFalse(brain.IsScratching);
            Assert.AreEqual(CreatureState.Investigate, brain.State);
        }

        [Test]
        public void LyingInWaitIsKnownOnlyWhileTheAmbushLasts()
        {
            var mind = new PreyPatterns(PatternSettings.Default, new CreatureHabitat(Rooms), 3);
            bool waited = false;
            for (int i = 0; i < 40 && !waited; i++)
            {
                for (float t = 0f; t < 6f; t += Dt) mind.Observe(Dt, new Percepts { SeesPrey = true, PreyId = 1, PreyPosition = Rooms[1] });
                waited = mind.Choose(Rooms[0], 5f, out var where) == HuntTactic.Ambush;
                Assert.AreEqual(waited, mind.IsLyingInWait);
                if (waited) Assert.AreEqual(where, mind.AmbushAt);
            }
            Assert.IsTrue(waited);
            for (float t = 0f; t < PatternSettings.Default.TacticSeconds + 1f; t += Dt) mind.Observe(Dt, default);
            Assert.IsFalse(mind.IsLyingInWait);
        }
    }
}
