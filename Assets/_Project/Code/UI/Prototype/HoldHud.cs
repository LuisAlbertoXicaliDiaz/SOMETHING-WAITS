using SomethingWaits.Inventory;
using SomethingWaits.Players;
using SomethingWaits.World;
using Unity.Netcode;
using UnityEngine;

namespace SomethingWaits.UI
{
    /// <summary>
    /// Lo que se hace manteniendo o sin moverse: abrir el candado y reanimar. Un emblema grande bajo la mira, con el arco que sube,
    /// qué está pasando y la tecla. Sustituye al aviso pequeño de la mira mientras se mira a uno de los dos.
    /// </summary>
    internal static class HoldHud
    {
        internal enum Kind { None, LockShut, LockReady, LockTurning, LockOpen, ReviveOffer, ReviveTaken, Reviving, Revived, BeingRevived, GettingUp, TruckReady, TruckMounting, TruckDone, ClampReady, ClampTurning, ClampDone }

        private const float FlashSeconds = 1.6f;
        private static CellPadlock turning;
        private static TruckMount mounting;
        private static CapsuleAnchor unclamping;
        private static MissionPieceId mountingPiece, shownPiece;
        private static PlayerVitals patient;
        private static Kind flash;
        private static string flashName;
        private static float flashAt = -10f, blend;
        private static Kind shownKind;
        private static RevivePace pace;

        private static Kind toldKind;
        private static int toldSeconds;
        private static string toldName, title = string.Empty, help = string.Empty;

        /// <summary>Hasta dónde llega por abajo, para poner los avisos debajo; 0 si no hay nada.</summary>
        public static float Bottom { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            turning = null;
            mounting = null;
            unclamping = null;
            mountingPiece = shownPiece = MissionPieceId.None;
            patient = told = null;
            flash = toldKind = shownKind = Kind.None;
            flashName = toldName = null;
            flashAt = -10f;
            blend = Bottom = 0f;
            toldSeconds = -1;
            title = help = string.Empty;
            pace = default;
        }

        /// <summary>Este objetivo tiene su propio dibujo: la mira no escribe su aviso.</summary>
        public static bool Covers(NetworkInteractable target) =>
            target is CellPadlock or PlayerRevive || target is TruckMount mount && mount.ActivePiece != MissionPieceId.None || target is CapsuleAnchor { IsReady: true };

        private static PlayerVitals told;
        /// <summary>Se está ofreciendo reanimar a este compañero: su aviso flotante sobra.</summary>
        public static bool Tells(PlayerVitals v) => told == v;

        /// <summary>
        /// Los segundos que faltan de una reanimación. La duración depende de quién la hace y con qué, y no se replica:
        /// se empieza por la normal de ese jugador y se corrige con lo que va avanzando. Nunca vuelve a subir.
        /// </summary>
        internal struct RevivePace
        {
            private ulong who;
            private float since, last, left;
            private bool running;

            public int Seconds(ulong reviver, float progress, float usual, float now)
            {
                if (!running || who != reviver || progress < last - 0.01f) (running, who, since, left) = (true, reviver, now - progress * usual, float.MaxValue);
                last = progress;
                float total = progress > 0.12f ? (now - since) / progress : usual;
                left = Mathf.Min(left, total * (1f - progress));
                return Mathf.Max(1, Mathf.CeilToInt(left - 0.05f));
            }

            public void Stop() => running = false;
        }

        internal static (string Title, string Help) Say(Kind kind, string name, int seconds) => kind switch
        {
            Kind.LockShut => ("Candado blindado", "Te falta su llave"),
            Kind.LockReady => ("Candado de la celda", "Mantén para abrir"),
            Kind.LockTurning => ("Abriendo el candado", $"No sueltes · {seconds} s"),
            Kind.LockOpen => ("Candado abierto", string.Empty),
            Kind.ReviveOffer => ($"Reanimar a {name}", seconds > 0 ? $"Pulsa · le quedan {seconds} s" : "Pulsa para reanimar"),
            Kind.ReviveTaken => ($"Ya están reanimando a {name}", "Vigila mientras tanto"),
            Kind.Reviving => ($"Reanimando a {name}", $"Quédate a su lado · {seconds} s"),
            Kind.Revived => ($"{name} vuelve a estar en pie", string.Empty),
            Kind.BeingRevived => ($"{name} te está reanimando", $"Aguanta · {seconds} s"),
            Kind.GettingUp => ("Te estás levantando", $"Segunda oportunidad · {seconds} s"),
            Kind.TruckReady => name switch
            {
                "manguera" => ("Manguera", "Mantén para montar"),
                "bidón" => ("Bidón de gasolina", "Mantén para echar"),
                "batería" => ("Batería cargada", "Mantén para montar"),
                _ => ("Pieza", "Mantén para montar"),
            },
            Kind.TruckMounting => name switch
            {
                "manguera" => ("Montando la manguera", $"No sueltes · {seconds} s"),
                "bidón" => ("Echando la gasolina", $"No sueltes · {seconds} s"),
                "batería" => ("Montando la batería", $"No sueltes · {seconds} s"),
                _ => ("Montando la pieza", $"No sueltes · {seconds} s"),
            },
            Kind.TruckDone => ("Pieza montada", string.Empty),
            Kind.ClampReady => ("Cápsula anclada", "Mantén para soltarla"),
            Kind.ClampTurning => ("Soltando la cápsula", $"No sueltes · {seconds} s"),
            Kind.ClampDone => ("La llevas tú", string.Empty),
            _ => (string.Empty, string.Empty),
        };

        /// <param name="refused">De 0 a 1: el host acaba de decir que no.</param>
        public static void Draw(NetworkObject local, PlayerInteractor hands, float refused)
        {
            if (Event.current.type != EventType.Repaint) return;
            Bottom = 0f;
            if (local == null || hands == null) return;
            var kind = Find(local, hands, out string name, out float share, out int seconds);
            float now = Time.unscaledTime;
            if (kind == Kind.None && now - flashAt < FlashSeconds) (kind, name, share) = (flash, flashName, 1f);
            blend = Mathf.MoveTowards(kind == shownKind || Family(kind) == Family(shownKind) ? blend : 0f, kind == Kind.None ? 0f : 1f, Time.unscaledDeltaTime * 8f);
            shownKind = kind;
            if (kind == Kind.None) return;
            float alpha = kind == flash && now - flashAt < FlashSeconds ? Mathf.Clamp01((FlashSeconds - (now - flashAt)) / 0.4f) : blend;
            Bottom = Block(Screen.height * 0.5f + HudSkin.S(46f), kind, name, share, seconds, alpha, refused);
        }

        /// <summary>A quien está en el suelo: quién lo atiende y cuánto falta.</summary>
        public static void DrawDowned(PlayerVitals me, float top)
        {
            if (Event.current.type != EventType.Repaint) return;
            int seconds = Left(me);
            Block(top, me.WillRecover ? Kind.GettingUp : Kind.BeingRevived, me.WillRecover ? null : NameOf(me.ReviverId), me.ReviveProgress, seconds, 1f, 0f);
        }

        private static int Family(Kind kind) => kind switch
        {
            Kind.None => 0,
            Kind.LockShut or Kind.LockReady or Kind.LockTurning or Kind.LockOpen or Kind.ClampReady or Kind.ClampTurning or Kind.ClampDone => 1,
            Kind.TruckReady or Kind.TruckMounting or Kind.TruckDone => 3,
            _ => 2,
        };

        private static Kind Find(NetworkObject local, PlayerInteractor hands, out string name, out float share, out int seconds)
        {
            (name, share, seconds) = (null, 0f, 0);
            told = hands.Target is PlayerRevive aimed ? aimed.Vitals : null;
            ulong me = local.OwnerClientId;
            var prey = PreyRegistry.All;
            PlayerVitals mine = null;
            for (int i = 0; i < prey.Count; i++)
                if (prey[i] is PlayerVitals v && v.Life == LifeState.Downed && v.ReviverId == me && v.OwnerClientId != me) mine = v;
            if (mine == null && patient != null)
            {
                if (patient.IsSpawned && !patient.IsDowned) Flash(Kind.Revived, Called(patient));
                patient = null;
                pace.Stop();
            }
            if (mine != null)
            {
                patient = mine;
                (name, share, seconds) = (Called(mine), mine.ReviveProgress, Left(mine));
                return Kind.Reviving;
            }

            if (turning != null)
            {
                if (turning.IsOpen) Flash(Kind.LockOpen, null);
                if (turning.IsOpen || turning.HoldProgressOf(me) <= 0f) turning = null;
            }
            if (hands.Holding is CellPadlock held && held.HoldProgressOf(me) is > 0f and var done)
            {
                turning = held;
                (share, seconds) = (done, Mathf.Max(1, Mathf.CeilToInt(held.HoldSeconds * (1f - done) - 0.05f)));
                return Kind.LockTurning;
            }
            if (mounting != null)
            {
                if (mounting.Repair != null && mounting.Repair.IsMounted(mountingPiece)) Flash(Kind.TruckDone, SurpriseRules.NameOf(mountingPiece));
                if (mounting.HoldProgressOf(me) <= 0f || mounting.Repair == null || mounting.Repair.IsMounted(mountingPiece)) mounting = null;
            }
            if (hands.Holding is TruckMount heldMount && heldMount.HoldProgressOf(me) is > 0f and var pct)
            {
                mounting = heldMount;
                mountingPiece = shownPiece = heldMount.ActivePiece;
                (name, share, seconds) = (SurpriseRules.NameOf(mountingPiece), pct, Mathf.Max(1, Mathf.CeilToInt(heldMount.HoldSeconds * (1f - pct) - 0.05f)));
                return Kind.TruckMounting;
            }
            if (hands.Target is TruckMount mount && mount.ActivePiece != MissionPieceId.None)
            {
                shownPiece = mount.ActivePiece;
                name = SurpriseRules.NameOf(shownPiece);
                return Kind.TruckReady;
            }
            if (unclamping != null && unclamping.HoldProgressOf(me) <= 0f)
            {
                if (TransferMission.IsCarrying(me)) Flash(Kind.ClampDone, null);
                unclamping = null;
            }
            if (hands.Holding is CapsuleAnchor wall && wall.HoldProgressOf(me) is > 0f and var loose)
            {
                unclamping = wall;
                (share, seconds) = (loose, Mathf.Max(1, Mathf.CeilToInt(wall.HoldSeconds * (1f - loose) - 0.05f)));
                return Kind.ClampTurning;
            }
            if (hands.Target is CapsuleAnchor { IsReady: true }) return Kind.ClampReady;
            if (hands.Target is CellPadlock padlock) return padlock.LocalHasKey ? Kind.LockReady : Kind.LockShut;
            if (hands.Target is PlayerRevive revive && revive.Vitals is { } down && down.Life == LifeState.Downed)
            {
                name = Called(down);
                if (down.IsBeingRevived) { share = down.ReviveProgress; return Kind.ReviveTaken; }
                bool bleeds = !down.IsStabilised && down.Settings.BleedOutSeconds > 0f;
                share = bleeds ? Mathf.Clamp01(down.BleedLeft / down.Settings.BleedOutSeconds) : 1f;
                seconds = bleeds ? Mathf.RoundToInt(down.BleedLeft) : 0;
                return Kind.ReviveOffer;
            }
            return Kind.None;
        }

        private static void Flash(Kind kind, string name) => (flash, flashName, flashAt) = (kind, name, Time.unscaledTime);

        private static int Left(PlayerVitals v)
        {
            float usual = v.WillRecover ? v.Settings.SecondWindSeconds : v.Settings.ReviveSeconds * ReviveTimeOf(v.ReviverId);
            return pace.Seconds(v.ReviverId, v.ReviveProgress, usual, Time.time);
        }

        private static PlayerVitals Player(ulong id)
        {
            var prey = PreyRegistry.All;
            for (int i = 0; i < prey.Count; i++) if (prey[i] is PlayerVitals v && v.OwnerClientId == id) return v;
            return null;
        }

        private static float ReviveTimeOf(ulong id) => Player(id) is { } v ? RoleTraits.Of(v.NetworkObject).ReviveTime : 1f;
        private static string NameOf(ulong id) => Called(Player(id));
        private static string Called(PlayerVitals v) => HudNames.Of(v) is { Length: > 0 } name ? name : "Un compañero";

        /// <summary>Emblema, título y línea de ayuda, centrados desde <paramref name="top"/>. Devuelve dónde acaba.</summary>
        internal static float Block(float top, Kind kind, string name, float share, int seconds, float alpha, float refused)
        {
            if (kind != toldKind || seconds != toldSeconds || !ReferenceEquals(name, toldName))
            {
                (toldKind, toldSeconds, toldName) = (kind, seconds, name);
                (title, help) = Say(kind, name, seconds);
            }
            bool shut = kind == Kind.LockShut, life = Family(kind) == 2, truck = Family(kind) == 3;
            bool busy = kind is Kind.LockTurning or Kind.Reviving or Kind.BeingRevived or Kind.GettingUp or Kind.TruckMounting or Kind.ClampTurning;
            bool done = kind is Kind.LockOpen or Kind.ClampDone or Kind.Revived or Kind.TruckDone;
            var tone = kind is Kind.ReviveOffer ? HudSkin.Danger : HudSkin.Accent;
            var ink = shut ? Color.Lerp(HudSkin.TextDim, HudSkin.Danger, refused) : kind is Kind.ReviveOffer ? HudSkin.Danger : busy || done ? HudSkin.Accent : HudSkin.Text;

            float cx = Screen.width * 0.5f, dial = HudSkin.TS(104f), titleH = HudSkin.TS(30f), helpH = help.Length > 0 ? HudSkin.TS(30f) : 0f, gap = HudSkin.S(8f);
            var titleStyle = HudSkin.Label(21f, HudGauge.Of(HudSkin.Text, alpha), TextAnchor.MiddleCenter, HudSkin.Weight.SemiBold);
            float wide = Mathf.Max(HudMeasure.Width(title, titleStyle), dial) + HudSkin.S(220f), tall = dial + gap + titleH + helpH;
            HudSkin.GlowRect(new Rect(cx - wide * 0.5f, top - HudSkin.S(50f), wide, tall + HudSkin.S(100f)), new Color(0f, 0f, 0f, 0.80f * alpha));

            // Franja propia tras las letras: sobre un uniforme claro alumbrado, la sombra sola no bastaba.
            float lines = Mathf.Max(HudMeasure.Width(title, titleStyle), helpH > 0f ? HudMeasure.Width(help, HudSkin.Label(16f, HudSkin.Text, TextAnchor.MiddleCenter, HudSkin.Weight.Medium)) + HudSkin.TS(40f) : 0f) * 1.7f + HudSkin.S(80f);
            var band = new Rect(cx - lines * 0.5f, top + dial + gap * 0.5f, lines, titleH + helpH + gap);
            HudSkin.FadeCenterRect(band, new Color(0f, 0f, 0f, 0.72f * alpha));
            HudSkin.FadeCenterRect(band, new Color(0f, 0f, 0f, 0.50f * alpha));

            float beat = life && !done ? Mathf.Clamp01(HudGauge.Beat(Mathf.Repeat(Time.unscaledTime * (busy ? 1.25f : 1.9f), 1f))) * AccessibilityPreferences.MotionScale : 0f;
            float shake = shut ? Mathf.Sin(Time.unscaledTime * 42f) * refused * HudSkin.S(4f) * AccessibilityPreferences.MotionScale : 0f;
            var icon = life ? ObjectiveIcons.Heart : truck ? ObjectiveIcons.Piece(shownPiece) : kind is Kind.LockOpen or Kind.ClampDone ? ObjectiveIcons.LockOpen : ObjectiveIcons.Lock;
            RoleHud.Dial(new Rect(cx - dial * 0.5f + shake, top, dial, dial), icon, done ? 1f : share, busy || done || kind == Kind.ReviveOffer, HudGauge.Of(ink, alpha), alpha, tone, fit: 0.46f * (1f + 0.14f * beat));

            float y = top + dial + gap;
            HudSkin.Shadowed(new Rect(0f, y, Screen.width, titleH), title, titleStyle);
            y += titleH;
            if (helpH <= 0f) return y;
            var soft = Color.Lerp(HudSkin.TextDim, HudSkin.Text, 0.7f);
            if (kind is Kind.LockReady or Kind.LockTurning or Kind.ReviveOffer or Kind.TruckReady or Kind.TruckMounting or Kind.ClampReady or Kind.ClampTurning)
            {
                float key = HudSkin.TS(28f), hint = InputPromptIcons.MeasureHint(key, help, 16f);
                InputPromptIcons.DrawHint(cx - hint * 0.5f, y + helpH * 0.5f, key, "Interact", help, HudGauge.Of(HudSkin.Accent, alpha), HudGauge.Of(soft, alpha), 16f);
            }
            else HudSkin.Shadowed(new Rect(0f, y, Screen.width, helpH), help, HudSkin.Label(16f, HudGauge.Of(soft, alpha), TextAnchor.MiddleCenter, HudSkin.Weight.Medium));
            return y + helpH;
        }
    }
}
