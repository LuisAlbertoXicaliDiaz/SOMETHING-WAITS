using SomethingWaits.Players;
using SomethingWaits.World;
using Unity.Netcode;
using UnityEngine;

namespace SomethingWaits.UI
{
    /// <summary>
    /// Estado vital, derribo, reanimación, compañeros caídos, espectador y viñeta de peligro.
    /// Estética orgánica sin cajas de código; los avisos de peligro nunca se ocultan.
    /// No nombra a la criatura: su identidad es desconocida (D-07).
    /// </summary>
    internal static class VitalsHud
    {
        private static Texture2D vignette;
        private static float threat;
        private static readonly RaycastHit[] sightHits = new RaycastHit[8];
        private const float NameplateFull = 10f, NameplateMax = 18f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            vignette = null;
            threat = phase = 0f;
            toldDowns = toldLeft = -1;
            fade.Reset(1f);
            markers.Clear();
            (hintKind, hintSeconds, watchedName, watching) = (-1, -1, null, null);
        }

        public static void Draw(NetworkObject local, bool crouched)
        {
            if (local == null || !local.TryGetComponent(out PlayerVitals me)) return;
            if (Event.current.type == EventType.Repaint) threat = Mathf.MoveTowards(threat, ThreatSense.Level, Time.unscaledDeltaTime * 0.7f);
            if (me.IsDead)
            {
                DrawSpectator(local.GetComponent<PlayerSpectator>());
                return;
            }
            if (me.IsDowned) Vignette(new Color(0.24f, 0.01f, 0.01f, 0.90f));
            else if (threat > 0.02f) Vignette(new Color(0.03f, 0f, 0f, threat * (0.60f + 0.10f * Mathf.Sin(Time.unscaledTime * 6.5f))));

            var rig = local.GetComponent<PlayerCameraRig>();
            var cam = rig != null ? rig.PlayerCamera : null;
            if (cam != null)
            {
                bool repaint = Event.current.type == EventType.Repaint;
                bool localHidden = HidingSpot.Of(local.OwnerClientId) != null;
                var myRole = repaint && !localHidden && !me.IsDowned && RoleTraits.Enabled
                    ? local.GetComponent<SomethingWaits.Roles.PlayerRole>() : null;
                bool roleCall = myRole != null && myRole.Settings != null && SomethingWaits.Roles.PlayerRole.TeamCall;
                float commRadius = myRole != null && myRole.Settings != null && myRole.Look == PlayerLook.Comunicador
                    ? myRole.Settings.SenseTeamRadius : 0f;

                var prey = PreyRegistry.All; // por índice: recorrerla como interfaz reserva memoria
                for (int i = 0; i < prey.Count; i++)
                {
                    var other = prey[i];
                    if (other is not PlayerVitals v || v == me) continue;
                    if (v.Life == LifeState.Downed)
                    {
                        Marker(cam, v);
                        if (v.ReviverId == local.OwnerClientId) Progress("REANIMANDO", v.ReviveProgress);
                    }
                    else if (repaint && v.Life == LifeState.Standing)
                    {
                        Nameplate(cam, local, v, roleCall, commRadius);
                    }
                }
            }

            if (!me.IsDowned)
            {
                if (local.TryGetComponent(out PlayerInteractor hands) && hands.Holding is { } holding && holding.HoldProgressOf(local.OwnerClientId) is > 0f and var done)
                    Progress(holding.HoldTitle, done);
                DrawVitalStatus(me, crouched);
                return;
            }

            DrawDownedOverlay(me);
        }

        private static HudAutoFade fade;
        private static float phase;
        private static int toldDowns = -1, toldLeft = -1;
        private static string title = string.Empty, holds = string.Empty;

        /// <summary>Cómo estás y cuántas caídas aguantas: lo que hay que saber antes de arriesgarse.</summary>
        internal static (string Title, string Holds) Describe(int downs, int left)
        {
            return (left == 0 ? "Última oportunidad" : downs == 0 ? "Sin heridas" : "Con heridas",
                left == 0 ? "La próxima caída es la última" : $"Aguantas {left} {(left == 1 ? "caída" : "caídas")}{(downs > 0 ? " más" : string.Empty)}");
        }

        /// <summary>
        /// Caídas de las que aún se puede volver. En solitario solo levanta la segunda oportunidad, una vez;
        /// y si los demás han muerto, ya no queda quien reanime.
        /// </summary>
        internal static int FallsLeft(int downs, int recoverable, int mates, int matesAlive, bool secondWind)
        {
            if (matesAlive > 0) return Mathf.Max(0, recoverable - downs);
            return mates == 0 && secondWind && downs == 0 ? Mathf.Min(1, recoverable) : 0;
        }

        private static int FallsLeft(PlayerVitals me)
        {
            int mates = 0, alive = 0;
            var all = SomethingWaits.Roles.PlayerRole.All;
            for (int i = 0; i < all.Count; i++)
            {
                var role = all[i];
                if (role.Vitals == null || role.Vitals == me) continue;
                mates++;
                if (!role.Vitals.IsDead) alive++;
            }
            return FallsLeft(me.Downs, me.Settings.RecoverableDowns, mates, alive, me.Settings.SecondWindSeconds > 0f);
        }

        /// <summary>Esquina inferior izquierda, espejo de la linterna: las marcas del emblema son las vidas que quedan, y el pulso se acelera con las heridas y el miedo.</summary>
        private static void DrawVitalStatus(PlayerVitals me, bool crouched)
        {
            int left = FallsLeft(me);
            bool last = left == 0, hurt = me.Downs > 0;
            if (me.Downs != toldDowns || left != toldLeft)
            {
                if (toldDowns >= 0) fade.Wake(Time.unscaledTime, 8f);
                (toldDowns, toldLeft) = (me.Downs, left);
                (title, holds) = Describe(toldDowns, left);
            }
            float alpha = fade.Alpha;
            if (Event.current.type == EventType.Repaint)
            {
                alpha = fade.Tick(Time.unscaledTime, Time.unscaledDeltaTime, urgent: hurt || last, restAlpha: HudSkin.CornerRest);
                phase = Mathf.Repeat(phase + Time.unscaledDeltaTime * ((last ? 118f : hurt ? 92f : 64f) + 46f * threat) / 60f, 1000f);
            }
            float dial = HudGauge.Dial, x = HudGauge.Margin, h = HudGauge.Head, y = Screen.height - HudGauge.Margin - h;
            var area = new Rect(x, y, HudGauge.Full, h);
            HudSkin.CornerShadeLeft(area, alpha);
            var tone = last ? HudSkin.Danger : HudSkin.Accent;
            var ink = last ? HudSkin.Danger : hurt ? HudSkin.Accent : HudSkin.Text;
            if (last) HudSkin.GlowRect(new Rect(x - HudSkin.S(30f), y - HudSkin.S(22f), area.width, h + HudSkin.S(44f)), HudGauge.Of(HudSkin.Danger, 0.20f * alpha));

            float beat = Mathf.Clamp01(HudGauge.Beat(phase + 0.05f));
            RoleHud.Dial(new Rect(x, y + (h - dial) * 0.5f, dial, dial), ObjectiveIcons.Heart, (left + 1f) / (left + 1f + me.Downs), hurt || last, HudGauge.Of(ink, alpha * (0.72f + 0.28f * beat)), alpha, tone);

            float tx = x + dial + HudGauge.Gap, w = HudGauge.Width, trace = HudSkin.S(96f);
            var name = HudSkin.Label(16f, HudGauge.Of(ink, alpha), TextAnchor.MiddleLeft, HudSkin.Weight.SemiBold);
            float nameW = HudMeasure.Width(title, name) + HudSkin.S(14f);
            HudSkin.Shadowed(new Rect(tx, y, w, h * 0.5f), title, name);
            trace = Mathf.Min(trace, w - nameW);
            if (trace > HudSkin.S(30f)) HudGauge.Pulse(new Rect(tx + nameW, y, trace, h * 0.5f), phase, 1.6f, tone, alpha);
            HudSkin.Shadowed(new Rect(tx, y + h * 0.52f, w, h * 0.48f), holds, HudSkin.Label(14f, HudGauge.Of(last ? HudSkin.Text : HudSkin.TextDim, alpha), TextAnchor.MiddleLeft, HudSkin.Weight.Medium));

            if (!crouched) return;
            float icon = HudSkin.TS(24f), cy = y - HudSkin.S(26f) - icon * 0.5f;
            var dim = Color.Lerp(HudSkin.TextDim, HudSkin.Text, 0.35f);
            InputPromptIcons.DrawTexture(new Rect(x + (dial - icon) * 0.5f, cy - icon * 0.5f, icon, icon), ProceduralUiIcons.Crouch, dim);
            HudSkin.Shadowed(new Rect(tx, cy - icon * 0.5f, w, icon), "En cuclillas", HudSkin.Label(14f, dim, TextAnchor.MiddleLeft, HudSkin.Weight.Medium));
        }

        private static void DrawDownedOverlay(PlayerVitals me)
        {
            float w = Mathf.Min(Screen.width * 0.86f, HudSkin.TS(560f));
            float h = HudSkin.TS(me.IsLastChance && !me.WillRecover ? 156f : 128f);
            float y = Screen.height * 0.26f;
            var area = new Rect((Screen.width - w) * 0.5f, y, w, h);
            HudSkin.GlowRect(new Rect(area.x - HudSkin.S(40f), area.y - HudSkin.S(20f), area.width + HudSkin.S(80f), area.height + HudSkin.S(40f)), new Color(HudSkin.Danger.r, HudSkin.Danger.g, HudSkin.Danger.b, 0.16f));
            HudSkin.SoftStrip(area, 0.88f, danger: true, underline: true);

            HudSkin.Shadowed(new Rect(area.x, area.y + HudSkin.TS(10f), area.width, HudSkin.TS(46f)),
                "DERRIBADO", HudSkin.Label(36f, HudSkin.Danger, TextAnchor.MiddleCenter, HudSkin.Weight.Display));

            string hint = DownedHint(me);
            HudSkin.Shadowed(new Rect(area.x + HudSkin.S(20f), area.y + HudSkin.TS(58f), area.width - HudSkin.S(40f), HudSkin.TS(28f)),
                hint, HudSkin.Label(15f, HudSkin.Text, TextAnchor.MiddleCenter, HudSkin.Weight.Medium));

            if (me.IsBeingRevived)
            {
                Progress(null, me.ReviveProgress);
            }
            else if (!me.WillRecover && me.Settings != null && me.Settings.BleedOutSeconds > 0f)
            {
                float bw = HudSkin.S(320f), left = Mathf.Clamp01(me.BleedLeft / me.Settings.BleedOutSeconds);
                HudGauge.TickBar(new Rect((Screen.width - bw) * 0.5f, area.y + HudSkin.TS(94f), bw, HudSkin.S(9f)), left, HudSkin.Danger, 1f);
            }

            if (me.IsLastChance && !me.WillRecover)
            {
                HudSkin.Shadowed(new Rect(area.x, area.y + HudSkin.TS(112f), area.width, HudSkin.TS(26f)),
                    "Si vuelven a capturarte, morirás", HudSkin.Label(14f, HudSkin.Danger, TextAnchor.MiddleCenter, HudSkin.Weight.SemiBold));
            }
        }

        private static int hintKind = -1, hintSeconds = -1;
        private static string hintText;

        private static string DownedHint(PlayerVitals me)
        {
            int kind = me.WillRecover ? 0 : me.IsBeingRevived ? 1 : me.IsStabilised ? 2 : 3;
            int seconds = kind == 2 ? Mathf.RoundToInt(me.StabilisedSeconds) : kind == 3 ? Mathf.RoundToInt(me.BleedLeft) : 0;
            if (kind == hintKind && seconds == hintSeconds) return hintText;
            (hintKind, hintSeconds) = (kind, seconds);
            return hintText = kind switch
            {
                0 => "Segunda oportunidad: te estás levantando.",
                1 => "Te están reanimando",
                2 => $"Te mantienen con vida: no te desangras durante {seconds} s",
                _ => $"Arrástrate y espera ayuda · {seconds} s",
            };
        }

        private static string watchedName, watching;

        private static void DrawSpectator(PlayerSpectator spectator)
        {
            var watched = spectator != null ? spectator.Watching : null;
            if (spectator == null || watched == null || !watched.IsSpawned)
            {
                Vignette(new Color(0.12f, 0f, 0f, 0.96f));
                float w = Mathf.Min(Screen.width * 0.85f, HudSkin.TS(460f)), h = HudSkin.TS(84f);
                var box = new Rect((Screen.width - w) * 0.5f, Screen.height * 0.36f, w, h);
                HudSkin.GlowRect(new Rect(box.x - HudSkin.S(40f), box.y - HudSkin.S(20f), box.width + HudSkin.S(80f), box.height + HudSkin.S(40f)), new Color(HudSkin.Danger.r, HudSkin.Danger.g, HudSkin.Danger.b, 0.22f));
                HudSkin.Shadowed(box, "HAS MUERTO", HudSkin.Label(44f, HudSkin.Danger, TextAnchor.MiddleCenter, HudSkin.Weight.Display));
                return;
            }

            Vignette(new Color(0f, 0f, 0f, 0.55f));
            string name = HudNames.Of(watched);
            if (string.IsNullOrEmpty(name)) name = "Compañero";
            if (!ReferenceEquals(name, watchedName)) (watchedName, watching) = (name, $"OBSERVANDO A {name.ToUpperInvariant()}");

            float pw = Mathf.Min(Screen.width * 0.82f, HudSkin.TS(460f)), ph = HudSkin.TS(76f);
            var area = new Rect((Screen.width - pw) * 0.5f, Screen.height - ph - HudSkin.S(34f), pw, ph);
            HudSkin.SoftStrip(area, 0.84f, danger: false, underline: false);

            HudSkin.Shadowed(new Rect(area.x + HudSkin.S(16f), area.y + HudSkin.S(8f), area.width - HudSkin.S(32f), HudSkin.TS(26f)),
                watching, HudSkin.Label(16f, HudSkin.Text, TextAnchor.MiddleCenter, HudSkin.Weight.SemiBold));

            float iconS = HudSkin.S(32f);
            float cy = area.y + HudSkin.TS(52f);
            var hintStyle = HudSkin.Label(14f, HudSkin.TextDim, TextAnchor.MiddleLeft, HudSkin.Weight.Medium);
            string label = "Cambiar de compañero";
            float labelW = HudMeasure.Width(label, hintStyle);
            float totalW = iconS + HudSkin.S(4f) + iconS + HudSkin.S(10f) + labelW;
            float sx = area.center.x - totalW * 0.5f;
            InputPromptIcons.Draw(new Rect(sx, cy - iconS * 0.5f, iconS, iconS), "SpectatorPrevious", HudSkin.Accent);
            InputPromptIcons.Draw(new Rect(sx + iconS + HudSkin.S(4f), cy - iconS * 0.5f, iconS, iconS), "SpectatorNext", HudSkin.Accent);
            HudSkin.Shadowed(new Rect(sx + iconS * 2f + HudSkin.S(14f), cy - HudSkin.TS(11f), labelW + 4f, HudSkin.TS(22f)), label, hintStyle);
        }

        private static readonly System.Collections.Generic.Dictionary<PlayerVitals, (string Name, int State, int Metres, string Text)> markers = new();

        private static void Marker(Camera cam, PlayerVitals v)
        {
            Vector3 s = cam.WorldToScreenPoint(v.transform.position + Vector3.up * 0.9f);
            float margin = HudSkin.S(84f);
            if (s.z <= 0f) s = new Vector3(Screen.width - s.x, 0f, 1f);
            float x = Mathf.Clamp(s.x, margin, Screen.width - margin);
            float y = Mathf.Clamp(Screen.height - s.y, margin, Screen.height - HudSkin.S(220f));
            if (SomethingWaits.Roles.PlayerRole.TeamCall) y = Mathf.Max(margin, y - HudSkin.S(58f)); // encima de su silueta
            float distance = Vector3.Distance(cam.transform.position, v.transform.position);
            float pulse = 0.65f + 0.35f * Mathf.Sin(Time.unscaledTime * 5f);

            var c = HudSkin.Danger;
            float iconS = HudSkin.S(22f);
            InputPromptIcons.DrawTexture(new Rect(x - iconS * 0.5f, y - iconS * 0.5f, iconS, iconS), ProceduralUiIcons.Warning, new Color(c.r, c.g, c.b, pulse));

            string name = HudNames.Of(v) ?? "Compañero";
            int state = v.IsBeingRevived ? -2 : v.IsStabilised ? -1 : Mathf.RoundToInt(v.BleedLeft), metres = Mathf.RoundToInt(distance);
            if (!markers.TryGetValue(v, out var told) || told.State != state || told.Metres != metres || !ReferenceEquals(told.Name, name))
                markers[v] = told = (name, state, metres, $"{name} · {(state == -2 ? "reanimándose" : state == -1 ? "estable" : $"{state} s")} · {metres} m");
            string text = told.Text;
            HudSkin.Shadowed(new Rect(x - HudSkin.S(160f), y + HudSkin.S(14f), HudSkin.S(320f), HudSkin.S(22f)),
                text, HudSkin.Label(14f, c, TextAnchor.MiddleCenter, HudSkin.Weight.SemiBold));
        }

        /// <summary>Nombre sobre la cabeza de los compañeros visibles, sin atravesar paredes ni duplicar el aviso de la Comunicadora.</summary>
        private static void Nameplate(Camera cam, NetworkObject local, PlayerVitals v, bool roleCall, float commRadius)
        {
            if (roleCall || HidingSpot.Of(v.OwnerClientId) != null) return;
            bool crouching = v.TryGetComponent(out PlayerMotor m) && m.IsCrouching;
            Vector3 eye = cam.transform.position;
            Vector3 head = v.transform.position + Vector3.up * (crouching ? 1.45f : 2.02f);
            float dist = Vector3.Distance(eye, head);
            if (dist < 0.25f || dist > NameplateMax || (commRadius > 0f && dist <= commRadius)) return;

            Vector3 s = cam.WorldToScreenPoint(head);
            if (s.z <= 0f || s.x < 0f || s.x > Screen.width || s.y < 0f || s.y > Screen.height) return;

            Vector3 aim = v.transform.position + Vector3.up * (crouching ? 1.05f : 1.55f);
            Vector3 dir = aim - eye;
            float len = dir.magnitude;
            if (len > 0.05f)
            {
                int hits = Physics.RaycastNonAlloc(eye, dir / len, sightHits, len, ~0, QueryTriggerInteraction.Ignore);
                for (int i = 0; i < hits; i++)
                {
                    var t = sightHits[i].transform;
                    if (t != null && !t.IsChildOf(local.transform) && !t.IsChildOf(v.transform)) return;
                }
            }

            string name = HudNames.Of(v);
            if (string.IsNullOrEmpty(name)) name = "Compañero";
            float alpha = (1f - Mathf.InverseLerp(NameplateFull, NameplateMax, dist)) * 0.92f;
            var color = new Color(HudSkin.Text.r, HudSkin.Text.g, HudSkin.Text.b, alpha);
            HudSkin.Shadowed(new Rect(s.x - HudSkin.S(140f), Screen.height - s.y - HudSkin.TS(22f), HudSkin.S(280f), HudSkin.TS(22f)),
                name, HudSkin.Label(13.5f, color, TextAnchor.MiddleCenter, HudSkin.Weight.SemiBold));
        }

        private static void Progress(string title, float value)
        {
            float w = HudSkin.S(300f), h = HudSkin.S(10f), y = Screen.height * 0.64f;
            var r = new Rect((Screen.width - w) * 0.5f, y, w, h);
            if (title != null)
                HudSkin.Shadowed(new Rect(0, y - HudSkin.S(28f), Screen.width, HudSkin.S(22f)), title, HudSkin.Label(14f, HudSkin.Accent, TextAnchor.MiddleCenter, HudSkin.Weight.SemiBold));
            HudSkin.FadeCenterRect(new Rect(r.x - HudSkin.S(40f), r.y - HudSkin.S(10f), r.width + HudSkin.S(80f), r.height + HudSkin.S(20f)), new Color(0f, 0f, 0f, 0.6f));
            HudGauge.TickBar(r, value, HudSkin.Accent, 1f);
        }

        private static void Vignette(Color color)
        {
            if (vignette == null)
            {
                const int n = 128;
                vignette = new Texture2D(n, n, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp };
                for (int y = 0; y < n; y++)
                    for (int x = 0; x < n; x++)
                    {
                        float d = new Vector2((x + 0.5f) / n * 2f - 1f, (y + 0.5f) / n * 2f - 1f).magnitude;
                        vignette.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.SmoothStep(0f, 1f, (d - 0.45f) / 0.95f)));
                    }
                vignette.Apply(false);
            }
            var old = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), vignette);
            GUI.color = old;
        }
    }
}
