using System.Collections;
using NUnit.Framework;
using SomethingWaits.Net;
using SomethingWaits.Players;
using SomethingWaits.World;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace SomethingWaits.Tests.PlayMode
{
    /// <summary>
    /// Pruebas con un host real (un solo proceso) sobre la escena generada Proto_NetworkTest.
    /// La conexión de un segundo jugador se verifica manualmente con Multiplayer Play Mode.
    /// </summary>
    public class HostSessionTests
    {
        private const string ScenePath = "Assets/_Project/Scenes/Proto_NetworkTest.unity";
        private const ushort TestPort = 7791;
        private const float Dt = 0.02f;

        private SessionService session;
        private PlayerMotor motor;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
#if UNITY_EDITOR
            var op = UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
            while (!op.isDone) yield return null;
#else
            Assert.Ignore("Requiere el Editor.");
#endif
            session = Object.FindAnyObjectByType<SessionService>();
            Assert.IsNotNull(session, "La escena de prueba debe tener un SessionService");
            Assert.IsTrue(session.StartHost(TestPort), "El host debe arrancar");

            float timeout = 5f;
            while (timeout > 0f && session.Network.LocalClient?.PlayerObject == null)
            {
                timeout -= Time.unscaledDeltaTime;
                yield return null;
            }
            Assert.IsNotNull(session.Network.LocalClient?.PlayerObject, "El host debe tener jugador local");
            motor = session.Network.LocalClient.PlayerObject.GetComponent<PlayerMotor>();
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (session != null)
            {
                var nm = session.Network;
                session.Leave();
                while (nm != null && nm.ShutdownInProgress) yield return null;
                if (nm != null) Object.Destroy(nm.gameObject);
            }
            yield return null;
            PlayerCameraRig.SetCursorLocked(false);
        }

        [UnityTest]
        public IEnumerator HostSpawnsOwnedPlayerAtFirstSpawnPoint()
        {
            var player = session.Network.LocalClient.PlayerObject;
            Assert.IsTrue(player.IsOwner);

            var identity = player.GetComponent<PlayerIdentity>();
            Assert.AreEqual(1, identity.PlayerNumber);
            Assert.AreEqual("Jugador 1", identity.DisplayName);

            var rig = player.GetComponent<PlayerCameraRig>();
            Assert.IsTrue(rig.PlayerCamera.enabled, "El jugador local usa su propia cámara");
            Assert.IsNull(Object.FindAnyObjectByType<OverviewCamera>(), "La cámara general se desactiva");

            var spawns = Object.FindAnyObjectByType<SpawnPointSet>();
            Assert.IsTrue(spawns.TryGetSpawnPose(0, out var expected, out _));
            Vector3 flat = player.transform.position - expected;
            flat.y = 0f;
            Assert.Less(flat.magnitude, 0.1f, "Aparece en el punto de la plaza 1");
            yield return null;
        }

        [UnityTest]
        public IEnumerator WalkRunAndCrouchSpeedsFollowSettings()
        {
            yield return WaitGrounded();

            float walk = Travel(new PlayerInputFrame { Move = Vector2.up }, 1f);
            float run = Travel(new PlayerInputFrame { Move = Vector2.up, SprintHeld = true }, 1f);
            float crouch = Travel(new PlayerInputFrame { Move = Vector2.up, CrouchHeld = true }, 1f);

            // Con aceleración, 1 s recorre algo menos que la velocidad nominal.
            Assert.That(walk, Is.InRange(2.6f, 3.25f), $"Caminar: {walk:0.00} m");
            Assert.That(run, Is.InRange(4.2f, 5.25f), $"Correr: {run:0.00} m");
            Assert.That(crouch, Is.InRange(1.3f, 1.85f), $"Agachado: {crouch:0.00} m");
            Assert.Greater(run, walk);
            Assert.Greater(walk, crouch);
        }

        [UnityTest]
        public IEnumerator RunningDrainsStaminaAndFallsBackToWalk()
        {
            yield return WaitGrounded();
            var sprint = new PlayerInputFrame { Move = Vector2.up, SprintHeld = true };

            // Corre en círculo para no chocar con las paredes durante 7.5 s.
            for (float t = 0f; t < 7.5f; t += Dt)
            {
                sprint.Look = new Vector2(40f, 0f); // ~3°/paso con la sensibilidad por defecto
                motor.Simulate(sprint, Dt);
            }

            Assert.IsTrue(motor.IsExhausted, "Tras 7.5 s corriendo la resistencia se agota");
            Assert.AreEqual(MovementMode.Walk, motor.Mode, "Agotado, el jugador camina aunque mantenga Shift");
        }

        [UnityTest]
        public IEnumerator HostCorrectsImplausibleMovement()
        {
            yield return WaitGrounded();
            var player = session.Network.LocalClient.PlayerObject;
            var guard = player.GetComponent<ServerMovementGuard>();
            Vector3 start = player.transform.position;

            // Simula un cliente que "se teletransporta" 15 m sin pasar por la validación.
            var cc = player.GetComponent<CharacterController>();
            cc.enabled = false;
            player.transform.position = start + new Vector3(0f, 0f, 15f);
            cc.enabled = true;

            float timeout = 2f;
            while (timeout > 0f && guard.Violations == 0)
            {
                timeout -= Time.deltaTime;
                yield return null;
            }
            yield return null;

            Assert.GreaterOrEqual(guard.Violations, 1, "El host detecta el desplazamiento imposible");
            Vector3 flat = player.transform.position - start;
            flat.y = 0f;
            Assert.Less(flat.magnitude, 1f, "El host devuelve al jugador a su última posición válida");
        }

        private IEnumerator WaitGrounded()
        {
            for (int i = 0; i < 30; i++) yield return null;
        }

        private float Travel(PlayerInputFrame frame, float seconds)
        {
            // Parte de reposo para que la medida sea comparable.
            for (int i = 0; i < 50; i++) motor.Simulate(new PlayerInputFrame { CrouchHeld = frame.CrouchHeld }, Dt);
            Vector3 start = motor.transform.position;
            for (float t = 0f; t < seconds; t += Dt) motor.Simulate(frame, Dt);
            Vector3 d = motor.transform.position - start;
            d.y = 0f;
            return d.magnitude;
        }
    }
}
