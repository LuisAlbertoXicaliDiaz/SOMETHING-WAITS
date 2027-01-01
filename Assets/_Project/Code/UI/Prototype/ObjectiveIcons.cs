using SomethingWaits.Missions;
using SomethingWaits.World;
using UnityEngine;
using static SomethingWaits.UI.AbilityIcons;

namespace SomethingWaits.UI
{
    /// <summary>Un dibujo por paso de la misión y el corazón de la vida, con el trazo de <see cref="AbilityIcons"/>.</summary>
    internal static class ObjectiveIcons
    {
        private static readonly Texture2D[] cache = new Texture2D[17];

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetCache() => System.Array.Clear(cache, 0, cache.Length);

        // Cada Make va dentro de su «??=»: pasar el método como argumento creaba un delegado en cada fotograma.
        public static Texture2D Of(MissionStage stage) => stage switch
        {
            MissionStage.Briefing or MissionStage.RestoreSystems => cache[0] ??= Make("consola", Console),
            MissionStage.FindRedKeycard => cache[1] ??= Make("tarjeta", Card),
            MissionStage.FindCredentials => cache[2] ??= Make("credencial", Badge),
            MissionStage.FindFuse or MissionStage.DeliverFuse => cache[3] ??= Make("fusible", Fuse),
            MissionStage.StartGenerator or MissionStage.ActivateGenerators => Generator,
            MissionStage.ScanSample or MissionStage.CollectSpecimens => cache[5] ??= Make("vial", Vial),
            MissionStage.WaitForElevator => cache[6] ??= Make("resistir", Hold),
            MissionStage.Gather => People,
            MissionStage.Surprise => cache[16] ??= Make("sorpresa", Wrench),
            _ => cache[8] ??= Make("ascensor", Lift),
        };

        public static Texture2D Generator => cache[4] ??= Make("generador", Bolt);
        public static Texture2D People => cache[7] ??= Make("equipo", Team);
        public static Texture2D Heart => cache[9] ??= Make("corazon", HeartShape);

        public static Texture2D Lungs => cache[12] ??= Make("pulmones", LungsShape);

        public static Texture2D Lock => cache[10] ??= Make("candado", p => Padlock(p, open: false));
        public static Texture2D LockOpen => cache[11] ??= Make("candado_abierto", p => Padlock(p, open: true));

        public static Texture2D Piece(MissionPieceId piece) => piece switch
        {
            MissionPieceId.Battery => cache[13] ??= Make("bateria_camioneta", CarBattery),
            MissionPieceId.Hose => cache[14] ??= Make("manguera", Hose),
            MissionPieceId.Jerrycan => cache[15] ??= Make("bidon", Jerrycan),
            _ => Generator,
        };

        private static void CarBattery(Color[] p)
        {
            Path(p, 5.5f, V(18, 28), V(110, 28), V(110, 86), V(18, 86), V(18, 28));
            ProceduralUiIcons.FillRect(p, 30, 86, 48, 100);
            ProceduralUiIcons.FillRect(p, 80, 86, 98, 100);
            Line(p, V(30, 56), V(50, 56), 4.5f);
            Line(p, V(78, 56), V(98, 56), 4.5f);
            Line(p, V(88, 46), V(88, 66), 4.5f);
        }

        private static void Hose(Color[] p)
        {
            Arc(p, V(64, 64), 34f, 0f, 360f, 6.5f);
            Line(p, V(64, 98), V(106, 98), 6.5f);
            Line(p, V(64, 30), V(22, 30), 6.5f);
            ProceduralUiIcons.FillRect(p, 102, 88, 114, 108);
            ProceduralUiIcons.FillRect(p, 14, 20, 26, 40);
        }

        private static void Jerrycan(Color[] p)
        {
            Path(p, 5.5f, V(26, 20), V(102, 20), V(102, 88), V(76, 112), V(26, 112), V(26, 20));
            Line(p, V(42, 98), V(68, 98), 5f);
            Line(p, V(82, 104), V(100, 120), 6f);
            Line(p, V(44, 42), V(84, 76), 4f);
            Line(p, V(84, 42), V(44, 76), 4f);
        }

        private static void Wrench(Color[] p)
        {
            Line(p, V(28, 28), V(78, 78), 7f);
            Arc(p, V(90, 90), 22f, 65f, 305f, 7f);
            Arc(p, V(28, 28), 10f, 0f, 360f, 5f);
        }

        private static void Padlock(Color[] p, bool open)
        {
            Path(p, 6f, V(26, 14), V(102, 14), V(102, 66), V(26, 66), V(26, 14));
            float lift = open ? 16f : 0f;
            Arc(p, V(64, 82 + lift), 24f, 0f, 180f, 7f);
            Line(p, V(40, 66), V(40, 82 + lift), 7f);
            if (!open) Line(p, V(88, 66), V(88, 82), 7f);
            ProceduralUiIcons.Disc(p, V(64, 46), 8f);
            Line(p, V(64, 44), V(64, 28), 4f);
        }

        /// <summary>Lo que hay que conseguir, con su color de verdad; null si el paso no va de un objeto.</summary>
        public static Texture2D Colored(MissionStage stage, World.CellClue cell) => stage switch
        {
            MissionStage.FindRedKeycard => ProceduralUiIcons.RedKeycard,
            MissionStage.FindCredentials => cell == World.CellClue.Found || cell == World.CellClue.KeyInHand ? ProceduralUiIcons.CellKey : ProceduralUiIcons.CredentialColor,
            MissionStage.FindFuse or MissionStage.DeliverFuse => ProceduralUiIcons.FuseColor,
            MissionStage.ScanSample => ProceduralUiIcons.Vial,
            _ => null,
        };

        private static void Console(Color[] p)
        {
            Path(p, 5f, V(18, 40), V(110, 40), V(110, 106), V(18, 106), V(18, 40));
            Path(p, 5f, V(34, 86), V(48, 74), V(34, 62));
            Line(p, V(58, 60), V(82, 60), 5f);
            Line(p, V(42, 20), V(86, 20), 5f);
            Line(p, V(64, 40), V(64, 20), 5f);
        }

        private static void Card(Color[] p)
        {
            Path(p, 5f, V(16, 30), V(112, 30), V(112, 98), V(16, 98), V(16, 30));
            ProceduralUiIcons.FillRect(p, 16, 72, 112, 88);
            Line(p, V(30, 46), V(60, 46), 4.5f);
            ProceduralUiIcons.Disc(p, V(94, 50), 7f);
        }

        private static void Badge(Color[] p)
        {
            Path(p, 5f, V(28, 10), V(100, 10), V(100, 88), V(28, 88), V(28, 10));
            Path(p, 4.5f, V(40, 120), V(64, 98), V(88, 120));
            ProceduralUiIcons.Disc(p, V(64, 64), 10f);
            Arc(p, V(64, 34), 17f, 0f, 180f, 5f);
            Line(p, V(47, 32), V(81, 32), 4f);
        }

        private static void Fuse(Color[] p)
        {
            Path(p, 5f, V(36, 28), V(92, 28), V(92, 100), V(36, 100), V(36, 28));
            ProceduralUiIcons.FillRect(p, 30, 14, 98, 32);
            ProceduralUiIcons.FillRect(p, 30, 96, 98, 114);
            Path(p, 4f, V(64, 94), V(64, 78), V(54, 70), V(74, 58), V(64, 50), V(64, 34));
        }

        private static void Bolt(Color[] p)
        {
            Arc(p, V(64, 64), 50f, 0f, 360f, 5f);
            Path(p, 6.5f, V(74, 98), V(48, 62), V(80, 66), V(54, 30));
        }

        private static void Vial(Color[] p)
        {
            Line(p, V(42, 114), V(86, 114), 6f);
            Path(p, 5f, V(48, 112), V(48, 34));
            Path(p, 5f, V(80, 112), V(80, 34));
            Arc(p, V(64, 34), 16f, 180f, 360f, 5f);
            ProceduralUiIcons.FillRect(p, 50, 34, 78, 64);
            ProceduralUiIcons.Disc(p, V(64, 34), 14f);
            ProceduralUiIcons.Disc(p, V(70, 82), 4.5f);
        }

        private static void Lift(Color[] p)
        {
            Path(p, 5f, V(22, 12), V(106, 12), V(106, 116), V(22, 116), V(22, 12));
            Line(p, V(64, 12), V(64, 116), 3.6f);
            Path(p, 5.5f, V(32, 58), V(43, 72), V(54, 58));
            Path(p, 5.5f, V(74, 72), V(85, 58), V(96, 72));
        }

        private static void Hold(Color[] p)
        {
            Path(p, 5f, V(64, 116), V(22, 100), V(24, 58), V(40, 30), V(64, 12), V(88, 30), V(104, 58), V(106, 100), V(64, 116));
            Path(p, 5.5f, V(64, 88), V(64, 60), V(80, 48));
        }

        private static void Team(Color[] p)
        {
            ProceduralUiIcons.Disc(p, V(64, 88), 16f);
            Arc(p, V(64, 24), 34f, 0f, 180f, 6f);
            Line(p, V(30, 24), V(98, 24), 6f);
            ProceduralUiIcons.Disc(p, V(24, 76), 10f);
            ProceduralUiIcons.Disc(p, V(104, 76), 10f);
            Arc(p, V(24, 34), 20f, 70f, 180f, 5f);
            Arc(p, V(104, 34), 20f, 0f, 110f, 5f);
        }

        /// <summary>Dos lóbulos llenos, más anchos abajo, y la tráquea entre ellos.</summary>
        private static void LungsShape(Color[] p)
        {
            Line(p, V(64, 120), V(64, 84), 5f);
            for (int side = -1; side <= 1; side += 2)
            {
                Line(p, V(64, 86), V(64 + side * 14, 72), 4.5f);
                for (int i = 0; i <= 44; i++)
                {
                    float t = i / 44f, y = Mathf.Lerp(16f, 98f, t);
                    float outer = 24f + 30f * Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Lerp(0.40f, 1f, t)), 0.62f); // el costado, redondo
                    float inner = 14f + 7f * Mathf.Pow(1f - t, 3f) + 8f * Mathf.Clamp01((t - 0.72f) / 0.28f);
                    Line(p, V(64 + side * inner, y + 5f * (1f - t)), V(64 + side * Mathf.Max(inner + 1f, outer - 5f), y - 5f * (1f - t)), 4f);
                }
            }
        }

        private static void HeartShape(Color[] p)
        {
            for (int i = 0; i <= 70; i++)
            {
                float t = i / 70f * Mathf.PI * 2f, s = Mathf.Sin(t);
                var edge = V(64f + 3.0f * 16f * s * s * s, 66f + 3.0f * (13f * Mathf.Cos(t) - 5f * Mathf.Cos(2f * t) - 2f * Mathf.Cos(3f * t) - Mathf.Cos(4f * t)));
                Line(p, V(64, 66), edge, 4f);
            }
        }
    }
}
