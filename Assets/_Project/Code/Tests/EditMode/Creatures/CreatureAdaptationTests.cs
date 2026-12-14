using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using SomethingWaits.Creatures.Core;
using SomethingWaits.Creatures.Guest;
using SomethingWaits.Creatures.Tracker;
using SomethingWaits.Inventory;
using SomethingWaits.Missions;
using SomethingWaits.World;
using Unity.Netcode;
using UnityEngine;

namespace SomethingWaits.Tests.EditMode.Creatures
{
    /// <summary>
    /// Pruebas deterministas de adaptación a circuitos observados (incluyendo oclusiones breves por mesas,
    /// contrajuego por cambio de dirección, sospecha en escondites, reinicio D-10 y autoridad del host).
    /// </summary>
    public class CreatureAdaptationTests
    {
        private const float Dt = 0.1f;

        private static readonly Vector3[] Rounds =
        {
            new(0, 0, 0), new(10, 0, 0), new(0, 0, 12), new(-10, 0, 5), new(15, 0, 15),
        };

        private static readonly Vector3[] Hideouts =
        {
            new(5, 0, 5), new(12, 0, 12), new(-8, 0, 2), new(2, 0, -6),
        };

        private static void FeedCircularWalk(
            CreatureAdaptationMemory memory,
            Vector3 center,
            float radius,
            int loops,
            bool seen,
            bool briefOcclusionsPerSide = false,
            int stepsPerLoop = 24)
        {
            int totalSteps = loops * stepsPerLoop + 2;
            for (int i = 0; i <= totalSteps; i++)
            {
                float angle = (i / (float)stepsPerLoop) * Mathf.PI * 2f;
                Vector3 pos = center + new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius);
                // Simula que un monitor/mesa oculta brevemente al jugador durante 3 ticks (0.3s) en dos esquinas por vuelta.
                bool occluded = briefOcclusionsPerSide && ((i % 12) is 5 or 6 or 7);
                bool seesNow = seen && !occluded;
                var p = new Percepts
                {
                    Self = center + new Vector3(0f, 0f, -radius - 2f),
                    SeesPrey = seesNow,
                    Certain = seesNow,
                    PreyId = 1,
                    PreyPosition = seesNow ? pos : Vector3.zero,
                    PreyDistance = seesNow ? Vector3.Distance(pos, center + new Vector3(0f, 0f, -radius - 2f)) : 0f,
                };
                memory.Observe(Dt, p);
            }
        }

        [Test]
        public void SingleAmbiguousLoopDoesNotTriggerInstantAdaptation()
        {
            var memory = new CreatureAdaptationMemory(AdaptationSettings.Default, new CreatureHabitat(Rounds, Hideouts));
            FeedCircularWalk(memory, Vector3.zero, 3f, loops: 1, seen: true);

            Assert.AreEqual(1, memory.ObservedLoopCount);
            Assert.Less(memory.LoopConfidence, memory.Settings.LoopInterceptThreshold, "Una sola vuelta no debe bastar para adaptarse");
            Assert.IsFalse(memory.TryGetInterceptGoal(new Vector3(0, 0, -5), new Vector3(3, 0, 0), out _));
        }

        [Test]
        public void RepeatedObservedLoopWithBriefObstacleOcclusionsTriggersReverseFlankIntercept()
        {
            var memory = new CreatureAdaptationMemory(AdaptationSettings.Default, new CreatureHabitat(Rounds, Hideouts));
            FeedCircularWalk(memory, Vector3.zero, 3f, loops: 2, seen: true, briefOcclusionsPerSide: true);

            Assert.GreaterOrEqual(memory.ObservedLoopCount, 2, "Debe tolerar oclusiones breves detrás de la mesa");
            Assert.GreaterOrEqual(memory.LoopConfidence, memory.Settings.LoopInterceptThreshold);

            // Criatura detrás en -60°, presa en 0° moviéndose CCW (+1): el punto de corte debe ir en sentido inverso (~ -165°).
            Vector3 preyPos = new(3f, 0f, 0f);
            Vector3 selfPos = new(1.5f, 0f, -2.6f);
            bool intercepted = memory.TryGetInterceptGoal(selfPos, preyPos, out Vector3 cutGoal);
            Assert.IsTrue(intercepted, "Tras 2 vueltas observadas debe intentar cortar por el lado opuesto");
            Assert.Greater(Vector3.Distance(cutGoal, preyPos), 2.0f, "El corte no debe apuntar al mismo sitio que la presa");

            // Comprueba que el ángulo de cutGoal respecto a selfPos está en sentido inverso (-loopWinding).
            float selfAngle = Mathf.Atan2(selfPos.z, selfPos.x) * Mathf.Rad2Deg;
            float cutAngle = Mathf.Atan2(cutGoal.z, cutGoal.x) * Mathf.Rad2Deg;
            float delta = Mathf.DeltaAngle(selfAngle, cutAngle);
            Assert.Less(delta * memory.LoopWinding, -30f, $"El destino de corte debe obligar a girar en sentido contrario (delta={delta:0.0}°, winding={memory.LoopWinding})");
        }

        [Test]
        public void UnseenCircuitAndLongOcclusionNeverCountAsLearned()
        {
            var memory = new CreatureAdaptationMemory(AdaptationSettings.Default, new CreatureHabitat(Rounds, Hideouts));
            FeedCircularWalk(memory, Vector3.zero, 3f, loops: 3, seen: false);

            Assert.Zero(memory.ObservedLoopCount);
            Assert.Zero(memory.LoopConfidence);
            Assert.IsFalse(memory.HasLastKnown);

            // Una vista inicial + interrupción larga (> BriefOcclusionGraceSeconds) tampoco debe cerrar un bucle.
            FeedCircularWalk(memory, Vector3.zero, 3f, loops: 0, seen: true, stepsPerLoop: 12);
            for (int i = 0; i < 40; i++) memory.Observe(Dt, default); // 4.0s sin ver (> 2.6s)
            memory.Observe(Dt, new Percepts { SeesPrey = true, Certain = true, PreyId = 1, PreyPosition = new Vector3(3f, 0f, 0f), PreyDistance = 4f });
            Assert.Zero(memory.ObservedLoopCount, "Una interrupción larga no debe cerrar un circuito no visto");
        }

        [Test]
        public void LosingSightNeverRevealsCurrentPlayerPosition()
        {
            var memory = new CreatureAdaptationMemory(AdaptationSettings.Default, new CreatureHabitat(Rounds, Hideouts));
            Vector3 lastSeen = new(4f, 0f, 4f);
            memory.Observe(Dt, new Percepts { SeesPrey = true, Certain = true, PreyId = 2, PreyPosition = lastSeen, PreyDistance = 4f });
            Assert.IsTrue(memory.HasLastKnown);
            Assert.AreEqual(lastSeen, memory.LastKnownPosition);

            memory.Observe(Dt, new Percepts { SeesPrey = false, PreyPosition = new Vector3(40f, 0f, 40f), PreyDistance = 40f });
            Assert.AreEqual(lastSeen, memory.LastKnownPosition, "Perder de vista no debe revelar la posición real actual");
        }

        [Test]
        public void ReversingDirectionOrLeavingLoopCancelsIntercept()
        {
            var memory = new CreatureAdaptationMemory(AdaptationSettings.Default, new CreatureHabitat(Rounds, Hideouts));
            FeedCircularWalk(memory, Vector3.zero, 3f, loops: 2, seen: true);

            Vector3 selfPos = new(1.5f, 0f, -2.6f);
            Vector3 preyStart = new(3f, 0f, 0f);
            Assert.IsTrue(memory.TryGetInterceptGoal(selfPos, preyStart, out _));
            Assert.IsTrue(memory.IsIntercepting);

            // El jugador invierte claramente el sentido (CW en lugar de CCW) durante 0.7s.
            for (int i = 1; i <= 8; i++)
            {
                float angle = -(i / 24f) * Mathf.PI * 2f;
                Vector3 pos = new(Mathf.Cos(angle) * 3f, 0f, Mathf.Sin(angle) * 3f);
                memory.Observe(Dt, new Percepts { Self = selfPos, SeesPrey = true, Certain = true, PreyId = 1, PreyPosition = pos, PreyDistance = 4f });
                memory.TryGetInterceptGoal(selfPos, pos, out _);
            }
            Assert.IsFalse(memory.IsIntercepting, "Invertir el sentido debe cancelar la predicción de corte");

            // Si abandona la zona de la mesa también cancela el corte.
            FeedCircularWalk(memory, Vector3.zero, 3f, loops: 2, seen: true);
            for (int i = 0; i < 100; i++) memory.Observe(Dt, default); // pasa el enfriamiento
            FeedCircularWalk(memory, Vector3.zero, 3f, loops: 2, seen: true);
            Assert.IsTrue(memory.TryGetInterceptGoal(selfPos, preyStart, out _));
            Assert.IsFalse(memory.TryGetInterceptGoal(selfPos, new Vector3(15f, 0f, 15f), out _));
            Assert.IsFalse(memory.IsIntercepting);
        }

        [Test]
        public void GuestBrainContinuesInterceptThroughTurnBlindSpotAndResetsNextMatch()
        {
            var d = ScriptableObject.CreateInstance<GuestDefinition>();
            try
            {
                var habitat = new CreatureHabitat(Rounds, Hideouts);
                var brain = new GuestBrain(d, habitat, 13);
                brain.Tick(Dt, default);

                var seen = new Percepts { Self = new Vector3(0, 0, -4), SeesPrey = true, Certain = true, PreyId = 5, PreyPosition = new Vector3(3, 0, 0), PreyDistance = 4.2f };
                brain.Tick(Dt, seen);
                for (float t = 0f; t < d.WarnSeconds + 0.3f; t += Dt) brain.Tick(Dt, seen);
                Assert.AreEqual(CreatureState.Chase, brain.State);

                bool adapted = false;
                Vector3 cutDestination = default;
                for (int i = 0; i <= 54; i++)
                {
                    float angle = (i / 24f) * Mathf.PI * 2f;
                    Vector3 preyPos = new(Mathf.Cos(angle) * 3f, 0f, Mathf.Sin(angle) * 3f);
                    Vector3 selfPos = new(Mathf.Cos(angle - 0.9f) * 3.5f, 0f, Mathf.Sin(angle - 0.9f) * 3.5f);
                    brain.Tick(Dt, new Percepts
                    {
                        Self = selfPos,
                        SeesPrey = true,
                        Certain = true,
                        PreyId = 5,
                        PreyPosition = preyPos,
                        PreyDistance = Vector3.Distance(selfPos, preyPos),
                    });
                    if (brain.State == CreatureState.Chase && brain.Adaptation.IsIntercepting && Vector3.Distance(brain.Goal, preyPos) > 2f)
                    {
                        adapted = true;
                        cutDestination = brain.Goal;
                        break;
                    }
                }
                Assert.IsTrue(adapted, "El Huésped debe activar un corte al observar 2 vueltas");

                // Al girar hacia el otro lado de la mesa deja de ver a la presa y oye un paso detrás:
                // debe mantener su destino de corte durante la ventana acotada sin desviarse al ruido trasero.
                for (int k = 0; k < 10; k++)
                {
                    brain.Tick(Dt, new Percepts
                    {
                        Self = new Vector3(2f, 0f, -2.5f),
                        SeesPrey = false,
                        Heard = true,
                        NoisePosition = new Vector3(3f, 0f, 1f),
                        NoiseLoudness = 12f,
                    });
                }
                Assert.AreEqual(CreatureState.Chase, brain.State, "No debe abortar el corte al girar la espalda");
                Assert.AreEqual(cutDestination, brain.Goal, "Un ruido detrás no debe sabotear el corte activo");

                // Nueva partida = memoria en cero (D-10).
                var nextMatch = new GuestBrain(d, habitat, 13);
                Assert.Zero(nextMatch.Adaptation.ObservedLoopCount);
                Assert.Zero(nextMatch.Adaptation.LoopConfidence);
            }
            finally
            {
                Object.DestroyImmediate(d);
            }
        }

        [Test]
        public void EvidenceBuildsSuspicionDecaysOverTimeAndRespectsHideoutCooldownAndLimit()
        {
            var memory = new CreatureAdaptationMemory(AdaptationSettings.Default, new CreatureHabitat(Rounds, Hideouts));
            var list = new List<Vector3>();

            memory.GetSuspiciousHideouts(Hideouts[0], 15f, list, 4);
            CollectionAssert.IsEmpty(list);

            memory.Observe(Dt, new Percepts { Heard = true, NoisePosition = new Vector3(30, 0, 30), NoiseLoudness = 12f });
            Assert.Zero(memory.GetHideoutSuspicion(Hideouts[0]));

            memory.Observe(Dt, new Percepts { Heard = true, NoisePosition = Hideouts[0] + Vector3.right * 0.5f, NoiseLoudness = 12f });
            memory.Observe(Dt, new Percepts { SmellsTrail = true, TrailPosition = Hideouts[1] + Vector3.forward * 0.5f });
            memory.Observe(Dt, new Percepts { Heard = true, NoisePosition = Hideouts[2] + Vector3.left * 0.5f, NoiseLoudness = 12f });

            Assert.IsTrue(memory.HasHideoutEvidence(Hideouts[0]));
            memory.GetSuspiciousHideouts(Hideouts[0], 30f, list, 4);
            Assert.LessOrEqual(list.Count, memory.Settings.MaxHideoutsPerSearch);
            Assert.AreEqual(Hideouts[0], list[0]);

            memory.MarkHideoutInspected(Hideouts[0]);
            Assert.IsTrue(memory.IsHideoutOnCooldown(Hideouts[0]));
            Assert.Zero(memory.GetHideoutSuspicion(Hideouts[0]));

            float beforeDecay = memory.GetHideoutSuspicion(Hideouts[1]);
            for (int i = 0; i < 400; i++) memory.Observe(Dt, default);
            Assert.Less(memory.GetHideoutSuspicion(Hideouts[1]), beforeDecay);
            Assert.Zero(memory.GetHideoutSuspicion(Hideouts[1]));
        }

        [Test]
        public void TrackerBrainAdaptsChaseRouteAfterObservedLoopingAndStartsFreshNextMatch()
        {
            var d = ScriptableObject.CreateInstance<TrackerDefinition>();
            try
            {
                d.StalkChance = 0f;
                d.PounceCooldown = 999f;
                var habitat = new CreatureHabitat(Rounds, Hideouts);
                var brain = new TrackerBrain(d, habitat, 11);
                brain.Tick(Dt, default);

                var firstSeen = new Percepts { Self = new Vector3(0, 0, -5), SeesPrey = true, Certain = true, PreyId = 4, PreyPosition = new Vector3(3, 0, 0), PreyDistance = 5.8f };
                brain.Tick(Dt, firstSeen);
                for (float t = 0f; t < d.AlertSeconds + 0.3f; t += Dt) brain.Tick(Dt, firstSeen);
                Assert.AreEqual(CreatureState.Chase, brain.State);

                bool adaptedGoalObserved = false;
                for (int i = 0; i <= 54; i++)
                {
                    float angle = (i / 24f) * Mathf.PI * 2f;
                    Vector3 preyPos = new(Mathf.Cos(angle) * 3f, 0f, Mathf.Sin(angle) * 3f);
                    Vector3 selfPos = new(Mathf.Cos(angle - 1.0f) * 3.8f, 0f, Mathf.Sin(angle - 1.0f) * 3.8f);
                    brain.Tick(Dt, new Percepts
                    {
                        Self = selfPos,
                        SeesPrey = true,
                        Certain = true,
                        PreyId = 4,
                        PreyPosition = preyPos,
                        PreyDistance = Vector3.Distance(selfPos, preyPos),
                    });
                    if (brain.State == CreatureState.Chase && brain.Adaptation.IsIntercepting && Vector3.Distance(brain.Goal, preyPos) > 2f)
                        adaptedGoalObserved = true;
                }

                Assert.IsTrue(adaptedGoalObserved, "El Rastreador debe adaptar la ruta de persecución tras observar vueltas repetidas");

                var nextMatchBrain = new TrackerBrain(d, habitat, 11);
                Assert.Zero(nextMatchBrain.Adaptation.LoopConfidence);
                Assert.Zero(nextMatchBrain.Adaptation.ObservedLoopCount);
            }
            finally
            {
                Object.DestroyImmediate(d);
            }
        }

        [Test]
        public void NetworkMissionAndCreatureStateVariablesAreServerWriteOnly()
        {
            var types = new[] { typeof(LabMission), typeof(NetworkGenerator), typeof(NetworkPickup), typeof(CreatureAgent) };
            foreach (var type in types)
            {
                var go = new GameObject(type.Name);
                try
                {
                    var comp = go.AddComponent(type);
                    var fields = type.GetFields(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                    foreach (var field in fields)
                    {
                        if (!typeof(NetworkVariableBase).IsAssignableFrom(field.FieldType)) continue;
                        var nv = (NetworkVariableBase)field.GetValue(comp);
                        Assert.IsNotNull(nv, $"{type.Name}.{field.Name} es nulo");
                        Assert.AreEqual(NetworkVariableWritePermission.Server, nv.WritePerm,
                            $"{type.Name}.{field.Name} debe ser solo escritura del host/servidor");
                    }
                }
                finally
                {
                    Object.DestroyImmediate(go);
                }
            }
        }
    }
}
