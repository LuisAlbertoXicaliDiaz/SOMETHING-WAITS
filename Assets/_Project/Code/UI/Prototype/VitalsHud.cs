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
            if (me.IsDowned) Vignette(new Color(0.22f, 0f, 0f, 0.92f));
            else if (threat > 0.02f) Vignette(new Color(0.02f, 0f, 0f, threat * (0.62f + 0.12f * Mathf.Sin(Time.unscaledTime * 7f))));

            var cam = local.GetComponent<PlayerCameraRig>().PlayerCamera;
            foreach (var other in PreyRegistry.All)
            {
                if (other is not PlayerVitals v || v == me || !v.IsDowned) continue;
                Marker(cam, v);
                if (v.ReviverId == local.OwnerClientId) Progress("Reanimando", v.ReviveProgress);
            }
            if (!me.IsDowned) return;
            float y = Screen.height * 0.30f;
            HudSkin.Shadowed(new Rect(0, y, Screen.width, HudSkin.S(50)), "DERRIBADO", HudSkin.Label(36, HudSkin.Danger, TextAnchor.MiddleCenter, bold: true));
            string hint = me.WillRecover ? "Segunda oportunidad: te estás levantando. No habrá otra" : me.IsBeingRevived ? "Te están reanimando" : "Arrástrate y espera a un compañero";
            HudSkin.Shadowed(new Rect(0, y + HudSkin.S(52), Screen.width, HudSkin.S(30)), hint, HudSkin.Label(18, HudSkin.Text, TextAnchor.MiddleCenter));
            if (me.IsBeingRevived) Progress(null, me.ReviveProgress);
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
                $"{v.GetComponent<PlayerIdentity>().DisplayName} derribado · {distance:0} m", HudSkin.Label(14, c, TextAnchor.MiddleCenter));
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
