using NUnit.Framework;
using SomethingWaits.Creatures.Core;
using SomethingWaits.Creatures.Goat;
using UnityEngine;

namespace SomethingWaits.Tests.EditMode.Creatures
{
    /// <summary>Decisiones del Cabrío, sin escena.</summary>
    public class GoatBrainTests
    {
        private const float Dt = 0.02f;
        private static readonly Vector3[] Rooms = { new(0, 0, 0), new(12, 0, 0), new(0, 0, 25) };
        private GoatDefinition d;
        private GoatBrain brain;

        [SetUp]
        public void SetUp()
        {
            d = ScriptableObject.CreateInstance<GoatDefinition>();
            brain = new GoatBrain(d, new CreatureHabitat(Rooms), 5);
            brain.Tick(Dt, default);
        }

        [TearDown] public void TearDown() => Object.DestroyImmediate(d);

        private void Run(float seconds, Percepts p)
        {
            for (float t = 0f; t < seconds - 0.001f; t += Dt) brain.Tick(Dt, p);
        }

        private void Until(CreatureState state, Percepts p, float seconds = 10f)
        {
            for (float t = 0f; t < seconds && brain.State != state; t += Dt) brain.Tick(Dt, p);
            Assert.AreEqual(state, brain.State, brain.Reason);
        }

        private static Percepts Seen(Vector3 at, Vector3 self = default) => new()
        {
            Self = self, SeesPrey = true, Certain = true, PreyId = 4, PreyPosition = at, PreyDistance = Vector3.Distance(at, self),
        };

        [Test]
        public void EatingItBarelyNotices()
        {
            Assert.AreEqual(CreatureState.Feed, brain.State);
            brain.Tick(Dt, new Percepts { Heard = true, NoisePosition = Vector3.forward * 5f, NoiseLoudness = d.FeedHearing - 1f });
            brain.Tick(Dt, Seen(Vector3.forward * (d.FeedNotice * 1.5f + 1f)));
            Assert.AreEqual(CreatureState.Feed, brain.State);
            brain.Tick(Dt, new Percepts { Heard = true, NoisePosition = Vector3.forward * 5f, NoiseLoudness = d.FeedHearing + 1f });
            Assert.AreEqual(CreatureState.Investigate, brain.State);
        }

        [Test]
        public void BleatsThenScrapesThenCharges()
        {
            var p = Seen(Vector3.forward * 6f);
            brain.Tick(Dt, p);
            Assert.AreEqual(CreatureState.Alert, brain.State);
            Assert.AreEqual(CreatureAction.Screech, brain.TakeAction());
            float warned = 0f;
            for (; brain.State != CreatureState.Pounce && warned < 9f; warned += Dt)
            {
                brain.Tick(Dt, p);
                if (brain.State != CreatureState.Pounce) Assert.IsNull(brain.Rush);
            }
            Assert.GreaterOrEqual(warned, d.AlertSeconds + d.CoilSeconds - 0.05f, "Avisa dos veces antes de moverse");
            Assert.AreEqual(Vector3.forward, brain.Rush.Value);
            Assert.AreEqual(d.ChargeSpeed, brain.Speed);
        }

        [Test]
        public void SteppingAsideOnceItAimsAvoidsTheCharge()
        {
            Until(CreatureState.Attack, Seen(Vector3.forward * 6f));
            Run(d.CoilSeconds * d.AimFraction + 0.02f, Seen(Vector3.forward * 6f));
            var aside = new Vector3(1.4f, 0f, 6f);
            Until(CreatureState.Pounce, Seen(aside));
            brain.TakeAction();
            for (float z = 0f; z < 10f; z += d.ChargeSpeed * Dt)
            {
                brain.Tick(Dt, Seen(aside, Vector3.forward * z));
                Assert.AreNotEqual(CreatureAction.Strike, brain.TakeAction(), $"Pasa de largo (z={z:0.0})");
                Assert.AreEqual(Vector3.forward, brain.Rush.Value, "No corrige");
            }
        }

        [Test]
        public void StayingInFrontGetsHitAndItLeaves()
        {
            Until(CreatureState.Pounce, Seen(Vector3.forward * 6f));
            brain.TakeAction();
            brain.Tick(Dt, Seen(Vector3.forward * 6f, Vector3.forward * 4.8f));
            Assert.AreEqual(CreatureAction.Strike, brain.TakeAction());
            Assert.AreEqual(4UL, brain.TargetId);
            brain.OnStrikeResolved(true);
            Run(d.HitRecoverSeconds + 0.1f, Seen(Vector3.forward * 3f));
            Assert.AreEqual(CreatureState.Retreat, brain.State, "No remata (D-08)");
            Run(2f, Seen(Vector3.forward * 3f));
            Assert.AreEqual(CreatureState.Retreat, brain.State);
        }

        [Test]
        public void AWallStopsItButDoesNotStunIt()
        {
            Until(CreatureState.Pounce, Seen(Vector3.forward * 6f));
            brain.TakeAction();
            brain.Tick(Dt, new Percepts { Blocked = true });
            Assert.AreEqual(CreatureAction.None, brain.TakeAction(), "No se estampa");
            Assert.IsNull(brain.Rush);
            Assert.AreEqual(CreatureState.Recover, brain.State);
            Run(d.SkidSeconds + 0.1f, Seen(Vector3.forward * 2f));
            Assert.AreEqual(CreatureState.Chase, brain.State, "Se revuelve enseguida");
        }

        [Test]
        public void DoesNotChargeThroughFurniture()
        {
            var p = Seen(Vector3.forward * 6f);
            p.LaneBlocked = true;
            for (float t = 0f; t < 8f; t += Dt)
            {
                brain.Tick(Dt, p);
                Assert.AreNotEqual(CreatureState.Attack, brain.State);
                Assert.AreNotEqual(CreatureState.Pounce, brain.State);
            }
            Assert.AreEqual(CreatureState.Chase, brain.State, "Lo rodea andando");
            Assert.Greater(brain.Speed, 0f);
            p.LaneBlocked = false;
            Until(CreatureState.Pounce, p);
        }

        [Test]
        public void HidingBehindSomethingWhileItAimsCallsOffTheCharge()
        {
            var p = Seen(Vector3.forward * 6f);
            Until(CreatureState.Attack, p);
            p.LaneBlocked = true;
            Run(d.CoilSeconds + 0.1f, p);
            Assert.AreEqual(CreatureState.Chase, brain.State);
        }

        [Test]
        public void DoesNotRunOnForeverAfterMissing()
        {
            Until(CreatureState.Pounce, Seen(Vector3.forward * 6f));
            var aside = new Vector3(2f, 0f, 6f);
            brain.Tick(Dt, Seen(aside, Vector3.forward * (6f + d.OvershootDistance - 0.3f)));
            Assert.AreEqual(CreatureState.Pounce, brain.State);
            brain.Tick(Dt, Seen(aside, Vector3.forward * (6f + d.OvershootDistance + 0.3f)));
            Assert.AreEqual(CreatureState.Recover, brain.State);
        }

        [Test]
        public void GivesUpAfterSeveralMisses()
        {
            var p = Seen(Vector3.forward * 8f);
            for (int i = 0; i < d.MaxCharges; i++)
            {
                Until(CreatureState.Pounce, p);
                brain.Tick(Dt, new Percepts { Blocked = true });
                Assert.AreEqual(CreatureState.Recover, brain.State);
            }
            Run(d.SkidSeconds + 0.1f, p);
            Assert.AreEqual(CreatureState.Retreat, brain.State);
        }

        [Test]
        public void BloodAttractsItButLate()
        {
            var blood = new Vector3(7f, 0f, 7f);
            var p = new Percepts { SmellsBlood = true, BloodPosition = blood, Arrived = true };
            for (float t = 0f; t < d.BloodDelay - 1f; t += Dt)
            {
                brain.Tick(Dt, p);
                Assert.AreNotEqual(blood, brain.Goal, "Da margen para levantar a quien ha caído");
            }
            for (float t = 0f; t < 40f && brain.Goal != blood; t += Dt) brain.Tick(Dt, p);
            Assert.AreEqual(blood, brain.Goal);
        }

        [Test]
        public void WitnessedHideoutEntryTriggersImmediateInspectAndUnmask()
        {
            var hideout = new Vector3(4f, 0f, 4f);
            var b = new GoatBrain(d, new CreatureHabitat(Rooms, new[] { hideout }), 7);
            b.Tick(Dt, default);

            // El Cabrío ve a la presa dentro de un escondite conocido (CreatureSenses.KnowsHideout -> SeesPrey + Certain en el escondite).
            var witnessed = new Percepts
            {
                Self = new Vector3(4f, 0f, 0f),
                SeesPrey = true,
                Certain = true,
                PreyId = 9,
                PreyPosition = hideout,
                PreyDistance = 4f,
                PreyInHideout = true,
            };
            b.Tick(Dt, witnessed);
            for (float t = 0f; t < d.AlertSeconds + 0.2f; t += Dt) b.Tick(Dt, witnessed);
            Assert.AreEqual(CreatureState.Inspect, b.State, "Al ver entrar al escondite debe ir a registrarlo");
            Assert.AreEqual(hideout, b.Goal);

            // Al llegar al escondite, lo saca y ataca.
            bool struck = false;
            for (float t = 0f; t < 2f && !struck; t += Dt)
            {
                b.Tick(Dt, new Percepts { Self = hideout + Vector3.back * 0.5f, Arrived = true, SmellsHidden = true, HiddenId = 9, SeesPrey = true, Certain = true, PreyId = 9, PreyPosition = hideout });
                struck = b.TakeAction() == CreatureAction.Strike;
            }
            Assert.IsTrue(struck, "Debe sacar al jugador que vio esconderse");
            Assert.AreEqual(9UL, b.Unmasked);
        }

        /// <summary>De pie junto a un escondite no se está escondido: antes lo registraba vacío una y otra vez y nunca atacaba.</summary>
        [Test]
        public void StandingNextToAHideoutDoesNotProtect()
        {
            var hideout = new Vector3(0f, 0f, 6f);
            var b = new GoatBrain(d, new CreatureHabitat(Rooms, new[] { hideout }), 7);
            var p = Seen(hideout + Vector3.right * 0.5f);
            for (float t = 0f; t < 10f && b.State != CreatureState.Pounce; t += Dt)
            {
                b.Tick(Dt, p);
                Assert.AreNotEqual(CreatureState.Inspect, b.State, b.Reason);
            }
            Assert.AreEqual(CreatureState.Pounce, b.State, b.Reason);
        }

        [Test]
        public void UnwitnessedHideoutIsInspectedOnlyWithNearbyClueNotOmnisciently()
        {
            var hideout = new Vector3(8f, 0f, 8f);
            var b = new GoatBrain(d, new CreatureHabitat(Rooms, new[] { hideout }), 7);
            b.Tick(Dt, default);

            var sure = SomethingWaits.World.MatchDifficultySettings.DefaultNormal;
            sure.HideoutFindChance = 1f; // la probabilidad se prueba en HideoutOddsTests
            b.SetDifficulty(sure);

            // Sin pistas cerca del escondite: un ruido lejano no hace que inspeccione el escondite.
            b.Tick(Dt, new Percepts { Heard = true, NoisePosition = new Vector3(0f, 0f, 2f), NoiseLoudness = 12f });
            b.Tick(Dt, new Percepts { Self = new Vector3(0f, 0f, 2f), Arrived = true });
            Assert.AreNotEqual(CreatureState.Inspect, b.State, "Sin evidencia cercana no debe revisar el escondite");

            // Ruido justo junto al escondite: acumula sospecha, pasa a Inspect y al llegar lo descubre.
            b.Tick(Dt, new Percepts { Self = new Vector3(4f, 0f, 8f), Heard = true, NoisePosition = hideout + Vector3.left * 0.6f, NoiseLoudness = 14f });
            b.Tick(Dt, new Percepts { Self = hideout + Vector3.left * 0.6f, Arrived = true });
            Assert.AreEqual(CreatureState.Inspect, b.State);
            Assert.AreEqual(hideout, b.Goal);

            bool struck = false;
            for (float t = 0f; t < d.InspectSeconds + 0.5f && !struck; t += Dt)
            {
                b.Tick(Dt, new Percepts { Self = hideout + Vector3.left * 0.5f, Arrived = true, SmellsHidden = true, HiddenId = 6 });
                struck = b.TakeAction() == CreatureAction.Strike;
            }
            Assert.IsTrue(struck, "Con pista real junto al escondite debe descubrir al jugador");
            Assert.AreEqual(6UL, b.Unmasked);
        }

        [Test]
        public void RetreatAfterAttackRunsFasterToRepositionBeforeHuntingAgain()
        {
            Until(CreatureState.Pounce, Seen(Vector3.forward * 6f));
            brain.TakeAction();
            brain.Tick(Dt, Seen(Vector3.forward * 6f, Vector3.forward * 4.8f));
            Assert.AreEqual(CreatureAction.Strike, brain.TakeAction());
            brain.OnStrikeResolved(true);
            Run(d.HitRecoverSeconds + 0.1f, default);

            Assert.AreEqual(CreatureState.Retreat, brain.State);
            Assert.AreEqual(d.RetreatSpeed, brain.Speed, "Debe correr rápido para reposicionarse tras el ataque");
            Assert.Greater(d.RetreatSpeed, d.ChaseSpeed, "La retirada de reposicionamiento debe ser ágil");
            Run(d.PostAttackRetreatSeconds + 0.2f, default);
            Assert.AreEqual(CreatureState.Roam, brain.State, "Tras el periodo breve vuelve a acechar");
        }
    }
}
