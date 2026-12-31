using System.Collections.Generic;
using SomethingWaits.World;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SomethingWaits.DebugTools
{
    /// <summary>
    /// Herramienta de depuración de estímulos (F2). Solo en el host, que es quien los procesa:
    /// lista de los últimos estímulos (tipo, intensidad, jugador, antigüedad) y marcas en pantalla
    /// en su posición con el alcance de la regla provisional de distancia. En la vista de escena
    /// del Editor dibuja esferas con ese alcance.
    /// </summary>
    public sealed class StimulusDebugOverlay : MonoBehaviour
    {
        [SerializeField, Min(0.5f)] private float markerLifetime = 3f;
        [SerializeField, Min(1)] private int listSize = 12;

        private readonly List<Stimulus> latest = new();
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

        private void OnEnable() => SyncDrawer();

        private void OnDisable()
        {
            if (drawer != null) drawer.enabled = false;
        }

        private void Update()
        {
            var kb = Keyboard.current;
            if (kb != null && kb.f2Key.wasPressedThisFrame) Visible = !Visible;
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

        private void DrawOverlay()
        {
            if (!visible || Event.current.type != EventType.Repaint) return;
            style ??= new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(13 * Mathf.Clamp(Screen.height / 1080f, 0.8f, 2f)) };

            var nm = NetworkManager.Singleton;
            var service = StimulusService.Instance;
            var panel = new Rect(Screen.width - 470, 20, 450, 46 + listSize * 20);
            GUI.color = new Color(0f, 0f, 0f, 0.75f);
            GUI.DrawTexture(panel, Texture2D.whiteTexture);
            GUI.color = Color.white;

            if (nm == null || !nm.IsServer || service == null || service.Log == null)
            {
                GUI.Label(new Rect(panel.x + 10, panel.y + 8, panel.width - 20, 40), "Estímulos (F2): solo disponible en el host", style);
                return;
            }

            var log = service.Log;
            GUI.Label(new Rect(panel.x + 10, panel.y + 6, panel.width - 20, 20),
                $"Estímulos (F2) · total {log.TotalRecorded} · en registro {log.Count}/{log.Capacity}", style);

            double now = Time.timeAsDouble;
            log.Latest(listSize, latest);
            for (int i = 0; i < latest.Count; i++)
            {
                var s = latest[i];
                string who = s.HasSource ? $"cliente {s.SourceClientId}" : "—";
                GUI.Label(new Rect(panel.x + 10, panel.y + 30 + i * 20, panel.width - 20, 20),
                    $"{now - s.Time,5:0.0}s  {Name(s.Type),-16} {s.Intensity,3:0}  {who}", style);
            }

            DrawWorldMarkers(service, now);
        }

        private void DrawWorldMarkers(StimulusService service, double now)
        {
            var cam = ActiveCamera();
            if (cam == null) return;
            var range = service.Attenuation as LinearDistanceAttenuation;
            foreach (var s in latest)
            {
                float age = (float)(now - s.Time);
                if (age > markerLifetime) continue;
                Vector3 sp = cam.WorldToScreenPoint(s.Position + Vector3.up * 0.3f);
                if (sp.z <= 0f) continue;
                float a = 1f - age / markerLifetime;
                GUI.color = new Color(1f, 0.75f, 0.3f, a);
                float y = Screen.height - sp.y;
                string text = $"{Name(s.Type)} {s.Intensity:0}";
                if (range != null) text += $" · {range.RangeOf(s.Intensity):0} m";
                GUI.Label(new Rect(sp.x - 80, y - 10, 160, 20), text, style);
                GUI.DrawTexture(new Rect(sp.x - 3, y + 10, 6, 6), Texture2D.whiteTexture);
            }
            GUI.color = Color.white;
        }

        private static Camera ActiveCamera() => ActiveCameraCache.Get();

        private sealed class OverlayDrawer : MonoBehaviour
        {
            public StimulusDebugOverlay Owner;
            private void Awake() => useGUILayout = false;
            private void OnGUI() { if (Owner != null) Owner.DrawOverlay(); }
        }

        public static string Name(StimulusType type) => type switch
        {
            StimulusType.Walk => "Caminar",
            StimulusType.Crouch => "Agachado",
            StimulusType.Run => "Correr",
            StimulusType.DoorSlow => "Puerta lenta",
            StimulusType.DoorFast => "Puerta rápida",
            StimulusType.PickupItem => "Recoger",
            StimulusType.StructureHit => "Golpe estructura",
            StimulusType.Machinery => "Maquinaria",
            StimulusType.DropItem => "Soltar",
            StimulusType.Switch => "Interruptor",
            StimulusType.BrokenGlass => "Cristales",
            StimulusType.LooseCans => "Latas",
            StimulusType.Toy => "Mono de cuerda",
            StimulusType.Gunshot => "Escopetazo",
            _ => type.ToString(),
        };

        private void OnDrawGizmos()
        {
            var service = StimulusService.Instance;
            if (!Application.isPlaying || service == null || service.Log == null) return;
            var range = service.Attenuation as LinearDistanceAttenuation;
            double now = Time.timeAsDouble;
            var log = service.Log;
            for (int i = log.Count - 1; i >= 0; i--)
            {
                var s = log[i];
                float age = (float)(now - s.Time);
                if (age > markerLifetime) break;
                Gizmos.color = new Color(1f, 0.6f, 0.2f, 1f - age / markerLifetime);
                Gizmos.DrawWireSphere(s.Position, range != null ? range.RangeOf(s.Intensity) : s.Intensity * 0.1f);
            }
        }
    }
}
