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

        private static readonly Vector3[] Hideouts = { new(2, 0, 2), new(30, 0, 30) };
        private static readonly Vector3[] Ducts = { new(1, 0, 0), new(20, 0, 0) };

        private TrackerDefinition d;
        private TrackerBrain brain;

        [SetUp]
        public void SetUp()
        {
            d = ScriptableObject.CreateInstance<TrackerDefinition>();
            brain = new TrackerBrain(d, new CreatureHabitat(Territory, Hideouts, Ducts), 7);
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
            var twin = new TrackerBrain(d, new CreatureHabitat(Territory, Hideouts, Ducts), 7);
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
            d.InspectRadius = 0f;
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
        public void LungesWhileWarningThenStopsAndWaitsForTheNetwork()
        {
            Chase();
            brain.Tick(Dt, Seen(2.2f));
            Assert.AreEqual(CreatureState.Attack, brain.State);
            brain.TakeAction();
            brain.LatencyGrace = 0.15f;
            float braking = 0f;
            brain.Tick(0.02f, Seen(2.2f));
            Assert.AreEqual(d.LungeSpeed, brain.Speed, "Andar no basta para librarse");
            braking = brain.Braking;
            Assert.Greater(braking, 14f, "y frena en seco");
            for (float t = 0.02f; t < d.WindUpSeconds * d.LungeFraction + 0.03f; t += 0.02f) brain.Tick(0.02f, Seen(2.2f));
            Assert.Zero(brain.Speed, "Al final se compromete: es el margen para esquivar");
            while (brain.SecondsInState < d.WindUpSeconds + 0.1f) brain.Tick(0.02f, Seen(2.2f));
            Assert.AreEqual(CreatureState.Attack, brain.State, "Con latencia, la presa recibe el mismo aviso");
            for (int i = 0; i < 4; i++) brain.Tick(0.02f, Seen(2.2f));
            Assert.AreEqual(CreatureAction.Strike, brain.TakeAction());
            Assert.Zero(brain.Speed);
            Assert.Less(brain.Braking, braking, "Recupera su forma normal de moverse");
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
            d.InspectRadius = 0f;
            Chase();
            Run(d.LoseSightSeconds + 0.1f, new Percepts { SmellsTrail = true, TrailScent = 3, TrailTime = 1, TrailPosition = Vector3.right });
            Assert.AreEqual(CreatureState.Track, brain.State);
            Chase();
            Run(d.LoseSightSeconds + 0.1f, new Percepts { Arrived = true });
            Assert.AreEqual(CreatureState.Search, brain.State);
        }

        [Test]
        public void FarAwayItStalksInSilenceUntilItIsLitOrClose()
        {
            d.StalkChance = 1f;
            brain.Tick(Dt, Seen(12f));
            Assert.AreEqual(CreatureState.Stalk, brain.State);
            Assert.AreEqual(d.StalkSpeed, brain.Speed);
            Assert.AreNotEqual(CreatureAction.Screech, brain.TakeAction(), "No avisa todavía");
            var lit = Seen(12f);
            lit.InLight = true;
            brain.Tick(Dt, lit);
            Assert.AreEqual(CreatureState.Alert, brain.State, "Alumbrarla la delata");
        }

        [Test]
        public void StalkingStillWarnsBeforeChasing()
        {
            d.StalkChance = 1f;
            brain.Tick(Dt, Seen(12f));
            brain.TakeAction();
            brain.Tick(Dt, Seen(d.StalkUntil - 0.5f));
            Assert.AreEqual(CreatureState.Alert, brain.State);
            Assert.AreEqual(CreatureAction.Screech, brain.TakeAction());
        }

        [Test]
        public void ThePounceIsAnnouncedAndCanBeDodged()
        {
            Chase();
            Run(1.5f, Seen(5f));
            Assert.AreEqual(CreatureState.Pounce, brain.State);
            Assert.AreEqual(CreatureAction.Coil, brain.TakeAction());
            Assert.Zero(brain.Speed, "Se encoge antes de saltar");
            Run(d.CoilSeconds, Seen(5f));
            Assert.AreEqual(CreatureAction.Leap, brain.TakeAction());
            Vector3 aimed = brain.Goal;
            var aside = Seen(4f);
            aside.PreyPosition = new Vector3(4f, 0f, 0f);
            Run(d.LeapSeconds + 0.1f, aside);
            Assert.AreEqual(aimed, brain.Goal, "No corrige en el aire");
            Assert.AreEqual(CreatureState.Recover, brain.State);
            Assert.AreEqual(CreatureAction.None, brain.TakeAction(), "Quien se aparta no recibe el golpe");
            Run(d.PounceRecoverSeconds - 0.9f, default);
            Assert.AreEqual(CreatureState.Recover, brain.State, "Fallar la deja vendida");
        }

        [Test]
        public void SearchesTheNearbyHideoutAndFindsWhoeverShowsLight()
        {
            LoseIt();
            brain.Tick(Dt, default);
            Assert.AreEqual(CreatureState.Inspect, brain.State);
            Assert.AreEqual(Hideouts[0], brain.Goal, "Solo los de alrededor");
            Run(d.InspectSeconds + 0.5f, new Percepts { Self = Hideouts[0], Arrived = true, SmellsHidden = true, HiddenId = 3, HiddenShowsLight = true });
            Assert.AreEqual(CreatureState.Attack, brain.State);
            Assert.AreEqual(3ul, brain.Unmasked);
        }

        [Test]
        public void InTheDarkTheHideoutUsuallyWorks()
        {
            d.FindChance = d.FindChancePerEscape = 0f;
            LoseIt();
            brain.Tick(Dt, default);
            Run(d.InspectSeconds + 0.5f, new Percepts { Self = Hideouts[0], Arrived = true, SmellsHidden = true, HiddenId = 3 });
            Assert.AreNotEqual(CreatureState.Attack, brain.State);
            Assert.IsNull(brain.Unmasked);
        }

        [Test]
        public void TravelsThroughTheDuctsAndIsHeardBeforeComingOut()
        {
            d.InspectRadius = 0f;
            Run(d.DuctCooldown, default);
            brain.Tick(Dt, new Percepts { Heard = true, NoisePosition = new Vector3(19, 0, 0), NoiseLoudness = 12f });
            brain.Tick(Dt, new Percepts { Arrived = true });
            Run(d.SearchSeconds + 0.2f, default);
            Assert.AreEqual(CreatureState.Duct, brain.State);
            brain.Tick(Dt, new Percepts { Self = Ducts[0] });
            Assert.AreEqual(CreatureAction.EnterDuct, brain.TakeAction());
            Assert.AreEqual(Ducts[1], brain.DuctExit, "Hacia el último ruido que oyó");
            float silent = 0f;
            while (brain.TakeAction() != CreatureAction.DuctNoise && silent < 20f) { brain.Tick(Dt, default); silent += Dt; }
            Run(d.DuctWarningSeconds - 0.3f, default);
            Assert.AreEqual(CreatureAction.None, brain.TakeAction(), "Da tiempo a apartarse de la rejilla");
            Run(0.6f, default);
            Assert.AreEqual(CreatureAction.ExitDuct, brain.TakeAction());
        }

        [Test]
        public void EveryEscapeMakesItLearnButOnlyDuringTheMatch()
        {
            Assert.Zero(brain.Level);
            LoseIt();
            Assert.AreEqual(1, brain.Level);
            Run(d.SecondsPerLevel * 6f, default);
            Assert.AreEqual(d.MaxLevel, brain.Level, "Tiene techo");
            Assert.Zero(new TrackerBrain(d, new CreatureHabitat(Territory), 7).Level, "La partida siguiente empieza de cero");
        }

        private void LoseIt()
        {
            Chase();
            for (int i = 0; i < 50 && brain.State == CreatureState.Chase; i++) brain.Tick(Dt, new Percepts { Arrived = true });
            Assert.AreEqual(CreatureState.Search, brain.State);
        }

        private void Chase()
        {
            brain.Tick(Dt, Seen(8f));
            Run(d.AlertSeconds + 0.2f, Seen(8f));
            Assert.AreEqual(CreatureState.Chase, brain.State);
            brain.TakeAction();
        }

        /// <summary>Idea del usuario (2026-12-15): a veces se queda mirando de lejos y se marcha sin atacar.</summary>
        [Test]
        public void SometimesStaresFromAfarAndLeaves()
        {
            d.WatchChance = 1f;
            d.WatchAfterSeconds = 0f;
            var watcher = new TrackerBrain(d, new CreatureHabitat(Territory, Hideouts, Ducts), 7);
            watcher.Tick(Dt, Seen(12f));
            Assert.IsTrue(watcher.IsWatching, watcher.Reason);
            Assert.Zero(watcher.Speed, "Se queda quieta");
            Assert.AreEqual(new Vector3(0, 0, 12f), watcher.Facing.Value, "Mirando a quien ve");
            for (float t = 0f; t < 4.5f; t += Dt) watcher.Tick(Dt, Seen(12f));
            Assert.IsTrue(watcher.IsLeaving, "Después se marcha");
            Assert.AreEqual(d.WatchLeaveSpeed, watcher.Speed);
            Assert.AreNotEqual(CreatureState.Chase, watcher.State, "Sin perseguir");
            Assert.Greater(Vector3.Distance(watcher.Goal, new Vector3(0, 0, 12f)), 12f, "Hacia lejos de quien miraba");
        }

        [Test]
        public void StaringStopsIfSomeoneComesClose()
        {
            d.WatchChance = 1f;
            d.WatchAfterSeconds = 0f;
            var watcher = new TrackerBrain(d, new CreatureHabitat(Territory, Hideouts, Ducts), 7);
            watcher.Tick(Dt, Seen(12f));
            Assert.IsTrue(watcher.IsWatching);
            for (float t = 0f; t < 1f; t += Dt) watcher.Tick(Dt, Seen(4f));
            Assert.IsFalse(watcher.IsWatching || watcher.IsLeaving, "De cerca vuelve a cazar");
        }

        /// <summary>Usuario, 2026-12-23: sin linterna no se conforma con mirar.</summary>
        [Test]
        public void WithoutALightItNeverJustStaresAndLeaves()
        {
            d.WatchChance = 1f;
            d.WatchAfterSeconds = 0f;
            d.StalkChance = d.StalkChancePerLevel = 0f;
            var hunter = new TrackerBrain(d, new CreatureHabitat(Territory, Hideouts, Ducts), 7);
            var far = Seen(12f);
            far.PreyInDark = true;
            hunter.Tick(Dt, far);
            Assert.IsFalse(hunter.IsWatching);
            Assert.AreEqual(CreatureState.Stalk, hunter.State, "Se acerca callada");
            hunter.TakeAction();
            var near = Seen(d.StalkUntil - 0.5f);
            near.PreyInDark = true;
            hunter.Tick(Dt, near);
            Assert.AreEqual(CreatureState.Pounce, hunter.State, "Salta desde la oscuridad");
            Assert.AreEqual(CreatureAction.Coil, hunter.TakeAction(), "Se la oye encogerse antes");
        }

        [Test]
        public void NeverStaresWhenDisabled()
        {
            Run(1f, Seen(12f));
            Assert.IsFalse(brain.IsWatching, "Sin WatchChance no cambia nada");
        }
    }
}
