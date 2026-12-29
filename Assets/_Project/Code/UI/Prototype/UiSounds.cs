using SomethingWaits.World;
using UnityEngine;

namespace SomethingWaits.UI
{
    /// <summary>
    /// Lo que suena al usar los menús, con ratón, teclado o mando: teclas de máquina de escribir y un interruptor (Tools/audio/make_menu_sounds.py).
    /// Solo lo oye quien lo usa y va con el volumen de Efectos.
    /// </summary>
    public static class UiSounds
    {
        public enum Kind { None, Move, Adjust, Choose, Back }

        private const float MoveVolume = 0.42f, AdjustVolume = 0.34f, ChooseVolume = 0.55f, BackVolume = 0.50f;
        private static readonly string[] Moves = { "menu_mover_1", "menu_mover_2", "menu_mover_3" };
        private static AudioSource light, firm;
        private static int turn, hoverKey, hoverFrame, moveFrame;
        private static Vector2 hoverAt;

        /// <summary>Lo último que ha sonado y cuántas veces ha sonado algo (para los tests).</summary>
        internal static Kind Last { get; private set; }
        internal static int Count { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        internal static void Reset()
        {
            light = firm = null;
            turn = Count = 0;
            hoverKey = hoverFrame = moveFrame = -1;
            hoverAt = Vector2.zero;
            Last = Kind.None;
        }

        /// <summary>Pasar a otra opción. Como mucho una vez por fotograma.</summary>
        public static void Move()
        {
            if (moveFrame == Time.frameCount) return;
            moveFrame = Time.frameCount;
            turn = (turn + 1) % Moves.Length; // tres teclas parecidas: al recorrer una lista no suena a metralleta
            Play(Kind.Move, Moves[turn], MoveVolume);
        }

        /// <summary>Cambiar un valor sin salir de la fila.</summary>
        public static void Adjust() => Play(Kind.Adjust, "menu_valor", AdjustVolume);
        public static void Choose() => Play(Kind.Choose, "menu_elegir", ChooseVolume);
        /// <summary>Volver atrás. Si la misma pulsación ya había sonado a «elegir», lo sustituye.</summary>
        public static void Back() => Play(Kind.Back, "menu_volver", BackVolume);

        /// <summary>
        /// El ratón está sobre esta opción; se llama en cada pintado. Suena al entrar en ella, pero no si es la pantalla
        /// la que ha cambiado debajo de un ratón quieto.
        /// </summary>
        public static void Hover(int key, Vector2 mouse)
        {
            bool entered = key != hoverKey || Time.frameCount > hoverFrame + 1;
            bool moved = (mouse - hoverAt).sqrMagnitude > 0.25f;
            hoverKey = key;
            hoverFrame = Time.frameCount;
            hoverAt = mouse;
            if (entered && moved) Move();
        }

        private static void Play(Kind kind, string name, float volume)
        {
            Last = kind;
            Count++;
            if (!Application.isPlaying) return;
            var clip = SoundFiles.Get(name);
            if (clip == null) return;
            if (light == null || firm == null) Build();
            if (kind is Kind.Move or Kind.Adjust) { light.PlayOneShot(clip, volume); return; }
            firm.clip = clip;
            firm.volume = volume;
            firm.Play();
        }

        private static void Build()
        {
            var go = new GameObject("Sonidos del menú") { hideFlags = HideFlags.DontSave };
            Object.DontDestroyOnLoad(go); // «Volver» y «Salir de la partida» se oyen aunque cambie la escena
            light = Source(go);
            firm = Source(go);
        }

        private static AudioSource Source(GameObject go)
        {
            var source = go.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            source.ignoreListenerPause = true;
            return source;
        }
    }
}
