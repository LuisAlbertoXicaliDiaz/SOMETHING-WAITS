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

namespace SomethingWaits.Tests.PlayMode
{
    /// <summary>El pienso que se ve caer en la bandeja al tocar la sirena (usuario, 2026-12-27).</summary>
    public sealed class FeedKibbleTests : HostSceneFixture
    {
        protected override string SceneToLoad => LabCaptureTests.LabScene;

        [UnityTest, Timeout(120000)]
        public IEnumerator TheFoodFallsIntoTheTroughAndIsEaten()
        {
            yield return WaitGrounded();
            var siren = Find<FeedDispenser>("Dispensador_Pienso");
            var food = siren.Kibble;
            Vector3 at = siren.transform.position, eye = at + new Vector3(1.0f, 1.65f, -2.3f), look = at + new Vector3(0f, 1.0f, -0.3f);
            Assert.Greater(food.Count, 300);
            Assert.Zero(food.Shown, "Antes de tocarla no ha caído nada");
            yield return TeleportLocal(at + new Vector3(-1.2f, 0.05f, -1.9f));
            yield return new WaitForSeconds(0.6f);
            PropPhoto.Take(eye, look, "comedor_0_espera", 6f);
            Assert.AreEqual(InteractionResult.Ok, siren.ServerTryInteract(LocalClientId));
            yield return new WaitForSeconds(0.35f);
            Assert.IsTrue(food.IsFalling);
            PropPhoto.Take(eye, look, "comedor_1_palanca", 6f);
            yield return new WaitForSeconds(1.6f);
            PropPhoto.Take(at + new Vector3(0.75f, 1.25f, -1.35f), at + new Vector3(0f, 0.6f, -0.45f), "comedor_2_cae", 4f);
            PropPhoto.Take(eye, look, "comedor_3_cae_lejos", 6f);
            yield return new WaitForSeconds(food.Seconds);
            Assert.IsFalse(food.IsFalling);
            Assert.AreEqual(food.Count, food.Shown, "Han caído todas");
            PropPhoto.Take(at + new Vector3(0.6f, 1.35f, -1.35f), at + new Vector3(0f, 0.3f, -0.47f), "comedor_4_lleno", 4f);

            // Siguiente ración: nunca hay más croquetas que las de una.
            for (int i = 0; i < 60; i++) { food.Eat(2f); yield return null; }
            Assert.Less(food.Shown, food.Count, "Al comer, baja");
            food.Serve();
            yield return new WaitForSeconds(food.Seconds + 0.3f);
            Assert.AreEqual(food.Count, food.Shown);
        }
    }
}
