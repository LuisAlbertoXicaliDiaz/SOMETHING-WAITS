using NUnit.Framework;
using SomethingWaits.Creatures.Core;
using SomethingWaits.Creatures.Goat;
using SomethingWaits.Creatures.Swine;
using SomethingWaits.Creatures.Guest;
using SomethingWaits.Creatures.Tracker;
using SomethingWaits.World;
using UnityEngine;

namespace SomethingWaits.Tests.EditMode.Creatures
{
    /// <summary>Con una pista, dar con quien se esconde es una probabilidad de la dificultad; la luz sigue siendo segura.</summary>
    public class HideoutOddsTests
    {
        private const float Dt = 0.1f, Tolerance = 0.06f;
        private const int Seeds = 800;
        private static readonly Vector3[] Rooms = { new(0, 0, 0), new(12, 0, 0), new(0, 0, 25) };
        private static readonly Vector3 Spot = new(0, 0, 7);

        private enum Kind { Guest, Goat, Tracker, Swine }

        private static MatchDifficultySettings.Level Level(MatchDifficulty difficulty) => MatchDifficultySettings.Default(difficulty);

        private static CreatureBrain Make(Kind kind, CreatureDefinition d, int seed, Vector3[] hideouts)
        {
            var habitat = new CreatureHabitat(Rooms, hideouts);
            return kind switch
            {
                Kind.Guest => new GuestBrain((GuestDefinition)d, habitat, seed),
                Kind.Swine => new SwineBrain((SwineDefinition)d, habitat, seed),
                Kind.Goat => new GoatBrain((GoatDefinition)d, habitat, seed),
                _ => new TrackerBrain((TrackerDefinition)d, habitat, seed),
            };
        }

        private static CreatureDefinition Definition(Kind kind) => kind switch
        {
            Kind.Guest => ScriptableObject.CreateInstance<GuestDefinition>(),
            Kind.Swine => ScriptableObject.CreateInstance<SwineDefinition>(),
            Kind.Goat => ScriptableObject.CreateInstance<GoatDefinition>(),
            _ => ScriptableObject.CreateInstance<TrackerDefinition>(),
        };

        /// <summary>Le da la pista propia de cada una: un ruido junto al mueble, o perder de vista a la presa cerca.</summary>
        private static void GiveClue(Kind kind, CreatureBrain brain)
        {
            if (kind != Kind.Tracker)
            {
                brain.Tick(Dt, new Percepts { Heard = true, NoisePosition = Spot + Vector3.right * 0.6f, NoiseLoudness = 14f });
                return;
            }
            var seen = new Percepts { SeesPrey = true, Certain = true, PreyId = 3, PreyPosition = new Vector3(0, 0, 8), PreyDistance = 8f };
            for (int i = 0; i < 30 && brain.State != CreatureState.Chase; i++) brain.Tick(Dt, seen);
            for (int i = 0; i < 50 && brain.State == CreatureState.Chase; i++) brain.Tick(Dt, new Percepts { Arrived = true, Self = seen.PreyPosition });
        }

        /// <summary>Deja que siga a lo suyo, con alguien escondido en el mueble, hasta que ataque o pase el tiempo.</summary>
        private static bool Finds(CreatureBrain brain, bool light = false)
        {
            for (float t = 0f; t < 45f; t += Dt)
            {
                bool there = (brain.Goal - Spot).sqrMagnitude < 1f;
                brain.Tick(Dt, new Percepts { Arrived = true, Self = brain.Goal, SmellsHidden = there, HiddenId = 3, HiddenShowsLight = there && light });
                if (brain.Unmasked == 3ul) return true;
            }
            return false;
        }

        private static float Rate(Kind kind, MatchDifficulty difficulty, bool repeated = false, bool light = false, bool clue = true)
        {
            var d = Definition(kind);
            int found = 0;
            for (int seed = 0; seed < Seeds; seed++)
            {
                var brain = Make(kind, d, seed, new[] { Spot });
                brain.SetDifficulty(Level(difficulty));
                if (difficulty == MatchDifficulty.Pesadilla) brain.StartAtFullStrength();
                brain.Tick(Dt, default);
                if (repeated)
                {
                    brain.Patterns.NoteHidden(Spot);
                    brain.Patterns.NoteHidden(Spot);
                }
                if (clue) GiveClue(kind, brain);
                if (Finds(brain, light)) found++;
            }
            Object.DestroyImmediate(d);
            return found / (float)Seeds;
        }

        [Test]
        public void TheOddsComeFromTheDifficulty()
        {
            Assert.AreEqual(0.15f, Level(MatchDifficulty.Facil).HideoutFindChance);
            Assert.AreEqual(0.25f, Level(MatchDifficulty.Normal).HideoutFindChance);
            Assert.AreEqual(0.35f, Level(MatchDifficulty.Dificil).HideoutFindChance);
            Assert.AreEqual(0.50f, Level(MatchDifficulty.Pesadilla).HideoutFindChance);
        }

        [Test]
        public void WithAClueTheyFindSometimesButNeverAlways(
            [Values("Guest", "Goat", "Tracker", "Swine")] string who,
            [Values(MatchDifficulty.Facil, MatchDifficulty.Normal, MatchDifficulty.Dificil, MatchDifficulty.Pesadilla)] MatchDifficulty difficulty)
        {
            var kind = (Kind)System.Enum.Parse(typeof(Kind), who);
            float expected = Level(difficulty).HideoutFindChance;
            // En Fácil el Rastreador, con una sola huida, ya supera el tope: también se queda en él.
            Assert.AreEqual(expected, Rate(kind, difficulty), Tolerance);
        }

        [Test]
        public void RepeatingAHideoutAddsABitButIsNeverSure([Values("Guest", "Goat", "Tracker", "Swine")] string who)
        {
            var kind = (Kind)System.Enum.Parse(typeof(Kind), who);
            Assert.AreEqual(0.35f, Rate(kind, MatchDifficulty.Normal, repeated: true), Tolerance);
            Assert.AreEqual(0.60f, Rate(kind, MatchDifficulty.Pesadilla, repeated: true), Tolerance);
        }

        [Test]
        public void LightInsideAlwaysGivesAway([Values("Guest", "Goat", "Tracker", "Swine")] string who)
        {
            var kind = (Kind)System.Enum.Parse(typeof(Kind), who);
            Assert.AreEqual(1f, Rate(kind, MatchDifficulty.Facil, light: true));
        }

        [Test]
        public void WithoutAnyClueTheyNeverFind([Values("Guest", "Goat", "Swine")] string who)
        {
            var kind = (Kind)System.Enum.Parse(typeof(Kind), who);
            Assert.Zero(Rate(kind, MatchDifficulty.Pesadilla, clue: false));
        }

        [TestCase(MatchDifficulty.Facil, 1)]
        [TestCase(MatchDifficulty.Normal, 1)]
        [TestCase(MatchDifficulty.Dificil, 2)]
        [TestCase(MatchDifficulty.Pesadilla, 2)]
        public void TheTrackerSearchesAsManyHideoutsAsTheDifficultySays(MatchDifficulty difficulty, int expected)
        {
            var d = Definition(Kind.Tracker);
            var brain = Make(Kind.Tracker, d, 7, new[] { Spot, new Vector3(2, 0, 8), new Vector3(-2, 0, 8), new Vector3(0, 0, 10) });
            brain.SetDifficulty(Level(difficulty));
            if (difficulty == MatchDifficulty.Pesadilla) brain.StartAtFullStrength();
            brain.Tick(Dt, default);
            GiveClue(Kind.Tracker, brain);
            int searched = 0;
            bool inspecting = false;
            Vector3 last = default;
            for (float t = 0f; t < 45f && brain.State != CreatureState.Roam; t += Dt)
            {
                brain.Tick(Dt, new Percepts { Arrived = true, Self = brain.Goal });
                bool now = brain.State == CreatureState.Inspect;
                if (now && (!inspecting || brain.Goal != last)) searched++;
                inspecting = now;
                last = brain.Goal;
            }
            Object.DestroyImmediate(d);
            Assert.AreEqual(expected, searched);
        }
    }
}
