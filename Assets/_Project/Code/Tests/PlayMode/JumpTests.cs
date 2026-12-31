using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using SomethingWaits.Players;
using SomethingWaits.World;
using UnityEngine;
using UnityEngine.TestTools;

namespace SomethingWaits.Tests.PlayMode
{
    /// <summary>Saltar (usuario, 2026-12-31): altura, techo, barandillas, aliento y ruido, con la física de verdad.</summary>
    public class JumpTests : HostSceneFixture
    {
        private static readonly Vector3 Stage = new Vector3(0f, 60f, 0f);
        private readonly List<Stimulus> heard = new();
        private PlayerInputReader input;

        [UnitySetUp]
        public IEnumerator SetStage()
        {
            input = player.GetComponent<PlayerInputReader>();
            Box(new Vector3(0f, -0.5f, 0f), new Vector3(60f, 1f, 60f));
            yield return WaitGrounded();
            yield return TeleportLocal(Stage + Vector3.up * 0.05f);
            Time.captureDeltaTime = 1f / 60f;
            input.Simulated = new PlayerInputFrame();
            yield return Frames(30);
            StimulusService.Emitted += heard.Add;
            heard.Clear();
        }

        [TearDown]
        public void Restore()
        {
            Time.captureDeltaTime = 0f;
            StimulusService.Emitted -= heard.Add;
            if (input != null) input.Simulated = null;
        }

        private static GameObject Box(Vector3 at, Vector3 size)
        {
            var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.transform.position = Stage + at;
            box.transform.localScale = size;
            Physics.SyncTransforms();
            return box;
        }

        private float Height => player.transform.position.y - Stage.y;

        /// <summary>Pulsa una vez y devuelve lo más alto que llega y lo que tarda en caer.</summary>
        private IEnumerator Leap(PlayerInputFrame frame, float[] result)
        {
            float from = Height, top = from;
            frame.JumpPressed = true;
            input.Simulated = frame;
            yield return null;
            frame.JumpPressed = false;
            input.Simulated = frame;
            int n = 0;
            do { yield return null; top = Mathf.Max(top, Height); n++; } while (motor.IsJumping && n < 200);
            result[0] = top - from;
            result[1] = n / 60f;
            input.Simulated = new PlayerInputFrame();
        }

        [UnityTest]
        public IEnumerator OneJumpRisesHalfAMetreSpendsBreathAndIsHeardOnLanding()
        {
            var r = new float[2];
            byte before = motor.Leaps;
            yield return Leap(default, r);
            Assert.That(r[0], Is.InRange(0.46f, 0.60f), "Altura");
            Assert.That(r[1], Is.InRange(0.38f, 0.60f), "Segundos en el aire");
            Assert.AreEqual(before + 1, motor.Leaps);
            Assert.That(motor.Stamina01, Is.InRange(0.88f, 0.97f), "Gasta algo de aliento");
            yield return Frames(20);
            Assert.AreEqual(1, heard.FindAll(s => s.Type == StimulusType.Run).Count, "Un golpe al caer: " + string.Join(", ", heard));
            Assert.AreEqual(1, heard.Count, "Y nada más");
        }

        [UnityTest]
        public IEnumerator CrouchedDownedOrOutOfBreathThereIsNoJump()
        {
            byte before = motor.Leaps;
            for (int i = 0; i < 40; i++) { input.Simulated = new PlayerInputFrame { CrouchHeld = true, JumpPressed = i % 5 == 0 }; yield return null; }
            Assert.AreEqual(before, motor.Leaps, "Agachado");
            input.Simulated = new PlayerInputFrame();
            yield return Frames(30);
            for (int i = 0; i < 8 * 60 && !motor.IsExhausted; i++) { input.Simulated = new PlayerInputFrame { Move = new Vector2(1f, 0f), Look = new Vector2(30f, 0f), SprintHeld = true }; yield return null; }
            Assert.IsTrue(motor.IsExhausted);
            for (int i = 0; i < 20; i++) { input.Simulated = new PlayerInputFrame { JumpPressed = i % 5 == 0 }; yield return null; }
            Assert.AreEqual(before, motor.Leaps, "Sin aliento");
            Assert.IsTrue(player.GetComponent<PlayerVitals>().ServerHit(player.transform.position + Vector3.forward));
            yield return Frames(4 * 60);
            for (int i = 0; i < 20; i++) { input.Simulated = new PlayerInputFrame { JumpPressed = i % 5 == 0 }; yield return null; }
            Assert.AreEqual(before, motor.Leaps, "Derribado");
        }

        [UnityTest]
        public IEnumerator ACeilingStopsItAndTheLowestRailingCannotBeCrossed()
        {
            var roof = Box(new Vector3(0f, 2.05f + 0.5f, 0f), new Vector3(4f, 1f, 4f));
            var r = new float[2];
            yield return Leap(default, r);
            Assert.Less(r[0], 0.30f, "Da con el techo");
            Assert.Less(r[1], 0.40f, "Y cae enseguida");
            Object.Destroy(roof);

            // La barandilla más baja del juego (Sótano): 0,96 m de alto y 6 cm de grueso.
            Box(new Vector3(0f, 0.48f, 6f), new Vector3(60f, 0.96f, 0.06f));
            float top = 0f;
            foreach (bool run in new[] { false, true })
            {
                yield return TeleportLocal(Stage + new Vector3(0f, 0.05f, 2f));
                yield return Frames(60);
                player.transform.rotation = Quaternion.identity;
                for (int i = 0; i < 5 * 60; i++)
                {
                    input.Simulated = new PlayerInputFrame { Move = Vector2.up, SprintHeld = run, JumpPressed = i % 4 == 0 };
                    yield return null;
                    top = Mathf.Max(top, Height);
                    Assert.Less(player.transform.position.z, Stage.z + 6.05f, $"Pasa la barandilla (corriendo: {run}, altura {Height:0.00})");
                }
            }
            Debug.Log($"[SALTAR] contra la barandilla sube como mucho {top:0.00} m");
            input.Simulated = new PlayerInputFrame();

            // Y a una caja de medio metro sí se sube.
            Box(new Vector3(8f, 0.24f, 6f), new Vector3(2f, 0.48f, 2f));
            yield return TeleportLocal(Stage + new Vector3(8f, 0.05f, 2.5f));
            yield return Frames(90);
            for (int i = 0; i < 3 * 60 && Height < 0.45f; i++) { input.Simulated = new PlayerInputFrame { Move = Vector2.up, JumpPressed = player.transform.position.z > Stage.z + 3.6f && i % 4 == 0 }; yield return null; }
            input.Simulated = new PlayerInputFrame();
            yield return Frames(30);
            Assert.That(Height, Is.InRange(0.44f, 0.56f), "Se queda de pie encima de la caja");
        }
    }
}
