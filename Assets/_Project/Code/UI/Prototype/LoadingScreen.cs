using System;
using System.Collections;
using SomethingWaits.World;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SomethingWaits.UI
{
    /// <summary>
    /// Lo que se ve mientras carga un mapa (usuario, 2026-12-24: al reunir al equipo asomaba el laboratorio a medio cargar): la foto del sitio al que se va,
    /// su nombre y una línea que avanza. Vive fuera de las escenas, así que las tapa mientras una se va y la otra llega.
    /// Se quita cuando hay algo que enseñar: la sala, la partida o el menú. También cubre a quien se une hasta que recibe la partida.
    /// </summary>
    public sealed class LoadingScreen : MonoBehaviour
    {
        private const float FadeIn = 0.28f, FadeOut = 0.65f, AtLeast = 1.7f;
        /// <summary>Solo negro, al abrir el juego: si el menú no llega, se quita igual. Cuenta fotogramas ya dibujados, no el logo de Unity.</summary>
        private const float DarkAtMost = 4f;
        /// <summary>Lo más que se espera de más a que termine <see cref="LoadWarmup"/>.</summary>
        private const float WarmupAtMost = 6f;

        private static readonly string[] Tips =
        {
            "La linterna gasta batería. Apágala cuando no la necesites.",
            "Correr se oye desde muy lejos.",
            "Escondido y con la linterna encendida, te encuentran igual.",
            "Un compañero caído se desangra. No tardes.",
            "Alguien dejó notas por todas partes. Léelas.",
            "Sin micrófono también se habla: busca «Frases rápidas» en los controles.",
        };

        private static LoadingScreen current;
        private static bool greeted;
        private static int tip;

        private MatchMap? map;
        private string line;
        private bool dark, instant, closing, travelling;
        private float opened, clock, closedAt, progress, shownProgress, photoAt, waitSince;
        private NetworkManager followed;
        private NetworkSceneManager scenes;
        private AsyncOperation networkLoad;

        /// <summary>Quien está volviendo a su partida: qué se le dice en lugar de la línea de siempre, y qué parte del tiempo le queda. Null si no es el caso.</summary>
        public static Func<(string Line, float Left)?> Returning;

        /// <summary>Hay una carga tapando la pantalla (también mientras se desvanece).</summary>
        public static bool IsOpen => current != null;
        /// <summary>Tapa del todo o va camino de ello: lo de debajo no debe responder.</summary>
        public static bool Covers => current != null && !current.closing;
        /// <summary>Se está cambiando de escena por aquí.</summary>
        public static bool IsTravelling => current != null && current.travelling;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            current = null;
            greeted = false;
            Returning = null;
            LoadWarmup.Covered = () => Covers;
        }

        /// <summary>Al abrir el juego, negro hasta que el menú tenga su escena: antes asomaba el laboratorio un instante.</summary>
        public static void Greet()
        {
            if (greeted || Application.isBatchMode) return;
            greeted = true;
            Open(null, null);
            current.dark = current.instant = true;
            PresentationScreen.Begin(); // el menú se prepara debajo
        }

        private static LoadingScreen Open(MatchMap? map, string line)
        {
            if (current == null)
            {
                var go = new GameObject("PantallaDeCarga");
                DontDestroyOnLoad(go);
                current = go.AddComponent<LoadingScreen>();
                current.useGUILayout = false;
                current.opened = Time.unscaledTime;
                tip = (tip + 1) % Tips.Length;
            }
            current.instant = PageTurn.Darkness >= 0.99f; // la luz ya se ha ido: se sigue desde el negro
            current.map = map;
            current.line = line;
            current.dark = current.closing = false;
            current.photoAt = Time.unscaledTime;
            current.waitSince = -1f;
            return current;
        }

        /// <summary>Cambia de escena tapándolo todo. <paramref name="beforeSwitch"/> se llama justo antes de que la nueva despierte.</summary>
        public static void Travel(string scene, MatchMap? map, string line, Action beforeSwitch)
        {
            var screen = Open(map, line);
            screen.StopAllCoroutines();
            screen.travelling = true;
            screen.StartCoroutine(screen.Go(scene, beforeSwitch));
        }

        private IEnumerator Go(string scene, Action beforeSwitch)
        {
            bool hurry = Application.isBatchMode;
            // Primero tapar; después, cargar: la carga puede dar tirones.
            while (!hurry && Alpha < 0.995f) yield return null;
            yield return null;
            var load = SceneManager.LoadSceneAsync(scene);
            load.allowSceneActivation = false;
            while (load.progress < 0.89f || !hurry && Time.unscaledTime - opened < AtLeast)
            {
                progress = load.progress * 0.8f;
                yield return null;
            }
            progress = 0.86f;
            yield return null;
            beforeSwitch?.Invoke();
            load.allowSceneActivation = true;
            while (!load.isDone) yield return null;
            progress = 1f;
            travelling = false;
        }

        /// <summary>Quien se une: tapa desde que pulsa «Unirse» hasta que tiene partida, y enseña el mapa en cuanto lo sabe.</summary>
        /// <param name="sameMap">Vuelve a la partida de la que se cayó: el mapa ya se sabe.</param>
        public static void Follow(NetworkManager network, bool sameMap = false)
        {
            var screen = sameMap && Covers ? current : Open(sameMap ? MatchMaps.Current : (MatchMap?)null, "Buscando a tu equipo");
            screen.Unfollow();
            screen.followed = network;
            screen.scenes = network.SceneManager;
            if (screen.scenes != null) screen.scenes.OnSceneEvent += screen.OnSceneEvent;
        }

        /// <summary>Se puede dejar de esperar con Cancelar: solo quien se está uniendo.</summary>
        public static bool CanCancel => Covers && (current.followed != null && !current.travelling || Returning?.Invoke() != null);

        private void Unfollow()
        {
            if (scenes != null) scenes.OnSceneEvent -= OnSceneEvent;
            scenes = null;
            followed = null;
            networkLoad = null;
        }

        private void OnSceneEvent(SceneEvent e)
        {
            if (e.SceneEventType != SceneEventType.Load) return;
            networkLoad = e.AsyncOperation;
            if (map == null) photoAt = Time.unscaledTime;
            map = e.SceneName == MatchMaps.ForestScene ? MatchMap.Bosque : MatchMap.Laboratorio;
            line = "Entrando en la partida";
        }

        /// <summary>Ya hay algo que ver debajo.</summary>
        public static void Close()
        {
            if (current == null || current.closing || current.travelling || current.dark && PresentationScreen.IsPlaying) return;
            if (LoadWarmup.Busy && !Application.isBatchMode)
            {
                if (current.waitSince < 0f) current.waitSince = Time.unscaledTime;
                if (Time.unscaledTime - current.waitSince < WarmupAtMost) return; // quien la cierra lo vuelve a pedir
            }
            current.Unfollow();
            current.closing = true;
            current.closedAt = current.clock;
        }

        private void OnDestroy()
        {
            Unfollow();
            if (current == this) current = null;
        }

        private float Alpha
        {
            get
            {
                float now = Time.unscaledTime;
                if (closing) return 1f - Mathf.SmoothStep(0f, 1f, (clock - closedAt) / FadeOut);
                return instant ? 1f : Mathf.SmoothStep(0f, 1f, (now - opened) / FadeIn);
            }
        }

        private void Update()
        {
            if (dark && PresentationScreen.IsPlaying) return;
            clock += Mathf.Min(Time.unscaledDeltaTime, 0.05f); // un tirón de carga no se come el fundido
            if (closing && clock - closedAt >= FadeOut) { Destroy(gameObject); return; }
            if (dark && !closing && clock > DarkAtMost) { Close(); return; }
            if (networkLoad != null) progress = Mathf.Max(progress, networkLoad.progress * 0.9f);
            else if (followed != null) progress = Mathf.Min(0.35f, (Time.unscaledTime - opened) * 0.05f);
            var back = Returning?.Invoke();
            if (closing) progress = 1f;
            // Mientras se prepara, el último tramo de la barra es suyo (y nunca retrocede).
            float goal = LoadWarmup.Busy && !closing ? Mathf.Max(shownProgress, Mathf.Min(progress, 0.86f) + 0.14f * LoadWarmup.Progress) : progress;
            if (back.HasValue && !closing) { shownProgress = back.Value.Left; return; } // no carga: se le acaba el tiempo
            shownProgress = Mathf.MoveTowards(shownProgress, goal, Mathf.Min(Time.unscaledDeltaTime, 0.05f) * 1.1f);
        }

        private void OnGUI()
        {
            GUI.depth = -100; // encima de cualquier otra pantalla
            var e = Event.current;
            if (!closing && (e.isMouse || e.isKey)) { e.Use(); return; }
            if (e.type != EventType.Repaint) return;
            float w = Screen.width, h = Screen.height, a = Alpha, now = Time.unscaledTime;
            HudSkin.Rect(new Rect(0f, 0f, w, h), new Color(0.004f, 0.005f, 0.006f, a));
            if (dark) return;

            // La foto aparece despacio y se acerca muy poco a poco.
            float seen = Mathf.SmoothStep(0f, 1f, (now - photoAt) / 0.7f) * a, push = 1.03f + 0.05f * (1f - Mathf.Exp(-(now - photoAt) * 0.10f)) * AccessibilityPreferences.MotionScale;
            var photo = map.HasValue ? MapPhotos.Of(map.Value) : null; // sin mapa todavía, o de vuelta al menú: solo negro
            if (photo != null) MapPhotos.Fill(new Rect(0f, 0f, w, h), photo, push, 0f, new Color(1f, 1f, 1f, 0.92f * seen));
            HudSkin.FadeBottomRect(new Rect(0f, h * 0.38f, w, h * 0.62f), new Color(0.004f, 0.005f, 0.006f, 0.94f * a));
            HudSkin.FadeRect(new Rect(0f, 0f, w * 0.7f, h), new Color(0.004f, 0.005f, 0.006f, 0.55f * a));

            float x = HudSkin.S(112f), y = h * 0.70f, wide = Mathf.Min(w * 0.5f, HudSkin.S(820f));
            Color Ink(Color c, float k) => new(c.r, c.g, c.b, k * seen);
            var back = Returning?.Invoke();
            string says = back.HasValue ? back.Value.Line : line;
            string title = map.HasValue ? MatchMaps.NameOf(map.Value) : "SOMETHING WAITS";
            HudSkin.Shadowed(new Rect(x, y, w - x * 2f, HudSkin.S(84f)), title, HudSkin.Label(64f / HudSkin.TextScale, Ink(HudSkin.Text, 0.97f), TextAnchor.MiddleLeft, HudSkin.Weight.Display));
            y += HudSkin.S(88f);
            if (!string.IsNullOrEmpty(says))
                HudSkin.Shadowed(new Rect(x + HudSkin.S(3f), y, wide, HudSkin.TS(28f)), says, HudSkin.Label(18f, Ink(HudSkin.Accent, 0.95f), TextAnchor.MiddleLeft, HudSkin.Weight.Medium));
            y += HudSkin.TS(28f) + HudSkin.S(16f);

            // La línea: un hilo apagado y, encima, el tramo encendido con su brasa en la punta.
            float thick = Mathf.Max(1.5f, HudSkin.S(2f)), lit = wide * Mathf.Clamp01(shownProgress);
            HudSkin.Rect(new Rect(x + HudSkin.S(3f), y, wide, thick), Ink(HudSkin.TextDim, 0.28f));
            HudSkin.Rect(new Rect(x + HudSkin.S(3f), y, lit, thick), Ink(HudSkin.Accent, 0.95f));
            float breath = AccessibilityPreferences.ReduceFlicker ? 1f : 0.82f + 0.18f * Mathf.Sin(now * 5.2f);
            float ember = HudSkin.S(46f);
            HudSkin.GlowRect(new Rect(x + HudSkin.S(3f) + lit - ember * 0.5f, y - ember * 0.5f, ember, ember), Ink(new Color(1f, 0.74f, 0.36f), 0.75f * breath));
            y += HudSkin.S(20f);
            HudSkin.Shadowed(new Rect(x + HudSkin.S(3f), y, wide, HudSkin.TS(26f)), Tips[tip], HudSkin.Label(15f, Ink(HudSkin.Text, 0.72f), TextAnchor.MiddleLeft, HudSkin.Weight.Regular));
            if (CanCancel && now - opened > 2f)
                InputPromptIcons.DrawHint(x, h - HudSkin.S(38f), HudSkin.S(32f), "Cancel", back.HasValue ? "Dejar de intentarlo" : "Dejar de buscar", HudSkin.Text, HudSkin.TextDim, 15f);
        }
    }
}
