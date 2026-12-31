using NUnit.Framework;
using SomethingWaits.Players;
using SomethingWaits.Roles;
using SomethingWaits.UI;
using SomethingWaits.World;
using UnityEngine;

namespace SomethingWaits.Tests.EditMode.UI
{
    /// <summary>
    /// Verifica los recursos de la interfaz (fuentes Special Elite e IBM Plex Mono con tildes españolas,
    /// fondo del menú, iconos Kenney por dispositivo derivados de ControlInput, iconos procedurales y atenuación del HUD).
    /// </summary>
    public class UiResourcesAndIconsTests
    {
        private static readonly string[] AllActions =
        {
            "Interact", "Crouch", "UseSelected", "Flashlight", "Battery",
            "Drop", "Ability", "AbilityInfo", "Previous", "Next", "Pause", "SpectatorPrevious", "SpectatorNext",
            "Submit", "Cancel", "Move", "Look", "Sprint", "Navigate",
            "Select1", "Select2", "Select3", "Select4",
        };

        private static readonly ControlInput.DeviceKind[] AllDevices =
        {
            ControlInput.DeviceKind.KeyboardMouse,
            ControlInput.DeviceKind.Xbox,
            ControlInput.DeviceKind.PlayStation,
        };

        [Test]
        public void EveryActionHasAnExistingPromptTextureForEveryDevice()
        {
            foreach (var device in AllDevices)
            {
                foreach (var action in AllActions)
                {
                    string name = InputPromptIcons.ResourceNameFor(action, device);
                    Assert.That(name, Is.Not.Null.And.Not.Empty, $"Falta nombre de icono para {action} en {device}");
                    var tex = InputPromptIcons.Get(action, device);
                    Assert.That(tex, Is.Not.Null, $"Falta la textura Resources/UI/Prompts/{name}.png ({action} / {device})");
                }
            }
        }

        [Test]
        public void XboxAndPlayStationUseDistinctFaceAndShoulderIcons()
        {
            foreach (string action in new[] { "Interact", "Crouch", "Flashlight", "Battery", "Previous", "Next", "Pause", "UseSelected" })
            {
                string xbox = InputPromptIcons.ResourceNameFor(action, ControlInput.DeviceKind.Xbox);
                string ps = InputPromptIcons.ResourceNameFor(action, ControlInput.DeviceKind.PlayStation);
                string km = InputPromptIcons.ResourceNameFor(action, ControlInput.DeviceKind.KeyboardMouse);
                Assert.That(xbox, Is.Not.EqualTo(ps), $"Xbox y PlayStation deben usar iconos distintos para {action}");
                Assert.That(xbox, Is.Not.EqualTo(km), $"Xbox y Teclado deben usar iconos distintos para {action}");
                Assert.That(ps, Is.Not.EqualTo(km), $"PlayStation y Teclado deben usar iconos distintos para {action}");
            }
        }

        [Test]
        public void MenuAndHudFontsLoadAndSupportSpanishCharacters()
        {
            const string spanishChars = "áéíóúñ¿¡ÁÉÍÓÚÑ";
            foreach (var weight in new[] { HudSkin.Weight.Display, HudSkin.Weight.Regular, HudSkin.Weight.Medium, HudSkin.Weight.SemiBold })
            {
                var font = HudSkin.FontFor(weight);
                Assert.That(font, Is.Not.Null, $"Falta la fuente ({weight}) en Resources/UI/Fonts/");
                foreach (char c in spanishChars)
                    Assert.That(font.HasCharacter(c), Is.True, $"La fuente {font.name} no contiene el carácter '{c}'");
            }
        }

        [Test]
        public void MenuBackdropLoads()
        {
            var backdrop = HudSkin.MenuBackdrop;
            Assert.That(backdrop, Is.Not.Null, "Falta Resources/UI/Backdrop/menu_backdrop.png");
            Assert.That(backdrop.width, Is.GreaterThanOrEqualTo(1280));
        }

        [Test]
        public void ProceduralIconsGenerateCrispNonEmptyTextures()
        {
            var icons = new[]
            {
                ProceduralUiIcons.TorchOn,
                ProceduralUiIcons.TorchOff,
                ProceduralUiIcons.Battery,
                ProceduralUiIcons.Crouch,
                ProceduralUiIcons.Warning,
                ProceduralUiIcons.Key,
                ProceduralUiIcons.Fuse,
                ProceduralUiIcons.GenericItem,
                ProceduralUiIcons.RedKeycard,
                ProceduralUiIcons.BlueKeycard,
                ProceduralUiIcons.GreenKeycard,
                ProceduralUiIcons.YellowKeycard,
                ProceduralUiIcons.BlackKeycard,
                ProceduralUiIcons.BoltCutter,
                ProceduralUiIcons.Crank,
                ProceduralUiIcons.Vial,
                ProceduralUiIcons.CodeNote,
                ProceduralUiIcons.Decoy,
                ProceduralUiIcons.Crowbar,
                ProceduralUiIcons.Screwdriver,
                ProceduralUiIcons.CredentialColor,
                ProceduralUiIcons.DartGunColor,
                ProceduralUiIcons.FuseColor,
                ProceduralUiIcons.BatteryColor,
                ProceduralUiIcons.TorchColor,
                ProceduralUiIcons.Shotgun,
                ProceduralUiIcons.Shells,
                AbilityIcons.Of(PlayerLook.Tecnico), AbilityIcons.Of(PlayerLook.Medico), AbilityIcons.Of(PlayerLook.Investigador),
                AbilityIcons.Of(PlayerLook.Explorador), AbilityIcons.Of(PlayerLook.Comunicador), AbilityIcons.Of(PlayerLook.Logistica), AbilityIcons.Of(PlayerLook.Guardabosques), AbilityIcons.Of(PlayerLook.Vigia),
                AbilityIcons.Of(AbilityFact.Reach), AbilityIcons.Of(AbilityFact.Lasts), AbilityIcons.Of(AbilityFact.Wait), AbilityIcons.Of(AbilityFact.Uses),
                AbilityIcons.Always, AbilityIcons.Against,
            };
            System.IO.Directory.CreateDirectory("BuildLogs/Captures/iconos");
            foreach (var icon in icons)
            {
                System.IO.File.WriteAllBytes($"BuildLogs/Captures/iconos/{icon.name}.png", icon.EncodeToPNG());
                Assert.That(icon, Is.Not.Null);
                Assert.That(icon.width, Is.EqualTo(ProceduralUiIcons.Size));
                Assert.That(icon.height, Is.EqualTo(ProceduralUiIcons.Size));
                bool hasInk = false;
                foreach (var p in icon.GetPixels32())
                {
                    if (p.a > 128) { hasInk = true; break; }
                }
                Assert.That(hasInk, Is.True, $"El icono procedural {icon.name} salió vacío");
            }
        }

        /// <summary>Usuario, 2026-12-17: en el inventario no se sabía qué tarjeta era cuál.</summary>
        [Test]
        public void EveryKeycardHasItsOwnColouredIcon()
        {
            var roles = new[] { SomethingWaits.World.MissionItemRole.RedKeycard, SomethingWaits.World.MissionItemRole.BlueKeycard, SomethingWaits.World.MissionItemRole.GreenKeycard, SomethingWaits.World.MissionItemRole.YellowKeycard, SomethingWaits.World.MissionItemRole.BlackKeycard };
            var icons = new System.Collections.Generic.HashSet<Texture2D>();
            foreach (var role in roles) Assert.IsTrue(icons.Add(ProceduralUiIcons.ForRole(role)), $"{role} comparte icono");
            foreach (var role in new[] { SomethingWaits.World.MissionItemRole.BoltCutter, SomethingWaits.World.MissionItemRole.Crank, SomethingWaits.World.MissionItemRole.Vial, SomethingWaits.World.MissionItemRole.CodeNote, SomethingWaits.World.MissionItemRole.CellKey })
                Assert.IsNotNull(ProceduralUiIcons.ForRole(role), $"{role} sin icono propio");
        }

        [Test]
        public void HudAutoFadeDimsAtRestWakesOnChangeAndNeverDimsWhenUrgent()
        {
            var fade = new HudAutoFade();
            fade.Reset(1f);

            float alpha = 1f;
            for (int i = 0; i < 60; i++) alpha = fade.Tick(10f + i * 0.05f, 0.05f, urgent: false, restAlpha: 0.28f);
            Assert.That(alpha, Is.EqualTo(0.28f).Within(0.01f));

            fade.Wake(14f, 4f);
            for (int i = 0; i < 20; i++) alpha = fade.Tick(14f + i * 0.05f, 0.05f, urgent: false, restAlpha: 0.28f);
            Assert.That(alpha, Is.EqualTo(1f).Within(0.01f));

            for (int i = 0; i < 60; i++) alpha = fade.Tick(30f + i * 0.05f, 0.05f, urgent: true, restAlpha: 0f);
            Assert.That(alpha, Is.EqualTo(1f).Within(0.01f));
        }
    }
}
