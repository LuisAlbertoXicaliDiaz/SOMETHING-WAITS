using SomethingWaits.Players;
using SomethingWaits.World;
using Unity.Netcode;
using UnityEngine;

namespace SomethingWaits.UI
{
    /// <summary>
    /// Aviso de derribo, progreso de reanimación, compañeros caídos y viñeta de peligro (provisional, IMGUI).
    /// No nombra a la criatura: su identidad es desconocida (D-07).
    /// </summary>
    internal static class VitalsHud
    {
        private static Texture2D vignette;
        private static float threat;

        public static void Draw(NetworkObject local)
        {
            if (local == null || !local.TryGetComponent(out PlayerVitals me)) return;
            if (Event.current.type == EventType.Repaint) threat = Mathf.MoveTowards(threat, ThreatSense.Level, Time.unscaledDeltaTime * 0.7f);
            if (me.IsDead)
            {
                DrawSpectator(local.GetComponent<PlayerSpectator>());
                return;
            }
            if (me.IsDowned) Vignette(new Color(0.22f, 0f, 0f, 0.92f));
            else if (threat > 0.02f) Vignette(new Color(0.02f, 0f, 0f, threat * (0.62f + 0.12f * Mathf.Sin(Time.unscaledTime * 7f))));

            var cam = local.GetComponent<PlayerCameraRig>().PlayerCamera;
            foreach (var other in PreyRegistry.All)
            {
                if (other is not PlayerVitals v || v == me || v.Life != LifeState.Downed) continue;
                Marker(cam, v);
                if (v.ReviverId == local.OwnerClientId) Progress("Reanimando", v.ReviveProgress);
            }
            if (!me.IsDowned)
            {
                DrawDowns(me);
                return;
            }
            float y = Screen.height * 0.30f;
            HudSkin.Shadowed(new Rect(0, y, Screen.width, HudSkin.S(50)), "DERRIBADO", HudSkin.Label(36, HudSkin.Danger, TextAnchor.MiddleCenter, bold: true));
            string hint = me.WillRecover ? "Segunda oportunidad: te estás levantando. No habrá otra" : me.IsBeingRevived ? "Te están reanimando" : $"Arrástrate y espera a un compañero · {me.BleedLeft:0} s";
            HudSkin.Shadowed(new Rect(0, y + HudSkin.S(52), Screen.width, HudSkin.S(30)), hint, HudSkin.Label(18, HudSkin.Text, TextAnchor.MiddleCenter));
            if (me.IsBeingRevived) Progress(null, me.ReviveProgress);
            else if (!me.WillRecover && me.Settings.BleedOutSeconds > 0f)
            {
                float w = HudSkin.S(280), left = Mathf.Clamp01(me.BleedLeft / me.Settings.BleedOutSeconds);
                var r = new Rect((Screen.width - w) * 0.5f, y + HudSkin.S(92), w, HudSkin.S(3));
                HudSkin.Rect(r, new Color(0f, 0f, 0f, 0.5f));
                HudSkin.Rect(new Rect(r.x, r.y, r.width * left, r.height), HudSkin.Danger);
            }
            if (me.IsLastChance && !me.WillRecover)
                HudSkin.Shadowed(new Rect(0, y + HudSkin.S(102), Screen.width, HudSkin.S(24)), "Si vuelven a capturarte, morirás", HudSkin.Label(14, HudSkin.Danger, TextAnchor.MiddleCenter));
        }

        /// <summary>Caídas gastadas: discreto, abajo a la izquierda, y solo si ya hay alguna.</summary>
        private static void DrawDowns(PlayerVitals me)
        {
            if (me.Downs == 0) return;
            float s = HudSkin.S(9), x = HudSkin.S(24), y = Screen.height - HudSkin.S(34);
            for (int i = 0; i < me.Settings.RecoverableDowns; i++)
                HudSkin.Rect(new Rect(x + i * HudSkin.S(16), y, s, s), i < me.Downs ? HudSkin.Danger : new Color(1f, 1f, 1f, 0.22f));
            HudSkin.Shadowed(new Rect(x + me.Settings.RecoverableDowns * HudSkin.S(16) + HudSkin.S(4), y - HudSkin.S(7), HudSkin.S(300), HudSkin.S(22)),
                me.IsLastChance ? "La próxima es la última" : "Herido", HudSkin.Label(13, me.IsLastChance ? HudSkin.Danger : HudSkin.TextDim));
        }

        private static void DrawSpectator(PlayerSpectator spectator)
        {
            float y = Screen.height - HudSkin.S(96);
            if (spectator == null || !spectator.IsSpectating)
            {
                Vignette(new Color(0.10f, 0f, 0f, 0.97f));
                HudSkin.Shadowed(new Rect(0, Screen.height * 0.36f, Screen.width, HudSkin.S(50)), "HAS MUERTO", HudSkin.Label(38, HudSkin.Danger, TextAnchor.MiddleCenter, bold: true));
                return;
            }
            Vignette(new Color(0f, 0f, 0f, 0.6f));
            HudSkin.Shadowed(new Rect(0, y, Screen.width, HudSkin.S(28)), $"Observas a {spectator.Watching.GetComponent<PlayerIdentity>().DisplayName}", HudSkin.Label(19, HudSkin.Text, TextAnchor.MiddleCenter));
            string previous = ControlInput.IsGamepad ? ControlInput.Button("SpectatorPrevious") : "Clic izquierdo";
            string next = ControlInput.IsGamepad ? ControlInput.Button("SpectatorNext") : "Clic derecho";
            HudSkin.Shadowed(new Rect(0, y + HudSkin.S(28), Screen.width, HudSkin.S(22)), $"{previous} / {next}: cambiar de compañero", HudSkin.Label(13, HudSkin.TextDim, TextAnchor.MiddleCenter));
        }

        private static void Marker(Camera cam, PlayerVitals v)
        {
            Vector3 s = cam.WorldToScreenPoint(v.transform.position + Vector3.up * 0.9f);
            float margin = HudSkin.S(70);
            if (s.z <= 0f) s = new Vector3(Screen.width - s.x, 0f, 1f); // detrás: borde inferior
            float x = Mathf.Clamp(s.x, margin, Screen.width - margin), y = Mathf.Clamp(Screen.height - s.y, margin, Screen.height - HudSkin.S(210));
            float distance = Vector3.Distance(cam.transform.position, v.transform.position);
            float d = HudSkin.S(10), pulse = 0.65f + 0.35f * Mathf.Sin(Time.unscaledTime * 5f);
            var c = HudSkin.Danger;
            HudSkin.Rect(new Rect(x - d * 0.5f, y - d * 0.5f, d, d), new Color(c.r, c.g, c.b, pulse));
            HudSkin.Shadowed(new Rect(x - HudSkin.S(150), y + HudSkin.S(8), HudSkin.S(300), HudSkin.S(22)),
                $"{v.GetComponent<PlayerIdentity>().DisplayName} {(v.IsBeingRevived ? "reanimándose" : $"derribado · {v.BleedLeft:0} s")} · {distance:0} m", HudSkin.Label(14, c, TextAnchor.MiddleCenter));
        }

        private static void Progress(string title, float value)
        {
            float w = HudSkin.S(280), h = HudSkin.S(8), y = Screen.height * 0.62f;
            var r = new Rect((Screen.width - w) * 0.5f, y, w, h);
            if (title != null) HudSkin.Shadowed(new Rect(0, y - HudSkin.S(32), Screen.width, HudSkin.S(26)), title, HudSkin.Label(17, HudSkin.Text, TextAnchor.MiddleCenter));
            HudSkin.Rect(new Rect(r.x - 2, r.y - 2, r.width + 4, r.height + 4), new Color(0f, 0f, 0f, 0.6f));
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
                vignette.Apply();
            }
            var old = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), vignette);
            GUI.color = old;
        }
    }
}
