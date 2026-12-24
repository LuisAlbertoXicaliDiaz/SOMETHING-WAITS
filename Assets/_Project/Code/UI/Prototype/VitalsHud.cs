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

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            vignette = null;
            threat = 0f;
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
                foreach (var other in PreyRegistry.All)
                {
                    if (other is not PlayerVitals v || v == me || v.Life != LifeState.Downed) continue;
                    Marker(cam, v);
                    if (v.ReviverId == local.OwnerClientId) Progress("REANIMANDO", v.ReviveProgress);
                }
            }

            if (!me.IsDowned)
            {
                DrawVitalStatus(me, crouched);
                return;
            }

            DrawDownedOverlay(me);
        }

        /// <summary>Esquina inferior izquierda sin cajas rígidas: caídas (peligro permanente) y postura agachada.</summary>
        private static void DrawVitalStatus(PlayerVitals me, bool crouched)
        {
            float m = HudSkin.S(32f);
            float y = Screen.height - m - HudSkin.S(46f);

            if (me.Downs > 0)
            {
                bool last = me.IsLastChance;
                float pw = HudSkin.TS(last ? 280f : 200f), ph = HudSkin.TS(46f);
                var area = new Rect(m - HudSkin.S(8f), y, pw, ph);
                if (last) HudSkin.GlowRect(new Rect(area.x - HudSkin.S(24f), area.y - HudSkin.S(16f), area.width, area.height + HudSkin.S(32f)), new Color(HudSkin.Danger.r, HudSkin.Danger.g, HudSkin.Danger.b, 0.22f));
                HudSkin.FadeRect(area, new Color(0.012f, 0.015f, 0.017f, 0.72f));

                int total = Mathf.Max(1, me.Settings.RecoverableDowns);
                float pipW = HudSkin.S(18f), pipH = HudSkin.S(4f), pipGap = HudSkin.S(5f);
                for (int i = 0; i < total; i++)
                {
                    bool used = i < me.Downs;
                    var pipColor = used ? HudSkin.Danger : new Color(HudSkin.TextDim.r, HudSkin.TextDim.g, HudSkin.TextDim.b, 0.25f);
                    HudSkin.Rect(new Rect(m + i * (pipW + pipGap), y + HudSkin.S(8f), pipW, pipH), pipColor);
                }

                string label = last ? "ÚLTIMA OPORTUNIDAD" : "HERIDO";
                var color = last ? HudSkin.Danger : HudSkin.Accent;
                HudSkin.Shadowed(new Rect(m, y + HudSkin.S(16f), pw - HudSkin.S(12f), HudSkin.TS(24f)),
                    label, HudSkin.Label(14f, color, TextAnchor.MiddleLeft, HudSkin.Weight.SemiBold));
                y -= ph + HudSkin.S(8f);
            }

            if (crouched)
            {
                float iconS = HudSkin.S(22f);
                float cy = y + HudSkin.S(26f);
                float crouchW = HudSkin.TS(156f);
                HudSkin.FadeRect(new Rect(m - HudSkin.S(10f), cy - HudSkin.TS(15f), crouchW, HudSkin.TS(30f)), new Color(0.010f, 0.012f, 0.014f, 0.56f));
                InputPromptIcons.DrawTexture(new Rect(m, cy - iconS * 0.5f, iconS, iconS), ProceduralUiIcons.Crouch, HudSkin.TextDim);
                HudSkin.Shadowed(new Rect(m + iconS + HudSkin.S(8f), cy - HudSkin.TS(11f), crouchW - iconS, HudSkin.TS(22f)),
                    "AGACHADO", HudSkin.Label(13f, HudSkin.TextDim, TextAnchor.MiddleLeft, HudSkin.Weight.Medium));
            }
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

            string hint = me.WillRecover
                ? "Segunda oportunidad: te estás levantando. No habrá otra."
                : me.IsBeingRevived
                    ? "Te están reanimando"
                    : me.IsStabilised
                        ? $"Te mantienen con vida: no te desangras durante {me.StabilisedSeconds:0} s"
                        : $"Arrástrate y espera ayuda · {me.BleedLeft:0} s";
            HudSkin.Shadowed(new Rect(area.x + HudSkin.S(20f), area.y + HudSkin.TS(58f), area.width - HudSkin.S(40f), HudSkin.TS(28f)),
                hint, HudSkin.Label(15f, HudSkin.Text, TextAnchor.MiddleCenter, HudSkin.Weight.Medium));

            if (me.IsBeingRevived)
            {
                Progress(null, me.ReviveProgress);
            }
            else if (!me.WillRecover && me.Settings != null && me.Settings.BleedOutSeconds > 0f)
            {
                float bw = HudSkin.S(320f), left = Mathf.Clamp01(me.BleedLeft / me.Settings.BleedOutSeconds);
                var bar = new Rect((Screen.width - bw) * 0.5f, area.y + HudSkin.TS(96f), bw, HudSkin.S(4f));
                HudSkin.Rect(bar, new Color(1f, 1f, 1f, 0.12f));
                HudSkin.Rect(new Rect(bar.x, bar.y, bar.width * left, bar.height), HudSkin.Danger);
            }

            if (me.IsLastChance && !me.WillRecover)
            {
                HudSkin.Shadowed(new Rect(area.x, area.y + HudSkin.TS(112f), area.width, HudSkin.TS(26f)),
                    "Si vuelven a capturarte, morirás", HudSkin.Label(14f, HudSkin.Danger, TextAnchor.MiddleCenter, HudSkin.Weight.SemiBold));
            }
        }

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
            var identity = watched.GetComponent<PlayerIdentity>();
            string watchedName = identity != null && !string.IsNullOrEmpty(identity.DisplayName) ? identity.DisplayName : "Compañero";

            float pw = Mathf.Min(Screen.width * 0.82f, HudSkin.TS(460f)), ph = HudSkin.TS(76f);
            var area = new Rect((Screen.width - pw) * 0.5f, Screen.height - ph - HudSkin.S(34f), pw, ph);
            HudSkin.SoftStrip(area, 0.84f, danger: false, underline: false);

            HudSkin.Shadowed(new Rect(area.x + HudSkin.S(16f), area.y + HudSkin.S(8f), area.width - HudSkin.S(32f), HudSkin.TS(26f)),
                $"OBSERVANDO A {watchedName.ToUpperInvariant()}", HudSkin.Label(16f, HudSkin.Text, TextAnchor.MiddleCenter, HudSkin.Weight.SemiBold));

            float iconS = HudSkin.S(32f);
            float cy = area.y + HudSkin.TS(52f);
            var hintStyle = HudSkin.Label(14f, HudSkin.TextDim, TextAnchor.MiddleLeft, HudSkin.Weight.Medium);
            string label = "Cambiar de compañero";
            float labelW = HudSkin.MeasureWidth(label, hintStyle);
            float totalW = iconS + HudSkin.S(4f) + iconS + HudSkin.S(10f) + labelW;
            float sx = area.center.x - totalW * 0.5f;
            InputPromptIcons.Draw(new Rect(sx, cy - iconS * 0.5f, iconS, iconS), "SpectatorPrevious", HudSkin.Accent);
            InputPromptIcons.Draw(new Rect(sx + iconS + HudSkin.S(4f), cy - iconS * 0.5f, iconS, iconS), "SpectatorNext", HudSkin.Accent);
            HudSkin.Shadowed(new Rect(sx + iconS * 2f + HudSkin.S(14f), cy - HudSkin.TS(11f), labelW + 4f, HudSkin.TS(22f)), label, hintStyle);
        }

        private static void Marker(Camera cam, PlayerVitals v)
        {
            Vector3 s = cam.WorldToScreenPoint(v.transform.position + Vector3.up * 0.9f);
            float margin = HudSkin.S(84f);
            if (s.z <= 0f) s = new Vector3(Screen.width - s.x, 0f, 1f);
            float x = Mathf.Clamp(s.x, margin, Screen.width - margin);
            float y = Mathf.Clamp(Screen.height - s.y, margin, Screen.height - HudSkin.S(220f));
            float distance = Vector3.Distance(cam.transform.position, v.transform.position);
            float pulse = 0.65f + 0.35f * Mathf.Sin(Time.unscaledTime * 5f);

            var c = HudSkin.Danger;
            float iconS = HudSkin.S(22f);
            InputPromptIcons.DrawTexture(new Rect(x - iconS * 0.5f, y - iconS * 0.5f, iconS, iconS), ProceduralUiIcons.Warning, new Color(c.r, c.g, c.b, pulse));

            var identity = v.GetComponent<PlayerIdentity>();
            string name = identity != null ? identity.DisplayName : "Compañero";
            string text = $"{name} · {(v.IsBeingRevived ? "reanimándose" : v.IsStabilised ? "estable" : $"{v.BleedLeft:0} s")} · {distance:0} m";
            HudSkin.Shadowed(new Rect(x - HudSkin.S(160f), y + HudSkin.S(14f), HudSkin.S(320f), HudSkin.S(22f)),
                text, HudSkin.Label(14f, c, TextAnchor.MiddleCenter, HudSkin.Weight.SemiBold));
        }

        private static void Progress(string title, float value)
        {
            float w = HudSkin.S(300f), h = HudSkin.S(6f), y = Screen.height * 0.64f;
            var r = new Rect((Screen.width - w) * 0.5f, y, w, h);
            if (title != null)
                HudSkin.Shadowed(new Rect(0, y - HudSkin.S(28f), Screen.width, HudSkin.S(22f)), title, HudSkin.Label(14f, HudSkin.Accent, TextAnchor.MiddleCenter, HudSkin.Weight.SemiBold));
            HudSkin.Rect(r, new Color(0f, 0f, 0f, 0.65f));
            HudSkin.Rect(new Rect(r.x, r.y, r.width * Mathf.Clamp01(value), r.height), HudSkin.Accent);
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
