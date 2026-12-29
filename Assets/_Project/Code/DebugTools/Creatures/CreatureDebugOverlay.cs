using SomethingWaits.Creatures.Core;
using SomethingWaits.World;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SomethingWaits.DebugTools
{
    /// <summary>Depuración de la criatura (F3), solo en el host: qué hace, por qué, qué percibe y el rastro que queda.</summary>
    public sealed class CreatureDebugOverlay : MonoBehaviour
    {
        private bool visible;
        private GUIStyle style;
        private OverlayDrawer drawer;

        public bool Visible
        {
            get => visible;
            set
            {
                visible = value;
                SyncDrawer();
            }
        }

        private void OnDisable()
        {
            if (drawer != null) drawer.enabled = false;
        }

        private void OnEnable() => SyncDrawer();

        private void Update()
        {
            var kb = Keyboard.current;
            if (kb != null && kb.f3Key.wasPressedThisFrame) Visible = !Visible;
        }

        private void SyncDrawer()
        {
            if (visible && isActiveAndEnabled)
            {
                if (drawer == null)
                {
                    drawer = gameObject.AddComponent<OverlayDrawer>();
                    drawer.Owner = this;
                }
                drawer.enabled = true;
            }
            else if (drawer != null)
            {
                drawer.enabled = false;
            }
        }

        /// <summary>Qué ha aprendido de vosotros y qué le está funcionando.</summary>
        private static string Learned(PreyPatterns a)
        {
            if (a == null) return string.Empty;
            string side = Mathf.Abs(a.DodgeSide) < 0.3f ? "sin patrón" : a.DodgeSide > 0f ? "a su derecha" : "a su izquierda";
            return $"Aprendido: la han perdido {a.Escapes} veces · última táctica {a.Current} · esquivan {side} · {(a.KnowsTheTorch ? "conoce la linterna" : "no conoce la linterna")}{(a.IsLyingInWait ? " · emboscada" : "")}\n" +
                   $"Le funciona: costumbre {a.SuccessOf(HuntTactic.Habit):P0} · adelantarse {a.SuccessOf(HuntTactic.CutOff):P0} · escondites {a.SuccessOf(HuntTactic.Hideouts):P0} · emboscada {a.SuccessOf(HuntTactic.Ambush):P0}";
        }

        private void DrawOverlay()
        {
            if (!visible || Event.current.type != EventType.Repaint) return;
            float k = Mathf.Clamp(Screen.height / 1080f, 0.8f, 2f);
            style ??= new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(13 * k), wordWrap = false };
            var nm = NetworkManager.Singleton;
            var panel = new Rect(20, 210 * k, 560 * k, 170 * k);
            GUI.color = new Color(0f, 0f, 0f, 0.75f);
            GUI.DrawTexture(panel, Texture2D.whiteTexture);
            GUI.color = Color.white;
            panel = new Rect(panel.x + 10, panel.y + 6, panel.width - 20, panel.height - 12);
            if (nm == null || !nm.IsServer)
            {
                GUI.Label(panel, "Criatura (F3): solo disponible en el host", style);
                return;
            }
            if (CreatureAgent.All.Count == 0)
            {
                GUI.Label(panel, "Criatura (F3): todavía no ha aparecido", style);
                return;
            }
            var agent = CreatureAgent.All[0];
            var brain = agent.Brain;
            var p = agent.LastPercepts;
            GUI.Label(panel,
                $"Criatura (F3) · {brain.State} {brain.SecondsInState:0.0} s\n" +
                $"Motivo: {brain.Reason}\n" +
                $"Velocidad {brain.Speed:0.0} m/s · destino {brain.Goal.x:0.0}, {brain.Goal.z:0.0}{(agent.IsForcingDoor ? " · forzando puerta" : "")}\n" +
                $"Ve: {(p.SeesPrey ? $"a {p.PreyDistance:0.0} m, atención {agent.Senses.AttentionOn(p.PreyId) * 100f:0}%" : "nada")}\n" +
                $"Huele: {(p.SmellsTrail ? $"marca de hace {Time.timeAsDouble - p.TrailTime:0} s" : "nada")}\n" +
                $"Marcas de rastro: {(TrailService.Instance != null ? TrailService.Instance.Field.Count : 0)}\n" +
                Learned(brain.Patterns), style);

            var cam = ActiveCameraCache.Get();
            if (cam == null) return;
            Vector3 s = cam.WorldToScreenPoint(agent.transform.position + Vector3.up * 1.5f);
            if (s.z > 0f) GUI.Label(new Rect(s.x - 60, Screen.height - s.y, 220, 24), $"{brain.State} · {s.z:0} m", style);
        }

        private sealed class OverlayDrawer : MonoBehaviour
        {
            public CreatureDebugOverlay Owner;
            private void Awake() => useGUILayout = false;
            private void OnGUI() { if (Owner != null) Owner.DrawOverlay(); }
        }
    }
}
