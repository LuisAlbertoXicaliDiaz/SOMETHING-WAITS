using SomethingWaits.Players;
using SomethingWaits.World;
using Unity.Netcode;
using UnityEngine;

namespace SomethingWaits.UI
{
    /// <summary>
    /// La rueda de frases: se mantiene el botón, se apunta con el ratón o el stick de mirar y al soltar se dice. Mientras, la vista no gira
    /// pero se puede seguir andando. Soltar en el centro, o que se abra un menú, no dice nada.
    /// </summary>
    [DefaultExecutionOrder(-200)] // antes de que el jugador lea hacia dónde mira
    public sealed class PhraseWheel : MonoBehaviour
    {
        private const float Reach = 90f, Dead = 0.35f;
        private static PhraseWheel instance;
        private static readonly RaycastHit[] hits = new RaycastHit[8];

        private Vector2 aim;
        private bool open;
        private float shown;
        private int chosen = -1;

        public static bool IsOpen => instance != null && instance.open;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Begin()
        {
            var go = new GameObject("Frases rápidas");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<PhraseWheel>();
        }

        /// <summary>La frase a la que se apunta, 0 arriba y en el sentido del reloj; -1 en el centro. <paramref name="aim"/>, de largo 0–1.</summary>
        internal static int Pick(Vector2 aim, int count)
        {
            if (aim.magnitude < Dead) return -1;
            float turn = Mathf.Repeat(Mathf.Atan2(aim.x, aim.y) / (Mathf.PI * 2f), 1f);
            return Mathf.RoundToInt(turn * count) % count;
        }

        private static PlayerIdentity Me()
        {
            var network = NetworkManager.Singleton;
            var body = network != null && network.IsConnectedClient ? network.LocalClient?.PlayerObject : null;
            return body != null && body.TryGetComponent(out PlayerVitals vitals) && !vitals.IsDead && body.TryGetComponent(out PlayerIdentity who) ? who : null;
        }

        private void Update()
        {
            if (!open && !ControlInput.Pressed("Phrases")) return;
            bool can = !ControlInput.GameplayBlocked && !ControlInput.PausePressed && Cursor.lockState == CursorLockMode.Locked && !ThreatSense.IsScaring;
            var me = can ? Me() : null;
            if (me == null) { open = false; return; }
            if (!open) (open, aim, chosen) = (true, Vector2.zero, -1);
            if (ControlInput.Held("Phrases"))
            {
                ControlInput.TakeLook();
                var look = ControlInput.ReadVector("Look");
                aim = ControlInput.IsGamepad ? look : Vector2.ClampMagnitude(aim + look / Reach, 1f);
                int now = Pick(aim, Phrases.All.Length);
                if (now != chosen && now >= 0) UiSounds.Move();
                chosen = now;
                return;
            }
            open = false;
            if (chosen < 0) return;
            UiSounds.Choose();
            me.RequestSay(chosen);
        }

        // ---------------- Dibujo ----------------

        /// <summary>Lo dicho hace poco, debajo de quién habla, y la rueda si está abierta.</summary>
        internal static void Draw(float y)
        {
            var said = Phrases.Recent;
            float now = Time.unscaledTime;
            for (int i = 0; i < said.Count; i++)
            {
                var s = said[i];
                float left = Phrases.Shown - (now - s.At);
                if (s.Who == null || left <= 0f) continue;
                float alpha = Mathf.Clamp01(left / 0.6f) * Mathf.Clamp01((now - s.At) / 0.12f);
                Line(ref y, s.Who.IsOwner ? "Tú" : HudNames.Of(s.Who) ?? "Compañero", s.Text, alpha);
                if (!s.Who.IsOwner) Above(s, alpha);
            }
            if (instance != null) instance.DrawWheel();
        }

        private static void Line(ref float y, string name, string text, float alpha)
        {
            float h = HudSkin.TS(28f), right = Screen.width - HudSkin.S(32f);
            var strong = HudSkin.Label(16f, HudGauge.Of(HudSkin.Text, alpha), TextAnchor.MiddleRight, HudSkin.Weight.SemiBold);
            float wide = HudMeasure.Width(text, strong) + HudSkin.S(4f);
            HudSkin.Shadowed(new Rect(right - wide, y, wide, h), text, strong);
            var soft = HudSkin.Label(14f, HudGauge.Of(HudSkin.Accent, alpha), TextAnchor.MiddleRight, HudSkin.Weight.Medium);
            float who = HudMeasure.Width(name, soft) + HudSkin.S(4f);
            HudSkin.Shadowed(new Rect(right - wide - HudSkin.S(10f) - who, y, who, h), name, soft);
            y += h;
        }

        /// <summary>Encima de su cabeza si se le ve: a través de una pared delataría dónde está, y eso es cosa de la Comunicadora.</summary>
        private static void Above(Phrases.Said s, float alpha)
        {
            var cam = Camera.main;
            var ear = NetworkManager.Singleton != null ? NetworkManager.Singleton.LocalClient?.PlayerObject : null;
            if (ear != null && ear.TryGetComponent(out PlayerCameraRig rig) && rig.PlayerCamera != null) cam = rig.PlayerCamera;
            if (cam == null || !s.Who.TryGetComponent(out PlayerVitals body)) return;
            Vector3 eye = cam.transform.position, head = body.Eyes, way = head - eye;
            float length = way.magnitude;
            if (length < 0.5f || length > 25f) return;
            Vector3 at = cam.WorldToScreenPoint(head + Vector3.up * 0.55f);
            if (at.z <= 0f) return;
            int count = Physics.RaycastNonAlloc(eye, way / length, hits, length, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
                if (hits[i].collider.GetComponentInParent<PlayerVitals>() == null) return;
            var ink = HudSkin.Label(16f, HudGauge.Of(HudSkin.Text, alpha), TextAnchor.MiddleCenter, HudSkin.Weight.SemiBold);
            float wide = HudMeasure.Width(s.Text, ink) + HudSkin.S(28f), h = HudSkin.TS(28f);
            var box = new Rect(at.x - wide * 0.5f, Mathf.Max(HudSkin.S(48f), Screen.height - at.y - h * 1.6f), wide, h); // muy cerca, la cabeza queda fuera por arriba
            HudSkin.SoftStrip(box, alpha, underline: true);
            HudSkin.Shadowed(box, s.Text, ink);
        }

        private void DrawWheel()
        {
            shown = Mathf.MoveTowards(shown, open ? 1f : 0f, Time.unscaledDeltaTime * 9f);
            if (shown <= 0.01f) return;
            float cx = Screen.width * 0.5f, cy = Screen.height * 0.5f, grow = Mathf.Lerp(0.9f, 1f, shown);
            float rx = HudSkin.TS(196f) * grow, ry = HudSkin.TS(128f) * grow, w = HudSkin.TS(190f), h = HudSkin.TS(38f);
            HudSkin.GlowRect(new Rect(cx - rx * 2.3f, cy - ry * 2.5f, rx * 4.6f, ry * 5f), new Color(0.004f, 0.006f, 0.008f, 0.90f * shown));

            float dial = HudSkin.TS(74f);
            var middle = new Rect(cx - dial * 0.5f, cy - dial * 0.5f, dial, dial);
            var old = GUI.color;
            GUI.color = new Color(0.055f, 0.060f, 0.062f, 0.92f * shown);
            GUI.DrawTexture(new Rect(middle.x + dial * 0.12f, middle.y + dial * 0.12f, dial * 0.76f, dial * 0.76f), AbilityIcons.Disc);
            GUI.color = old;
            HudGauge.TickRing(middle, HudGauge.Ticks, chosen >= 0 ? HudSkin.Accent : HudSkin.TextMuted, 0.9f * shown);
            float dot = HudSkin.TS(9f), far = dial * 0.24f;
            var to = new Vector2(cx + aim.x * far, cy - aim.y * far);
            HudSkin.GlowRect(new Rect(to.x - dot * 2f, to.y - dot * 2f, dot * 4f, dot * 4f), HudGauge.Of(HudSkin.Accent, (chosen >= 0 ? 0.55f : 0.15f) * shown));
            GUI.color = HudGauge.Of(chosen >= 0 ? HudSkin.Accent : HudSkin.TextDim, shown);
            GUI.DrawTexture(new Rect(to.x - dot * 0.5f, to.y - dot * 0.5f, dot, dot), AbilityIcons.Disc);
            GUI.color = old;

            for (int i = 0; i < Phrases.All.Length; i++)
            {
                float angle = i * Mathf.PI * 2f / Phrases.All.Length;
                bool on = i == chosen;
                var at = new Rect(cx + Mathf.Sin(angle) * rx - w * 0.5f, cy - Mathf.Cos(angle) * ry - h * 0.5f, w, h);
                if (on) HudSkin.SoftStrip(at, shown, underline: true);
                HudSkin.Shadowed(at, Phrases.All[i], HudSkin.Label(on ? 20f : 17f, HudGauge.Of(on ? HudSkin.Accent : HudSkin.Text, (on ? 1f : 0.78f) * shown), TextAnchor.MiddleCenter, on ? HudSkin.Weight.SemiBold : HudSkin.Weight.Medium));
            }
        }

        /// <summary>Capturas: la rueda abierta apuntando a una frase.</summary>
        internal static void ShowForCapture(int phrase)
        {
            float angle = phrase * Mathf.PI * 2f / Phrases.All.Length;
            (instance.open, instance.shown, instance.chosen, instance.aim) = (true, 1f, phrase, new Vector2(Mathf.Sin(angle), Mathf.Cos(angle)));
            instance.enabled = false;
        }

        internal static void EndCapture()
        {
            instance.open = false;
            instance.enabled = true;
        }
    }
}
