using System.Collections;
using System.Linq;
using NUnit.Framework;
using SomethingWaits.Inventory;
using SomethingWaits.Missions;
using SomethingWaits.Players;
using SomethingWaits.World;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.TestTools;

namespace SomethingWaits.Tests.PlayMode
{
    /// <summary>Misión sorpresa «El traslado» en Lab_01.</summary>
    public class TransferSceneTests : SurpriseSceneFixture
    {
        protected override string SceneToLoad => LabCaptureTests.LabScene;
        protected override SurpriseKind SurpriseForced => SurpriseKind.Transfer;

        private static TransferMission Transfer => Object.FindAnyObjectByType<TransferMission>();
        private static CapsuleStand Stand => Object.FindAnyObjectByType<CapsuleStand>();

        /// <summary>Con las llaves, la luz y la cápsula ya en brazos.</summary>
        private IEnumerator Carrying()
        {
            yield return WaitGrounded();
            foreach (var piece in Transfer.Pieces) Assert.IsTrue(Transfer.ServerTakePiece(piece));
            yield return RestoreMissionPower();
            Assert.IsTrue(Transfer.ServerRelease(LocalClientId));
            yield return new WaitForSeconds(0.7f);
            Assert.IsTrue(TransferMission.IsCarrying(LocalClientId));
        }

        [UnityTest]
        public IEnumerator PiecesAreReachableAndEveryAnchorCanBeUsedStandingUp()
        {
            yield return WaitGrounded();
            var mission = Transfer;
            Assert.AreSame(mission, SurpriseMission.Active);
            Assert.AreEqual(3, mission.Anchors.Length);
            var path = new NavMeshPath();
            yield return RestoreMissionPower();
            Assert.IsTrue(NavMesh.SamplePosition(Stand.transform.position - Stand.transform.forward * 0.9f, out var end, 0.6f, NavMesh.AllAreas), "Delante de la base se está de pie");
            for (int i = 0; i < mission.Anchors.Length; i++)
            {
                mission.ServerSetAnchor(i);
                yield return null;
                var anchor = mission.Anchors[i];
                SpotsAreGood(mission.Spots, mission.Pieces, new Vector3(0f, 0f, -18.6f), new[] { anchor.transform.position });
                yield return CanBeAimedAt(anchor);
                Assert.AreEqual("Le faltan las dos llaves", anchor.GetPrompt());
                Assert.AreEqual(1, mission.Anchors.Count(a => a.transform.Find("Cuerpo").gameObject.activeSelf), "Solo se ve el de esta partida");
                NavMesh.CalculatePath(player.transform.position, end.position, NavMesh.AllAreas, path);
                Assert.AreEqual(NavMeshPathStatus.PathComplete, path.status, $"De {anchor.Place} al ascensor se llega");
            }
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator FromTheFirstKeyToTheLift()
        {
            yield return WaitGrounded();
            var mission = Transfer;
            foreach (var piece in mission.Pieces) yield return Take(mission.Spots, piece);
            yield return Use(mission.Anchor, InteractionResult.NoPower);
            yield return RestoreMissionPower();
            yield return Until(() => Mission.Stage == MissionStage.Surprise, 3f, "Toca la sorpresa");

            // Soltarla: dejarlo a medias empieza de cero.
            yield return Use(mission.Anchor);
            yield return new WaitForSeconds(1.5f);
            Assert.That(mission.Anchor.HoldProgressOf(LocalClientId), Is.InRange(0.2f, 0.7f));
            mission.Anchor.ServerRelease(LocalClientId);
            yield return Frames(2);
            Assert.Zero(mission.Anchor.HoldProgressOf(LocalClientId));
            Assert.AreEqual(CapsuleState.Anchored, mission.State);
            yield return Use(mission.Anchor);
            yield return Until(() => mission.State == CapsuleState.Carried, mission.ReleaseSeconds + 1.5f, "Queda en los brazos de quien la suelta");
            Assert.AreEqual(LocalClientId, mission.HolderId);
            StringAssert.Contains("junto al ascensor", mission.Objective);

            // Con las manos ocupadas no se usa nada, ni la consola.
            yield return StandAt(Mission.ExtractionConsole);
            Assert.AreEqual(InteractionResult.HandsFull, Mission.ExtractionConsole.ServerTryInteract(LocalClientId));

            yield return CanBeAimedAt(Stand);
            Assert.AreEqual("Poner la cápsula", Stand.GetPrompt());
            Assert.AreEqual(InteractionResult.Ok, Stand.ServerTryInteract(LocalClientId));
            yield return Frames(3);
            Assert.IsTrue(mission.IsComplete);
            Assert.Less(Vector3.Distance(mission.Capsule.transform.position, Stand.transform.position + Vector3.up * 0.64f), 0.02f, "Apoyada en su base");
            yield return Until(() => Mission.Stage != MissionStage.Surprise, 3f, "Ya se puede llamar al ascensor");
            yield return StandAt(Mission.ExtractionConsole);
            Assert.AreEqual(InteractionResult.Ok, Mission.ExtractionConsole.ServerTryInteract(LocalClientId));
        }

        [UnityTest]
        public IEnumerator PuttingItDownAndPickingItUpAgain()
        {
            yield return Carrying();
            var mission = Transfer;
            yield return TeleportLocal(new Vector3(0f, 0.05f, -8f));
            yield return new WaitForSeconds(0.3f);
            var bag = player.GetComponent<PlayerInventory>();
            int held = bag.SelectedSlot;
            Assert.IsTrue(mission.ServerPutDown(LocalClientId));
            yield return Frames(3);
            Assert.AreEqual(CapsuleState.Resting, mission.State);
            Assert.That(mission.Capsule.transform.position.y, Is.InRange(0.12f, 0.24f), "En el suelo");
            Assert.Less(Vector3.Distance(mission.Capsule.transform.position, player.transform.position), 1.2f);
            Assert.AreEqual(held, bag.SelectedSlot);
            yield return new WaitForSeconds(0.55f);
            LookAt(mission.Capsule.transform.position);
            Assert.AreEqual(mission.Capsule, Interactor.FindTarget(), "Se apunta a ella en el suelo");
            Assert.AreEqual("Coger la cápsula", mission.Capsule.GetPrompt());
            Assert.AreEqual(InteractionResult.Ok, mission.Capsule.ServerTryInteract(LocalClientId));
            Assert.IsTrue(TransferMission.IsCarrying(LocalClientId));
        }

        [UnityTest]
        public IEnumerator FallingLeavesItOnTheFloor()
        {
            yield return Carrying();
            yield return TeleportLocal(new Vector3(0f, 0.05f, -8f));
            Assert.IsTrue(player.GetComponent<PlayerVitals>().ServerHit(player.transform.position + Vector3.forward));
            yield return Frames(4);
            Assert.AreEqual(CapsuleState.Resting, Transfer.State);
            Assert.AreEqual(ulong.MaxValue, Transfer.HolderId);
            Assert.That(Transfer.Capsule.transform.position.y, Is.InRange(0.12f, 0.24f));
            Assert.AreNotEqual(InteractionResult.Ok, Transfer.Capsule.ServerTryInteract(LocalClientId), "En el suelo no se coge");
        }

        [UnityTest]
        public IEnumerator ItWeighsAndTheTorchGoesOff()
        {
            yield return Carrying();
            yield return TeleportLocal(new Vector3(0f, 0.05f, -12f));
            Assert.IsFalse(player.GetComponent<PlayerFlashlight>().IsOn);
            var input = player.GetComponent<PlayerInputReader>();
            Vector3 from = player.transform.position;
            for (float t = 0f; t < 2f; t += Time.deltaTime)
            {
                input.Simulated = new PlayerInputFrame { Move = Vector2.up, SprintHeld = true };
                yield return null;
            }
            input.Simulated = null;
            float speed = Vector3.Distance(player.transform.position, from) / 2f;
            Assert.That(speed, Is.InRange(1.8f, 2.7f), "Ni corriendo pasa de la velocidad de carga");
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator Photos()
        {
            if (NoGraphics) Assert.Ignore("Necesita tarjeta gráfica (-Graphics).");
            yield return WaitGrounded();
            var mission = Transfer;
            var spot = mission.Spots.First(s => s.Piece == MissionPieceId.ClampKeyA);
            Photo("traslado_llave_suelo", spot.transform, new Vector3(0.4f, 1.3f, -1.0f), new Vector3(0f, 0.3f, 0f));
            for (int i = 0; i < mission.Anchors.Length; i++)
            {
                mission.ServerSetAnchor(i);
                yield return Frames(3);
                Photo("traslado_anclaje_" + mission.Anchors[i].Place, mission.Anchors[i].transform, new Vector3(0.5f, 0.25f, -1.7f), new Vector3(0f, -0.05f, -0.1f));
            }
            Photo("traslado_base", Stand.transform, new Vector3(0.6f, 1.5f, -2.4f), new Vector3(0f, 0.5f, 0f));
            foreach (var piece in mission.Pieces) mission.ServerTakePiece(piece);
            yield return RestoreMissionPower();
            Assert.IsTrue(mission.ServerRelease(LocalClientId));
            yield return TeleportLocal(new Vector3(0f, 0.05f, -8f));
            yield return new WaitForSeconds(1f);
            foreach (PlayerLook look in new[] { PlayerLook.Tecnico, PlayerLook.Medico, PlayerLook.Vigia })
            {
                player.GetComponent<PlayerAppearance>().ServerSetLook(look);
                yield return new WaitForSeconds(0.3f);
                OwnPhoto("traslado_propio_" + look);
            }
            Assert.IsTrue(mission.ServerPutDown(LocalClientId));
            yield return Frames(4);
            Photo("traslado_suelo", mission.Capsule.transform, new Vector3(0.5f, 1.1f, -1.3f), Vector3.zero);

            // Otra persona la lleva: se ve en sus manos.
            var go = Object.Instantiate(session.Network.NetworkConfig.PlayerPrefab, new Vector3(0f, 0.05f, -5f), Quaternion.Euler(0f, 180f, 0f));
            go.GetComponent<NetworkObject>().SpawnWithOwnership(99, destroyWithScene: true);
            const System.Reflection.BindingFlags hidden = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
            ((NetworkVariable<ulong>)typeof(TransferMission).GetField("holder", hidden).GetValue(mission)).Value = 99;
            ((NetworkVariable<byte>)typeof(TransferMission).GetField("state", hidden).GetValue(mission)).Value = (byte)CapsuleState.Carried;
            foreach (PlayerLook look in new[] { PlayerLook.Explorador, PlayerLook.Logistica })
            {
                go.GetComponent<PlayerAppearance>().ServerSetLook(look);
                yield return new WaitForSeconds(1f);
                Photo($"traslado_ajeno_{look}_frente", go.transform, new Vector3(0.7f, 1.5f, 2.0f), new Vector3(0f, 1.0f, 0.1f));
                Photo($"traslado_ajeno_{look}_lado", go.transform, new Vector3(1.6f, 1.3f, 0.5f), new Vector3(0f, 1.05f, 0.2f));
            }
        }
    }
}
