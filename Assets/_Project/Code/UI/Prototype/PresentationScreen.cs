using System;
using SomethingWaits.World;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.Rendering;

namespace SomethingWaits.UI
{
    /// <summary>
    /// Lo primero tras el logo de Unity (usuario, 2026-12-26: «que salga mi nombre como al estilo de los resident evil»): el nombre del autor
    /// sale del negro, un zarpazo lo cruza, y después el aviso de contenido. Cualquier tecla o botón pasa a lo siguiente.
    /// El menú se prepara debajo, tapado por <see cref="LoadingScreen"/>. Una vez por arranque; en el editor no sale, para no estorbar.
    /// </summary>
    public sealed class PresentationScreen : MonoBehaviour
    {
        public const float SlashAt = 3.5f, NameUntil = 5.6f, WarningFrom = 6.1f, Length = 10.4f;
        private const string Warning = "Este juego contiene escenas explícitas\nde violencia y sangre.";

        private static PresentationScreen current;

        /// <summary>Solo pruebas: la enseña también en el editor.</summary>
        public static bool Forced { get; set; }
        /// <summary>Solo pruebas: fija el instante.</summary>
        public static float? PreviewTime { get; set; }
        public static bool IsPlaying => current != null;

        private Texture2D letters, slashed, halo;
        private AudioSource sound, bed;
        private float clock;
        private int cue;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            current = null;
            PreviewTime = null;
        }

        public static void Begin()
        {
            if (current != null || Application.isBatchMode || !Forced && (Application.isEditor || Array.IndexOf(Environment.GetCommandLineArgs(), "-autoplay") >= 0)) return;
            var go = new GameObject("Presentacion");
            DontDestroyOnLoad(go);
            current = go.AddComponent<PresentationScreen>();
            current.useGUILayout = false;
        }

        private void Awake()
        {
            letters = Resources.Load<Texture2D>("UI/Presentacion/nombre");
            slashed = Resources.Load<Texture2D>("UI/Presentacion/nombre_tajo");
            halo = Resources.Load<Texture2D>("UI/Presentacion/nombre_halo");
            sound = Source(false);
            bed = Source(true);
            bed.clip = SoundFiles.Get("ambiente_tension");
            AudioListener.pause = true; // el menú, debajo, espera callado
        }

        private AudioSource Source(bool loop)
        {
            var source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            source.loop = loop;
            source.ignoreListenerPause = true;
            return source;
        }

        private void OnDestroy()
        {
            AudioListener.pause = false;
            if (current == this) current = null;
        }

        private void Update()
        {
            if (PreviewTime is { } fixedAt) { clock = fixedAt; return; }
            if (!SplashScreen.isFinished) return;
            clock += Mathf.Min(Time.unscaledDeltaTime, 0.05f); // la carga da tirones: no se come nada
            if (clock > 0.4f && AnyPressed()) clock = clock < NameUntil ? NameUntil : Length;
            if (clock >= Length) { Destroy(gameObject); return; }

            if (!bed.isPlaying && bed.clip != null) bed.Play();
            bed.volume = 0.5f * Mathf.Clamp01(clock / 1.5f) * Mathf.Clamp01((Length - clock) / 1.5f);
            if (cue == 0 && clock >= 0.7f) { cue = 1; Play("golpe_mirada", 0.8f); }
            if (cue == 1 && clock >= SlashAt - 0.03f)
            {
                cue = 2;
                if (clock >= NameUntil) return; // se saltó: sin zarpazo
                Play("rastreador_golpe", 1f);
                Play("golpe_caza", 0.8f);
            }
        }

        private void Play(string clip, float volume)
        {
            var c = SoundFiles.Get(clip);
            if (c != null) sound.PlayOneShot(c, volume);
        }

        private static bool AnyPressed()
        {
            if (Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame) return true;
            if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame) return true;
            if (Gamepad.current == null) return false;
            foreach (var control in Gamepad.current.allControls)
                if (control is ButtonControl { synthetic: false } button && button.wasPressedThisFrame) return true;
            return false;
        }

        private void OnGUI()
        {
            GUI.depth = -110; // encima de la cortina de carga
            if (Event.current.type != EventType.Repaint) return;
            float w = Screen.width, h = Screen.height, t = clock, motion = AccessibilityPreferences.MotionScale;
            HudSkin.Rect(new Rect(0f, 0f, w, h), Color.black);

            if (t < NameUntil && letters != null)
            {
                float appear = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.7f, 2.3f, t)), leave = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(NameUntil - 0.9f, NameUntil - 0.1f, t));
                float since = t - SlashAt, hit = since < 0f ? 0f : Mathf.Exp(-since * 7f) * motion;
                float wide = w * 0.66f * (1f + 0.045f * motion * t / NameUntil + 0.02f * hit), tall = wide * 0.5f; // la imagen es 2:1
                var r = new Rect((w - wide) * 0.5f + Mathf.Sin(t * 91f) * hit * w * 0.006f, h * 0.46f - tall * 0.5f + Mathf.Sin(t * 77f + 1f) * hit * h * 0.009f, wide, tall);

                // Primero la brasa roja detrás; luego las letras se afinan desde su propio desenfoque.
                float ember = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.4f, 1.8f, t)) * (since < 0f ? 0.42f : 0.42f + 0.4f * Mathf.Exp(-since * 2.2f)) * leave;
                Draw(r, halo, new Color(0.62f, 0.035f, 0.02f, ember));
                Draw(r, halo, new Color(0.9f, 0.86f, 0.8f, 0.30f * Mathf.Sin(appear * Mathf.PI)));
                Draw(r, since < 0f ? letters : slashed, new Color(1f, 1f, 1f, appear * leave));
                float under = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(1.9f, 2.7f, t)) * (since < 0f ? 1f : Mathf.Exp(-since * 9f)); // el zarpazo se lo lleva
                GUI.Label(new Rect(0f, r.y + tall * 0.71f, w, HudSkin.S(50f)), "presenta", HudSkin.Label(30f / HudSkin.TextScale, new Color(0.78f, 0.74f, 0.68f, 0.85f * under), TextAnchor.MiddleCenter, HudSkin.Weight.Display));
            }
            if (t < WarningFrom) return;
            float show = Mathf.SmoothStep(0f, 1f, (t - WarningFrom) / 0.7f) * Mathf.SmoothStep(0f, 1f, (Length - 0.2f - t) / 0.7f);
            GUI.Label(new Rect(w * 0.1f, h * 0.40f, w * 0.8f, h * 0.2f), Warning, HudSkin.Label(36f, new Color(0.86f, 0.83f, 0.78f, show), TextAnchor.MiddleCenter, HudSkin.Weight.Display));
        }

        private static void Draw(Rect r, Texture2D image, Color tint)
        {
            if (image == null || tint.a <= 0.002f) return;
            GUI.DrawTexture(r, image, ScaleMode.StretchToFill, true, 0f, tint, 0f, 0f);
        }
    }
}
