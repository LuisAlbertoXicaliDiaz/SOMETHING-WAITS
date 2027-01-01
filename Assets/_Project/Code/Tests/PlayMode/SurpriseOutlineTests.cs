using System.Collections;
using System.Linq;
using NUnit.Framework;
using SomethingWaits.DebugTools;
using SomethingWaits.World;
using UnityEngine;
using UnityEngine.TestTools;

namespace SomethingWaits.Tests.PlayMode
{
    /// <summary>Las piezas de las misiones sorpresa llevan el contorno de los demás objetos; de paso, F4 las trae delante.</summary>
    public abstract class SurpriseOutlineTests : SurpriseSceneFixture
    {
        protected static bool Outlined(Component thing) => thing.GetComponentsInChildren<MeshRenderer>().Any(r => r.name == "Contorno" && r.enabled);

        [UnityTest]
        public IEnumerator PiecesBroughtByF4AreOutlined()
        {
            yield return WaitGrounded();
            yield return Until(() => SurpriseMission.Active != null, 3f, "Hay misión sorpresa");
            var mission = SurpriseMission.Active;
            Assert.AreEqual(mission.Pieces.Length, SurpriseCheat.ServerBringPieces(player.transform));
            yield return new WaitForSecondsRealtime(0.5f);
            var spots = Object.FindObjectsByType<PieceSpot>().Where(s => s.IsAvailable).ToArray();
            Assert.AreEqual(mission.Pieces.Length, spots.Length);
            foreach (var spot in spots)
            {
                Assert.Less(Vector3.Distance(spot.transform.position, player.transform.position), 2.6f, $"{spot.Piece} delante");
                Assert.IsTrue(Outlined(spot), $"{spot.Piece} con contorno");
            }
            if (NoGraphics) yield break;
            LookAt(spots[spots.Length / 2].transform.position);
            yield return Frames(4);
            OwnPhoto("contorno_" + mission.Kind);
        }
    }

    public class TruckOutlineTests : SurpriseOutlineTests
    {
        protected override string SceneToLoad => "Assets/_Project/Scenes/Forest_01.unity";
        protected override SurpriseKind SurpriseForced => SurpriseKind.Truck;
    }

    public class DistressOutlineTests : SurpriseOutlineTests
    {
        protected override string SceneToLoad => "Assets/_Project/Scenes/Forest_01.unity";
        protected override SurpriseKind SurpriseForced => SurpriseKind.Distress;
    }

    public class PressureOutlineTests : SurpriseOutlineTests
    {
        protected override string SceneToLoad => LabCaptureTests.LabScene;
        protected override SurpriseKind SurpriseForced => SurpriseKind.Pressure;
    }

    public class TransferOutlineTests : SurpriseOutlineTests
    {
        protected override string SceneToLoad => LabCaptureTests.LabScene;
        protected override SurpriseKind SurpriseForced => SurpriseKind.Transfer;

        [UnityTest]
        public IEnumerator CapsuleIsOutlinedOnlyOnTheFloor()
        {
            yield return WaitGrounded();
            var mission = Object.FindAnyObjectByType<TransferMission>();
            foreach (var piece in mission.Pieces) mission.ServerTakePiece(piece);
            Mission.ServerForcePower();
            yield return Until(() => Mission.IsPowered && mission.IsPowered, 60f, "F8 devuelve la luz");
            Assert.IsTrue(mission.ServerRelease(LocalClientId));
            yield return TeleportLocal(new Vector3(0f, 0.05f, -8f));
            yield return new WaitForSecondsRealtime(1f);
            Assert.IsFalse(Outlined(mission.Capsule), "En brazos, no");
            Assert.IsTrue(mission.ServerPutDown(LocalClientId));
            yield return new WaitForSecondsRealtime(0.5f);
            Assert.IsTrue(Outlined(mission.Capsule), "En el suelo, sí");
            if (NoGraphics) yield break;
            Photo("contorno_capsula", mission.Capsule.transform, new Vector3(0.5f, 1.1f, -1.3f), Vector3.zero);
        }
    }
}
