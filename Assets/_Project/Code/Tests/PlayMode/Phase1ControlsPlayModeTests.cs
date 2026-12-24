using System.Collections;
using NUnit.Framework;
using SomethingWaits.Players;
using SomethingWaits.World;
using UnityEngine;
using UnityEngine.TestTools;

namespace SomethingWaits.Tests.PlayMode
{
    /// <summary>
    /// Pruebas PlayMode de la Fase 1 (Encargo 011):
    /// agacharse con un toque (levantarse, correr, derribo, escondite y techo bajo) e inversión vertical del ratón.
    /// </summary>
    public class Phase1ControlsPlayModeTests : HostSceneFixture
    {
        protected override string SceneToLoad => "Assets/_Project/Scenes/Lab_01.unity";

        private bool savedCrouchToggle, savedInvertMouse, savedInvertStick;

        [SetUp]
        public void SavePrefs()
        {
            savedCrouchToggle = PlayerPreferences.CrouchToggle;
            savedInvertMouse = PlayerPreferences.InvertMouseY;
            savedInvertStick = PlayerPreferences.InvertY;
        }

        [TearDown]
        public void RestorePrefs()
        {
            PlayerPreferences.CrouchToggle = savedCrouchToggle;
            PlayerPreferences.InvertMouseY = savedInvertMouse;
            PlayerPreferences.InvertY = savedInvertStick;
        }

        [UnityTest]
        public IEnumerator CrouchToggleStandsUpRunsClearsOnDownedAndHidingAndStaysUnderLowCeiling()
        {
            yield return WaitGrounded();
            PlayerPreferences.CrouchToggle = true;

            // Zona abierta en Seguridad
            yield return TeleportLocal(new Vector3(0f, 0.05f, -18f));
            Assert.IsFalse(motor.IsCrouching, "Empieza de pie");

            // 1) Un toque agacha; otro toque levanta
            motor.Simulate(new PlayerInputFrame { CrouchPressed = true }, Dt);
            Assert.IsTrue(motor.IsCrouching, "Un toque debe agachar");
            motor.Simulate(new PlayerInputFrame(), Dt);
            Assert.IsTrue(motor.IsCrouching, "Al soltar sigue agachado");
            motor.Simulate(new PlayerInputFrame { CrouchPressed = true }, Dt);
            Assert.IsFalse(motor.IsCrouching, "Un segundo toque debe levantar");

            // 2) Correr levanta al jugador
            motor.Simulate(new PlayerInputFrame { CrouchPressed = true }, Dt);
            Assert.IsTrue(motor.IsCrouching);
            motor.Simulate(new PlayerInputFrame { Move = Vector2.up, SprintHeld = true }, Dt);
            Assert.IsFalse(motor.IsCrouching, "Correr debe levantar al jugador");
            Assert.AreEqual(MovementMode.Run, motor.Mode);

            // 3) Al ser derribado, se limpia el estado de agacharse con un toque
            motor.Simulate(new PlayerInputFrame { CrouchPressed = true }, Dt);
            Assert.IsTrue(motor.IsCrouching);
            var vitals = player.GetComponent<PlayerVitals>();
            Assert.IsTrue(vitals.ServerHit(player.transform.position + Vector3.forward));
            motor.Simulate(new PlayerInputFrame(), Dt);
            vitals.ServerRecover();
            yield return null;
            motor.Simulate(new PlayerInputFrame(), Dt);
            Assert.IsFalse(motor.IsCrouching, "Tras levantarse de un derribo el estado de toque debe estar limpio");

            // 4) Al entrar y salir de un escondite, se limpia el estado
            var spot = Find<HidingSpot>("Escondite_Taquilla_Pasillo");
            yield return TeleportLocal(spot.ExitPosition);
            motor.Simulate(new PlayerInputFrame { CrouchPressed = true }, Dt);
            Assert.IsTrue(motor.IsCrouching);
            Assert.AreEqual(InteractionResult.Ok, spot.ServerTryInteract(LocalClientId));
            yield return new WaitForSeconds(0.5f);
            motor.Simulate(new PlayerInputFrame(), Dt);
            spot.ServerRelease();
            yield return new WaitForSeconds(0.5f);
            motor.Simulate(new PlayerInputFrame(), Dt);
            Assert.IsFalse(motor.IsCrouching, "Al salir del escondite no debe quedarse agachado por un toque anterior");

            // 5) Bajo techo bajo: ni pulsar agacharse ni correr te levanta
            yield return TeleportLocal(new Vector3(0f, 0.05f, -18f));
            var lowCeiling = GameObject.CreatePrimitive(PrimitiveType.Cube);
            lowCeiling.transform.position = new Vector3(0f, 1.45f, -18f);
            lowCeiling.transform.localScale = new Vector3(3f, 0.2f, 3f);
            Physics.SyncTransforms();
            yield return new WaitForFixedUpdate();
            try
            {
                motor.Simulate(new PlayerInputFrame { CrouchPressed = true }, Dt);
                // Deja que baje la altura del CharacterController por debajo del techo
                for (int i = 0; i < 15; i++) motor.Simulate(new PlayerInputFrame(), Dt);
                Assert.IsTrue(motor.IsCrouching);

                motor.Simulate(new PlayerInputFrame { CrouchPressed = true }, Dt);
                Assert.IsTrue(motor.IsCrouching, "Bajo techo bajo otro toque no puede levantar");

                motor.Simulate(new PlayerInputFrame { Move = Vector2.up, SprintHeld = true }, Dt);
                Assert.IsTrue(motor.IsCrouching, "Bajo techo bajo correr no puede levantar");
            }
            finally
            {
                Object.Destroy(lowCeiling);
            }
        }

        /// <summary>La tecla elegida en Opciones llega a las acciones que lee el jugador, y cambiar la distribución del mando no la borra.</summary>
        [UnityTest]
        public IEnumerator ChosenKeyReachesTheRealActionsAndSurvivesAGamepadLayoutChange()
        {
            yield return WaitGrounded();
            string before = KeyboardBindings.PathFor("Crouch");
            int layout = GamepadLayouts.Current;
            var crouch = UnityEngine.InputSystem.InputSystem.actions.FindAction("Player/Crouch", true);
            bool Has(string path) { foreach (var b in crouch.bindings) if (b.effectivePath == path) return true; return false; }
            try
            {
                Assert.IsTrue(KeyboardBindings.Set("Crouch", "<Keyboard>/space", out _));
                Assert.IsTrue(Has("<Keyboard>/space"), "La tecla nueva funciona al momento");
                GamepadLayouts.Current = (layout + 1) % GamepadLayouts.All.Length;
                Assert.IsTrue(Has("<Keyboard>/space"), "Cambiar el mando no toca el teclado");
            }
            finally
            {
                GamepadLayouts.Current = layout;
                KeyboardBindings.Set("Crouch", before, out _);
            }
            Assert.IsTrue(Has(before), "Y vuelve a la de antes");
        }

        [UnityTest]
        public IEnumerator InvertMouseYIsIndependentOfStickInvertY()
        {
            yield return WaitGrounded();
            yield return TeleportLocal(new Vector3(0f, 0.05f, -18f));

            PlayerPreferences.InvertMouseY = false;
            PlayerPreferences.InvertY = false;
            float basePitch = motor.AimPitch;
            motor.Simulate(new PlayerInputFrame { Look = new Vector2(0f, 10f), LookFromStick = false }, Dt);
            float normalDelta = motor.AimPitch - basePitch;

            PlayerPreferences.InvertMouseY = true;
            float beforeInv = motor.AimPitch;
            motor.Simulate(new PlayerInputFrame { Look = new Vector2(0f, 10f), LookFromStick = false }, Dt);
            float invertedDelta = motor.AimPitch - beforeInv;

            Assert.Less(normalDelta * invertedDelta, 0f, "InvertMouseY debe invertir el eje vertical del ratón");

            // El stick sigue su propia preferencia (InvertY = false)
            Vector2 stickNormal = PlayerPreferences.ProcessStickLook(new Vector2(0f, 1f), 0.1f);
            Assert.Greater(stickNormal.y, 0f, "InvertMouseY no debe invertir el stick del mando");
        }
    }
}
