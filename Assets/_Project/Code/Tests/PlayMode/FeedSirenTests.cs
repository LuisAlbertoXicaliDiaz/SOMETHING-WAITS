using System.Collections;
using NUnit.Framework;
using SomethingWaits.Creatures.Core;
using SomethingWaits.World;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.TestTools;

namespace SomethingWaits.Tests.PlayMode
{
    /// <summary>
    /// Sirena de comida del Bioterio en el laboratorio real (usuario, 2026-12-24): cada criatura que anda por el suelo
    /// acude, come y después vuelve a lo suyo.
    /// </summary>
    public abstract class FeedSirenTests : HostSceneFixture
    {
        protected override string SceneToLoad => LabCaptureTests.LabScene;

        private static readonly Vector3 Away = new(0f, 0.05f, -31f);

        protected static IEnumerator Until(System.Func<bool> condition, float seconds, System.Func<string> what)
        {
            float end = Time.time + seconds;
            while (!condition() && Time.time < end) yield return null;
            Assert.IsTrue(condition(), what());
        }

        protected IEnumerator Ring(FeedDispenser siren)
        {
            yield return TeleportLocal(siren.transform.position + Vector3.back * 1.3f);
            yield return new WaitForSeconds(0.6f);
            Assert.AreEqual(InteractionResult.Ok, siren.ServerTryInteract(LocalClientId), "Toca la sirena");
            yield return TeleportLocal(Away);
        }

        protected static CreatureAgent Spawn(Vector3 near)
        {
            Assert.IsTrue(NavMesh.SamplePosition(near, out var hit, 2f, NavMesh.AllAreas));
            return Object.FindAnyObjectByType<CreatureSpawner>().ServerSpawn(hit.position, 11);
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator ComesEatsAndThenGoesBackToHunting()
        {
            yield return WaitGrounded();
            var siren = Find<FeedDispenser>("Dispensador_Pienso");
            var agent = Spawn(new Vector3(5f, 0f, 39f));
            yield return Ring(siren);
            Assert.IsTrue(agent.IsCalledToEat, $"Acude. {agent.State}/{agent.Brain.Reason}");
            yield return Until(() => agent.IsEating, 35f, () => $"Llega y come. {agent.State}/{agent.Brain.Reason} en {agent.transform.position}");
            Assert.Less(Vector3.Distance(agent.transform.position, siren.transform.position), 3f, "Delante del comedero");
            yield return new WaitForSeconds(3f);
            Assert.IsTrue(siren.IsAnyoneEating, "Todos saben que está comiendo");
            Assert.IsTrue(agent.IsEating, "Sigue comiendo si nadie la molesta");
            yield return Until(() => !agent.IsCalledToEat, siren.Settings.EatSeconds, () => "Termina de comer");
            Vector3 left = agent.transform.position;
            yield return Until(() => Vector3.Distance(agent.transform.position, left) > 1.5f, 25f, () => $"Vuelve a moverse. {agent.State}/{agent.Brain.Reason}");
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator EatsWithItsHeadInTheTrough()
        {
            yield return WaitGrounded();
            var siren = Find<FeedDispenser>("Dispensador_Pienso");
            yield return TeleportLocal(Away);
            var agent = Spawn(siren.transform.position + Vector3.back * 3f);
            Vector3 place = siren.transform.position + Vector3.back * 1.35f;
            yield return Until(() => agent.IsCalledToEat || agent.ServerCallToEat(place, siren.transform.position, 3f, 12f), 8f, () => $"Acude. {agent.State}/{agent.Brain.Reason}");
            yield return Until(() => agent.IsEating, 12f, () => $"Come. {agent.State}/{agent.Brain.Reason}");
            yield return new WaitForSeconds(3f);
            float height = -1f;
            AfterPose.Do(() =>
            {
                foreach (var bone in agent.GetComponentsInChildren<Transform>())
                    if (bone.name == "Head") height = bone.position.y - siren.transform.position.y;
                PropPhoto.Take(siren.transform.position + new Vector3(3.2f, 1.9f, -3.6f), siren.transform.position + new Vector3(0f, 1f, -0.8f), "comedero_" + CreatureId);
            });
            yield return null;
            yield return null;
            Assert.That(height, Is.InRange(0.2f, 1.1f), "Con la cabeza en el comedero");
        }
    }

    public sealed class FeedSirenTrackerTests : FeedSirenTests
    {
        protected override string CreatureId => "rastreador";

        [UnityTest, Timeout(180000)]
        public IEnumerator HearsItFromTheOtherSideOfTheLabAndLeavesTheTroughIfYouGetClose()
        {
            yield return WaitGrounded();
            var siren = Find<FeedDispenser>("Dispensador_Pienso");
            var agent = Spawn(new Vector3(0f, 0f, -8f));
            Assert.Greater(Vector3.Distance(agent.transform.position, siren.transform.position), 55f, "Desde la otra punta");
            yield return Ring(siren);
            Assert.IsTrue(agent.IsCalledToEat, $"Acude. {agent.State}/{agent.Brain.Reason}");
            yield return Until(() => agent.IsEating, 90f, () => $"Llega y come. {agent.State}/{agent.Brain.Reason} en {agent.transform.position}");
            Assert.AreEqual(InteractionResult.Busy, siren.IsAvailable ? InteractionResult.Ok : InteractionResult.Busy, "Con alguien comiendo no se puede tocar otra vez");

            // Ponerse delante, a la vista y muy cerca, la saca de la comida.
            yield return TeleportLocal(agent.transform.position + new Vector3(2.2f, 0.05f, 0f));
            agent.transform.rotation = Quaternion.LookRotation(Vector3.right);
            yield return Until(() => !agent.IsCalledToEat, 6f, () => $"Deja de comer. {agent.State}/{agent.Brain.Reason}");
        }
    }

    public sealed class FeedSirenObserverTests : FeedSirenTests { protected override string CreatureId => "observador"; }
    public sealed class FeedSirenGoatTests : FeedSirenTests { protected override string CreatureId => "cabrio"; }
    public sealed class FeedSirenGuestTests : FeedSirenTests { protected override string CreatureId => "huesped"; }
    public sealed class FeedSirenClimberTests : FeedSirenTests { protected override string CreatureId => "trepador"; }
}
