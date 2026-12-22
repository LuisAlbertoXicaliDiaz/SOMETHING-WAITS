using System.Collections;
using System.Linq;
using NUnit.Framework;
using SomethingWaits.Creatures.Core;
using SomethingWaits.Creatures.Goat;
using SomethingWaits.Players;
using SomethingWaits.World;
using UnityEngine;
using UnityEngine.TestTools;

namespace SomethingWaits.Tests.PlayMode
{
    /// <summary>Criaturas elegidas en el menú: salen las que tocan, y dos a la vez no se estorban.</summary>
    public class MatchChoiceTests : HostSceneFixture
    {
        protected override string SceneToLoad => LabCaptureTests.LabScene;
        protected override string CreatureId => null;

        [UnityTearDown]
        public IEnumerator CleanChoices()
        {
            MatchSetup.Reset();
            yield return null;
        }

        [UnityTest]
        public IEnumerator TwoChosenCreaturesHuntTogether()
        {
            yield return WaitGrounded();
            MatchSetup.Toggle("cabrio");
            MatchSetup.Toggle("observador");
            var spawner = Object.FindAnyObjectByType<CreatureSpawner>();
            CollectionAssert.AreEqual(new[] { "cabrio", "observador" }, spawner.ServerChooseAll(7, 2));
            var goat = spawner.ServerSpawn(new Vector3(0f, 0f, -8f), 7, spawner.ChosenIds[0]);
            var watcher = spawner.ServerSpawn(new Vector3(9f, 0f, -8f), 8, spawner.ChosenIds[1]);
            Assert.AreEqual(2, CreatureAgent.All.Count);
            Assert.AreEqual(2, spawner.Spawned.Count);
            Assert.IsNotNull(goat.GetComponent<GoatJumpscare>());
            Assert.IsNotNull(watcher.GetComponent<SomethingWaits.Creatures.Observer.ObserverJumpscare>());
            yield return TeleportLocal(new Vector3(0f, 0.05f, 2f));
            float end = Time.time + 30f;
            while (Time.time < end && !player.GetComponent<PlayerVitals>().IsDowned)
            {
                StimulusService.TryEmit(StimulusType.StructureHit, player.transform.position, LocalClientId);
                yield return new WaitForSeconds(2f);
            }
            Assert.IsTrue(goat.IsSpawned && watcher.IsSpawned);
            Assert.IsTrue(player.GetComponent<PlayerVitals>().IsDowned,
                $"Entre las dos lo alcanzan. Cabrío {goat.State}/{goat.Brain.Reason} en {goat.transform.position}; Observador {watcher.State}/{watcher.Brain.Reason} en {watcher.transform.position}");
        }

        [UnityTest]
        public IEnumerator AloneOnlyTheFirstChosenComes()
        {
            yield return WaitGrounded();
            MatchSetup.Toggle("cabrio");
            MatchSetup.Toggle("observador");
            var spawner = Object.FindAnyObjectByType<CreatureSpawner>();
            CollectionAssert.AreEqual(new[] { "cabrio" }, spawner.ServerChooseAll(7, 1), "D-06: en solitario, una");
        }

        [UnityTest]
        public IEnumerator RandomNeverPairsResidentAndClimber()
        {
            yield return WaitGrounded();
            MatchSetup.SetDifficulty(MatchDifficulty.Dificil);
            var spawner = Object.FindAnyObjectByType<CreatureSpawner>();
            var ids = spawner.ServerChooseAll(3, 3);
            Assert.AreEqual(2, ids.Count, "En Difícil con compañía, dos al azar");
            Assert.AreNotEqual(ids[0], ids[1]);
            Assert.IsFalse(MatchSetup.Forbidden(ids[0], ids[1]));
        }

        [UnityTest]
        public IEnumerator RandomStaysConsistentAcrossConsecutiveMatchesWithoutStuckChoices()
        {
            yield return WaitGrounded();
            MatchSetup.Reset();
            MatchSetup.SetDifficulty(MatchDifficulty.Dificil);
            Assert.IsTrue(MatchSetup.IsRandom, "Al empezar, Al azar está activo");
            Assert.IsEmpty(MatchSetup.Resolve(2), "En Al azar, Resolve devuelve vacío");

            var spawner = Object.FindAnyObjectByType<CreatureSpawner>();
            var history = new CreatureMatchHistory();
            var rules = CreatureHistoryRules.Default;
            string prevPair = null;
            for (int match = 0; match < 6; match++)
            {
                var ids = spawner.Roster.PickWithHistory(2, 100 + match * 13, history, rules);
                Assert.AreEqual(2, ids.Length);
                Assert.IsFalse(MatchSetup.Forbidden(ids[0], ids[1]));
                string pair = string.Compare(ids[0], ids[1], System.StringComparison.OrdinalIgnoreCase) <= 0
                    ? $"{ids[0]}+{ids[1]}" : $"{ids[1]}+{ids[0]}";
                Assert.AreNotEqual(prevPair, pair, $"Partida {match}: no repite la pareja anterior");
                prevPair = pair;
                history.Record(ids, rules.MaxHistoryEntries);
            }
        }
    }

    /// <summary>Partida del usuario (2026-12-14): durante el susto la cámara se movía y el suelo cortaba la cara.</summary>
    public class JumpscareCameraTests : HostSceneFixture
    {
        protected override string SceneToLoad => LabCaptureTests.LabScene;
        protected override string CreatureId => "cabrio";

        [UnityTest]
        public IEnumerator TheViewHoldsStillAndShowsOnlyTheCreature()
        {
            yield return WaitGrounded();
            yield return TeleportLocal(new Vector3(0f, 0.05f, 2f));
            var agent = Object.FindAnyObjectByType<CreatureSpawner>().ServerSpawn(new Vector3(0f, 0f, 3.5f), 11);
            var vitals = player.GetComponent<PlayerVitals>();
            var cam = player.GetComponent<PlayerCameraRig>().PlayerCamera;
            int mask = cam.cullingMask;
            yield return null;
            var scare = agent.GetComponent<CreatureJumpscare>();
            Assert.IsTrue(vitals.ServerHit(agent.transform.position), "Lo derriba");
            scare.Play(cam);
            Vector3 eye = cam.transform.localPosition;
            float lowest = eye.y;
            bool onlyCreature = false;
            var input = player.GetComponent<PlayerInputReader>();
            while (scare.IsPlaying)
            {
                // Mueve el ratón y se arrastra: no debe notarse.
                input.Simulated = new PlayerInputFrame { Move = Vector2.up, Look = new Vector2(40f, -25f) };
                yield return null;
                if (!scare.IsPlaying) break;
                lowest = Mathf.Min(lowest, cam.transform.localPosition.y);
                if (scare.ShowsFace) onlyCreature |= cam.cullingMask == 1 << CreatureJumpscare.FaceLayer;
            }
            input.Simulated = null;
            Assert.AreEqual(eye.y, lowest, 0.02f, "La vista no baja al suelo mientras está la cara");
            Assert.IsTrue(onlyCreature, "Con la cara encima solo se dibuja la criatura");
            Assert.AreEqual(mask, cam.cullingMask, "Y luego vuelve a verse todo");
            foreach (var r in agent.GetComponentsInChildren<Renderer>(true)) Assert.AreNotEqual(CreatureJumpscare.FaceLayer, r.gameObject.layer, r.name);
            yield return new WaitForSeconds(1f);
            Assert.Less(cam.transform.localPosition.y, eye.y - 0.5f, "Después sí cae al suelo, derribado");
        }
    }
}
