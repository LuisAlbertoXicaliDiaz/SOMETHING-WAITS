using System.Collections;
using System.Linq;
using NUnit.Framework;
using SomethingWaits.Missions;
using SomethingWaits.World;
using UnityEngine;
using UnityEngine.TestTools;

namespace SomethingWaits.Tests.PlayMode
{
    /// <summary>Misión sorpresa «Presión en Criogenia» en Lab_01.</summary>
    public class PressureSceneTests : SurpriseSceneFixture
    {
        protected override string SceneToLoad => LabCaptureTests.LabScene;
        protected override SurpriseKind SurpriseForced => SurpriseKind.Pressure;

        private static PressureMission Pressure => Object.FindAnyObjectByType<PressureMission>();
        private static PressureHandle Handle(int valve, bool opens) => Object.FindObjectsByType<PressureHandle>().Single(h => h.Valve == valve && h.Opens == opens);

        private void TakeWheels()
        {
            foreach (var piece in Pressure.Pieces) Assert.IsTrue(Pressure.ServerTakePiece(piece));
        }

        [UnityTest]
        public IEnumerator PiecesAreReachableAndEverythingCanBeAimedAt()
        {
            yield return WaitGrounded();
            Assert.AreSame(Pressure, SurpriseMission.Active);
            SpotsAreGood(Pressure.Spots, Pressure.Pieces, new Vector3(0f, 0f, -18.6f), new[] { Handle(1, true).transform.position, Handle(2, true).transform.position });
            foreach (var caller in Object.FindObjectsByType<PressureCaller>()) yield return CanBeAimedAt(caller);
            foreach (var handle in Object.FindObjectsByType<PressureHandle>()) yield return CanBeAimedAt(handle);
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator FromTheFirstWheelToTheLift()
        {
            yield return WaitGrounded();
            var mission = Pressure;
            yield return Use(Handle(PressureMission.Laboratorio, true), InteractionResult.Locked);
            foreach (var piece in mission.Pieces) yield return Take(mission.Spots, piece);
            Assert.AreEqual(2, mission.WheelsInHand);
            StringAssert.Contains("Falta colocar", mission.Objective);

            // Los volantes se ponen también a oscuras; girar, no.
            yield return Use(Handle(PressureMission.Laboratorio, true));
            yield return Use(Handle(PressureMission.Bombas, false));
            Assert.AreEqual(0, mission.WheelsInHand);
            yield return Use(Handle(PressureMission.Contencion, true), InteractionResult.NoPower);
            Assert.AreEqual(0, mission.Pressure);

            yield return RestoreMissionPower();
            yield return Until(() => Mission.Stage == MissionStage.Surprise, 3f, "Toca la sorpresa");

            // Llamar al ascensor antes de tiempo no lo gasta: dice qué falta y luego funciona.
            yield return StandAt(Mission.ExtractionConsole);
            Assert.AreEqual(mission.CallRefusal, Mission.ExtractionConsole.GetPrompt());
            Assert.AreEqual(InteractionResult.Locked, Mission.ExtractionConsole.ServerTryInteract(LocalClientId));
            Assert.AreEqual(MissionStage.Surprise, Mission.Stage);

            // Con una sola persona en pie las luces dicen solas lo que hace falta.
            for (int turns = 0; turns < 12 && !mission.Model.InGreen(4f); turns++)
            {
                yield return new WaitForSeconds(0.5f);
                int valve = Enumerable.Range(0, 3).First(v => mission.SignalOf(v) is ValveSignal.More or ValveSignal.Less);
                int before = mission.PositionOf(valve);
                yield return Use(Handle(valve, mission.SignalOf(valve) == ValveSignal.More));
                Assert.AreEqual(1, Mathf.Abs(mission.PositionOf(valve) - before));
            }
            Assert.IsFalse(mission.IsComplete);
            StringAssert.Contains("nadie toque", mission.Objective);
            yield return Until(() => mission.IsComplete, 10f, "Ocho segundos en lo verde");
            yield return Until(() => Mission.Stage != MissionStage.Surprise, 3f, "Ya se puede llamar al ascensor");
            yield return Use(Handle(0, true), InteractionResult.Busy);
            yield return StandAt(Mission.ExtractionConsole);
            Assert.AreEqual(InteractionResult.Ok, Mission.ExtractionConsole.ServerTryInteract(LocalClientId), "La consola no se había gastado");
        }

        [UnityTest]
        public IEnumerator TooMuchPressureBurstsAndEverythingGoesBackToZero()
        {
            yield return WaitGrounded();
            var mission = Pressure;
            TakeWheels();
            Assert.IsTrue(mission.ServerMountWheel(PressureMission.Laboratorio, LocalClientId));
            Assert.IsTrue(mission.ServerMountWheel(PressureMission.Bombas, LocalClientId));
            yield return RestoreMissionPower();
            for (int v = 0; v < 3; v++) for (int i = 0; i < 4; i++) Assert.IsTrue(mission.ServerTurn(v, 1, LocalClientId));
            Assert.AreEqual(88, mission.Pressure);
            yield return Until(() => mission.Pressure == 0, 9f, "Revienta");
            for (int v = 0; v < 3; v++) Assert.AreEqual(0, mission.PositionOf(v));
            Assert.IsFalse(mission.IsComplete);
            Assert.IsTrue(mission.HasWheel(PressureMission.Bombas), "Los volantes siguen puestos");
        }

        [UnityTest]
        public IEnumerator Photos()
        {
            if (NoGraphics) Assert.Ignore("Necesita tarjeta gráfica (-Graphics).");
            yield return WaitGrounded();
            var mission = Pressure;
            var spot = mission.Spots.First(s => s.Piece == MissionPieceId.WheelA);
            Photo("presion_volante_suelo", spot.transform, new Vector3(0.05f, 1.5f, -0.25f), Vector3.zero);
            TakeWheels();
            mission.ServerMountWheel(PressureMission.Laboratorio, LocalClientId);
            yield return RestoreMissionPower();
            for (int i = 0; i < 2; i++) mission.ServerTurn(0, 1, LocalClientId);
            mission.ServerTurn(1, 1, LocalClientId);
            yield return new WaitForSeconds(2f);
            Photo("presion_manometro", mission.transform, new Vector3(0f, -0.1f, -2.3f), new Vector3(0f, -0.3f, 0f), light: 0.12f);
            Photo("presion_manometro_cerca", mission.transform, new Vector3(0.1f, 0.05f, -1.0f), new Vector3(0f, -0.05f, 0f), flashlight: false);
            Photo("presion_sala", mission.transform, new Vector3(1.6f, 0.4f, -4.5f), new Vector3(0f, -0.3f, 0f));
            foreach (string room in new[] { "Contencion", "Laboratorio", "Bombas" })
                Photo("presion_valvula_" + room, GameObject.Find("Valvula_" + room).transform, new Vector3(0.5f, 0.3f, -2.0f), new Vector3(0.1f, 0f, 0f), light: 0.06f);
        }
    }
}
