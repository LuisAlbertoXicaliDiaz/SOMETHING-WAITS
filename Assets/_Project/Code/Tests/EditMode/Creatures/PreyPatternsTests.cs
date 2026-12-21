using NUnit.Framework;
using SomethingWaits.Creatures.Core;
using SomethingWaits.Creatures.Goat;
using SomethingWaits.Creatures.Guest;
using SomethingWaits.Creatures.Tracker;
using UnityEngine;

namespace SomethingWaits.Tests.EditMode.Creatures
{
    /// <summary>Lo que las criaturas aprenden de los jugadores durante una partida.</summary>
    public class PreyPatternsTests
    {
        private const float Dt = 0.1f;
        // Un pasillo: A — B — C, y otra sala D al lado de A.
        private static readonly Vector3[] Rooms = { new(0, 0, 0), new(0, 0, 10), new(0, 0, 20), new(12, 0, 0) };
        private static readonly Vector3[] Hideouts = { new(3, 0, 10), new(12, 0, 4) };
        private PreyPatterns mind;

        [SetUp] public void SetUp() => mind = New(5);

        private static PreyPatterns New(int seed) => new(PatternSettings.Default, new CreatureHabitat(Rooms, Hideouts), seed);

        private static Percepts Seen(Vector3 at) => new() { SeesPrey = true, Certain = true, PreyId = 1, PreyPosition = at, PreyDistance = 5f };

        private static void Blind(PreyPatterns m, float seconds) { for (float t = 0f; t < seconds; t += Dt) m.Observe(Dt, default); }

        private static void Flee(PreyPatterns m, Vector3 from, Vector3 to)
        {
            for (float k = 0f; k <= 1f; k += 0.05f) m.Observe(Dt, Seen(Vector3.Lerp(from, to, k)));
            Blind(m, 16f);
        }

        [Test]
        public void StartsKnowingNothing()
        {
            Assert.Zero(mind.Interest(Rooms[0]));
            Assert.Zero(mind.DodgeSide);
            Assert.IsFalse(mind.TryPredict(Rooms[0], out _));
            Assert.AreEqual(HuntTactic.Habit, mind.Choose(Rooms[0], 20f, out _), "La primera vez hace lo de siempre");
        }

        [Test]
        public void LearnsWhereTheyRunAfterSeeingItTwice()
        {
            Flee(mind, Rooms[0], Rooms[1]);
            Assert.IsFalse(mind.TryPredict(Rooms[0], out _), "Una vez no es una costumbre");
            Flee(mind, Rooms[0], Rooms[1]);
            Assert.IsTrue(mind.TryPredict(Rooms[0], out var next));
            Assert.AreEqual(Rooms[1], next);
        }

        [Test]
        public void ChangingRouteFoolsItAgain()
        {
            for (int i = 0; i < 2; i++) Flee(mind, Rooms[0], Rooms[1]);
            for (int i = 0; i < 3; i++) Flee(mind, Rooms[0], Rooms[3]);
            Assert.IsTrue(mind.TryPredict(Rooms[0], out var next));
            Assert.AreEqual(Rooms[3], next, "Aprende la ruta nueva");
        }

        [Test]
        public void TwoPeopleAreNotOneEscape()
        {
            for (int i = 0; i < 6; i++)
            {
                mind.Observe(Dt, Seen(Rooms[0]));
                var other = Seen(Rooms[1]);
                other.PreyId = 2;
                mind.Observe(Dt, other);
            }
            Assert.IsFalse(mind.TryPredict(Rooms[0], out _));
        }

        [Test]
        public void RemembersTheHideoutTheyUse()
        {
            Assert.IsFalse(mind.Suspects(Hideouts[0]));
            mind.NoteHidden(Hideouts[0]);
            Assert.IsFalse(mind.Suspects(Hideouts[0]), "Repetir una vez aún vale");
            mind.NoteHidden(Hideouts[0]);
            Assert.IsTrue(mind.Suspects(Hideouts[0]));
            Assert.IsTrue(mind.TryFavouriteHideout(Rooms[1], 10f, out var spot));
            Assert.AreEqual(Hideouts[0], spot);
            mind.NoteEmpty(Hideouts[0]);
            mind.NoteEmpty(Hideouts[0]);
            Assert.IsFalse(mind.Suspects(Hideouts[0]), "Si lo encuentra vacío, deja de sospechar");
        }

        [Test]
        public void ForgetsTheHideoutOverTime()
        {
            mind.NoteHidden(Hideouts[0]);
            mind.NoteHidden(Hideouts[0]);
            Assert.IsTrue(mind.Suspects(Hideouts[0]));
            Blind(mind, mind.Settings.ForgetHalfLife);
            Assert.IsFalse(mind.Suspects(Hideouts[0]));
        }

        [Test]
        public void PatrolsWhereItNoticesThemAndForgets()
        {
            for (float t = 0f; t < 10f; t += Dt) mind.Observe(Dt, Seen(Rooms[2]));
            Assert.Greater(mind.RoamBonus(Rooms[2]), mind.RoamBonus(Rooms[0]) + 20f);
            Blind(mind, 900f);
            Assert.Less(mind.Interest(Rooms[2]), 0.3f);
        }

        /// <summary>Con una táctica que siempre acierta y otra que siempre falla, acaba usando la buena. En la mayoría de las partidas, no en una afortunada.</summary>
        [Test]
        public void KeepsTheTacticThatWorks()
        {
            int good = 0, total = 0;
            for (int seed = 0; seed < 20; seed++)
            {
                var m = New(seed);
                for (int i = 0; i < 3; i++) Flee(m, Rooms[0], Rooms[1]);
                for (int round = 0; round < 14; round++)
                {
                    var tactic = m.Choose(Rooms[0], 0f, out _);
                    if (tactic == HuntTactic.CutOff) m.Observe(Dt, Seen(Rooms[1]));
                    else Blind(m, PatternSettings.Default.TacticSeconds + 1f);
                    if (round < 7) continue;
                    total++;
                    if (tactic == HuntTactic.CutOff) good++;
                }
            }
            Assert.Greater(good / (float)total, 0.65f, $"{good} de {total}");
        }

        [Test]
        public void LearnsTheSideTheyDodge()
        {
            mind.NoteDodge(1.2f);
            Assert.Zero(mind.DodgeSide, "Una vez puede ser casualidad");
            mind.NoteDodge(1.2f);
            mind.NoteDodge(1.2f);
            Assert.Greater(mind.DodgeSide, 0.9f);
            mind.NoteDodge(-1.2f);
            mind.NoteDodge(-1.2f);
            Assert.Less(mind.DodgeSide, 0.3f, "Cambiar de lado la engaña");
        }

        /// <summary>De principio a fin con un cerebro real: tras varias esquivas al mismo lado, la embestida va hacia ese lado.</summary>
        [Test]
        public void TheGoatAimsWhereTheyAlwaysStep()
        {
            var d = ScriptableObject.CreateInstance<GoatDefinition>();
            var brain = new GoatBrain(d, new CreatureHabitat(Rooms, Hideouts), 3);
            float first = float.NaN, last = 0f;
            for (int charge = 0; charge < 5; charge++)
            {
                float end = 0f;
                while (brain.State != CreatureState.Pounce && end < 60f) { brain.Tick(0.05f, Seen(new Vector3(0, 0, 5))); end += 0.05f; }
                Assert.AreEqual(CreatureState.Pounce, brain.State);
                last = brain.Rush.Value.x;
                if (float.IsNaN(first)) first = last;
                for (float t = 0f; t < 6f && brain.State == CreatureState.Pounce; t += 0.05f) brain.Tick(0.05f, Seen(new Vector3(1.6f, 0, 5)));
            }
            Object.DestroyImmediate(d);
            Assert.AreEqual(0f, first, 0.01f, "La primera va recta");
            Assert.Greater(last, 0.05f, "Ya sabe hacia dónde se apartan");
        }

        [Test]
        public void ANewMatchStartsFromZero()
        {
            var d = ScriptableObject.CreateInstance<TrackerDefinition>();
            var habitat = new CreatureHabitat(Rooms, Hideouts);
            var old = new TrackerBrain(d, habitat, 3);
            for (int i = 0; i < 50; i++) old.Tick(Dt, Seen(Rooms[1]));
            Assert.Greater(old.Patterns.Interest(Rooms[1]), 0f);
            Assert.Zero(new TrackerBrain(d, habitat, 3).Patterns.Interest(Rooms[1]), "D-10: nada pasa a la siguiente partida");
            Object.DestroyImmediate(d);
        }

        [Test]
        public void GammaHandlesExtremeRandomValuesWithoutNaN()
        {
            float atZero = PreyPatterns.Gamma(1f, () => 0.0);
            float atOne = PreyPatterns.Gamma(1f, () => 1.0);
            float nearOne = PreyPatterns.Gamma(2.5f, () => 1.0 - 1e-16);
            Assert.IsFalse(float.IsNaN(atZero) || float.IsInfinity(atZero));
            Assert.IsFalse(float.IsNaN(atOne) || float.IsInfinity(atOne));
            Assert.IsFalse(float.IsNaN(nearOne) || float.IsInfinity(nearOne));
            Assert.Greater(atZero, 0f);
            Assert.Greater(atOne, 0f);
            Assert.Greater(nearOne, 0f);
        }

        [Test]
        public void ResetAdaptationAlsoResetsPatterns()
        {
            var d = ScriptableObject.CreateInstance<TrackerDefinition>();
            var habitat = new CreatureHabitat(Rooms, Hideouts);
            var brain = new TrackerBrain(d, habitat, 3);
            for (int i = 0; i < 50; i++) brain.Tick(Dt, Seen(Rooms[1]));
            Assert.Greater(brain.Patterns.Interest(Rooms[1]), 0f);
            brain.ResetAdaptation();
            Assert.Zero(brain.Patterns.Interest(Rooms[1]), "ResetAdaptation debe reiniciar también Patterns");
            Assert.Zero(brain.Patterns.Escapes);
            Object.DestroyImmediate(d);
        }

        [Test]
        public void LandedStrikeDoesNotRegisterAsDodge()
        {
            var d = ScriptableObject.CreateInstance<GuestDefinition>();
            var habitat = new CreatureHabitat(Rooms, Hideouts);
            var brain = new GuestBrain(d, habitat, 7);
            for (int attempt = 0; attempt < 3; attempt++)
            {
                // Acercar a la presa para que entre en Attack y suelte Strike
                float t = 0f;
                while (brain.State != CreatureState.Attack && t < 20f)
                {
                    brain.Tick(0.05f, new Percepts { SeesPrey = true, Certain = true, PreyId = 1, Self = Vector3.zero, PreyPosition = new Vector3(0, 0, 1.0f), PreyDistance = 1.0f });
                    t += 0.05f;
                }
                Assert.AreEqual(CreatureState.Attack, brain.State);
                while (brain.State == CreatureState.Attack && t < 30f)
                {
                    // La presa se mueve un poco hacia la derecha, pero el golpe acierta
                    brain.Tick(0.05f, new Percepts { SeesPrey = true, Certain = true, PreyId = 1, Self = Vector3.zero, PreyPosition = new Vector3(0.9f, 0, 1.0f), PreyDistance = 1.3f });
                    t += 0.05f;
                }
                Assert.AreEqual(CreatureAction.Strike, brain.TakeAction());
                brain.OnStrikeResolved(true);
                // Dejar que salga de Recover/Retreat
                for (int i = 0; i < 120; i++) brain.Tick(0.1f, default);
            }
            Assert.AreEqual(0f, brain.Patterns.DodgeSide, 0.001f, "Un golpe acertado no debe contarse como esquiva");
            Object.DestroyImmediate(d);
        }

        [Test]
        public void OnStunnedExitsAttackAndPounceToSafeRecover()
        {
            var d = ScriptableObject.CreateInstance<GoatDefinition>();
            var habitat = new CreatureHabitat(Rooms, Hideouts);
            var brain = new GoatBrain(d, habitat, 1);
            float t = 0f;
            while (brain.State != CreatureState.Pounce && t < 60f)
            {
                brain.Tick(0.05f, Seen(new Vector3(0, 0, 5)));
                t += 0.05f;
            }
            Assert.AreEqual(CreatureState.Pounce, brain.State);
            brain.OnStunned();
            Assert.AreEqual(CreatureState.Recover, brain.State);
            Assert.IsNull(brain.Rush);
            Assert.AreEqual(0f, brain.Speed);
            Assert.AreEqual(CreatureAction.None, brain.TakeAction());
            Object.DestroyImmediate(d);
        }

        [Test]
        public void HideoutTacticRespectsAdaptationCooldown()
        {
            var d = ScriptableObject.CreateInstance<GuestDefinition>();
            var habitat = new CreatureHabitat(Rooms, Hideouts);
            var brain = new GuestBrain(d, habitat, 11);
            // Enseñar a Patterns que Hideouts[0] es muy usado
            brain.Patterns.NoteHidden(Hideouts[0]);
            brain.Patterns.NoteHidden(Hideouts[0]);
            brain.Patterns.NoteHidden(Hideouts[0]);
            // Poner Hideouts[0] en enfriamiento en Adaptation
            brain.Adaptation.MarkHideoutInspected(Hideouts[0]);
            Assert.IsTrue(brain.Adaptation.IsHideoutOnCooldown(Hideouts[0]));
            // Perseguir cerca de Hideouts[0] y perder de vista
            for (int i = 0; i < 20; i++)
                brain.Tick(Dt, new Percepts { SeesPrey = true, Certain = true, PreyId = 1, Self = new Vector3(0, 0, 10), PreyPosition = new Vector3(2, 0, 10), PreyDistance = 2f });
            for (int i = 0; i < 40 && brain.State == CreatureState.Chase; i++)
                brain.Tick(Dt, new Percepts { Self = new Vector3(2, 0, 10) });
            Assert.AreNotEqual("recuerda dónde se esconden", brain.Reason, "No debe inspeccionar un escondite que está en enfriamiento");
            Object.DestroyImmediate(d);
        }
    }
}
