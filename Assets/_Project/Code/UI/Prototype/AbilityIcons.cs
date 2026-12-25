using SomethingWaits.Players;
using SomethingWaits.Roles;
using UnityEngine;

namespace SomethingWaits.UI
{
    /// <summary>
    /// Iconos de las habilidades y de sus datos (alcance, duración, espera, usos), con el mismo trazo que
    /// <see cref="ProceduralUiIcons"/>: blancos sobre transparente para teñirlos. Origen abajo a la izquierda, 128 × 128.
    /// </summary>
    internal static class AbilityIcons
    {
        private static readonly Texture2D[] abilities = new Texture2D[PlayerAppearance.Count], facts = new Texture2D[4];
        private static Texture2D always, against, disc, hidden;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetCache()
        {
            System.Array.Clear(abilities, 0, abilities.Length);
            System.Array.Clear(facts, 0, facts.Length);
            always = against = disc = hidden = null;
        }

        public static Texture2D Of(PlayerLook look)
        {
            int i = Mathf.Clamp((int)look, 0, abilities.Length - 1);
            return abilities[i] ??= (PlayerLook)i switch
            {
                PlayerLook.Tecnico => Make("tecnico", Recharge),
                PlayerLook.Medico => Make("medica", Stabilise),
                PlayerLook.Investigador => Make("investigador", Tracks),
                PlayerLook.Explorador => Make("explorador", QuietSteps),
                PlayerLook.Comunicador => Make("comunicadora", Radio),
                PlayerLook.Guardabosques => Make("guardabosques", Lantern),
                PlayerLook.Vigia => Make("vigia", Binoculars),
                _ => Make("logistica", Supplies),
            };
        }

        public static Texture2D Of(AbilityFact fact)
        {
            int i = (int)fact;
            return facts[i] ??= fact switch
            {
                AbilityFact.Reach => Make("alcance", Reach),
                AbilityFact.Lasts => Make("dura", Hourglass),
                AbilityFact.Wait => Make("espera", Clock),
                _ => Make("usos", Stack),
            };
        }

        /// <summary>Ventaja que siempre está activa.</summary>
        public static Texture2D Always => always ??= Make("siempre", p =>
        {
            Path(p, 5f, V(64, 112), V(24, 96), V(26, 56), V(42, 30), V(64, 16), V(86, 30), V(102, 56), V(104, 96), V(64, 112));
            Path(p, 6f, V(44, 64), V(59, 48), V(86, 80));
        });

        /// <summary>Lo que juega en contra.</summary>
        public static Texture2D Against => against ??= Make("contra", p =>
        {
            Path(p, 5f, V(38, 74), V(90, 74), V(104, 22), V(24, 22), V(38, 74));
            Arc(p, V(64, 90), 16f, -20f, 200f, 5f);
            Line(p, V(48, 48), V(80, 48), 5.5f);
        });

        /// <summary>Ojo cerrado: estás escondido.</summary>
        public static Texture2D Hidden => hidden ??= Make("escondido", p =>
        {
            Arc(p, V(64, 104), 58f, 214f, 326f, 5f);
            Line(p, V(24, 58), V(14, 44), 4.5f);
            Line(p, V(44, 48), V(38, 30), 4.5f);
            Line(p, V(64, 45), V(64, 26), 4.5f);
            Line(p, V(84, 48), V(90, 30), 4.5f);
            Line(p, V(104, 58), V(114, 44), 4.5f);
        });

        /// <summary>Fondo redondo del emblema.</summary>
        public static Texture2D Disc => disc ??= Make("disco", p => ProceduralUiIcons.Disc(p, V(64, 64), 62f));

        internal static Texture2D Make(string name, System.Action<Color[]> draw) => ProceduralUiIcons.Create("ui_hab_" + name, draw, mips: true);

        // ---------------- Habilidades ----------------

        /// <summary>Pila con un rayo.</summary>
        private static void Recharge(Color[] p)
        {
            Path(p, 5f, V(34, 98), V(34, 16), V(94, 16), V(94, 98), V(34, 98));
            ProceduralUiIcons.FillRect(p, 52, 101, 76, 113);
            Path(p, 5.5f, V(72, 86), V(50, 56), V(78, 60), V(56, 28));
        }

        /// <summary>Corazón con el pulso estable.</summary>
        private static void Stabilise(Color[] p)
        {
            Vector2 last = default;
            for (int i = 0; i <= 60; i++)
            {
                float t = i / 60f * Mathf.PI * 2f, s = Mathf.Sin(t);
                var at = V(64f + 3.0f * 16f * s * s * s, 66f + 3.0f * (13f * Mathf.Cos(t) - 5f * Mathf.Cos(2f * t) - 2f * Mathf.Cos(3f * t) - Mathf.Cos(4f * t)));
                if (i > 0) Line(p, last, at, 5f);
                last = at;
            }
            Path(p, 4.2f, V(28, 66), V(46, 66), V(55, 84), V(68, 46), V(77, 66), V(100, 66));
        }

        /// <summary>Lupa sobre una huella de garra.</summary>
        private static void Tracks(Color[] p)
        {
            Arc(p, V(54, 74), 40f, 0f, 360f, 5f);
            Line(p, V(84, 44), V(110, 18), 8.5f);
            Path(p, 8f, V(46, 56), V(54, 63), V(62, 56));
            ProceduralUiIcons.Disc(p, V(54, 58), 9f);
            Line(p, V(37, 72), V(31, 84), 4.4f);
            Line(p, V(49, 79), V(46, 96), 4.4f);
            Line(p, V(61, 79), V(63, 96), 4.4f);
            Line(p, V(72, 72), V(79, 83), 4.4f);
        }

        /// <summary>Suela de una bota y el sonido tachado.</summary>
        private static void QuietSteps(Color[] p)
        {
            for (int i = 0; i <= 12; i++) ProceduralUiIcons.Disc(p, V(40f - 2f * Mathf.Sin(i / 12f * Mathf.PI), 62f + i * 3.2f), 15f + 4f * Mathf.Sin(i / 12f * Mathf.PI));
            ProceduralUiIcons.Disc(p, V(41, 28), 13f);
            ProceduralUiIcons.FillRect(p, 28, 28, 54, 38);
            Arc(p, V(62, 64), 18f, -48f, 48f, 4.6f);
            Arc(p, V(62, 64), 36f, -48f, 48f, 4.6f);
            Line(p, V(72, 20), V(112, 108), 5f);
        }

        /// <summary>Radio de mano transmitiendo.</summary>
        private static void Radio(Color[] p)
        {
            Path(p, 5f, V(28, 12), V(74, 12), V(74, 76), V(28, 76), V(28, 12));
            Line(p, V(38, 76), V(38, 112), 5f);
            for (int y = 24; y <= 44; y += 10) Line(p, V(41, y), V(61, y), 3.2f);
            ProceduralUiIcons.FillRect(p, 40, 56, 62, 65);
            Arc(p, V(56, 96), 20f, -42f, 42f, 4.6f);
            Arc(p, V(56, 96), 38f, -42f, 42f, 4.6f);
        }

        /// <summary>Caja de suministros que se deja en el suelo.</summary>
        private static void Supplies(Color[] p)
        {
            Path(p, 5f, V(20, 14), V(108, 14), V(108, 60), V(20, 60), V(20, 14));
            Line(p, V(20, 42), V(50, 42), 4f);
            Line(p, V(78, 42), V(108, 42), 4f);
            Path(p, 4.4f, V(50, 32), V(78, 32), V(78, 50), V(50, 50), V(50, 32));
            Line(p, V(64, 114), V(64, 78), 6f);
            Path(p, 6f, V(48, 92), V(64, 76), V(80, 92));
        }

        /// <summary>Farol de mano con la llama encendida.</summary>
        private static void Lantern(Color[] p)
        {
            Arc(p, V(64, 88), 30f, 0f, 180f, 4.6f);
            Path(p, 5f, V(44, 88), V(84, 88));
            Path(p, 5f, V(46, 84), V(38, 58), V(46, 30));
            Path(p, 5f, V(82, 84), V(90, 58), V(82, 30));
            Path(p, 6f, V(36, 26), V(92, 26));
            Path(p, 6f, V(42, 14), V(86, 14));
            Path(p, 5f, V(64, 74), V(54, 54), V(58, 42), V(64, 39), V(70, 42), V(74, 54), V(64, 74));
            Line(p, V(18, 58), V(8, 58), 4.4f);
            Line(p, V(110, 58), V(120, 58), 4.4f);
            Line(p, V(22, 32), V(13, 25), 4.4f);
            Line(p, V(106, 32), V(115, 25), 4.4f);
        }

        /// <summary>Prismáticos de frente, con un ojo encendido.</summary>
        private static void Binoculars(Color[] p)
        {
            foreach (float s in new[] { -1f, 1f })
            {
                Arc(p, V(64 + s * 27, 42), 23f, 0f, 360f, 5.5f);
                Path(p, 5.5f, V(64 + s * 48, 52), V(64 + s * 38, 96), V(64 + s * 18, 96), V(64 + s * 10, 60));
                Line(p, V(64 + s * 36, 106), V(64 + s * 20, 106), 5.5f);
            }
            Path(p, 6f, V(56, 74), V(72, 74));
            ProceduralUiIcons.Disc(p, V(37, 42), 9f);
        }

        // ---------------- Datos ----------------

        private static void Reach(Color[] p)
        {
            ProceduralUiIcons.Disc(p, V(64, 64), 11f);
            Arc(p, V(64, 64), 28f, 0f, 360f, 5f);
            for (int i = 0; i < 4; i++) Arc(p, V(64, 64), 49f, i * 90f + 18f, i * 90f + 72f, 5.5f);
        }

        private static void Hourglass(Color[] p)
        {
            Line(p, V(30, 110), V(98, 110), 6f);
            Line(p, V(30, 18), V(98, 18), 6f);
            Path(p, 5f, V(40, 108), V(42, 84), V(60, 64), V(42, 44), V(40, 20));
            Path(p, 5f, V(88, 108), V(86, 84), V(68, 64), V(86, 44), V(88, 20));
            for (int i = 0; i <= 5; i++) Line(p, V(50 + i * 2f, 26 + i * 3f), V(78 - i * 2f, 26 + i * 3f), 3f);
        }

        private static void Clock(Color[] p)
        {
            Arc(p, V(64, 64), 48f, 0f, 360f, 6f);
            Path(p, 6f, V(64, 94), V(64, 64), V(84, 50));
        }

        private static void Stack(Color[] p)
        {
            Path(p, 5.5f, V(18, 20), V(76, 20), V(76, 76), V(18, 76), V(18, 20));
            Path(p, 5.5f, V(40, 92), V(40, 106), V(108, 106), V(108, 42), V(92, 42));
        }

        // ---------------- Trazos ----------------

        internal static Vector2 V(float x, float y) => new(x, y);
        internal static void Line(Color[] p, Vector2 a, Vector2 b, float radius) => ProceduralUiIcons.Line(p, a, b, radius);

        internal static void Path(Color[] p, float radius, params Vector2[] points)
        {
            for (int i = 1; i < points.Length; i++) Line(p, points[i - 1], points[i], radius);
        }

        internal static void Arc(Color[] p, Vector2 center, float radius, float from, float to, float thick)
        {
            int n = Mathf.Max(6, Mathf.CeilToInt(Mathf.Abs(to - from) / 8f));
            Vector2 At(int i)
            {
                float a = Mathf.Lerp(from, to, i / (float)n) * Mathf.Deg2Rad;
                return center + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius;
            }
            for (int i = 1; i <= n; i++) Line(p, At(i - 1), At(i), thick);
        }
    }
}
