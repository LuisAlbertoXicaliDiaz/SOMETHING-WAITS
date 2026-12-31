using System.Collections;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using SomethingWaits.Creatures.Core;
using SomethingWaits.Creatures.Tracker;
using SomethingWaits.Inventory;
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
        protected override bool LobbyEnabled => TestContext.CurrentContext.Test.Name.StartsWith("CaptureLobby");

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
            menu.ShowForCapture("Host");
            SomethingWaits.World.MatchSetup.SetDifficulty(SomethingWaits.World.MatchDifficulty.Dificil);
            SomethingWaits.World.MatchSetup.Toggle("cabrio");
            SomethingWaits.World.MatchSetup.Toggle("residente");
            yield return Shot("ui_menu_Host_elegidas");
            SomethingWaits.World.MatchSetup.Reset();
        }

        /// <summary>La pantalla de inicio en vivo: tranquila, lo que cruza, los ojos, el apagón y los paneles.</summary>
        [UnityTest]
        public IEnumerator CaptureTitleScreen()
        {
            if (Application.isBatchMode) Assert.Ignore("Necesita el editor con ventana.");
            yield return WaitGrounded();
            float fog = RenderSettings.fogDensity;
            session.Leave();
            yield return new WaitForSeconds(4f);
            var menu = Object.FindAnyObjectByType<ConnectionMenu>();
            Assert.IsNotNull(MenuStage.Current, "Se ve la escena del menú");
            yield return Shot("titulo");
            foreach (var (what, at) in new[] { ("Walk", 3.4f), ("Eyes", 1f), ("Blackout", 1.2f), ("Blackout", 2.6f) })
            {
                MenuStage.Current.Preview(what, at - 0.4f);
                yield return Shot($"titulo_{what}_{at:0}");
            }
            foreach (string page in new[] { "Join", "Options" })
            {
                menu.ShowForCapture(page);
                yield return new WaitForSeconds(0.6f);
                yield return Shot("titulo_" + page);
            }
            menu.enabled = false; // si no, la vuelve a crear
            MenuStage.Show(false);
            yield return null;
            Assert.AreEqual(fog, RenderSettings.fogDensity, 1e-4f, "El aire del mapa vuelve a su sitio");
        }

        /// <summary>El aliento a medias, bajo y agotado (usuario, 2026-12-30: la barra era solo una línea). Necesita el editor con ventana.</summary>
        [UnityTest]
        public IEnumerator CaptureTheBreath()
        {
            if (Application.isBatchMode) Assert.Ignore("Necesita el editor con ventana.");
            Directory.CreateDirectory("BuildLogs/Captures");
            SetGameView1080p();
            yield return WaitGrounded();
            var input = player.GetComponent<PlayerInputReader>();
            var place = player.transform.position;
            foreach (var (share, name) in new[] { (0.62f, "medio"), (0.15f, "bajo"), (0f, "agotado") })
            {
                input.Simulated = new PlayerInputFrame { Move = Vector2.up, SprintHeld = true };
                for (float limit = Time.time + 15f; Time.time < limit && (share > 0f ? motor.Stamina01 > share : !motor.IsExhausted);)
                {
                    if ((player.transform.position - place).magnitude > 4f) yield return TeleportLocal(place);
                    yield return null;
                }
                input.Simulated = new PlayerInputFrame();
                yield return new WaitForSeconds(0.25f);
                yield return Shot("aliento_" + name);
            }
            input.Simulated = null;
        }

        /// <summary>
        /// Capturas de revisión a 1920x1080 del menú principal y del HUD (objetos, estamina, batería baja, escondite y mando).
        /// Necesita el editor con ventana (sin -batchmode).
        /// </summary>
        [UnityTest]
        public IEnumerator CaptureUiPreview1080()
        {
            if (Application.isBatchMode) Assert.Ignore("Necesita el editor con ventana.");
            Directory.CreateDirectory("BuildLogs/Captures");
            SetGameView1080p();
            yield return WaitGrounded();
            yield return new WaitForSeconds(0.4f);

            var menu = Object.FindAnyObjectByType<ConnectionMenu>();
            var inv = player.GetComponent<PlayerInventory>();
            var flash = player.GetComponent<PlayerFlashlight>();
            var input = player.GetComponent<PlayerInputReader>();

            // 1) HUD en partida mirando la consola de entrada: objetos (linterna, batería, llave, fusible), linterna encendida y estamina gastándose.
            inv.ServerTryAdd(3); // llave
            inv.ServerTryAdd(4); // fusible
            inv.Select(3);       // muestra el fusible elegido
            if (!flash.IsOn) flash.ServerUse();
            yield return TeleportLocal(new Vector3(2.1f, 0.05f, -26.0f));
            player.transform.rotation = Quaternion.Euler(0f, 18f, 0f);
            input.Simulated = new PlayerInputFrame { Move = Vector2.up, SprintHeld = true };
            yield return new WaitForSeconds(1.8f);
            input.Simulated = new PlayerInputFrame();
            yield return TeleportLocal(new Vector3(2.2f, 0.05f, -26.1f));
            player.transform.rotation = Quaternion.Euler(0f, 12f, 0f);
            menu.WakeHudForCapture();
            yield return Shot("ui_preview_hud_objetos_estamina");

            // 2) HUD con batería crítica, estamina agotada y agachado.
            flash.ServerSetCharge(0.08f);
            input.Simulated = new PlayerInputFrame { Move = Vector2.up, SprintHeld = true };
            yield return new WaitForSeconds(5.5f);
            input.Simulated = new PlayerInputFrame { CrouchHeld = true };
            yield return TeleportLocal(new Vector3(0f, 0.05f, -26.2f));
            player.transform.rotation = Quaternion.Euler(0f, 0f, 0f);
            menu.WakeHudForCapture();
            yield return Shot("ui_preview_hud_bateria_baja");
            input.Simulated = null;
            flash.ServerSetCharge(0.85f);

            // 3) Dentro de un escondite con la linterna encendida (aviso de linterna + salir).
            var spot = Find<HidingSpot>("Escondite_Taquilla_Pasillo");
            yield return TeleportLocal(spot.ExitPosition);
            spot.ServerTryInteract(LocalClientId);
            yield return new WaitForSeconds(1.2f);
            yield return Shot("ui_preview_hud_escondite_linterna");
            spot.ServerRelease();
            yield return new WaitForSeconds(0.5f);

            // 3b) Pausa en partida a 1080p.
            PlayerCameraRig.SetCursorLocked(false);
            menu.ShowForCapture("Pause");
            yield return Shot("ui_preview_pausa");
            PlayerCameraRig.SetCursorLocked(true);

            // 4) Menú principal y todas las pantallas (Crear, Unirse, cada pestaña de Opciones, confirmación 15 s) a 1080p.
            session.Leave();
            yield return new WaitForSeconds(2.5f);
            menu = Object.FindAnyObjectByType<ConnectionMenu>();
            ConnectionMenu.SetPreviewDeviceForCapture(ControlInput.DeviceKind.KeyboardMouse);
            try
            {
                yield return Shot("ui_preview_menu_principal");

                menu.ShowForCapture("Host");
                yield return Shot("ui_preview_crear_partida");
                SomethingWaits.World.MatchSetup.SetDifficulty(SomethingWaits.World.MatchDifficulty.Dificil);
                SomethingWaits.World.MatchSetup.Toggle("cabrio");
                SomethingWaits.World.MatchSetup.Toggle("residente");
                yield return Shot("ui_preview_crear_partida_elegidas");
                SomethingWaits.World.MatchSetup.Reset();

                menu.ShowForCapture("Join");
                yield return Shot("ui_preview_unirse");

                menu.ShowForCapture("OptionsGraphics");
                yield return Shot("ui_preview_opciones_graficos");

                menu.ShowForCapture("OptionsSound");
                yield return Shot("ui_preview_opciones_sonido");

                menu.ShowForCapture("OptionsControls");
                yield return Shot("ui_preview_opciones_controles_teclado");

                ConnectionMenu.SetPreviewDeviceForCapture(ControlInput.DeviceKind.PlayStation);
                menu.ShowForCapture("OptionsControls");
                yield return Shot("ui_preview_opciones_controles_mando");

                ConnectionMenu.SetPreviewDeviceForCapture(ControlInput.DeviceKind.KeyboardMouse);
                menu.ShowForCapture("OptionsConfirm");
                yield return Shot("ui_preview_opciones_confirmar_15s");

                menu.ShowForCapture("Main");
                ConnectionMenu.SetPreviewDeviceForCapture(ControlInput.DeviceKind.Xbox);
                yield return Shot("ui_preview_menu_mando_xbox");

                ConnectionMenu.SetPreviewDeviceForCapture(ControlInput.DeviceKind.PlayStation);
                yield return Shot("ui_preview_menu_mando_ps");

                // 5) Comprobación a 1280x720 (Opciones y Menú principal).
                SetGameViewSize(1280, 720, "1280x720 Preview");
                ConnectionMenu.SetPreviewDeviceForCapture(ControlInput.DeviceKind.KeyboardMouse);
                menu.ShowForCapture("OptionsGraphics");
                yield return Shot("ui_preview_720p_opciones");
                menu.ShowForCapture("Main");
                yield return Shot("ui_preview_720p_menu");
            }
            finally
            {
                ConnectionMenu.SetPreviewDeviceForCapture(null);
                SetGameViewSize(1920, 1080, "1920x1080 Preview");
            }
        }

        /// <summary>Los tres tamaños de letra a 720p y 1080p: HUD, escondite, derribo, menús y resultados. Se miran a mano.</summary>
        [UnityTest, Timeout(300000)]
        public IEnumerator CaptureTextSizes()
        {
            if (Application.isBatchMode) Assert.Ignore("Necesita el editor con ventana.");
            var before = AccessibilityPreferences.TextSize;
            bool subtitles = AccessibilityPreferences.SoundSubtitles;
            IEnumerator Every(string name)
            {
                foreach (var (w, h) in new[] { (1280, 720), (1920, 1080) })
                {
                    SetGameViewSize(w, h, $"{w}x{h} Preview");
                    foreach (TextSizeOption size in System.Enum.GetValues(typeof(TextSizeOption)))
                    {
                        AccessibilityPreferences.TextSize = size;
                        yield return Shot($"letra_{name}_{h}_{(int)size}");
                    }
                }
            }
            try
            {
                AccessibilityPreferences.SoundSubtitles = true;
                yield return WaitGrounded();
                var menu = Object.FindAnyObjectByType<ConnectionMenu>();
                var inv = player.GetComponent<PlayerInventory>();
                var flash = player.GetComponent<PlayerFlashlight>();
                var vitals = player.GetComponent<PlayerVitals>();
                inv.ServerTryAdd(3);
                inv.ServerTryAdd(4);
                inv.Select(3);
                if (!flash.IsOn) flash.ServerUse();
                flash.ServerSetCharge(0.08f);
                yield return TeleportLocal(new Vector3(2.2f, 0.05f, -26.1f));
                player.transform.rotation = Quaternion.Euler(0f, 12f, 0f);
                foreach (string s in new[] { "Puerta abriéndose", "Escape de vapor", "Latido acelerado" }) SoundSubtitles.ReportLocal(s, 60f);
                player.GetComponent<PlayerInputReader>().Simulated = new PlayerInputFrame { CrouchHeld = true };
                menu.WakeHudForCapture();
                yield return Every("hud");
                player.GetComponent<PlayerInputReader>().Simulated = null;

                var spot = Find<HidingSpot>("Escondite_Taquilla_Pasillo");
                yield return TeleportLocal(spot.ExitPosition);
                spot.ServerTryInteract(LocalClientId);
                yield return new WaitForSeconds(1.2f);
                yield return Every("escondite");
                spot.ServerRelease();
                yield return new WaitForSeconds(0.6f);

                PlayerCameraRig.SetCursorLocked(false);
                menu.ShowForCapture("Pause");
                yield return Every("pausa");
                PlayerCameraRig.SetCursorLocked(true);

                for (int i = 0; i <= vitals.Settings.RecoverableDowns; i++)
                {
                    if (i > 0) { vitals.ServerRecover(); yield return new WaitForSeconds(vitals.Settings.ProtectedSeconds + 0.1f); }
                    vitals.ServerHit(player.transform.position + Vector3.forward);
                }
                Assert.IsTrue(vitals.IsDead, "Sin la última caída no hay pantalla de resultado que capturar");
                yield return new WaitForSeconds(9f);
                yield return Every("resultado");

                session.Leave();
                yield return new WaitForSeconds(2.5f);
                menu = Object.FindAnyObjectByType<ConnectionMenu>();
                ConnectionMenu.SetPreviewDeviceForCapture(ControlInput.DeviceKind.KeyboardMouse);
                foreach (string page in new[] { "Main", "Host", "Join", "OptionsGraphics", "OptionsSound", "OptionsControls" })
                {
                    menu.ShowForCapture(page);
                    yield return Every("menu_" + page);
                }
            }
            finally
            {
                AccessibilityPreferences.TextSize = before;
                AccessibilityPreferences.SoundSubtitles = subtitles;
                ConnectionMenu.SetPreviewDeviceForCapture(null);
            }
        }

        /// <summary>Sala previa y derrota, con el equipo completo y en solitario, a 1080p y a 720p con la letra más grande.</summary>
        [UnityTest, Timeout(300000)]
        public IEnumerator CaptureLobbyAndDefeat()
        {
            if (Application.isBatchMode) Assert.Ignore("Necesita el editor con ventana.");
            var before = AccessibilityPreferences.TextSize;
            ConnectionMenu.SetPreviewDeviceForCapture(ControlInput.DeviceKind.KeyboardMouse);
            var others = new System.Collections.Generic.List<Unity.Netcode.NetworkObject>();
            try
            {
                AccessibilityPreferences.TextSize = TextSizeOption.Normal;
                SetGameView1080p();
                yield return WaitGrounded();
                yield return Shot("ui_sala_solo");
                for (ulong id = 91; id < 94; id++)
                {
                    var o = Object.Instantiate(session.Network.NetworkConfig.PlayerPrefab, new Vector3(0f, 0.02f, -26f), Quaternion.identity).GetComponent<Unity.Netcode.NetworkObject>();
                    o.SpawnWithOwnership(id, destroyWithScene: true);
                    others.Add(o);
                }
                others[0].GetComponent<PlayerAppearance>().ServerSetReady(true);
                others[2].GetComponent<PlayerAppearance>().ServerSetReady(true);
                yield return Shot("ui_sala_equipo");
                for (int i = 0; i < PlayerAppearance.Count; i++)
                {
                    LobbyHud.Reading = i;
                    yield return new WaitForSeconds(0.3f);
                    yield return Shot($"ui_historia_{(PlayerLook)i}");
                }
                LobbyHud.Reading = -1;
                SetGameViewSize(1280, 720, "1280x720 Preview");
                AccessibilityPreferences.TextSize = TextSizeOption.MuyGrande;
                yield return Shot("ui_sala_720_letra_grande");
                LobbyHud.Reading = (int)PlayerLook.Investigador;
                yield return new WaitForSeconds(0.3f);
                yield return Shot("ui_historia_720_letra_grande");
                LobbyHud.Reading = -1;
                AccessibilityPreferences.TextSize = TextSizeOption.Normal;
                SetGameView1080p();

                SomethingWaits.Missions.LabMission.Instance.ServerCloseLobby();
                yield return new WaitForSeconds(0.5f);
                yield return Shot("ui_sala_al_salir");
                SomethingWaits.World.RoleTraits.Enabled = true;
                others[0].GetComponent<PlayerMotor>().transform.position = player.transform.position + new Vector3(2f, 0f, 7f);
                player.GetComponent<PlayerAppearance>().ServerSetLook(PlayerLook.Comunicador);
                player.GetComponent<PlayerFlashlight>().ServerSetEquipped(true);
                yield return new WaitForSeconds(0.5f);
                yield return Shot("ui_rol_lista");
                Assert.IsTrue(player.GetComponent<SomethingWaits.Roles.PlayerRole>().ServerUse(out _));
                yield return new WaitForSeconds(1f);
                yield return Shot("ui_rol_activa");
                SomethingWaits.World.RoleTraits.Enabled = false;
                foreach (var o in others) o.Despawn();
                var entry = SomethingWaits.Missions.LabMission.Instance.EntryConsole;
                yield return TeleportLocal(new Vector3(2.5f, 0.05f, -25.6f));
                entry.ServerTryInteract(LocalClientId);
                var vitals = player.GetComponent<PlayerVitals>();
                for (int i = 0; i <= vitals.Settings.RecoverableDowns; i++)
                {
                    if (i > 0) { vitals.ServerRecover(); yield return new WaitForSeconds(vitals.Settings.ProtectedSeconds + 0.1f); }
                    vitals.ServerHit(player.transform.position + Vector3.forward);
                }
                float limit = Time.time + 20f;
                while (SomethingWaits.Missions.LabMission.Instance.Stage != SomethingWaits.Missions.MissionStage.Failed && Time.time < limit) yield return null;
                Assert.AreEqual(SomethingWaits.Missions.MissionStage.Failed, SomethingWaits.Missions.LabMission.Instance.Stage);
                yield return new WaitForSeconds(4f);
                yield return Shot("ui_derrota_solo");
                var team = new System.Collections.Generic.List<DefeatHud.Member>();
                for (int i = 0; i < PlayerAppearance.Count; i++) team.Add(new DefeatHud.Member($"Jugador {i + 1}", (PlayerLook)i));
                DefeatHud.SetTeamForCapture(team.GetRange(0, 4));
                yield return Shot("ui_derrota_cuatro");
                DefeatHud.SetTeamForCapture(team);
                yield return Shot("ui_derrota_seis");
                SetGameViewSize(1280, 720, "1280x720 Preview");
                AccessibilityPreferences.TextSize = TextSizeOption.MuyGrande;
                yield return Shot("ui_derrota_720_letra_grande");
            }
            finally
            {
                AccessibilityPreferences.TextSize = before;
                ConnectionMenu.SetPreviewDeviceForCapture(null);
                SetGameView1080p();
            }
        }

        /// <summary>Usuario, 2026-12-31: los avisos estorbaban en mitad de la pantalla.</summary>
        [UnityTest]
        public IEnumerator CaptureNotices()
        {
            if (Application.isBatchMode) Assert.Ignore("Necesita el editor con ventana.");
            var text = AccessibilityPreferences.TextSize;
            bool card = GraphicsPreferences.ShowAbilityCard;
            try
            {
                AccessibilityPreferences.TextSize = TextSizeOption.Normal;
                GraphicsPreferences.ShowAbilityCard = true;
                SetGameView1080p();
                yield return WaitGrounded();
                if (SomethingWaits.Missions.LabMission.Instance != null) SomethingWaits.Missions.LabMission.Instance.ServerCloseLobby();
                player.GetComponent<PlayerAppearance>().ServerSetLook(PlayerLook.Investigador);
                yield return new WaitForSeconds(2f);
                yield return Shot("avisos_paso");
                yield return new WaitForSeconds(9f);
                Assert.IsEmpty(NoticeHud.Shown, "Se van solos");
                PlayerFeedback.ShowInfo("Pasó hace 1 s, hacia tu espalda. Es The Watcher · 2 señales clave detectadas cerca", NoticeTopic.Ability, (int)PlayerLook.Investigador);
                yield return new WaitForSeconds(0.5f);
                yield return Shot("avisos_rastro");
                PlayerFeedback.ShowInfo("Bombas de achique: 1 de 3", NoticeTopic.Errand);
                yield return new WaitForSeconds(0.3f);
                PlayerFeedback.ShowLocal("Hace falta la tarjeta roja de seguridad");
                yield return new WaitForSeconds(0.6f);
                yield return Shot("avisos_tres");
                SetGameViewSize(1280, 720, "1280x720 Preview");
                AccessibilityPreferences.TextSize = TextSizeOption.MuyGrande;
                yield return new WaitForSeconds(0.6f);
                yield return Shot("avisos_720_letra_grande");
            }
            finally
            {
                AccessibilityPreferences.TextSize = text;
                GraphicsPreferences.ShowAbilityCard = card;
                SetGameView1080p();
            }
        }

        /// <summary>Usuario, 2026-12-23: la esquina de la linterna no se leía, y una ficha con lo que hace la habilidad.</summary>
        [UnityTest]
        public IEnumerator CaptureAbilityCard()
        {
            if (Application.isBatchMode) Assert.Ignore("Necesita el editor con ventana.");
            var text = AccessibilityPreferences.TextSize;
            bool card = GraphicsPreferences.ShowAbilityCard, roles = SomethingWaits.World.RoleTraits.Enabled;
            try
            {
                AccessibilityPreferences.TextSize = TextSizeOption.Normal;
                GraphicsPreferences.ShowAbilityCard = true;
                SomethingWaits.World.RoleTraits.Enabled = true;
                SetGameView1080p();
                yield return WaitGrounded();
                if (SomethingWaits.Missions.LabMission.Instance != null) SomethingWaits.Missions.LabMission.Instance.ServerCloseLobby();
                player.GetComponent<PlayerFlashlight>().ServerSetEquipped(true);
                yield return new WaitForSeconds(6f);
                for (int i = 0; i < PlayerAppearance.Count; i++)
                {
                    player.GetComponent<PlayerAppearance>().ServerSetLook((PlayerLook)i);
                    yield return new WaitForSeconds(0.4f);
                    yield return Shot($"ui_habilidad_{(PlayerLook)i}");
                }
                player.GetComponent<PlayerAppearance>().ServerSetLook(PlayerLook.Comunicador);
                yield return null;
                Assert.IsTrue(player.GetComponent<SomethingWaits.Roles.PlayerRole>().ServerUse(out _));
                yield return new WaitForSeconds(4f);
                yield return Shot("ui_habilidad_activa");
                GraphicsPreferences.ShowAbilityCard = false;
                yield return new WaitForSeconds(0.6f);
                yield return Shot("ui_habilidad_oculta");
                GraphicsPreferences.ShowAbilityCard = true;
                player.GetComponent<PlayerAppearance>().ServerSetLook(PlayerLook.Investigador);
                SetGameViewSize(1280, 720, "1280x720 Preview");
                AccessibilityPreferences.TextSize = TextSizeOption.MuyGrande;
                yield return new WaitForSeconds(0.6f);
                yield return Shot("ui_habilidad_720_letra_grande");
            }
            finally
            {
                AccessibilityPreferences.TextSize = text;
                GraphicsPreferences.ShowAbilityCard = card;
                SomethingWaits.World.RoleTraits.Enabled = roles;
                SetGameView1080p();
            }
        }

        /// <summary>Usuario, 2026-12-23: transición entre las criaturas y la selección de personaje, por el camino del botón.</summary>
        [UnityTest, Timeout(300000)]
        public IEnumerator CapturePageTurn()
        {
            if (Application.isBatchMode) Assert.Ignore("Necesita el editor con ventana.");
            bool flicker = AccessibilityPreferences.ReduceFlicker;
            try
            {
                AccessibilityPreferences.ReduceFlicker = false;
                SetGameView1080p();
                yield return WaitGrounded();
                session.Leave();
                yield return new WaitForSeconds(3f);
                TeamLobby.Enabled = true;
                session = Object.FindAnyObjectByType<SomethingWaits.Net.SessionService>();
                var menu = Object.FindAnyObjectByType<ConnectionMenu>();
                menu.ShowForCapture("Host");
                yield return Frames(20);
                PageTurn.Leave(() => menu.HostForTests(room: false));
                while (PageTurn.Darkness < 0.5f) yield return null;
                yield return Shot("paso_1_falla");
                float limit = Time.unscaledTime + 8f;
                while (PageTurn.Leaving && Time.unscaledTime < limit) yield return null;
                Assert.IsTrue(session.Network.IsListening, "La partida se ha creado a oscuras");
                Assert.IsTrue(TeamLobby.IsOpen, "Y sale la selección de personaje");
                while (PageTurn.Darkness > 0.6f) yield return null;
                yield return Shot("paso_2_vuelve");
                yield return new WaitForSeconds(1.2f);
                Assert.AreEqual(0f, PageTurn.Darkness);
                yield return Shot("paso_3_personajes");
            }
            finally
            {
                AccessibilityPreferences.ReduceFlicker = flicker;
                TeamLobby.Enabled = false;
            }
        }

        /// <summary>Usuario, 2026-12-23: marcar a mano el código de la caja fuerte.</summary>
        [UnityTest, Timeout(300000)]
        public IEnumerator CaptureKeypad()
        {
            if (Application.isBatchMode) Assert.Ignore("Necesita el editor con ventana.");
            var text = AccessibilityPreferences.TextSize;
            try
            {
                AccessibilityPreferences.TextSize = TextSizeOption.Normal;
                SetGameView1080p();
                yield return WaitGrounded();
                if (SomethingWaits.Missions.LabMission.Instance != null) SomethingWaits.Missions.LabMission.Instance.ServerCloseLobby();
                ConnectionMenu.SetPreviewDeviceForCapture(ControlInput.DeviceKind.KeyboardMouse);
                var safe = Find<NetworkContainer>("CajaFuerte_Despacho");
                Vector3 at = safe.transform.position + safe.transform.forward;
                at.y = (at.y < 2f ? 0f : 4f) + 0.05f;
                yield return TeleportLocal(at);
                player.transform.rotation = Quaternion.LookRotation(-safe.transform.forward);
                PlayerCameraRig.SetCursorLocked(true);
                yield return new WaitForSeconds(0.8f);
                yield return Shot("caja_aviso");
                var bag = player.GetComponent<PlayerInventory>();
                int note = 0;
                for (int i = 1; i <= bag.Catalog.Count; i++) if (bag.Catalog.Get(i).EffectiveRole == MissionItemRole.CodeNote) note = i;
                bag.Select(bag.ServerTryAdd(note));
                yield return null;
                bag.RequestUseSelected();
                safe.RequestInteract();
                yield return new WaitForSeconds(0.4f);
                KeypadHud.Press(6);
                KeypadHud.Press(2);
                yield return new WaitForSeconds(0.3f);
                yield return Shot("caja_teclado_nota");
                KeypadHud.Press(0);
                KeypadHud.Press(0);
                yield return new WaitForSeconds(0.1f);
                yield return Shot("caja_mal");
                yield return new WaitForSeconds(1f);
                foreach (char c in SafeCombination.Code.ToString()) KeypadHud.Press(c == '0' ? KeypadHud.Zero : c - '1');
                yield return new WaitForSeconds(0.1f);
                yield return Shot("caja_bien");
                yield return new WaitForSeconds(1.2f);
                yield return Shot("caja_abierta");
            }
            finally
            {
                AccessibilityPreferences.TextSize = text;
                ConnectionMenu.SetPreviewDeviceForCapture(null);
                CodeLock.Close();
            }
        }

        /// <summary>Usuario, 2026-12-23: dentro de un escondite, con la linterna apagada y encendida.</summary>
        [UnityTest, Timeout(300000)]
        public IEnumerator CaptureHiding()
        {
            if (Application.isBatchMode) Assert.Ignore("Necesita el editor con ventana.");
            var text = AccessibilityPreferences.TextSize;
            try
            {
                AccessibilityPreferences.TextSize = TextSizeOption.Normal;
                SetGameView1080p();
                yield return WaitGrounded();
                if (SomethingWaits.Missions.LabMission.Instance != null) SomethingWaits.Missions.LabMission.Instance.ServerCloseLobby();
                ConnectionMenu.SetPreviewDeviceForCapture(ControlInput.DeviceKind.KeyboardMouse);
                var torch = player.GetComponent<PlayerFlashlight>();
                torch.ServerSetEquipped(true);
                if (torch.IsOn) torch.ServerUse();
                var spot = Find<HidingSpot>("Escondite_Taquilla_Pasillo");
                yield return TeleportLocal(spot.ExitPosition);
                PlayerCameraRig.SetCursorLocked(true);
                spot.ServerTryInteract(LocalClientId);
                yield return new WaitForSeconds(1.6f);
                yield return Shot("escondido_a_oscuras");
                torch.ServerUse();
                yield return new WaitForSeconds(0.7f);
                yield return Shot("escondido_con_luz");
                AccessibilityPreferences.TextSize = TextSizeOption.MuyGrande;
                SetGameViewSize(1280, 720, "1280x720 Preview");
                yield return new WaitForSeconds(0.6f);
                yield return Shot("escondido_con_luz_720");
                spot.ServerRelease();
            }
            finally
            {
                AccessibilityPreferences.TextSize = text;
                ConnectionMenu.SetPreviewDeviceForCapture(null);
                SetGameView1080p();
            }
        }

        /// <summary>Usuario, 2026-12-23: los objetos que llevas, con emblemas en vez de casillas.</summary>
        [UnityTest, Timeout(300000)]
        public IEnumerator CaptureItemBar()
        {
            if (Application.isBatchMode) Assert.Ignore("Necesita el editor con ventana.");
            var text = AccessibilityPreferences.TextSize;
            try
            {
                AccessibilityPreferences.TextSize = TextSizeOption.Normal;
                SetGameView1080p();
                yield return WaitGrounded();
                if (SomethingWaits.Missions.LabMission.Instance != null) SomethingWaits.Missions.LabMission.Instance.ServerCloseLobby();
                ConnectionMenu.SetPreviewDeviceForCapture(ControlInput.DeviceKind.KeyboardMouse);
                yield return TeleportLocal(new Vector3(0f, 0.05f, -19f));
                PlayerCameraRig.SetCursorLocked(true);
                var bag = player.GetComponent<SomethingWaits.Inventory.PlayerInventory>();
                int Id(System.Func<SomethingWaits.Inventory.ItemDefinition, bool> which)
                {
                    for (int i = 1; i <= bag.Catalog.Count; i++) if (which(bag.Catalog.Get(i))) return i;
                    return 0;
                }
                yield return new WaitForSeconds(0.6f);
                yield return Shot("objetos_inicio");
                int gun = bag.ServerTryAdd(Id(d => d.CanAim)), flare = bag.ServerTryAdd(Id(d => d.Kind == ItemKind.Flare));
                bag.ServerTryAdd(Id(d => d.Kind == ItemKind.Battery));
                bag.Select(gun);
                yield return new WaitForSeconds(0.6f);
                yield return Shot("objetos_dardos");
                bag.Select(flare);
                yield return new WaitForSeconds(0.4f);
                bag.ServerUseFlare(flare, player.transform.forward);
                yield return new WaitForSeconds(9f);
                yield return Shot("objetos_bengala");
                bag.Select(3);
                AccessibilityPreferences.TextSize = TextSizeOption.MuyGrande;
                SetGameViewSize(1280, 720, "1280x720 Preview");
                yield return new WaitForSeconds(0.6f);
                yield return Shot("objetos_vacio_720");
                bag.Select(gun);
                yield return new WaitForSeconds(0.4f);
                yield return Shot("objetos_dardos_720");
            }
            finally
            {
                AccessibilityPreferences.TextSize = text;
                ConnectionMenu.SetPreviewDeviceForCapture(null);
                SetGameView1080p();
            }
        }

        /// <summary>Usuario, 2026-12-23: elegir criaturas en su expediente.</summary>
        [UnityTest, Timeout(300000)]
        public IEnumerator CaptureCreatureFiles()
        {
            if (Application.isBatchMode) Assert.Ignore("Necesita el editor con ventana.");
            var text = AccessibilityPreferences.TextSize;
            try
            {
                SetGameView1080p();
                AccessibilityPreferences.TextSize = TextSizeOption.Normal;
                yield return WaitGrounded();
                session.Leave();
                yield return new WaitForSeconds(3f);
                ConnectionMenu.SetPreviewDeviceForCapture(ControlInput.DeviceKind.KeyboardMouse);
                var menu = Object.FindAnyObjectByType<ConnectionMenu>();
                yield return Shot("crear_menu");
                MatchSetup.Reset();
                menu.ShowForCapture("Host");
                yield return Shot("crear_azar");
                MatchSetup.Toggle("huesped");
                MatchSetup.Toggle("residente");
                HudSkin.ResetFocus(5);
                yield return Shot("crear_dos");
                HudSkin.ResetFocus(3);
                yield return Shot("crear_ficha");
                HostSetupHud.Reading = 1;
                HudSkin.ResetFocus(0);
                yield return Shot("crear_historia");
                HostSetupHud.Reading = 5;
                yield return Shot("crear_historia_larga");
                HostSetupHud.Reading = 6;
                yield return Shot("crear_historia_dogdi");
                HostSetupHud.CloseStory();
                HudSkin.ResetFocus(9);
                yield return Shot("crear_dogdi");
                MatchSetup.SetDifficulty(MatchDifficulty.Pesadilla);
                HudSkin.ResetFocus(0);
                yield return Shot("crear_pesadilla");
                MatchSetup.Reset();
                // En el bosque son siete: el Carnicero solo vive allí.
                MatchSetup.Map = MatchMap.Bosque;
                MatchSetup.Toggle(MatchSetup.ForestOnly);
                yield return Shot("crear_bosque");
                HostSetupHud.Reading = MatchSetup.Creatures.Length - 1;
                yield return Shot("crear_historia_carnicero");
                HostSetupHud.CloseStory();
                MatchSetup.Reset();
                MatchSetup.Map = MatchMap.Laboratorio;
                MatchSetup.Toggle("rastreador");
                AccessibilityPreferences.TextSize = TextSizeOption.MuyGrande;
                SetGameViewSize(1280, 720, "1280x720 Preview");
                HudSkin.ResetFocus(4);
                yield return new WaitForSeconds(0.6f);
                yield return Shot("crear_720");
                HostSetupHud.Reading = 5;
                yield return Shot("crear_historia_720");
                HostSetupHud.CloseStory();
            }
            finally
            {
                MatchSetup.Reset();
                AccessibilityPreferences.TextSize = text;
                ConnectionMenu.SetPreviewDeviceForCapture(null);
                SetGameView1080p();
            }
        }

        /// <summary>Usuario, 2026-12-23: siluetas de la Comunicadora, huellas del Investigador y HUD de vida, linterna y objetivos.</summary>
        [UnityTest, Timeout(300000)]
        public IEnumerator CaptureHudAndAbilities()
        {
            if (Application.isBatchMode) Assert.Ignore("Necesita el editor con ventana.");
            var text = AccessibilityPreferences.TextSize;
            bool card = GraphicsPreferences.ShowAbilityCard, roles = RoleTraits.Enabled;
            try
            {
                AccessibilityPreferences.TextSize = TextSizeOption.Normal;
                GraphicsPreferences.ShowAbilityCard = false;
                RoleTraits.Enabled = true;
                SetGameView1080p();
                yield return WaitGrounded();
                if (SomethingWaits.Missions.LabMission.Instance != null) SomethingWaits.Missions.LabMission.Instance.ServerCloseLobby();
                ConnectionMenu.SetPreviewDeviceForCapture(ControlInput.DeviceKind.KeyboardMouse);
                var me = player.GetComponent<SomethingWaits.Roles.PlayerRole>();
                var torch = player.GetComponent<PlayerFlashlight>();
                torch.ServerSetEquipped(true);
                torch.ServerUse();
                yield return TeleportLocal(new Vector3(0f, 0.05f, -19f));
                player.transform.rotation = Quaternion.identity;
                PlayerCameraRig.SetCursorLocked(true);
                yield return new WaitForSeconds(1f);
                yield return Shot("hud_solo");

                // Lo que manda de verdad el host cuando algo ha pasado cerca.
                const BindingFlags hidden = BindingFlags.NonPublic | BindingFlags.Instance;
                var ready = (Unity.Netcode.NetworkVariable<double>)typeof(SomethingWaits.Roles.PlayerRole).GetField("readyAt", hidden).GetValue(me);
                player.GetComponent<PlayerAppearance>().ServerSetLook(PlayerLook.Investigador);
                yield return new WaitForSeconds(0.3f);
                Vector3 here = player.transform.position;
                for (int i = 0; i < 9; i++)
                {
                    IncidentSignals.NotifyServerCreatureSample(4242, here + new Vector3(Mathf.Sin(i * 0.7f) * 1.7f, 0f, 9f - i * 2.1f), false, true);
                    yield return new WaitForSeconds(0.12f);
                }
                ready.Value = 0d;
                Assert.IsTrue(me.ServerUse(out string no), no);
                yield return new WaitForSeconds(0.9f);
                Assert.Greater(SomethingWaits.Roles.TrailView.Shown, 3);
                yield return Shot("hud_rastro_real");

                // Cada paso de la misión, puesto a mano.
                var mission = SomethingWaits.Missions.LabMission.Instance;
                mission.enabled = false;
                object Field(string name) => typeof(SomethingWaits.Missions.LabMission).GetField(name, hidden).GetValue(mission);
                ((Unity.Netcode.NetworkVariable<int>)Field("generatorsRequired")).Value = 3;
                var stage = (Unity.Netcode.NetworkVariable<SomethingWaits.Missions.MissionStage>)Field("stage");
                stage.Value = SomethingWaits.Missions.MissionStage.FindRedKeycard;
                yield return new WaitForSeconds(0.5f);
                stage.Value = SomethingWaits.Missions.MissionStage.FindCredentials;
                ((Unity.Netcode.NetworkVariable<byte>)Field("credentialsMask")).Value = 1;
                yield return new WaitForSeconds(0.6f);
                yield return Shot("hud_paso_completado");
                yield return new WaitForSeconds(3f);
                yield return Shot("hud_paso_credenciales");
                ((Unity.Netcode.NetworkVariable<int>)Field("generatorsRunning")).Value = 1;
                stage.Value = SomethingWaits.Missions.MissionStage.ActivateGenerators;
                yield return new WaitForSeconds(4.2f);
                yield return Shot("hud_paso_generadores");
                ready.Value = 0d;

                // Compañeros: a la vista, tras las paredes y uno caído.
                var spots = new[] { new Vector3(1.6f, 0.05f, -14f), new Vector3(-9f, 0.05f, -8f), new Vector3(9f, 0.05f, -6f), new Vector3(-2f, 0.05f, 6f) };
                for (int i = 0; i < spots.Length; i++)
                {
                    var o = Object.Instantiate(session.Network.NetworkConfig.PlayerPrefab, spots[i], Quaternion.Euler(0f, 150f + i * 40f, 0f));
                    o.GetComponent<Unity.Netcode.NetworkObject>().SpawnWithOwnership((ulong)(90 + i), destroyWithScene: true);
                    o.GetComponent<PlayerAppearance>().ServerSetLook((PlayerLook)(i == 0 ? 1 : i == 1 ? 0 : i == 2 ? 3 : 5));
                    if (i == 2) o.GetComponent<PlayerVitals>().ServerHit(Vector3.zero);
                }
                player.GetComponent<PlayerAppearance>().ServerSetLook(PlayerLook.Comunicador);
                yield return new WaitForSeconds(0.5f);
                Assert.IsTrue(me.ServerUse(out string why), why);
                yield return new WaitForSeconds(0.8f);
                yield return Shot("hud_siluetas");
                Assert.AreEqual(spots.Length * 2, TeamSilhouettes.Shown, "Un cuerpo y su banda de color por compañero, no las tres versiones a la vez");
                yield return new WaitForSeconds(me.Settings.CallSeconds);
                Assert.Zero(TeamSilhouettes.Shown, "Al acabar la llamada se quitan");

                // Huellas de cada criatura, una fila por cada una.
                player.GetComponent<PlayerAppearance>().ServerSetLook(PlayerLook.Investigador);
                Vector3 feet = player.transform.position;
                var at = new System.Collections.Generic.List<Vector3>();
                var marks = new System.Collections.Generic.List<Vector2>();
                var kinds = new System.Collections.Generic.List<byte>();
                for (int k = 0; k < SomethingWaits.Roles.TrailPrints.Kinds; k++)
                    for (int i = 0; i < 6; i++)
                    {
                        at.Add(feet + new Vector3(-3f + k * 1.2f, 0f, 1f + i * 2f));
                        marks.Add(new Vector2(0f, (i + 1) / 6f));
                        kinds.Add((byte)k);
                    }
                player.GetComponent<PlayerMotor>().Simulate(new PlayerInputFrame { Look = new Vector2(0f, -200f) }, 0.01f);
                SomethingWaits.Roles.TrailView.Show(feet, 16f, 14f, 2f, at.ToArray(), marks.ToArray(), kinds.ToArray());
                yield return new WaitForSeconds(0.2f);
                yield return Shot("hud_huellas_formas");

                // Vida y linterna en cada estado.
                var vitals = player.GetComponent<PlayerVitals>();
                torch.ServerSetCharge(0.22f);
                Assert.IsTrue(vitals.ServerHit(player.transform.position + Vector3.forward));
                yield return new WaitForSeconds(0.4f);
                Assert.IsNull(GameObject.Find("Linterna_Caida"));
                yield return Shot("hud_derribado");
                vitals.ServerRecover();
                yield return Shot("hud_herido");
                yield return new WaitForSeconds(vitals.Settings.ProtectedSeconds + 0.3f);
                Assert.IsTrue(vitals.ServerHit(player.transform.position + Vector3.forward));
                yield return new WaitForSeconds(0.4f);
                vitals.ServerRecover();
                torch.ServerSetCharge(0.04f);
                AccessibilityPreferences.TextSize = TextSizeOption.MuyGrande;
                SetGameViewSize(1280, 720, "1280x720 Preview");
                yield return new WaitForSeconds(0.6f);
                yield return Shot("hud_ultima_720");
            }
            finally
            {
                AccessibilityPreferences.TextSize = text;
                GraphicsPreferences.ShowAbilityCard = card;
                RoleTraits.Enabled = roles;
                ConnectionMenu.SetPreviewDeviceForCapture(null);
                SetGameView1080p();
            }
        }

        /// <summary>Usuario, 2026-12-23: menú de opciones nuevo, con más ajustes y los créditos.</summary>
        [UnityTest, Timeout(300000)]
        public IEnumerator CaptureOptions()
        {
            if (Application.isBatchMode) Assert.Ignore("Necesita el editor con ventana.");
            var text = AccessibilityPreferences.TextSize;
            int cross = GraphicsPreferences.Crosshair, vision = GraphicsPreferences.ColorFilter;
            string crouch = KeyboardBindings.PathFor("Crouch");
            try
            {
                AccessibilityPreferences.TextSize = TextSizeOption.Normal;
                SetGameView1080p();
                yield return WaitGrounded();
                session.Leave();
                yield return new WaitForSeconds(2.5f);
                var menu = Object.FindAnyObjectByType<ConnectionMenu>();
                ConnectionMenu.SetPreviewDeviceForCapture(ControlInput.DeviceKind.KeyboardMouse);
                Assert.IsTrue(KeyboardBindings.Set("Crouch", "<Keyboard>/space", out _));
                GraphicsPreferences.Crosshair = 2;
                foreach (string page in new[] { "OptionsGraphics", "OptionsGraphics@8", "OptionsGraphics@17", "OptionsGraphics@21", "OptionsSound", "OptionsSound@4", "OptionsControls", "OptionsControls@11", "OptionsControls@18", "OptionsControls@30", "OptionsCredits", "OptionsCredits@3" })
                {
                    menu.ShowForCapture(page);
                    yield return Shot("opciones_" + page.Substring(7).Replace('@', '_'));
                }
                ConnectionMenu.SetPreviewDeviceForCapture(ControlInput.DeviceKind.Xbox);
                menu.ShowForCapture("OptionsControls@16");
                yield return Shot("opciones_mando");
                ConnectionMenu.SetPreviewDeviceForCapture(ControlInput.DeviceKind.KeyboardMouse);
                AccessibilityPreferences.TextSize = TextSizeOption.MuyGrande;
                SetGameViewSize(1280, 720, "1280x720 Preview");
                foreach (string page in new[] { "OptionsGraphics@8", "OptionsControls@3", "OptionsCredits@3" })
                {
                    menu.ShowForCapture(page);
                    yield return Shot("opciones_720_" + page.Substring(7).Replace('@', '_'));
                }
                SetGameViewSize(1024, 768, "1024x768 Preview");
                menu.ShowForCapture("OptionsGraphics");
                yield return Shot("opciones_1024");
            }
            finally
            {
                AccessibilityPreferences.TextSize = text;
                (GraphicsPreferences.Crosshair, GraphicsPreferences.ColorFilter) = (cross, vision);
                KeyboardBindings.Set("Crouch", crouch, out _);
                ConnectionMenu.SetPreviewDeviceForCapture(null);
                SetGameView1080p();
            }
        }

        internal static void SetGameView1080p() => SetGameViewSize(1920, 1080, "1920x1080 Preview");

        internal static void SetGameViewSize(int targetW, int targetH, string label)
        {
#if UNITY_EDITOR
            try
            {
                var asm = typeof(UnityEditor.Editor).Assembly;
                var gvType = asm.GetType("UnityEditor.GameView");
                var sizesType = asm.GetType("UnityEditor.GameViewSizes");
                var singletonType = typeof(UnityEditor.ScriptableSingleton<>).MakeGenericType(sizesType);
                var instance = singletonType.GetProperty("instance", BindingFlags.Public | BindingFlags.Static)?.GetValue(null);
                var currentGroup = sizesType.GetProperty("currentGroup")?.GetValue(instance);
                var getTotalCount = currentGroup.GetType().GetMethod("GetTotalCount");
                var getGameViewSize = currentGroup.GetType().GetMethod("GetGameViewSize");
                int count = (int)getTotalCount.Invoke(currentGroup, null);
                int index = -1;
                for (int i = 0; i < count; i++)
                {
                    var s = getGameViewSize.Invoke(currentGroup, new object[] { i });
                    int w = (int)s.GetType().GetProperty("width").GetValue(s);
                    int h = (int)s.GetType().GetProperty("height").GetValue(s);
                    if (w == targetW && h == targetH) { index = i; break; }
                }
                if (index < 0)
                {
                    var sizeType = asm.GetType("UnityEditor.GameViewSize");
                    var sizeKind = asm.GetType("UnityEditor.GameViewSizeType");
                    var fixedRes = System.Enum.Parse(sizeKind, "FixedResolution");
                    var custom = System.Activator.CreateInstance(sizeType, fixedRes, targetW, targetH, label);
                    currentGroup.GetType().GetMethod("AddCustomSize")?.Invoke(currentGroup, new[] { custom });
                    index = count;
                }
                var gv = UnityEditor.EditorWindow.GetWindow(gvType);
                gv.minSize = new Vector2(960f, 540f);
                gvType.GetProperty("selectedSizeIndex")?.SetValue(gv, index);
                gv.Repaint();
            }
            catch (System.Exception e)
            {
                Debug.LogWarning($"[ScreenCaptureTests] No se pudo fijar GameView a {targetW}x{targetH}: {e.Message}");
            }
#endif
        }

        internal static IEnumerator Shot(string name)
        {
            Directory.CreateDirectory("BuildLogs/Captures");
            yield return new WaitForSeconds(0.5f);
            ScreenCapture.CaptureScreenshot($"BuildLogs/Captures/{name}.png");
            yield return new WaitForSeconds(0.35f);
        }
    }
}
