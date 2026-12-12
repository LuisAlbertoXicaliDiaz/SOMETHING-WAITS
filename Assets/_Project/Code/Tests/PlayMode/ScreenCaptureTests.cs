using System.Collections;
using NUnit.Framework;
using SomethingWaits.Creatures.Core;
using SomethingWaits.Creatures.Tracker;
using SomethingWaits.Players;
using SomethingWaits.UI;
using SomethingWaits.World;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace SomethingWaits.Tests.PlayMode
{
    /// <summary>
    /// Capturas de pantalla completas, con menú y HUD. Necesitan el editor con ventana (sin -batchmode): en batch se omiten.
    /// </summary>
    public class ScreenCaptureTests : HostSceneFixture
    {
        protected override string SceneToLoad => LabCaptureTests.LabScene;

        [UnityTest]
        public IEnumerator CaptureMenuAndHud()
        {
            if (Application.isBatchMode) Assert.Ignore("Necesita el editor con ventana.");
            yield return WaitGrounded();
            PlayerCameraRig.SetCursorLocked(false);
            var menu = Object.FindAnyObjectByType<ConnectionMenu>();
            yield return Shot("ui_pausa");
            menu.ShowForCapture("pauseOptions");
            yield return Shot("ui_pausa_opciones");
            PlayerCameraRig.SetCursorLocked(true);
            var spot = Find<HidingSpot>("Escondite_Taquilla_Pasillo");
            foreach (string name in new[] { "Escondite_Taquilla_Pasillo", "Escondite_Contenedor_Almacen", "Escondite_Catre_2" })
            {
                spot = Find<HidingSpot>(name);
                yield return TeleportLocal(spot.ExitPosition - spot.View.forward * -1.2f);
                player.transform.rotation = Quaternion.LookRotation(-spot.View.forward);
                player.GetComponent<PlayerFlashlight>().ServerUse();
                yield return Shot("ui_fuera_" + name);
                yield return TeleportLocal(spot.ExitPosition);
                spot.ServerTryInteract(LocalClientId);
                yield return Shot("ui_dentro_" + name);
                spot.ServerRelease();
                yield return new WaitForSeconds(0.5f);
            }
            yield return TeleportLocal(new Vector3(0f, 0.05f, 2f));
            player.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            player.GetComponent<PlayerFlashlight>().ServerUse();
            var agent = Object.FindAnyObjectByType<CreatureSpawner>().ServerSpawn(new Vector3(0f, 0f, -5f), 11);
            agent.transform.rotation = Quaternion.identity;
            float end = Time.time + 10f;
            while (!agent.GetComponent<TrackerJumpscare>().IsPlaying && Time.time < end) yield return null;
            for (int i = 0; i < 5; i++)
            {
                ScreenCapture.CaptureScreenshot($"BuildLogs/Captures/ui_susto_{i}.png");
                yield return new WaitForSeconds(0.18f);
            }
            yield return new WaitForSeconds(0.6f);
            yield return Shot("ui_segunda_oportunidad");

            session.Leave();
            yield return new WaitForSeconds(3f);
            menu = Object.FindAnyObjectByType<ConnectionMenu>();
            yield return Shot("ui_menu");
            foreach (string page in new[] { "Host", "Join", "Options" })
            {
                menu.ShowForCapture(page);
                yield return Shot("ui_menu_" + page);
            }
        }

        private static IEnumerator Shot(string name)
        {
            yield return new WaitForSeconds(0.5f);
            ScreenCapture.CaptureScreenshot($"BuildLogs/Captures/{name}.png");
            yield return new WaitForSeconds(0.3f);
        }
    }
}
