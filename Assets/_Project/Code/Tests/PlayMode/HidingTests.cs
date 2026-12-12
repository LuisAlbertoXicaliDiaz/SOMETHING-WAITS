using System.Collections;
using System.Linq;
using NUnit.Framework;
using SomethingWaits.Creatures.Core;
using SomethingWaits.Creatures.Tracker;
using SomethingWaits.DebugTools;
using SomethingWaits.Inventory;
using SomethingWaits.Players;
using SomethingWaits.World;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.TestTools;

namespace SomethingWaits.Tests.PlayMode
{
    /// <summary>Escondites, segunda oportunidad, susto y colocación de objetos en el laboratorio real.</summary>
    public class HidingTests : HostSceneFixture
    {
        protected override string SceneToLoad => LabCaptureTests.LabScene;

        private PlayerVitals Vitals => player.GetComponent<PlayerVitals>();

        private static IEnumerator Until(System.Func<bool> condition, float seconds, string what)
        {
            float end = Time.time + seconds;
            while (!condition() && Time.time < end) yield return null;
            Assert.IsTrue(condition(), what);
        }

        private IEnumerator Enter(HidingSpot spot)
        {
            yield return TeleportLocal(spot.ExitPosition);
            yield return new WaitForSeconds(0.4f);
            Assert.AreEqual(InteractionResult.Ok, spot.ServerTryInteract(LocalClientId), spot.name);
            yield return Frames(3);
        }

        [UnityTest]
        public IEnumerator EverySpotCanBeEnteredAndLeft()
        {
            yield return WaitGrounded();
            Assert.GreaterOrEqual(HidingSpot.All.Count, 15);
            var eyes = player.GetComponent<PlayerCameraRig>().PlayerCamera.transform;
            int violations = player.GetComponent<ServerMovementGuard>().Violations;
            foreach (var spot in HidingSpot.All.ToArray())
            {
                Vector3 feet = spot.ExitPosition;
                var blocking = Physics.OverlapCapsule(feet + Vector3.up * 0.42f, feet + Vector3.up * 1.4f, 0.34f, ~0, QueryTriggerInteraction.Ignore)
                    .Where(c => !c.transform.IsChildOf(player.transform)).Select(c => c.name).ToArray();
                Assert.IsEmpty(blocking, $"La salida de {spot.name} está tapada");
                Assert.IsFalse(Physics.CheckSphere(spot.View.position, 0.04f, ~0, QueryTriggerInteraction.Ignore), $"La vista de {spot.name} queda dentro de algo");
                Assert.IsFalse(Physics.Raycast(spot.View.position, spot.View.forward, 0.7f, ~0, QueryTriggerInteraction.Ignore), $"{spot.name} no deja ver nada");

                yield return Enter(spot);
                Assert.IsTrue(Vitals.IsHidden, spot.name);
                Assert.Less(Vector3.Distance(eyes.position, spot.View.position), 0.02f, $"{spot.name}: la vista va a la rendija");
                Assert.AreEqual(spot, player.GetComponent<PlayerInteractor>().Target, "Desde dentro solo se puede salir");
                yield return new WaitForSeconds(0.4f);
                Assert.AreEqual(InteractionResult.Ok, spot.ServerTryInteract(LocalClientId));
                yield return Frames(3);
                Assert.IsFalse(Vitals.IsHidden);
                Assert.Less(Vector3.Distance(player.transform.position, spot.ExitPosition), 0.3f, $"Sale delante de {spot.name}");
            }
            Assert.AreEqual(violations, player.GetComponent<ServerMovementGuard>().Violations, "Esconderse no es movimiento ilegal");
        }

        [UnityTest]
        public IEnumerator InsideYouCannotMoveUseTheTorchOrOtherThings()
        {
            yield return WaitGrounded();
            var spot = HidingSpot.All.First(s => s.Kind == HidingKind.Locker);
            var light = player.GetComponent<PlayerFlashlight>();
            light.ServerUse();
            Assert.IsTrue(light.IsOn);
            yield return Enter(spot);
            Assert.IsFalse(light.IsOn, "Al esconderse se apaga");
            yield return new WaitForSeconds(0.5f);
            light.ServerUse();
            Assert.IsFalse(light.IsOn);

            var input = player.GetComponent<PlayerInputReader>();
            Vector3 before = player.transform.position;
            input.Simulated = new PlayerInputFrame { Move = Vector2.up, SprintHeld = true, Look = new Vector2(900f, 400f) };
            yield return new WaitForSeconds(0.6f);
            input.Simulated = null;
            Assert.Less(Vector3.Distance(before, player.transform.position), 0.01f);
            Assert.LessOrEqual(Vector3.Angle(spot.View.forward, player.transform.forward), 50f, "Solo mira por la rendija");
            var door = NetworkDoor.All[0];
            Assert.AreEqual(InteractionResult.NotAllowed, door.ServerTryInteract(LocalClientId));
            Assert.IsTrue(player.GetComponentsInChildren<Renderer>(true).All(r => r.forceRenderingOff), "Su cuerpo no se ve");
        }

        [UnityTest]
        public IEnumerator TheCreatureWalksPastSomeoneHidden()
        {
            yield return WaitGrounded();
            var spot = Find<HidingSpot>("Escondite_Taquilla_Pasillo");
            yield return Enter(spot);
            var agent = Object.FindAnyObjectByType<CreatureSpawner>().ServerSpawn(new Vector3(0f, 0f, -3.5f), 11);
            agent.transform.rotation = Quaternion.identity;
            float end = Time.time + 8f;
            while (Time.time < end)
            {
                Assert.AreNotEqual(CreatureState.Alert, agent.State);
                Assert.AreNotEqual(CreatureState.Chase, agent.State);
                yield return null;
            }
            Assert.IsFalse(Vitals.IsDowned);
        }

        [UnityTest]
        public IEnumerator HidingInFrontOfItDoesNotWork()
        {
            yield return WaitGrounded();
            var spot = Find<HidingSpot>("Escondite_Taquilla_Pasillo");
            yield return TeleportLocal(spot.ExitPosition);
            var agent = Object.FindAnyObjectByType<CreatureSpawner>().ServerSpawn(new Vector3(0f, 0f, -4.5f), 11);
            agent.transform.rotation = Quaternion.identity;
            yield return Until(() => agent.State is CreatureState.Alert or CreatureState.Chase, 5f, "Debe verlo");
            Assert.AreEqual(InteractionResult.Ok, spot.ServerTryInteract(LocalClientId));
            yield return Until(() => Vitals.IsDowned, 9f, "Lo vio entrar: lo saca");
            Assert.IsFalse(Vitals.IsHidden);
            yield return Frames(4);
            Assert.Less(Vector3.Distance(player.transform.position, spot.ExitPosition), 0.5f);
            var scare = agent.GetComponent<TrackerJumpscare>();
            yield return Until(() => scare.IsPlaying, 0.5f, "Al atraparte, susto");
            var cam = player.GetComponent<PlayerCameraRig>().PlayerCamera;
            float fov = 0f;
            yield return new WaitForSeconds(0.4f);
            yield return new WaitForEndOfFrameSafe();
            Vector3 head = agent.GetComponent<TrackerAnimator>().Bone(TrackerBone.Head).position - cam.transform.position;
            Assert.Less(head.magnitude, 1.1f, "La cabeza, delante de la cara");
            yield return Until(() => !scare.IsPlaying, TrackerJumpscare.Seconds + 0.5f, "Y termina");
            fov = cam.fieldOfView;
            Assert.Greater(fov, 60f, "La cámara vuelve a la normalidad");
        }

        private sealed class WaitForEndOfFrameSafe : CustomYieldInstruction
        {
            private int frames = 2;
            public override bool keepWaiting => frames-- > 0; // WaitForEndOfFrame se cuelga en batch
        }

        [UnityTest]
        public IEnumerator AloneThereIsExactlyOneSecondChance()
        {
            yield return WaitGrounded();
            Assert.IsTrue(Vitals.ServerHit(Vector3.zero));
            yield return Until(() => Vitals.WillRecover, 0.5f, "Empieza a levantarse");
            yield return Until(() => !Vitals.IsDowned, Vitals.Settings.SecondWindSeconds + 0.5f, "Se levanta");
            Assert.IsFalse(Vitals.CanBeHunted, "Con unos segundos a salvo");
            yield return new WaitForSeconds(Vitals.Settings.ProtectedSeconds + 0.1f);
            Assert.IsTrue(Vitals.ServerHit(Vector3.zero));
            yield return new WaitForSeconds(Vitals.Settings.SecondWindSeconds + 0.5f);
            Assert.IsTrue(Vitals.IsDowned, "No hay una tercera");
        }

        [UnityTest]
        public IEnumerator NothingFloatsAndBatteriesAreScarce()
        {
            yield return WaitGrounded();
            var pickups = Object.FindObjectsByType<NetworkPickup>();
            foreach (var p in pickups)
            {
                var below = Physics.RaycastAll(p.transform.position + Vector3.up * 0.06f, Vector3.down, 0.12f, ~0, QueryTriggerInteraction.Ignore)
                    .Where(h => !h.collider.transform.IsChildOf(p.transform)).ToArray();
                // Sobre una mesa, la colisión del mueble puede envolver al objeto.
                bool resting = below.Length > 0 || Physics.OverlapSphere(p.transform.position, 0.04f, ~0, QueryTriggerInteraction.Ignore).Any(c => !c.transform.IsChildOf(p.transform));
                Assert.IsTrue(resting, $"{p.name} flota en {p.transform.position}");
            }
            Assert.AreEqual(2, pickups.Count(p => p.Item != null && p.Item.Kind == ItemKind.Battery));
        }

        [Test]
        public void PressingPlayAfterRunningTestsBringsTheCreatureBack()
        {
            CreatureSpawner.Enabled = false;
            CreatureSpawner.DelayOverride = 0f;
            CreatureSpawner.ResetOverrides();
            Assert.IsTrue(CreatureSpawner.Enabled);
            Assert.IsNull(CreatureSpawner.DelayOverride);
        }
    }
}
