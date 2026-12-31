using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using SomethingWaits.Net;
using SomethingWaits.UI;
using SomethingWaits.Voice;
using SomethingWaits.World;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SomethingWaits.Tests.EditMode.Voice
{
    /// <summary>Quién oye a quién, cuánto, cuándo se abre el micrófono y que la voz llegue sin cortes ni retraso.</summary>
    public class VoiceTests
    {
        private static VoiceSettings Settings => VoiceSettings.Current;

        private static short[] Tone(int count, short value) => Enumerable.Repeat(value, count).ToArray();

        [Test]
        public void VoiceIsWholeUpCloseAndGoneFarAway()
        {
            Assert.AreEqual((4f, 35f), (Settings.ClearDistance, Settings.MaxDistance));
            Assert.AreEqual(1f, VoiceRules.Gain(0f, Settings));
            Assert.AreEqual(1f, VoiceRules.Gain(4f, Settings));
            Assert.AreEqual(0f, VoiceRules.Gain(35f, Settings));
            Assert.AreEqual(0f, VoiceRules.Gain(400f, Settings));
            for (float d = 4f; d < 35f; d += 0.5f) Assert.Greater(VoiceRules.Gain(d, Settings), VoiceRules.Gain(d + 0.5f, Settings), $"{d} m");
        }

        [Test]
        public void TheDeadOnlyTalkToTheDead()
        {
            foreach (bool together in new[] { false, true })
                Assert.AreEqual(VoiceRoute.Silent, VoiceRules.Route(false, speakerDead: true, listenerDead: false, together), "D-16");
            Assert.AreEqual(VoiceRoute.Flat, VoiceRules.Route(false, true, true, false), "Entre ellos, sin distancia: ya no tienen sitio");
            Assert.AreEqual(VoiceRoute.World, VoiceRules.Route(false, false, true, false), "Oyen a los vivos cerca de quien observan");
            Assert.AreEqual(VoiceRoute.World, VoiceRules.Route(false, false, false, false));
            Assert.AreEqual(VoiceRoute.Flat, VoiceRules.Route(false, false, false, true), "En la sala, todos igual");
        }

        [Test]
        public void AMutedPlayerIsNeverHeard()
        {
            foreach (bool a in new[] { false, true }) foreach (bool b in new[] { false, true }) foreach (bool c in new[] { false, true })
                Assert.AreEqual(VoiceRoute.Silent, VoiceRules.Route(true, a, b, c));
        }

        [Test]
        public void TheMicrophoneOnlyOpensWhenAsked()
        {
            Assert.IsFalse(VoiceRules.ShouldSend(true, false, false, false));
            Assert.IsTrue(VoiceRules.ShouldSend(true, false, true, false));
            Assert.IsFalse(VoiceRules.ShouldSend(true, false, true, true), "Escribir una V en el nombre no abre el micrófono");
            Assert.IsTrue(VoiceRules.ShouldSend(true, true, false, true));
            Assert.IsFalse(VoiceRules.ShouldSend(false, true, true, false), "Sin voz conectada, nada");
        }

        [Test]
        public void TheBufferWaitsForACushionAndThenPlaysEverything()
        {
            var buffer = new VoiceBuffer();
            var mono = new float[480];
            for (int i = 0; i < 5; i++) buffer.Write(Tone(480, 16384), 1, 48000);
            Assert.AreEqual(0, buffer.Read(mono, 480, 48000), "50 ms: aún espera");
            Assert.That(mono, Is.All.Zero);
            buffer.Write(Tone(960, 16384), 1, 48000);
            Assert.AreEqual(480, buffer.Read(mono, 480, 48000));
            Assert.That(mono, Is.All.EqualTo(0.5f).Within(1e-3f));
            int left = 0, got;
            while ((got = buffer.Read(mono, 480, 48000)) > 0) left += got;
            Assert.AreEqual(3360 - 480 - 1, left, "Al terminar de hablar suena hasta el final");
            Assert.That(mono, Is.All.Zero, "Y después, silencio");
        }

        [Test]
        public void DelayNeverPilesUp()
        {
            var buffer = new VoiceBuffer();
            for (int i = 0; i < 500; i++)
            {
                buffer.Write(Tone(480, 1000), 1, 48000);
                Assert.LessOrEqual(buffer.Waiting, VoiceBuffer.MostDelay + 0.001f);
            }
            buffer.Clear();
            Assert.AreEqual(0f, buffer.Waiting);
            Assert.AreEqual(0f, buffer.TakePeak());
        }

        [Test]
        public void StereoAndOtherRatesKeepPitchAndLevel()
        {
            var buffer = new VoiceBuffer();
            var stereo = new short[3200 * 2]; // 200 ms a 16 kHz: solo por la izquierda
            for (int i = 0; i < 3200; i++) stereo[i * 2] = 16384;
            buffer.Write(stereo, 2, 16000);
            Assert.AreEqual(0.2f, buffer.Waiting, 1e-3f);
            var mono = new float[4800];
            Assert.AreEqual(4800, buffer.Read(mono, 4800, 48000));
            Assert.That(mono, Is.All.EqualTo(0.25f).Within(1e-3f));
            Assert.AreEqual(0.1f, buffer.Waiting, 1e-3f, "100 ms de salida gastan 100 ms de voz");
        }

        [Test]
        public void BrokenSoundIsIgnored()
        {
            var buffer = new VoiceBuffer();
            buffer.Write(null, 1, 48000);
            buffer.Write(new short[480], 0, 48000);
            buffer.Write(new short[480], 1, 0);
            Assert.AreEqual(0f, buffer.Waiting);
            Assert.AreEqual(0, buffer.Read(new float[10], 10, 48000));
        }

        [Test]
        public void TheSpeakerKeepsEachEarAndAWallLetsOnlyTheLowThrough()
        {
            float Loudness(int period, bool wall)
            {
                var go = new GameObject("voz");
                try
                {
                    var speaker = go.AddComponent<VoiceSpeaker>();
                    var buffer = new VoiceBuffer();
                    var wave = new short[9600];
                    for (int i = 0; i < wave.Length; i++) wave[i] = (short)(16000 * Mathf.Sin(2f * Mathf.PI * i / period));
                    buffer.Write(wave, 1, 48000);
                    typeof(VoiceSpeaker).GetField("buffer", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).SetValue(speaker, buffer);
                    typeof(VoiceSpeaker).GetField("gain", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).SetValue(speaker, 1f);
                    if (wall) typeof(VoiceSpeaker).GetField("cutoff", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).SetValue(speaker, Settings.WallCutoff);
                    var data = new float[4096];
                    for (int i = 0; i < data.Length; i += 2) (data[i], data[i + 1]) = (1f, 0.25f); // lo que reparte Unity entre los oídos
                    speaker.Mix(data, 2, 48000);
                    float left = 0f, right = 0f;
                    for (int i = 0; i < data.Length; i += 2) { left += data[i] * data[i]; right += data[i + 1] * data[i + 1]; }
                    Assert.AreEqual(0.25f, Mathf.Sqrt(right / left), 1e-3f, "Se conserva por qué lado viene");
                    return Mathf.Sqrt(left / 2048f);
                }
                finally { UnityEngine.Object.DestroyImmediate(go); }
            }
            Assert.Greater(Loudness(12, false), 0.15f); // el primer bloque sube desde cero para no chascar
            Assert.Less(Loudness(12, true), Loudness(12, false) * 0.35f, "4 kHz tras la pared");
            Assert.Greater(Loudness(240, true), Loudness(240, false) * 0.85f, "200 Hz pasa");
        }

        /// <summary>El usuario, 2026-12-30: con la voz al 200 % no se oían la cinemática ni el ascensor.</summary>
        [Test]
        public void EvenAtTwoHundredPercentTheVoiceLeavesRoomForTheGame()
        {
            var go = new GameObject("voz");
            try
            {
                var speaker = go.AddComponent<VoiceSpeaker>();
                var buffer = new VoiceBuffer();
                var wave = new short[9600];
                for (int i = 0; i < wave.Length; i++) wave[i] = (short)(30000 * Mathf.Sin(2f * Mathf.PI * i / 200f));
                buffer.Write(wave, 1, 48000);
                void Set(string field, object value) => typeof(VoiceSpeaker).GetField(field, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).SetValue(speaker, value);
                (float gain, float top) Play(float gain)
                {
                    Set("gain", gain);
                    float top = 0f;
                    for (int block = 0; block < 2; block++)
                    {
                        var data = new float[1024];
                        System.Array.Fill(data, 1f);
                        speaker.Mix(data, 1, 48000);
                        top = 0f;
                        foreach (float v in data) top = Mathf.Max(top, Mathf.Abs(v));
                    }
                    return (gain, top);
                }
                Set("buffer", buffer);
                Set("push", 2f);
                float near = Play(1f).top;
                Assert.That(near, Is.InRange(0.4f, VoiceSpeaker.Ceiling + 1e-3f));
                Assert.AreEqual(0.25f, Play(0.25f).top / near, 0.03f, "Y al alejarse baja de verdad");
            }
            finally { UnityEngine.Object.DestroyImmediate(go); }
        }

        [Test]
        public void EveryStepAwayIsHeard()
        {
            float Db(float metres) => 20f * Mathf.Log10(VoiceRules.Gain(metres, Settings));
            for (float d = 4f; d <= 30f; d += 2f) Assert.Less(Db(d + 2f), Db(d) - 1f, $"De {d} a {d + 2f} m se nota");
            Assert.Greater(Db(8f), -6f, "En la misma sala se entiende (usuario, 2026-12-31)");
            Assert.Less(Db(28f), -20f);
            Assert.Greater(VoiceRules.Cutoff(4f, Settings), VoiceRules.Cutoff(28f, Settings) * 3f);
        }

        [Test]
        public void TheFilterKeepsTheOwnerAndSilencesWhoeverIsNearby([Values(1, 2)] int strength)
        {
            float before = VoiceGate.Depth;
            var random = new System.Random(3);
            try
            {
                VoiceGate.Depth = strength == 1 ? 9f : 5f;
                var gate = new VoiceGate();
                // Palabras de 300 ms con huecos de 200 ms; devuelve la energía que pasa.
                float Speak(float level, float seconds, int rate = 48000)
                {
                    double sum = 0; int n = (int)(seconds * rate);
                    for (int i = 0; i < n; i++)
                    {
                        bool word = i % (rate / 2) < rate * 3 / 10;
                        float v = gate.Next(word ? level * (float)(random.NextDouble() * 2 - 1) : 0f, rate);
                        sum += v * v;
                    }
                    return Mathf.Sqrt((float)(sum / n));
                }
                Speak(0.3f, 4f);
                float own = Speak(0.3f, 4f);
                Assert.Greater(own, 0.05f);
                Speak(0.03f, 0.5f); // lo que dura la espera entre palabras
                Assert.Less(Speak(0.03f, 6f), own * 0.01f, "Alguien al fondo, diez veces más flojo");
                Assert.Greater(Speak(0.3f, 2f), own * 0.8f, "Y vuelve a oírse a la primera");
                VoiceGate.Depth = float.PositiveInfinity;
                Speak(0.03f, 0.5f);
                Assert.Greater(Speak(0.03f, 2f), own * 0.05f, "Apagado, pasa todo");
            }
            finally { VoiceGate.Depth = before; }
        }

        /// <summary>El usuario, 2026-12-31: «se pierde muy fácil la voz aunque estemos cerca». En su registro, el micrófono llegaba al máximo al gritar
        /// y después hablaba normal: el filtro tomaba el grito por su voz de siempre y callaba lo demás.</summary>
        [Test]
        public void AfterAShoutTheNormalVoiceIsStillHeard()
        {
            var gate = new VoiceGate();
            var random = new System.Random(3);
            float Speak(float level, float seconds)
            {
                double sum = 0; int n = (int)(seconds * 48000);
                for (int i = 0; i < n; i++)
                {
                    float v = gate.Next(i % 24000 < 14400 ? level * (float)(random.NextDouble() * 2 - 1) : 0f, 48000);
                    sum += v * v;
                }
                return Mathf.Sqrt((float)(sum / n));
            }
            Speak(0.07f, 4f);
            Speak(1f, 2f);
            Speak(0.07f, 1.5f);
            Assert.Greater(Speak(0.07f, 1f), 0.03f, "Segundo y medio después del grito ya se le oye");
            Assert.Greater(Speak(0.07f, 5f), 0.05f, "Y enseguida con su volumen");
        }

        [Test]
        public void TheFilterEvensOutAQuietMicrophone()
        {
            var gate = new VoiceGate();
            double sum = 0;
            for (int i = 0; i < 48000 * 6; i++)
            {
                float v = gate.Next(0.04f * Mathf.Sin(2f * Mathf.PI * i / 200f), 48000);
                if (i >= 48000 * 5) sum += v * v;
            }
            Assert.Greater(Mathf.Sqrt((float)(sum / 48000)), 0.028f * 2f);
        }

        [Test]
        public void VoiceVolumeIsIndependentOfEffects()
        {
            float effects = AudioMix.Effects, voice = AudioMix.Voice, master = AudioMix.Master;
            try
            {
                (AudioMix.Master, AudioMix.Effects, AudioMix.Voice) = (0.5f, 0f, 1.5f);
                Assert.AreEqual((0.5f, 1.5f), (AudioMix.VoiceGain, AudioMix.Voice));
                AudioMix.Duck = 0f;
                Assert.Zero(AudioMix.VoiceGain, "En la captura calla todo menos el grito");
            }
            finally { AudioMix.Duck = 1f; (AudioMix.Effects, AudioMix.Voice, AudioMix.Master) = (effects, voice, master); }
        }

        [Test]
        public void ALostVoiceIsAskedForAgainUntilItComesBack()
        {
            var recovery = new VoiceRecovery();
            Assert.IsFalse(recovery.IsDue(1e9), "Sin caída no se pide nada");
            recovery.Lost(100);
            Assert.IsFalse(recovery.IsDue(100 + VoiceRecovery.Grace - 0.1), "Primero se deja a Epic");
            double now = 100 + VoiceRecovery.Grace, last = 0;
            for (int i = 0; i < 200; i++)
            {
                Assert.IsTrue(recovery.IsDue(now), $"intento {i}");
                Assert.IsFalse(recovery.IsDue(now), "Una vez por aviso");
                recovery.Failed(now);
                double wait = Math.Min(VoiceRecovery.Most, VoiceRecovery.First * Math.Pow(2, Math.Min(i, 8)));
                Assert.IsFalse(recovery.IsDue(now + wait - 0.1));
                Assert.GreaterOrEqual(wait, last, "Cada vez con más calma y sin rendirse");
                last = wait;
                now += wait;
            }
            recovery.Asked(now);
            Assert.IsFalse(recovery.IsDue(now + 5));
            Assert.IsTrue(recovery.IsDue(now + VoiceRecovery.NoAnswer), "Si nadie contesta, también");
            recovery.Lost(now);
            recovery.Settle();
            Assert.IsFalse(recovery.IsDue(1e9));
        }

        [Test]
        public void NoCreatureKnowsTheVoice()
        {
            string code = Path.Combine(Application.dataPath, "_Project/Code");
            foreach (string file in Directory.GetFiles(Path.Combine(code, "Creatures"), "*.asmdef", SearchOption.AllDirectories).Append(Path.Combine(code, "World/SomethingWaits.World.asmdef")))
                StringAssert.DoesNotContain("SomethingWaits.Voice", File.ReadAllText(file), "C-06: " + file);
            foreach (string file in Directory.GetFiles(Path.Combine(code, "Voice"), "*.cs"))
                StringAssert.DoesNotContain("Stimul", File.ReadAllText(file), "Hablar no es un ruido para las criaturas: " + file);
        }

        [Test]
        public void ThePadHasItsTalkButtonAndIcons()
        {
            Assert.AreEqual("dpad/left", GamepadLayouts.ControlFor("Talk"));
            foreach (var pad in new[] { ControlInput.DeviceKind.Xbox, ControlInput.DeviceKind.PlayStation })
                foreach (string action in new[] { "Talk", "TalkMenu" }) Assert.IsNotNull(InputPromptIcons.Get(action, pad), $"{action} {pad}");
            Assert.AreEqual("xbox_button_y_outline", InputPromptIcons.ResourceNameFor("TalkMenu", ControlInput.DeviceKind.Xbox));
            Assert.AreEqual("playstation_button_triangle_outline", InputPromptIcons.ResourceNameFor("TalkMenu", ControlInput.DeviceKind.PlayStation));
        }
    }

    /// <summary>La tecla de hablar en partida y con menús abiertos.</summary>
    public class VoiceKeyTests : InputTestFixture
    {
        [Test]
        public void InMenusTheDpadMovesTheFocusAndTheTopButtonTalks()
        {
            var map = InputSystem.actions.FindActionMap("Player", true);
            bool enabled = map.enabled;
            var pad = InputSystem.AddDevice<Gamepad>();
            var keyboard = InputSystem.AddDevice<Keyboard>();
            try
            {
                map.Enable();
                Assert.IsFalse(ControlInput.TalkHeld(false));
                Press(pad.dpad.left);
                Assert.IsTrue(ControlInput.TalkHeld(false));
                Assert.IsFalse(ControlInput.TalkHeld(true));
                Release(pad.dpad.left);
                Press(pad.buttonNorth);
                Assert.IsTrue(ControlInput.TalkHeld(true));
                Assert.IsFalse(ControlInput.TalkHeld(false), "En partida enciende la linterna");
                Release(pad.buttonNorth);
                Press(keyboard.vKey);
                Assert.IsTrue(ControlInput.TalkHeld(false));
                Assert.IsTrue(ControlInput.TalkHeld(true));
            }
            finally { if (!enabled) map.Disable(); }
        }
    }
}
