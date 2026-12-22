using NUnit.Framework;
using SomethingWaits.Players;
using SomethingWaits.World;
using UnityEngine;

namespace SomethingWaits.Tests.EditMode.Players
{
    public class Phase1AccessibilityTests
    {
        private bool savedCrouchToggle, savedInvertMouse, savedInvertStick, savedMotion, savedFlicker, savedSubtitles;
        private TextSizeOption savedTextSize;

        [SetUp]
        public void SavePrefs()
        {
            savedCrouchToggle = PlayerPreferences.CrouchToggle;
            savedInvertMouse = PlayerPreferences.InvertMouseY;
            savedInvertStick = PlayerPreferences.InvertY;
            savedMotion = AccessibilityPreferences.ReduceCameraMotion;
            savedFlicker = AccessibilityPreferences.ReduceFlicker;
            savedTextSize = AccessibilityPreferences.TextSize;
            savedSubtitles = AccessibilityPreferences.SoundSubtitles;
        }

        [TearDown]
        public void RestorePrefs()
        {
            PlayerPreferences.CrouchToggle = savedCrouchToggle;
            PlayerPreferences.InvertMouseY = savedInvertMouse;
            PlayerPreferences.InvertY = savedInvertStick;
            AccessibilityPreferences.ReduceCameraMotion = savedMotion;
            AccessibilityPreferences.ReduceFlicker = savedFlicker;
            AccessibilityPreferences.TextSize = savedTextSize;
            AccessibilityPreferences.SoundSubtitles = savedSubtitles;
        }

        [Test]
        public void CrouchToggleAlternatesRunsStandsUpClearsOnEventsAndRespectsLowCeiling()
        {
            var model = new CrouchToggleModel();

            // Apagado: se comporta como pulsación mantenida
            Assert.IsTrue(model.Resolve(false, false, crouchHeld: true, false, false, false, false, true));
            Assert.IsFalse(model.Resolve(false, false, crouchHeld: false, false, false, false, false, true));

            // Encendido: un toque agacha, otro levanta
            Assert.IsTrue(model.Resolve(true, crouchPressedThisFrame: true, false, false, false, false, false, canStandUp: true));
            Assert.IsTrue(model.Resolve(true, crouchPressedThisFrame: false, false, false, false, false, false, canStandUp: true));
            Assert.IsFalse(model.Resolve(true, crouchPressedThisFrame: true, false, false, false, false, false, canStandUp: true));

            // Correr levanta cuando hay techo normal
            Assert.IsTrue(model.Resolve(true, true, false, false, false, false, false, true));
            Assert.IsFalse(model.Resolve(true, false, false, sprintRequested: true, false, false, false, canStandUp: true));

            // Bajo techo bajo: ni pulsar de nuevo ni correr te levanta
            Assert.IsTrue(model.Resolve(true, true, false, false, false, false, false, true));
            Assert.IsTrue(model.Resolve(true, crouchPressedThisFrame: true, false, false, false, false, false, canStandUp: false));
            Assert.IsTrue(model.Resolve(true, false, false, sprintRequested: true, false, false, false, canStandUp: false));

            // Derribo, escondite y menú limpian el estado
            Assert.IsFalse(model.Resolve(true, false, false, false, false, isDownedOrDead: true, false, true));
            Assert.IsFalse(model.IsLatched);

            Assert.IsTrue(model.Resolve(true, true, false, false, false, false, false, true));
            Assert.IsFalse(model.Resolve(true, false, false, false, false, false, isHidden: true, true));
            Assert.IsFalse(model.IsLatched);

            Assert.IsTrue(model.Resolve(true, true, false, false, false, false, false, true));
            Assert.IsFalse(model.Resolve(true, false, false, false, blockedOrMenu: true, false, false, true));
            Assert.IsFalse(model.IsLatched);
        }

        [Test]
        public void TappingCrouchWhileRunningCrouches()
        {
            var model = new CrouchToggleModel();
            model.Resolve(true, false, false, sprintRequested: true, false, false, false, true);
            Assert.IsTrue(model.Resolve(true, crouchPressedThisFrame: true, false, sprintRequested: true, false, false, false, true), "Corriendo, un toque agacha");
            Assert.IsTrue(model.Resolve(true, false, false, sprintRequested: true, false, false, false, true), "Seguir con la tecla de correr pulsada no lo levanta");
            model.Resolve(true, false, false, sprintRequested: false, false, false, false, true);
            Assert.IsFalse(model.Resolve(true, false, false, sprintRequested: true, false, false, false, true), "Volver a correr sí");

            // Corre bajo techo bajo: se levanta en cuanto cabe.
            model.Resolve(true, false, false, false, false, false, false, true);
            Assert.IsTrue(model.Resolve(true, true, false, false, false, false, false, true));
            Assert.IsTrue(model.Resolve(true, false, false, sprintRequested: true, false, false, false, canStandUp: false));
            Assert.IsFalse(model.Resolve(true, false, false, sprintRequested: true, false, false, false, canStandUp: true));
        }

        [Test]
        public void RepeatedSoundsKeepTheirLine()
        {
            var log = new SoundSubtitleLog(maxEntries: 4, defaultDuration: 2.5f, dedupeWindow: 0.8f);
            log.TryAddLocal("Latido acelerado", 1d);
            log.TryAddLocal("Puerta abriéndose", 1.1d);
            log.TryAddLocal("Latido acelerado", 2.2d);
            Assert.AreEqual("Latido acelerado", log.Entries[0].Text);
            Assert.AreEqual(2, log.Entries.Count);
        }

        [Test]
        public void AccessibilityAndControlPreferencesPersistInPlayerPrefs()
        {
            PlayerPreferences.CrouchToggle = true;
            PlayerPreferences.InvertMouseY = true;
            PlayerPreferences.InvertY = false;
            AccessibilityPreferences.ReduceCameraMotion = true;
            AccessibilityPreferences.ReduceFlicker = true;
            AccessibilityPreferences.TextSize = TextSizeOption.MuyGrande;
            AccessibilityPreferences.SoundSubtitles = true;

            Assert.AreEqual(1, PlayerPrefs.GetInt("sw.crouchToggle", 0));
            Assert.AreEqual(1, PlayerPrefs.GetInt("sw.invertMouseY", 0));
            Assert.AreEqual(0, PlayerPrefs.GetInt("sw.invertY", 0));
            Assert.AreEqual(1, PlayerPrefs.GetInt("sw.reduceCameraMotion", 0));
            Assert.AreEqual(1, PlayerPrefs.GetInt("sw.reduceFlicker", 0));
            Assert.AreEqual((int)TextSizeOption.MuyGrande, PlayerPrefs.GetInt("sw.textSize", 0));
            Assert.AreEqual(1, PlayerPrefs.GetInt("sw.soundSubtitles", 0));
            Assert.AreEqual(0f, AccessibilityPreferences.MotionScale);
            Assert.Greater(AccessibilityPreferences.TextSizeMultiplier, 1.3f);
        }

        [Test]
        public void SoundSubtitleLogFiltersByAudibleRangeComputesDirectionAndExpires()
        {
            var log = new SoundSubtitleLog(maxEntries: 4, defaultDuration: 2.5f, dedupeWindow: 0.8f);
            Vector3 listener = Vector3.zero;
            Vector3 forward = Vector3.forward;

            // Fuera de alcance audible: no se añade
            Assert.IsFalse(log.TryAddSpatial("Puerta abriéndose", new Vector3(0f, 0f, 30f), audibleRange: 16f, listener, forward, now: 1d));
            Assert.AreEqual(0, log.Entries.Count);

            // Dentro de alcance: direcciones exactas
            Assert.IsTrue(log.TryAddSpatial("Puerta abriéndose", new Vector3(0f, 0f, 6f), 16f, listener, forward, now: 1d));
            Assert.AreEqual("Puerta abriéndose (delante)", log.Entries[0].Formatted);

            Assert.IsTrue(log.TryAddSpatial("Escape de vapor", new Vector3(-5f, 0f, 0f), 24f, listener, forward, now: 1.2d));
            Assert.AreEqual("Escape de vapor (izquierda)", log.Entries[1].Formatted);

            Assert.IsTrue(log.TryAddSpatial("Alarma de sensor", new Vector3(5f, 0f, 0f), 30f, listener, forward, now: 1.3d));
            Assert.AreEqual("Alarma de sensor (derecha)", log.Entries[2].Formatted);

            Assert.IsTrue(log.TryAddSpatial("Generador arrancando", new Vector3(0f, 0f, -8f), 24f, listener, forward, now: 1.4d));
            Assert.AreEqual("Generador arrancando (detrás)", log.Entries[3].Formatted);

            // Deduplicación dentro de la ventana
            Assert.IsFalse(log.TryAddSpatial("Generador arrancando", new Vector3(0f, 0f, -8f), 24f, listener, forward, now: 1.8d));

            // Caducidad
            log.Prune(now: 10d);
            Assert.AreEqual(0, log.Entries.Count);

            // Sonido local sin dirección (latido)
            Assert.IsTrue(log.TryAddLocal("Latido acelerado", now: 10d));
            Assert.AreEqual("Latido acelerado", log.Entries[0].Formatted);
        }
    }
}
