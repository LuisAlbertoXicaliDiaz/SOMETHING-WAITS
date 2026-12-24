using System.Linq;
using NUnit.Framework;
using SomethingWaits.UI;
using SomethingWaits.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SomethingWaits.Tests.EditMode.UI
{
    /// <summary>Teclas configurables, matriz de color, volúmenes por tipo y créditos obligatorios del menú de opciones.</summary>
    public class OptionsSettingsTests
    {
        private string[] saved;

        [SetUp]
        public void Save()
        {
            saved = KeyboardBindings.All.Select(KeyboardBindings.PathFor).ToArray();
            KeyboardBindings.ResetToDefaults();
        }

        [TearDown]
        public void Restore()
        {
            KeyboardBindings.ResetToDefaults();
            int i = 0;
            foreach (string id in KeyboardBindings.All.ToArray()) KeyboardBindings.Set(id, saved[i++], out _);
        }

        [Test]
        public void ATakenKeyIsSwappedSoNothingIsLeftWithoutOne()
        {
            Assert.IsTrue(KeyboardBindings.Set("Interact", "<Keyboard>/f", out string other));
            Assert.AreEqual("Flashlight", other);
            Assert.AreEqual("<Keyboard>/f", KeyboardBindings.PathFor("Interact"));
            Assert.AreEqual("<Keyboard>/e", KeyboardBindings.PathFor("Flashlight"));
            CollectionAssert.AllItemsAreUnique(KeyboardBindings.All.Select(KeyboardBindings.PathFor));
            Assert.AreEqual("F", ControlInput.PromptFor("Interact", ControlInput.DeviceKind.KeyboardMouse), "Los avisos dicen la tecla nueva");
            Assert.IsFalse(KeyboardBindings.AreDefault);
            KeyboardBindings.ResetToDefaults();
            Assert.IsTrue(KeyboardBindings.AreDefault);
        }

        [Test]
        public void MenuAndSlotKeysCannotBeTaken()
        {
            foreach (string key in new[] { "escape", "enter", "1", "4", "upArrow" })
                Assert.IsFalse(KeyboardBindings.Set("Crouch", "<Keyboard>/" + key, out _), key);
            Assert.AreEqual("<Keyboard>/c", KeyboardBindings.PathFor("Crouch"));
        }

        [Test]
        public void ChosenKeysReachTheActionsAndArrowsStillMove()
        {
            var asset = Object.Instantiate(AssetDatabase.LoadAssetAtPath<InputActionAsset>("Assets/_Project/Settings/InputSystem_Actions.inputactions"));
            try
            {
                KeyboardBindings.Set(KeyboardBindings.Forward, "<Keyboard>/i", out _);
                KeyboardBindings.Set("UseSelected", "<Keyboard>/space", out _);
                KeyboardBindings.Apply(asset);
                var map = asset.FindActionMap("Player");
                var up = map.FindAction("Move").bindings.Where(b => b.name == "up").Select(b => b.effectivePath).ToArray();
                CollectionAssert.AreEquivalent(new[] { "<Keyboard>/i", "<Keyboard>/upArrow" }, up);
                var use = map.FindAction("UseSelected").bindings.Select(b => b.effectivePath).ToArray();
                CollectionAssert.Contains(use, "<Keyboard>/space");
                CollectionAssert.DoesNotContain(use, "<Mouse>/leftButton");
                CollectionAssert.Contains(use, "<Gamepad>/rightTrigger", "El mando no se toca");
                KeyboardBindings.ResetToDefaults();
                KeyboardBindings.Apply(asset);
                Assert.IsFalse(map.bindings.Any(b => b.hasOverrides && !b.effectivePath.StartsWith("<Gamepad>")), "Restablecer no deja restos");
            }
            finally { Object.DestroyImmediate(asset); }
        }

        [Test]
        public void ColorHelpNeverTintsGreys()
        {
            for (int filter = 0; filter < ColorVision.Names.Length; filter++)
                foreach (float intensity in new[] { 0f, 1f, 1.6f })
                {
                    var c = ColorVision.Apply(ColorVision.Matrix(filter, intensity), new Color(0.5f, 0.5f, 0.5f));
                    Assert.That(new[] { c.r, c.g, c.b }, Is.All.EqualTo(0.5f).Within(0.005f), $"{ColorVision.Names[filter]}, {intensity}");
                }
            var red = ColorVision.Apply(ColorVision.Matrix(0, 1f), Color.red);
            Assert.That(red.r, Is.EqualTo(1f).Within(1e-4f));
            Assert.That(red.g, Is.EqualTo(0f).Within(1e-4f), "Sin ayuda ni cambios, el color queda igual");
        }

        [Test]
        public void EachVolumeOnlyMovesItsOwn()
        {
            float effects = AudioMix.Effects, scares = AudioMix.Scares, music = AudioMix.Music, ambience = AudioMix.Ambience, master = AudioMix.Master;
            try
            {
                AudioMix.Master = 0.5f;
                AudioMix.Music = AudioMix.Ambience = AudioMix.Scares = 1f;
                AudioMix.Effects = 0.4f;
                Assert.That(AudioListener.volume, Is.EqualTo(0.2f).Within(1e-3f), "General × efectos");
                Assert.That(new[] { AudioMix.MusicGain, AudioMix.AmbienceGain, AudioMix.ScareGain }, Is.All.EqualTo(0.5f).Within(1e-3f));
                AudioMix.Duck = 0f;
                Assert.That(AudioMix.MusicGain, Is.Zero, "En la captura calla todo…");
                Assert.That(AudioMix.ScareGain, Is.EqualTo(0.5f).Within(1e-3f), "…menos el grito");
            }
            finally
            {
                AudioMix.Duck = 1f;
                (AudioMix.Effects, AudioMix.Scares, AudioMix.Music, AudioMix.Ambience, AudioMix.Master) = (effects, scares, music, ambience, master);
            }
        }

        [Test]
        public void WorksThatDemandCreditCarryAuthorLicenseAndLink()
        {
            var all = GameCredits.Groups.SelectMany(g => g.Entries).ToArray();
            foreach (var e in all) { Assert.IsNotEmpty(e.What); Assert.IsNotEmpty(e.Who); Assert.IsNotEmpty(e.About); }
            var steps = all.Single(e => e.Who == "congusbongus");
            Assert.AreEqual("CC BY 3.0", steps.License);
            StringAssert.Contains("opengameart.org/content/footsteps-on-different-surfaces", steps.Link);
            StringAssert.Contains("creativecommons.org/licenses/by/3.0", steps.Link);
        }
    }
}
