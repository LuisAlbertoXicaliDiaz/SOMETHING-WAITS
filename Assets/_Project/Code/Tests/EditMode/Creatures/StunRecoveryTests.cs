using System;
using NUnit.Framework;
using SomethingWaits.Creatures.Climber;
using SomethingWaits.Creatures.Core;
using SomethingWaits.Creatures.Goat;
using SomethingWaits.Creatures.Swine;
using SomethingWaits.Creatures.Guest;
using SomethingWaits.Creatures.Observer;
using SomethingWaits.Creatures.Resident;
using SomethingWaits.Creatures.Tracker;
using UnityEngine;
using Object = UnityEngine.Object;
using S = SomethingWaits.Creatures.Core.CreatureState;

namespace SomethingWaits.Tests.EditMode.Creatures
{
    /// <summary>Al despertar de un dardo, ninguna criatura se queda parada, esté como esté y aunque no perciba nada.</summary>
    public class StunRecoveryTests
    {
        private const float Dt = 0.1f;
        private static readonly Vector3 Offset = new(50, 0, 50);
        private static readonly Vector3[] Rooms = { Offset, Offset + new Vector3(8, 0, 0), Offset + new Vector3(0, 0, 14), Offset + new Vector3(-20, 0, 5), Offset + new Vector3(30, 0, 30) };
        private static readonly Vector3[] Hideouts = { Offset + new Vector3(3, 0, 2), Offset + new Vector3(6, 0, 8) };
        private static readonly Vector3[] Ducts = { Offset + new Vector3(1, 0, 0), Offset + new Vector3(20, 0, 0) };

        private ScriptableObject definition;

        [TearDown] public void TearDown() => Object.DestroyImmediate(definition);

        private CreatureBrain Make(string who, int seed)
        {
            if (definition != null) Object.DestroyImmediate(definition);
            var habitat = new CreatureHabitat(Rooms, Hideouts, Ducts);
            switch (who)
            {
                case "Tracker": { var d = ScriptableObject.CreateInstance<TrackerDefinition>(); definition = d; return new TrackerBrain(d, habitat, seed); }
                case "Guest": { var d = ScriptableObject.CreateInstance<GuestDefinition>(); definition = d; return new GuestBrain(d, habitat, seed); }
                case "Observer": { var d = ScriptableObject.CreateInstance<ObserverDefinition>(); definition = d; return new ObserverBrain(d, habitat, seed); }
                case "Climber": { var d = ScriptableObject.CreateInstance<ClimberDefinition>(); definition = d; return new ClimberBrain(d, habitat, seed); }
                case "Resident": { var d = ScriptableObject.CreateInstance<ResidentDefinition>(); definition = d; return new ResidentBrain(d, habitat, seed); }
                case "Swine": { var d = ScriptableObject.CreateInstance<SwineDefinition>(); definition = d; return new SwineBrain(d, habitat, seed); }
                default: { var d = ScriptableObject.CreateInstance<GoatDefinition>(); definition = d; return new GoatBrain(d, habitat, seed); }
            }
        }

        /// <summary>Percepciones sueltas, mantenidas un rato, hasta que la criatura llega al estado pedido.</summary>
        private CreatureBrain Reach(string who, S wanted)
        {
            for (int seed = 1; seed <= 40; seed++)
            {
                var brain = Make(who, seed);
                var random = new System.Random(seed);
                int kind = 0, hold = 0;
                Vector3 self = Offset, at = Offset;
                float distance = 5f;
                for (int tick = 0; tick < 6000; tick++)
                {
                    if (hold-- <= 0)
                    {
                        kind = random.Next(10);
                        hold = random.Next(1, 40);
                        distance = new[] { 0.5f, 1.2f, 4f, 10f, 15f }[random.Next(5)];
                        at = self + new Vector3(0, 0, distance);
                    }
                    var p = new Percepts { Self = self };
                    switch (kind)
                    {
                        case 1: p.Arrived = true; break;
                        case 2: p.Heard = true; p.NoisePosition = at; p.NoiseLoudness = 15f; break;
                        case 3:
                        case 4: p.SeesPrey = true; p.Certain = kind == 3; p.PreyId = 3; p.PreyPosition = at; p.PreyDistance = distance; break;
                        case 5: p.InLight = true; p.LightFrom = at; break;
                        case 6: p.SmellsTrail = true; p.TrailPosition = at; p.TrailTime = tick; p.TrailScent = 3; break;
                        case 7: p.Arrived = true; p.SmellsHidden = true; p.HiddenId = 3; p.HiddenShowsLight = true; break;
                        case 8: p.SeesPrey = p.Certain = p.Observed = true; p.PreyId = 3; p.PreyPosition = at; p.PreyDistance = p.ObserverDistance = distance; break;
                    }
                    brain.Tick(Dt, p);
                    if (p.Arrived) self = brain.Goal;
                    if (brain.TakeAction() == CreatureAction.Strike) brain.OnStrikeResolved(random.Next(2) == 0);
                    if (brain.State == wanted) return brain;
                }
            }
            return null;
        }

        [TestCase("Tracker", S.Roam, S.Investigate, S.Track, S.Alert, S.Chase, S.Attack, S.Search, S.Retreat, S.Stalk, S.Pounce, S.Inspect, S.Duct)]
        [TestCase("Guest", S.Roam, S.Listen, S.Investigate, S.Search, S.Inspect, S.Stalk, S.Alert, S.Chase, S.Attack, S.Retreat)]
        [TestCase("Observer", S.Roam, S.Investigate, S.Stalk, S.Search, S.Attack, S.Frozen, S.Retreat)]
        [TestCase("Climber", S.Roam, S.Listen, S.Investigate, S.Stalk, S.Pounce, S.Retreat, S.Duct)]
        [TestCase("Resident", S.Roam, S.Listen, S.Investigate, S.Alert, S.Chase, S.Attack, S.Search, S.Retreat)]
        [TestCase("Goat", S.Feed, S.Roam, S.Investigate, S.Alert, S.Chase, S.Inspect, S.Attack, S.Pounce, S.Search, S.Retreat)]
        [TestCase("Swine", S.Feed, S.Roam, S.Investigate, S.Alert, S.Chase, S.Inspect, S.Attack, S.Search, S.Retreat)]
        public void MovesAgainAfterADart(string who, params S[] states)
        {
            var stuck = new System.Text.StringBuilder();
            foreach (var state in states)
            {
                var brain = Reach(who, state);
                if (brain == null) { stuck.AppendLine($"{state}: no se alcanza"); continue; }
                brain.OnStunned();
                Vector3 self = Offset;
                bool moves = false;
                for (float t = 0f; t < 10f && !moves; t += Dt)
                {
                    brain.Tick(Dt, new Percepts { Self = self });
                    moves = brain.State != S.Recover && (brain.Speed > 0f || IsAtRest(who, brain.State));
                }
                if (!moves) stuck.AppendLine($"{state}: parada en {brain.State} ({brain.Reason})");
            }
            Assert.IsEmpty(stuck.ToString());
        }

        /// <summary>Su forma normal de estar quieta: el Residente fundido con la pared, el Cabrío comiendo.</summary>
        private static bool IsAtRest(string who, S state) => who == "Resident" && state == S.Listen || who == "Goat" && state == S.Feed;

        [Test]
        public void GuestStunnedOnItsWayToANoiseWalksAgain()
        {
            var brain = Make("Guest", 7);
            brain.Tick(Dt, default);
            brain.Tick(Dt, new Percepts { Heard = true, NoisePosition = Offset, NoiseLoudness = 10f });
            for (int i = 0; i < 40 && brain.State != S.Investigate; i++) brain.Tick(Dt, default);
            Assert.AreEqual(S.Investigate, brain.State);
            brain.OnStunned();
            for (int i = 0; i < 90; i++) brain.Tick(Dt, default);
            Assert.Greater(brain.Speed, 0f, brain.State + ": " + brain.Reason);
        }

        /// <summary>Sin haber visto a nadie no tiene un "último sitio": vuelve a lo suyo, no al origen del mapa.</summary>
        [TestCase("Resident")]
        [TestCase("Goat")]
        [TestCase("Swine")]
        public void DartedWhileCalmItDoesNotWanderToNowhere(string who)
        {
            var brain = Make(who, 7);
            var p = new Percepts { Self = Offset };
            brain.Tick(Dt, p);
            brain.OnStunned();
            brain.OnStunned(); // un segundo dardo encima no cambia nada
            for (int i = 0; i < 90; i++)
            {
                brain.Tick(Dt, p);
                if (brain.Speed > 0f) Assert.IsTrue(Array.Exists(Rooms, r => Vector3.Distance(r, brain.Goal) < 8f), brain.Reason + " → " + brain.Goal);
            }
        }
    }
}
