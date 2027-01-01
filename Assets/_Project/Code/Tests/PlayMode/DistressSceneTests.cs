using System.Collections;
using System.Linq;
using NUnit.Framework;
using SomethingWaits.Missions;
using SomethingWaits.World;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.TestTools;

namespace SomethingWaits.Tests.PlayMode
{
    /// <summary>Misión sorpresa «Pedir auxilio» en Forest_01.</summary>
    public class DistressSceneTests : SurpriseSceneFixture
    {
        protected override string SceneToLoad => "Assets/_Project/Scenes/Forest_01.unity";
        protected override SurpriseKind SurpriseForced => SurpriseKind.Distress;

        private static DistressMission Distress => Object.FindAnyObjectByType<DistressMission>();
        private static DistressRadio Radio => Object.FindAnyObjectByType<DistressRadio>();
        private static DistressBreaker Breaker(int i) => Object.FindObjectsByType<DistressBreaker>().Single(b => b.Index == i);

        private static bool Sounds(string clip)
        {
            foreach (var source in Object.FindObjectsByType<AudioSource>(FindObjectsInactive.Exclude))
                if (source.isPlaying && source.clip != null && source.clip.name == clip) return true;
            return false;
        }

        private IEnumerator OpenGate()
        {
            yield return WaitGrounded();
            yield return TeleportLocal(new Vector3(4.6f, 0.05f, -36.5f));
            Assert.AreEqual(InteractionResult.Ok, Mission.EntryConsole.ServerTryInteract(LocalClientId));
            yield return Until(() => Mission.Stage == MissionStage.CollectSpecimens, 3f, "Empieza la partida");
            yield return new WaitForSeconds(2.5f);
        }

        private IEnumerator RestorePower()
        {
            foreach (var s in Mission.Specimens.Where(s => s.IsWaiting).ToArray())
            {
                Vector3 floor = s.transform.position.y > 0.6f ? s.transform.position + Vector3.down * 0.95f : s.transform.position;
                Assert.IsTrue(NavMesh.SamplePosition(floor, out var hit, 2.2f, NavMesh.AllAreas), s.name);
                yield return TeleportLocal(hit.position + Vector3.up * 0.05f);
                Assert.AreEqual(InteractionResult.Ok, s.ServerTryInteract(LocalClientId), s.name);
                yield return null;
            }
            yield return Until(() => Mission.Stage == MissionStage.ActivateGenerators, 3f, "A los generadores");
            foreach (var g in Mission.GeneratorCandidates.Where(g => g.IsCandidateActive).ToArray()) g.ServerForcePowered();
            yield return Until(() => Mission.Stage == MissionStage.Surprise && Distress.IsPowered, 3f, "Toca la sorpresa");
        }

        [UnityTest]
        public IEnumerator PiecesAreReachableAndEverythingCanBeAimedAt()
        {
            yield return OpenGate();
            Assert.AreSame(Distress, SurpriseMission.Active);
            SpotsAreGood(Distress.Spots, Distress.Pieces, new Vector3(0f, 0f, -30f), new[] { Radio.transform.position });
            yield return CanBeAimedAt(Radio);
            foreach (var piece in Distress.Pieces) { Distress.ServerTakePiece(piece); Assert.IsTrue(Distress.ServerMount(LocalClientId)); }
            foreach (var button in Object.FindObjectsByType<AntennaButton>()) yield return CanBeAimedAt(button);
            yield return CanBeAimedAt(Radio);
            // Los interruptores no ofrecen nada hasta que saltan, pero hay que poder llegar a los tres.
            for (int i = 0; i < 3; i++)
            {
                Assert.IsFalse(Breaker(i).IsAvailable);
                yield return StandAt(Breaker(i));
            }
        }

        [UnityTest, Timeout(240000)]
        public IEnumerator FromTheFirstPieceToTheBarrier()
        {
            yield return OpenGate();
            var mission = Distress;
            foreach (var piece in mission.Pieces) yield return Take(mission.Spots, piece);
            for (int i = 0; i < 3; i++) yield return Use(Radio);
            Assert.IsTrue(mission.AllMounted);
            yield return Use(Radio, InteractionResult.NoPower);
            yield return RestorePower();

            // Sin señal no se transmite, y la barrera dice por qué no se abre.
            yield return Use(Radio, InteractionResult.Locked);
            yield return StandAt(Mission.ExtractionConsole);
            Assert.AreEqual(InteractionResult.Locked, Mission.ExtractionConsole.ServerTryInteract(LocalClientId));
            Assert.AreEqual(mission.CallRefusal, Mission.ExtractionConsole.GetPrompt());

            // Girar la antena manteniendo el botón; soltar la para.
            int side = mission.Model.Target > mission.Model.Heading ? 1 : -1;
            var button = Object.FindObjectsByType<AntennaButton>().Single(b => b.Side == side);
            yield return Use(button);
            float last = mission.Model.Heading;
            yield return new WaitForSeconds(0.5f);
            Assert.Greater((mission.Model.Heading - last) * side, 3f, "Gira hacia su lado");
            yield return Until(() => mission.IsAligned, 15f, "Llega a la señal");
            button.ServerRelease(LocalClientId);
            yield return Frames(3);
            last = mission.Model.Heading;
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual(last, mission.Model.Heading, "Al soltar se para");

            yield return Use(Radio);
            Assert.IsTrue(mission.IsTransmitting);
            yield return null;
            Assert.IsTrue(Sounds("radio_telegrafo"), "Se oye el telégrafo mientras se transmite");
            int resets = 0;
            for (float t = 0f; t < 110f && !mission.IsComplete; t += Time.deltaTime)
            {
                if (mission.Tripped >= 0)
                {
                    resets++;
                    var breaker = Breaker(mission.Tripped);
                    yield return null;
                    Assert.IsTrue(Sounds("chispas"), "El interruptor saltado suelta chispas");
                    Assert.AreEqual("Subir el interruptor", breaker.GetPrompt());
                    yield return CanBeAimedAt(breaker);
                    Assert.AreEqual(InteractionResult.Ok, breaker.ServerTryInteract(LocalClientId));
                    Assert.AreEqual(-1, mission.Tripped);
                }
                yield return null;
            }
            Assert.IsTrue(mission.IsComplete, "Señal enviada");
            Assert.AreEqual(1, resets, "Con una sola persona en pie, una caída menos");
            yield return Until(() => Mission.Stage != MissionStage.Surprise, 3f, "Ya se puede abrir la barrera");
            yield return StandAt(Mission.ExtractionConsole);
            Assert.AreEqual(InteractionResult.Ok, Mission.ExtractionConsole.ServerTryInteract(LocalClientId), "La consola no se había gastado");
        }

        [UnityTest]
        public IEnumerator Photos()
        {
            if (NoGraphics) Assert.Ignore("Necesita tarjeta gráfica (-Graphics).");
            yield return OpenGate();
            var mission = Distress;
            foreach (var piece in mission.Pieces)
                Photo("auxilio_pieza_" + piece, mission.Spots.First(s => s.Piece == piece).transform, new Vector3(0.06f, 1.5f, -0.3f), new Vector3(0f, 0.3f, 0f));
            Photo("auxilio_mesa_vacia", Radio.transform, new Vector3(0.4f, 1.6f, -2.0f), new Vector3(0f, 0.9f, 0f));
            foreach (var piece in mission.Pieces) { mission.ServerTakePiece(piece); mission.ServerMount(LocalClientId); }
            yield return RestorePower();
            mission.Model.Turn(mission.Model.Target - mission.Model.Heading);
            mission.ServerAim(1, 0.01f);
            Assert.IsTrue(mission.ServerTransmit(LocalClientId));
            yield return new WaitForSeconds(1f);
            Photo("auxilio_mesa_transmitiendo", Radio.transform, new Vector3(0.2f, 1.55f, -1.35f), new Vector3(0f, 0.95f, 0f), light: 0.2f);
            Photo("auxilio_sala", Radio.transform, new Vector3(1.2f, 1.7f, -4.5f), new Vector3(0f, 0.9f, 0f));
            for (int i = 0; i < 3; i++)
            {
                var b = Breaker(i);
                Photo("auxilio_interruptor_" + i, b.transform, new Vector3(0.5f, 0.2f, -1.8f), Vector3.zero);
            }
            for (float t = 0f; t < 60f && mission.Tripped < 0; t += Time.deltaTime) yield return null;
            yield return new WaitForSeconds(0.6f);
            Photo("auxilio_interruptor_saltado", Breaker(mission.Tripped).transform, new Vector3(0.3f, 0.1f, -1.0f), Vector3.zero, light: 0.15f);
        }
    }
}
