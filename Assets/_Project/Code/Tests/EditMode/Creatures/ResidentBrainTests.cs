using NUnit.Framework;
using SomethingWaits.Creatures.Core;
using SomethingWaits.Creatures.Resident;
using UnityEngine;

namespace SomethingWaits.Tests.EditMode.Creatures
{
    /// <summary>Decisiones del Residente, sin escena.</summary>
    public class ResidentBrainTests
    {
        private const float Dt = 0.05f;
        private static readonly Vector3[] Rooms = { new(0, 0, 0), new(6, 0, 0), new(0, 0, 30), new(40, 0, 0) };
        private ResidentDefinition d;
        private ResidentBrain brain;

        [SetUp]
        public void SetUp()
        {
            d = ScriptableObject.CreateInstance<ResidentDefinition>();
            brain = new ResidentBrain(d, new CreatureHabitat(Rooms), 7);
            brain.Tick(Dt, default);
        }

        [TearDown] public void TearDown() => Object.DestroyImmediate(d);

        private void Run(float seconds, Percepts p)
        {
            for (float t = 0f; t < seconds - 0.001f; t += Dt) brain.Tick(Dt, p);
        }

        private static Percepts Seen(float distance, float self = 0f) => new()
        {
            Self = new Vector3(0, 0, self), SeesPrey = true, Certain = true, PreyId = 3, PreyPosition = new Vector3(0, 0, self + distance), PreyDistance = distance,
        };

        private static Percepts Noise(float z) => new() { Heard = true, NoisePosition = new Vector3(0, 0, z), NoiseLoudness = 3f };

        [Test]
        public void OnlyCaresAboutNoisesInItsZone()
        {
            brain.Tick(Dt, Noise(d.StartRadius + 6f));
            Assert.AreEqual(CreatureState.Listen, brain.State);
            brain.Tick(Dt, Noise(d.StartRadius - 2f));
            Assert.AreEqual(CreatureState.Investigate, brain.State);
        }

        [Test]
        public void SomeoneRightOutsideItsDoorIsNotIgnored()
        {
            float edge = d.StartRadius + d.Leash - 1f;
            brain.Tick(Dt, Seen(5f, edge));
            Assert.AreEqual(CreatureState.Alert, brain.State, "Lo tiene a 5 m: no hace como si no estuviera");
        }

        [Test]
        public void TurnsToALightFromBehind()
        {
            var light = new Vector3(0f, 0f, -5f);
            brain.Tick(Dt, new Percepts { InLight = true, LightFrom = light });
            Assert.AreEqual(CreatureState.Investigate, brain.State);
            Assert.AreEqual(light, brain.Goal);
        }

        [Test]
        public void LooksAroundWhileItWaits()
        {
            var seen = new System.Collections.Generic.HashSet<Vector3>();
            for (float t = 0f; t < 8f; t += Dt) { brain.Tick(Dt, default); if (brain.State == CreatureState.Listen && brain.Facing.HasValue) seen.Add(brain.Facing.Value); }
            Assert.GreaterOrEqual(seen.Count, 2);
        }

        [Test]
        public void RoarsFirstAndThenSlamsTheDoors()
        {
            brain.Tick(Dt, Seen(6f));
            Assert.AreEqual(CreatureState.Alert, brain.State);
            Assert.Zero(brain.Speed);
            Assert.AreEqual(CreatureAction.Screech, brain.TakeAction());
            Run(d.AlertSeconds - 0.2f, Seen(6f));
            Assert.AreEqual(CreatureState.Alert, brain.State, "Da tiempo a reaccionar");
            for (int i = 0; i < 10 && brain.State != CreatureState.Chase; i++) brain.Tick(Dt, Seen(6f));
            brain.Tick(Dt, Seen(6f));
            Assert.AreEqual(CreatureState.Chase, brain.State);
            Assert.AreEqual(CreatureAction.SealDoors, brain.TakeAction());
        }

        [Test]
        public void LeavingItsZoneEndsTheChase()
        {
            Run(d.AlertSeconds + 0.3f, Seen(6f));
            Assert.AreEqual(CreatureState.Chase, brain.State);
            brain.Tick(Dt, Seen(4f, d.GrownRadius + d.Leash));
            Assert.AreEqual(CreatureState.Retreat, brain.State);
            Assert.AreEqual(brain.Home, brain.Goal);
        }

        [Test]
        public void TheBlowIsAnnouncedAndAMissLeavesItStuck()
        {
            Run(d.AlertSeconds + 0.3f, Seen(6f));
            brain.TakeAction();
            brain.Tick(Dt, Seen(1.5f));
            Assert.AreEqual(CreatureState.Attack, brain.State);
            Assert.AreEqual(CreatureAction.WindUp, brain.TakeAction());
            Run(d.WindUpSeconds - 0.1f, Seen(1.5f));
            Assert.AreEqual(CreatureAction.None, brain.TakeAction(), "Todavía no ha caído");
            for (int i = 0; i < 10 && brain.State != CreatureState.Recover; i++) brain.Tick(Dt, Seen(1.5f));
            Assert.AreEqual(CreatureAction.Strike, brain.TakeAction());
            brain.OnStrikeResolved(false);
            Run(d.MissRecoverSeconds - 0.2f, Seen(1.5f));
            Assert.AreEqual(CreatureState.Recover, brain.State);
            Assert.Zero(brain.Speed);
            Run(0.4f, Seen(5f));
            Assert.AreEqual(CreatureState.Chase, brain.State);
        }

        [Test]
        public void AfterAHitItGoesHome()
        {
            Run(d.AlertSeconds + 0.3f, Seen(6f));
            for (int i = 0; i < 60 && brain.State != CreatureState.Recover; i++) brain.Tick(Dt, Seen(1.5f));
            brain.OnStrikeResolved(true);
            Run(d.HitRecoverSeconds + 0.2f, default);
            Assert.AreEqual(CreatureState.Retreat, brain.State, "No remata (D-08)");
            Assert.GreaterOrEqual(Vector3.Distance(brain.Goal, Vector3.zero), 10f, "Se aleja de verdad del lugar del golpe aunque estuviera en su base");
            Assert.Greater(brain.Speed, 0f, "Se marcha andando en vez de quedarse parado");
        }

        [Test]
        public void ItsZoneGrowsInTheDarkAndShrinksWithPower()
        {
            float start = brain.Radius;
            Run(60f, default);
            Assert.Greater(brain.Radius, start + 0.5f);
            float grown = brain.Radius;
            brain.Tick(Dt, new Percepts { Powered = true });
            Assert.AreEqual(grown * d.PoweredShare, brain.Radius, 0.1f);
            Run(60f, new Percepts { Powered = true });
            Assert.AreEqual(grown * d.PoweredShare, brain.Radius, 0.1f, "Con energía no crece");
            Assert.AreEqual(brain.Radius, brain.Lair.w, 0.1f);
        }

        [Test]
        public void MovesHouseWhenNobodyComes()
        {
            Vector3 first = brain.Home;
            for (float t = 0f; t < d.MoveHouseSeconds * 2f && brain.Home == first; t += Dt) brain.Tick(Dt, new Percepts { Arrived = true });
            Assert.Greater(Vector3.Distance(first, brain.Home), 11f);
        }

        /// <summary>Usuario, 2026-12-15: un ruido fuerte cerca de su zona la agranda.</summary>
        [Test]
        public void ALoudNoiseNearItsZoneMakesItBigger()
        {
            float before = brain.Radius;
            brain.Tick(Dt, new Percepts { Heard = true, NoisePosition = new Vector3(0, 0, d.StartRadius + 5f), NoiseLoudness = d.HearingThreshold * d.LoudNoiseFactor + 1f });
            Assert.Greater(brain.Radius, before + d.NoiseGrowth * 0.9f);
            Run(60f, default);
            Assert.Less(brain.Radius, before + d.NoiseGrowth, "Con silencio vuelve poco a poco a su tamaño");
        }

        /// <summary>Usuario, 2026-12-15: no se rinde justo en el borde; la sigue unos metros fuera.</summary>
        [Test]
        public void ItChasesAFewMetresOutsideBeforeGivingUp()
        {
            Run(d.AlertSeconds + 0.3f, Seen(4f));
            Assert.AreEqual(CreatureState.Chase, brain.State);
            var outside = Seen(8f, self: d.StartRadius);
            Run(d.OutsideChaseSeconds * 0.5f, outside);
            Assert.AreEqual(CreatureState.Chase, brain.State, "Aún la sigue fuera de su zona");
            Run(d.OutsideChaseSeconds, outside);
            Assert.AreEqual(CreatureState.Retreat, brain.State, "Y luego vuelve a casa");
        }
    }
}
