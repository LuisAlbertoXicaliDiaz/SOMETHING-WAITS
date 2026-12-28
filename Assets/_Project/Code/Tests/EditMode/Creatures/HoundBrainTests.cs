using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SomethingWaits.Creatures.Core;
using SomethingWaits.Creatures.Hound;
using UnityEngine;
using Object = UnityEngine.Object;

namespace SomethingWaits.Tests.EditMode.Creatures
{
    /// <summary>Dogdi: acecha quieto, avisa con un ladrido, salta, persigue unos segundos y vuelve a lo oscuro (Docs/design/DOGDI.md).</summary>
    public class HoundBrainTests
    {
        private const float Dt = 0.02f;
        private const int Normal = 1;

        private sealed class House : IHoundHome
        {
            public readonly bool[] Dark = { true, true, true, true };
            public IReadOnlyList<Vector3> Dens { get; } = new[] { new Vector3(0, 0, 0), new Vector3(12, 0, 0), new Vector3(0, 0, 12), new Vector3(-12, 0, 0) };
            public bool IsDark(int den) => Dark[den];
            public Bounds Territory => new(Vector3.zero, new Vector3(60f, 10f, 60f));
            public Bounds Cell => new(new Vector3(22f, 1.5f, 22f), new Vector3(4f, 3f, 4f));
            public Vector3 CellDoor => new(22f, 0f, 20f);
            public Vector3 GuardPost => new(22f, 0f, 14f);
            public bool CellLooted { get; set; }
        }

        private HoundDefinition d;
        private House home;
        private HoundBrain brain;
        private Vector3 self;
        private readonly List<(float time, CreatureAction action)> done = new();
        private float clock;

        [SetUp]
        public void SetUp()
        {
            d = ScriptableObject.CreateInstance<HoundDefinition>();
            home = new House();
            Begin(Normal);
        }

        [TearDown] public void TearDown() => Object.DestroyImmediate(d);

        private void Begin(int difficulty, int seed = 5)
        {
            brain = new HoundBrain(d, home, difficulty, seed);
            self = Vector3.zero;
            done.Clear();
            clock = 0f;
        }

        /// <summary>Un instante: el cuerpo va donde dice el cerebro, sin paredes.</summary>
        private void Step(Percepts p)
        {
            p.Self = self;
            if (p.SeesPrey) p.PreyDistance = Vector3.Distance(self, p.PreyPosition);
            p.Arrived = Vector3.Distance(self, brain.Goal) < 0.7f;
            brain.Tick(Dt, p);
            clock += Dt;
            var a = brain.TakeAction();
            if (a != CreatureAction.None) done.Add((clock, a));
            if (a == CreatureAction.Strike) brain.OnStrikeResolved(Hits);
            if (brain.Rush is { } line) self += line.normalized * (brain.Speed * Dt);
            else self = Vector3.MoveTowards(self, brain.Goal, brain.Speed * Dt);
        }

        private bool Hits = true;

        private void Run(float seconds, Func<Percepts> what, Func<bool> until = null)
        {
            for (float t = 0f; t < seconds && (until == null || !until()); t += Dt) Step(what());
        }

        /// <summary>Una luz sin nadie a la vista: se vuelve a mirar y, si sigue, deja el rincón.</summary>
        private void DriveOut()
        {
            Run(1f, () => new Percepts { InLight = true, LightFrom = self + Vector3.forward * 6f }, () => brain.State == CreatureState.Retreat);
            Assert.AreEqual(CreatureState.Retreat, brain.State);
        }

        private Percepts Lit(float away = 5f) { var p = Ahead(away); p.InLight = true; return p; }

        private static Percepts Nobody() => default;
        private static Percepts At(Vector3 at, ulong who = 4) => new() { SeesPrey = true, Certain = true, PreyId = who, PreyPosition = at, PreyInDark = true };
        private Percepts Ahead(float away = 5f) => At(self + Vector3.forward * away);
        private int Count(CreatureAction a) => done.Count(x => x.action == a);
        private bool Attacking => brain.State is CreatureState.Alert or CreatureState.Pounce or CreatureState.Chase or CreatureState.Attack;

        [Test]
        public void DoesNotBarkAtSomeoneBehindAClosedDoor()
        {
            Percepts Through(bool closed) { var p = Ahead(5f); p.PreyBehindDoor = p.LaneBlocked = closed; return p; }
            Run(6f, () => Through(true));
            Assert.AreEqual(0, Count(CreatureAction.Screech), "No gasta el ataque contra una puerta");
            Assert.IsTrue(brain.EyesOpen, "Pero lo mira");
            Run(1f, () => Through(false), () => Count(CreatureAction.Screech) > 0);
            Assert.AreEqual(1, Count(CreatureAction.Screech), "En cuanto se abre, sí");
        }

        /// <summary>Hasta que persigue: ladra, salta y no acierta.</summary>
        private void MakeItChase()
        {
            Hits = false;
            Run(12f, () => Ahead(5f), () => brain.State == CreatureState.Chase);
            Assert.AreEqual(CreatureState.Chase, brain.State);
        }

        /// <summary>Alguien quieto a cinco metros: ladra, salta y lo alcanza.</summary>
        private void Bitten()
        {
            Vector3 prey = self + Vector3.forward * 5f;
            Run(6f, () => At(prey), () => Count(CreatureAction.Strike) > 0);
            Assert.AreEqual(1, Count(CreatureAction.Strike));
        }

        [Test]
        public void WaitsStillAndSilentWithItsEyesOpen()
        {
            Run(20f, Nobody);
            Assert.AreEqual(CreatureState.Stalk, brain.State);
            Assert.Zero(brain.Speed);
            Assert.IsTrue(brain.EyesOpen);
            Assert.IsEmpty(done);
            Assert.Zero(brain.Den, "Sigue en su rincón");
        }

        [Test]
        public void BarksThenLeaps()
        {
            var prey = new Vector3(0f, 0f, 5f);
            Run(5f, () => At(prey), () => brain.State == CreatureState.Pounce);
            Assert.AreEqual(CreatureState.Pounce, brain.State);
            float bark = done.First(x => x.action == CreatureAction.Screech).time, leap = done.First(x => x.action == CreatureAction.Leap).time;
            Assert.That(leap - bark, Is.InRange(0.65f, 0.8f), "El ladrido avisa");
            Assert.AreEqual(d.LeapSpeed, brain.Speed);
            Assert.IsTrue(brain.Rush.HasValue);
        }

        [Test]
        public void NeverLeapsBeforeItsEyesHaveBeenInSight()
        {
            for (int again = 0; again < 4; again++)
            {
                Run(1.4f, () => Ahead());
                Assert.IsEmpty(done, "Con 1,4 s no ladra");
                Run(0.3f, Nobody);
            }
            Run(1.6f, () => Ahead());
            Assert.AreEqual(1, Count(CreatureAction.Screech), "Con un segundo y medio seguido, sí");
        }

        [Test]
        public void FarAwayItOnlyWatches()
        {
            Run(20f, () => Ahead(9f));
            Assert.IsEmpty(done);
            Assert.AreEqual(CreatureState.Stalk, brain.State);
        }

        [Test]
        public void TheFirstTimeSomeoneNearsTheCellItOnlyWarns()
        {
            self = new Vector3(22f, 0f, 11f);
            var near = new Vector3(22f, 0f, 16f);
            Run(8f, () => At(near));
            Assert.AreEqual(1, Count(CreatureAction.Growl));
            Assert.AreEqual(1, done.Count, "Gruñe y nada más");
            Run(4f, Nobody);
            Run(4f, () => At(near), () => brain.State == CreatureState.Pounce);
            Assert.AreEqual(1, Count(CreatureAction.Growl), "Avisa una sola vez");
            Assert.AreEqual(1, Count(CreatureAction.Screech), "La segunda vez ataca");
        }

        [Test]
        public void ALightWhileStalkingMovesItToAnotherDen()
        {
            Run(1f, Nobody);
            DriveOut();
            Assert.AreEqual(CreatureState.Retreat, brain.State);
            Assert.IsFalse(brain.EyesOpen, "Cierra los ojos");
            Assert.AreNotEqual(0, brain.Den);
            int den = brain.Den;
            Run(10f, Nobody);
            Assert.AreEqual(CreatureState.Stalk, brain.State);
            Assert.AreEqual(den, brain.Den);
            Assert.Less(Vector3.Distance(self, home.Dens[den]), 1f);
            Assert.IsTrue(brain.EyesOpen);
        }

        [TestCase(0, 1f)]
        [TestCase(1, 1.5f)]
        [TestCase(2, 2f)]
        [TestCase(3, 2.5f)]
        public void ItTakesAWhileOfLightToEndTheChase(int difficulty, float seconds)
        {
            Begin(difficulty);
            MakeItChase();
            Run(seconds - 0.1f, () => Lit(4f));
            Assert.AreEqual(CreatureState.Chase, brain.State);
            Run(0.2f, () => Lit(4f));
            Assert.AreEqual(CreatureState.Retreat, brain.State);
            Assert.AreEqual(d.Rest(difficulty) * 0.5f, brain.RestLeft, 0.3f, "Vuelve antes que si hubiera mordido");
        }

        [Test]
        public void AFlickerOfLightDoesNotEndTheChase()
        {
            MakeItChase();
            for (int i = 0; i < 4; i++)
            {
                Vector3 away = self.z > 0f ? Vector3.back : Vector3.forward; // sin salir del Bioterio
                Run(0.9f, () => { var p = At(self + away * 4f); p.InLight = true; return p; });
                Run(0.1f, () => At(self + away * 4f));
            }
            Assert.AreEqual(CreatureState.Chase, brain.State);
        }

        [Test]
        public void LitUpCloseItGrowlsAndAttacksAnyway()
        {
            Vector3 prey = self + Vector3.forward * 5f;
            Percepts Torch() { var p = At(prey); p.InLight = true; return p; }
            Run(1.4f, Torch);
            Assert.AreEqual(CreatureState.Stalk, brain.State, "No se va");
            Assert.AreEqual(1, Count(CreatureAction.Growl), "Avisa una vez");
            Assert.Zero(Count(CreatureAction.Screech), "Y sigue dando segundo y medio");
            Run(3f, Torch, () => Count(CreatureAction.Strike) > 0);
            Assert.AreEqual(1, Count(CreatureAction.Leap), "La luz no corta el ladrido");
            Assert.AreEqual(1, Count(CreatureAction.Strike));
        }

        [Test]
        public void LitFromAFewMetresMoreItRunsAtYou()
        {
            Run(4f, () => Lit(8.5f), () => brain.State == CreatureState.Chase);
            Assert.AreEqual(CreatureState.Chase, brain.State);
        }

        [Test]
        public void LitFromAfarItMovesToADenCloserToYou()
        {
            var prey = new Vector3(3f, 0f, 20f);
            Step(new Percepts { SeesPrey = true, Certain = true, PreyId = 4, PreyPosition = prey, InLight = true });
            Assert.AreEqual(CreatureState.Retreat, brain.State);
            Assert.AreEqual(2, brain.Den, "El más cercano a quien lo alumbra");
            Assert.LessOrEqual(brain.RestLeft, d.RelocateRestSeconds);
        }

        [Test]
        public void WhileRestingTheLightStillDrivesItAway()
        {
            Bitten();
            Run(12f, Nobody, () => brain.State == CreatureState.Stalk);
            Step(Lit());
            Assert.AreEqual(CreatureState.Retreat, brain.State);
            Assert.Zero(Count(CreatureAction.Growl));
        }

        [Test]
        public void ItNeverShowsTwoSmiles()
        {
            for (float away = 0f; away < 15f; away += 0.05f)
            {
                var (teeth, drawn) = HoundEyeShine.Smiles(away);
                Assert.IsTrue(teeth == 0f || drawn == 0f, $"A {away:0.00} m se ven dos bocas");
            }
            Assert.AreEqual((1f, 0f), HoundEyeShine.Smiles(1.5f));
            Assert.AreEqual((0f, 1f), HoundEyeShine.Smiles(3f));
        }

        [TestCase(0, 4f)]
        [TestCase(1, 5f)]
        [TestCase(2, 6f)]
        [TestCase(3, 7f)]
        public void TheChaseLastsWhatTheDifficultySays(int difficulty, float seconds)
        {
            Begin(difficulty);
            MakeItChase();
            float from = clock;
            Assert.AreEqual(d.ChaseSpeed, brain.Speed);
            Run(12f, () => At(self + (self.z > 0f ? Vector3.back : Vector3.forward) * 4f), () => brain.State == CreatureState.Retreat); // sin salir del Bioterio
            Assert.AreEqual(CreatureState.Retreat, brain.State);
            Assert.AreEqual(seconds, clock - from, 0.1f);
        }

        [TestCase(0, 45f)]
        [TestCase(1, 30f)]
        [TestCase(2, 20f)]
        [TestCase(3, 14f)]
        public void AfterAnAttackItRestsInADifferentDen(int difficulty, float rest)
        {
            Begin(difficulty);
            int before = brain.Den;
            Hits = true;
            Bitten();
            Step(default);
            Assert.AreEqual(CreatureState.Retreat, brain.State);
            Assert.AreNotEqual(before, brain.Den);
            float from = clock;
            int barks = Count(CreatureAction.Screech);
            // Cada vez alguien distinto y siempre a tiro.
            Run(rest + 5f, () => brain.State == CreatureState.Retreat ? default : At(self + Vector3.forward * 5f, 9), () => Count(CreatureAction.Screech) > barks);
            Assert.AreEqual(barks + 1, Count(CreatureAction.Screech), "Luego vuelve a cazar");
            Assert.GreaterOrEqual(clock - from, rest - 0.1f);
        }

        [Test]
        public void OneBiteAndItLeaves()
        {
            var prey = new Vector3(0f, 0f, 5f);
            Hits = true;
            Run(10f, () => At(prey));
            Assert.AreEqual(1, Count(CreatureAction.Strike));
            Assert.IsFalse(Attacking);
            Assert.Greater(Vector3.Distance(self, prey), 5f, "No se queda encima");
        }

        [Test]
        public void MissingTheLeapItChasesAndBites()
        {
            Hits = false;
            Run(6f, () => Ahead(5f), () => brain.State == CreatureState.Chase);
            int before = Count(CreatureAction.Strike);
            Hits = true;
            var prey = self + Vector3.forward * 3f;
            Run(4f, () => At(prey), () => Count(CreatureAction.Strike) > before);
            Assert.AreEqual(before + 1, Count(CreatureAction.Strike));
            Assert.IsTrue(done.Any(x => x.action == CreatureAction.WindUp), "También el mordisco avisa");
        }

        [Test]
        public void NeverBitesInsideTheCell()
        {
            self = new Vector3(22f, 0f, 15f);
            var inside = new Vector3(22f, 0f, 22f);
            Run(40f, () => At(inside), () => Attacking);
            Assert.IsFalse(Attacking);
            Assert.IsTrue(brain.IsGuarding);
            Assert.IsTrue(brain.EyesOpen);
            Assert.That(Vector3.Distance(self, home.CellDoor), Is.InRange(5f, 7f), "Se queda fuera");
            Assert.Zero(brain.Speed);
        }

        [Test]
        public void SomeoneRunningIntoTheCellIsSafe()
        {
            self = new Vector3(22f, 0f, 12f);
            brain = new HoundBrain(d, home, Normal, 5);
            Run(3f, () => At(new Vector3(22f, 0f, 16f)));
            Run(4f, Nobody);
            Hits = false;
            Run(6f, () => At(self + new Vector3(-4.5f, 0f, 0f)), () => brain.State == CreatureState.Chase);
            Assert.AreEqual(CreatureState.Chase, brain.State);
            int strikes = Count(CreatureAction.Strike);
            Run(10f, () => At(new Vector3(22f, 0f, 21f)));
            Assert.AreEqual(strikes, Count(CreatureAction.Strike));
            Assert.IsFalse(home.Cell.Contains(self + Vector3.up), "Ni entra");
        }

        [Test]
        public void TheNoiseOfThePadlockBringsItToStandGuard()
        {
            Step(new Percepts { Heard = true, NoisePosition = home.CellDoor, NoiseLoudness = 20f });
            Run(11f, Nobody);
            Assert.IsTrue(brain.IsGuarding);
            Assert.That(Vector3.Distance(self, home.CellDoor), Is.InRange(5f, 7f));
        }

        [Test]
        public void LitWhileGuardingItStepsAside()
        {
            self = new Vector3(22f, 0f, 14f);
            Percepts Inside(bool lit) { var p = At(new Vector3(22f, 0f, 22f)); p.InLight = lit; return p; }
            Run(2f, () => Inside(false));
            Assert.IsTrue(brain.IsGuarding);
            Step(Inside(true));
            Assert.IsFalse(brain.IsGuarding);
            Assert.AreEqual(CreatureState.Retreat, brain.State);
            Run(8f, () => Inside(false));
            Assert.IsFalse(brain.IsGuarding, "Deja salir");
        }

        [Test]
        public void LeavesReadersAlone()
        {
            Percepts Reading() { var p = Ahead(); p.PreyReading = true; return p; }
            Run(20f, Reading);
            Assert.IsEmpty(done);
            Run(1.4f, () => Ahead());
            Assert.IsEmpty(done, "Al cerrarla, otra vez segundo y medio");
            Run(0.3f, () => Ahead());
            Assert.AreEqual(1, Count(CreatureAction.Screech));
        }

        [Test]
        public void SparesWhoeverIsHidden()
        {
            Percepts Hidden() { var p = Ahead(); p.PreyInHideout = true; return p; }
            Run(20f, Hidden);
            Assert.IsEmpty(done);
        }

        [Test]
        public void SparesTheSamePersonIfAnotherIsNear()
        {
            Hits = true;
            Bitten();
            Assert.AreEqual(4ul, brain.SparedPrey);
            Run(45f, Nobody);
            int barks = Count(CreatureAction.Screech);
            Percepts WithFriend() { var p = Ahead(5f); p.OtherPreyNear = true; return p; }
            Run(10f, WithFriend);
            Assert.AreEqual(barks, Count(CreatureAction.Screech));
            Run(4f, () => Ahead(5f), () => Count(CreatureAction.Screech) > barks);
            Assert.AreEqual(barks + 1, Count(CreatureAction.Screech), "Si está sola, sí");
        }

        [Test]
        public void NeverChasesOutOfTheVivarium()
        {
            MakeItChase();
            self = new Vector3(0f, 0f, 27f);
            Run(4f, () =>
            {
                Assert.IsTrue(home.Territory.Contains(brain.Goal), $"{brain.Goal}");
                return At(new Vector3(0f, 0f, 33f));
            });
            Assert.IsFalse(Attacking);
            Assert.IsTrue(home.Territory.Contains(brain.Goal));
            Run(60f, () => At(new Vector3(0f, 0f, 33f)));
            Assert.IsFalse(Attacking, "Ni empieza con quien está fuera");
        }

        [Test]
        public void OnlyUsesDarkDens()
        {
            home.Dark[1] = home.Dark[3] = false;
            for (int i = 0; i < 12; i++)
            {
                Run(8f, Nobody);
                Assert.IsTrue(home.IsDark(brain.Den), $"Rincón {brain.Den}");
                DriveOut();
                Assert.IsTrue(home.IsDark(brain.Den), $"Rincón {brain.Den}");
            }
        }

        [Test]
        public void ALampComingOnSendsItToTheDark()
        {
            Run(2f, Nobody);
            home.Dark[0] = false;
            Run(8f, Nobody);
            Assert.AreNotEqual(0, brain.Den);
            Assert.AreEqual(CreatureState.Stalk, brain.State);
        }

        [Test]
        public void LootingTheCellHowlsOnceAndDoublesTheRest()
        {
            Run(2f, Nobody);
            home.CellLooted = true;
            Run(0.1f, Nobody);
            Assert.AreEqual(1, Count(CreatureAction.Howl));
            Assert.AreEqual(60f, brain.RestLeft, 0.2f);
            Run(30f, Nobody);
            Assert.AreEqual(1, Count(CreatureAction.Howl));
            Run(32f, Nobody);
            Hits = true;
            Bitten();
            Step(default);
            Assert.AreEqual(60f, brain.RestLeft, 0.2f, "Y así desde entonces");
        }

        [Test]
        public void StunnedInMidLeapItWakesAndHides()
        {
            var prey = new Vector3(0f, 0f, 6.5f);
            Run(5f, () => At(prey), () => brain.State == CreatureState.Pounce);
            brain.OnStunned();
            Assert.IsNull(brain.Rush);
            Run(0.5f, () => At(prey));
            Assert.AreEqual(CreatureState.Retreat, brain.State);
            Assert.Zero(Count(CreatureAction.Strike));
            Assert.IsNull(brain.Rush);
            Run(8f, Nobody);
            Assert.AreEqual(CreatureState.Stalk, brain.State);
        }

        [Test]
        public void ADoorInTheWaySendsItToAnotherDen()
        {
            DriveOut();
            int den = brain.Den;
            Run(0.9f, () => new Percepts { DoorInWay = true });
            Assert.AreEqual(den, brain.Den);
            Run(0.2f, () => new Percepts { DoorInWay = true });
            Assert.AreNotEqual(den, brain.Den);
            Assert.AreEqual(CreatureState.Retreat, brain.State);
        }

        [Test]
        public void ADoorClosedInItsFaceEndsTheChase()
        {
            MakeItChase();
            Percepts Behind() { var p = Ahead(4f); p.DoorInWay = true; return p; }
            Run(0.9f, Behind);
            Assert.AreEqual(CreatureState.Chase, brain.State);
            Run(0.2f, Behind);
            Assert.AreEqual(CreatureState.Retreat, brain.State);
        }

        [Test]
        public void ShutInWithNoDenItWaitsWhereItIs()
        {
            DriveOut();
            Run(8f, () => new Percepts { DoorInWay = true });
            Assert.AreEqual(CreatureState.Stalk, brain.State, "No se queda empujando");
            Assert.Zero(brain.Speed);
        }

        [Test]
        public void NoiseDrawsItToTheNearestDenWhenNobodyComes()
        {
            Run(d.RelocateSeconds + 1f, Nobody);
            Step(new Percepts { Heard = true, NoisePosition = new Vector3(-10f, 0f, 1f), NoiseLoudness = 8f });
            Assert.AreEqual(3, brain.Den);
            Assert.AreEqual(CreatureState.Retreat, brain.State);
        }

        [Test]
        public void TheFeedSirenCallsItAndThenItHides()
        {
            Assert.IsTrue(brain.CallToEat(new Vector3(5f, 0f, 0f), new Vector3(6f, 0f, 0f), 4f, 3f, 20f, default));
            Run(3f, Nobody);
            Assert.AreEqual(CreatureState.Feed, brain.State);
            Run(10f, Nobody);
            Assert.AreEqual(CreatureState.Stalk, brain.State);
        }

        [Test]
        public void TheSameSeedDoesTheSame()
        {
            List<int> Dens(int seed)
            {
                Begin(Normal, seed);
                var dens = new List<int>();
                for (int i = 0; i < 6; i++) { DriveOut(); dens.Add(brain.Den); Run(8f, Nobody); }
                return dens;
            }
            CollectionAssert.AreEqual(Dens(9), Dens(9));
        }
    }
}
