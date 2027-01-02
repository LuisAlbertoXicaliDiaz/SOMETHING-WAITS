using SomethingWaits.Missions;
using SomethingWaits.World;
using UnityEngine;

namespace SomethingWaits.UI
{
    /// <summary>Lo que necesita el aviso de extracción, sacado de la misión y del ascensor (todo replicado).</summary>
    public struct ExtractionFacts
    {
        public MissionStage Stage;
        public ElevatorState Elevator;
        public float ArrivalLeft;     // segundos hasta que llegue
        public float ArrivalTotal;
        public float CloseIn;         // segundos hasta que empiecen a cerrarse; -1 si no hay cuenta atrás
        public float DoorsLeft;       // segundos hasta que acaben de cerrarse
        public float SinceReopened;   // segundos desde que se reabrieron porque alguien salió
        public bool Inside;
        public bool ByRoad;           // bosque: la salida es la camioneta y lo que se abre es la barrera
        public int PlayersInside, PlayersTotal;
        public float Distance;        // del jugador a la cabina, en metros
        public float Bearing;         // ángulo de la cabina respecto a la mirada: negativo a la izquierda
    }

    /// <summary>Textos del aviso de extracción. Separado del dibujo para poder probarlo.</summary>
    public readonly struct ExtractionLines
    {
        public readonly string Title, Detail, Alert;
        public readonly bool Good, Urgent;
        public readonly float Progress; // 0–1, o negativo si no hay barra

        public ExtractionLines(string title, string detail, string alert, bool good, bool urgent, float progress)
        {
            Title = title;
            Detail = detail;
            Alert = alert;
            Good = good;
            Urgent = urgent;
            Progress = progress;
        }
    }

    /// <summary>
    /// Aviso de la fase final: cuánto falta para que llegue el ascensor, si estás dentro de la cabina, cuántos faltan,
    /// cuándo se cierran las puertas y por qué se vuelven a abrir. Solo lee lo replicado: no decide nada.
    /// </summary>
    public static class ExtractionHud
    {
        /// <summary>Segundos que se muestra el aviso de «alguien ha salido».</summary>
        public const float ReopenNoticeSeconds = 3.5f;

        public static bool Applies(MissionStage stage) => stage is MissionStage.WaitForElevator or MissionStage.Gather;

        public static ExtractionLines Describe(in ExtractionFacts f)
        {
            if (f.ByRoad) return DescribeRoad(f);
            if (f.Stage == MissionStage.WaitForElevator || f.Elevator == ElevatorState.Arriving)
            {
                int s = Mathf.CeilToInt(f.ArrivalLeft);
                string title = s > 0 ? $"EL ASCENSOR LLEGA EN {s / 60}:{s % 60:00}" : "EL ASCENSOR ESTÁ LLEGANDO";
                float progress = f.ArrivalTotal > 0f ? 1f - Mathf.Clamp01(f.ArrivalLeft / f.ArrivalTotal) : -1f;
                return new ExtractionLines(title, "Aguanta cerca, pero el ruido de la maquinaria atrae a las criaturas", null, false, false, progress);
            }

            string alert = f.SinceReopened < ReopenNoticeSeconds ? "Alguien ha salido: las puertas se vuelven a abrir" : null;
            string count = $"Dentro {f.PlayersInside}/{f.PlayersTotal}";
            if (!f.Inside)
                return new ExtractionLines("ENTRA EN EL ASCENSOR", $"{count}  ·  {Where(f.Distance, f.Bearing)}", alert, false, f.Elevator == ElevatorState.Closing || f.CloseIn >= 0f, -1f);

            if (f.Elevator == ElevatorState.Closing)
                return new ExtractionLines("ESTÁS DENTRO  ·  CERRANDO PUERTAS", "No salgas de la cabina", alert, true, false, -1f);
            if (f.CloseIn >= 0f)
                return new ExtractionLines("ESTÁS DENTRO", $"Las puertas se cierran en {Mathf.Max(1, Mathf.CeilToInt(f.CloseIn))}", alert, true, false, -1f);
            int missing = Mathf.Max(0, f.PlayersTotal - f.PlayersInside);
            string wait = missing == 1 ? "Falta 1 jugador: las puertas no se cierran sin él" : $"Faltan {missing} jugadores: las puertas no se cierran sin ellos";
            return new ExtractionLines("ESTÁS DENTRO", missing > 0 ? $"{count}  ·  {wait}" : count, alert, true, false, -1f);
        }

        /// <summary>Bosque: se levanta la barrera y hay que juntarse en la camioneta.</summary>
        private static ExtractionLines DescribeRoad(in ExtractionFacts f)
        {
            if (f.Stage == MissionStage.WaitForElevator || f.Elevator == ElevatorState.Arriving)
            {
                int s = Mathf.CeilToInt(f.ArrivalLeft);
                return new ExtractionLines(s > 0 ? $"LA BARRERA SE ABRE EN {s / 60}:{s % 60:00}" : "LA BARRERA SE ESTÁ ABRIENDO", "Aguanta cerca de la camioneta: el timbre atrae a las criaturas", null, false, false,
                    f.ArrivalTotal > 0f ? 1f - Mathf.Clamp01(f.ArrivalLeft / f.ArrivalTotal) : -1f);
            }
            string alert = f.SinceReopened < ReopenNoticeSeconds ? "Alguien se ha alejado: la camioneta espera" : null, count = $"En la camioneta {f.PlayersInside}/{f.PlayersTotal}";
            bool leaving = f.Elevator == ElevatorState.Closing;
            if (!f.Inside) return new ExtractionLines("SUBE A LA CAMIONETA", $"{count}  ·  {Where(f.Distance, f.Bearing)}", alert, false, leaving || f.CloseIn >= 0f, -1f);
            if (leaving) return new ExtractionLines("ESTÁS EN LA CAMIONETA  ·  ARRANCANDO", "No te alejes", alert, true, false, -1f);
            if (f.CloseIn >= 0f) return new ExtractionLines("ESTÁS EN LA CAMIONETA", $"Saliendo en {Mathf.Max(1, Mathf.CeilToInt(f.CloseIn))}", alert, true, false, -1f);
            int missing = Mathf.Max(0, f.PlayersTotal - f.PlayersInside);
            string wait = missing == 1 ? "Falta 1 jugador: la camioneta no sale sin él" : $"Faltan {missing} jugadores: la camioneta no sale sin ellos";
            return new ExtractionLines("ESTÁS EN LA CAMIONETA", missing > 0 ? $"{count}  ·  {wait}" : count, alert, true, false, -1f);
        }

        /// <summary>Hacia dónde queda la cabina, en palabras (sin flechas: no todas las fuentes las tienen).</summary>
        public static string Where(float distance, float bearing)
        {
            string side = Mathf.Abs(bearing) <= 35f ? "delante"
                : Mathf.Abs(bearing) >= 145f ? "detrás de ti"
                : bearing < 0f ? "a tu izquierda" : "a tu derecha";
            return $"{Mathf.Max(1, Mathf.RoundToInt(distance))} m {side}";
        }

        public static ExtractionFacts Gather(LabMission mission, Transform player, Transform view)
        {
            var elevator = mission.Elevator;
            var f = new ExtractionFacts
            {
                Stage = mission.Stage,
                ByRoad = elevator != null && elevator.ByRoad,
                Elevator = elevator != null ? elevator.State : ElevatorState.Away,
                ArrivalLeft = elevator != null && elevator.State == ElevatorState.Arriving ? elevator.SecondsLeft : 0f,
                ArrivalTotal = elevator != null ? elevator.ArrivalSeconds : 0f,
                CloseIn = mission.SecondsUntilDoorsClose,
                DoorsLeft = elevator != null && elevator.State == ElevatorState.Closing ? elevator.SecondsLeft : 0f,
                SinceReopened = mission.SecondsSinceReopened,
                PlayersInside = mission.PlayersInside,
                PlayersTotal = mission.PlayersTotal,
            };
            if (elevator != null && player != null)
            {
                f.Inside = elevator.Contains(player.position);
                Vector3 cabin = elevator.transform.TransformPoint(elevator.Cabin.center);
                Vector3 to = cabin - player.position;
                to.y = 0f;
                f.Distance = to.magnitude;
                Vector3 look = view != null ? view.forward : player.forward;
                look.y = 0f;
                f.Bearing = look.sqrMagnitude > 1e-4f && to.sqrMagnitude > 1e-4f ? Vector3.SignedAngle(look, to, Vector3.up) : 0f;
            }
            return f;
        }

        // Los textos se componen diez veces por segundo, no en cada fotograma.
        private static LabMission shownFor;
        private static MissionStage shownStage;
        private static ExtractionLines shown;
        private static float again;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => shownFor = null;

        /// <summary>Dibuja el aviso en la parte baja del centro de la pantalla, por encima del inventario.</summary>
        public static void Draw(LabMission mission, Transform player, Transform view)
        {
            if (mission == null || !Applies(mission.Stage)) return;
            if (shownFor != mission || shownStage != mission.Stage || Time.unscaledTime >= again)
            {
                (shownFor, shownStage, again) = (mission, mission.Stage, Time.unscaledTime + 0.1f);
                shown = Describe(Gather(mission, player, view));
            }
            var lines = shown;
            float w = Mathf.Min(Screen.width * 0.62f, HudSkin.S(720f));
            float x = (Screen.width - w) * 0.5f, y = Screen.height * 0.66f;
            float blink = lines.Urgent ? 0.55f + 0.45f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 4f)) : 1f;

            var strip = new Rect(x, y, w, HudSkin.S(lines.Progress >= 0f ? 74f : 66f));
            HudSkin.SoftStrip(strip, 0.9f, danger: !lines.Good && lines.Urgent, underline: true);

            var titleColor = lines.Good ? HudSkin.Accent : lines.Urgent ? HudSkin.Danger : HudSkin.Text;
            titleColor.a = blink;
            HudSkin.Shadowed(new Rect(x, y + HudSkin.S(6f), w, HudSkin.S(30f)), lines.Title, HudSkin.Label(22f, titleColor, TextAnchor.MiddleCenter, HudSkin.Weight.Display));
            HudSkin.Shadowed(new Rect(x, y + HudSkin.S(36f), w, HudSkin.S(22f)), lines.Detail, HudSkin.Label(14f, HudSkin.TextDim, TextAnchor.MiddleCenter, HudSkin.Weight.Medium));

            if (lines.Progress >= 0f)
            {
                float bw = w * 0.55f, bx = x + (w - bw) * 0.5f, by = y + HudSkin.S(63f), bh = Mathf.Max(2f, HudSkin.S(3f));
                HudSkin.Rect(new Rect(bx, by, bw, bh), new Color(1f, 1f, 1f, 0.10f));
                HudSkin.Rect(new Rect(bx, by, bw * lines.Progress, bh), HudSkin.Accent);
            }

            if (lines.Alert != null)
            {
                var alert = new Rect(x, y - HudSkin.S(44f), w, HudSkin.S(36f));
                HudSkin.SoftStrip(alert, 0.95f, danger: true, underline: true);
                HudSkin.Shadowed(alert, lines.Alert, HudSkin.Label(16f, HudSkin.Text, TextAnchor.MiddleCenter, HudSkin.Weight.SemiBold));
            }
        }
    }
}
