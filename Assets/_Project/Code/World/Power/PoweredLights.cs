using UnityEngine;

namespace SomethingWaits.World
{
    /// <summary>Efecto local: enciende luces y materiales emisivos según una fuente de energía replicada.</summary>
    public sealed class PoweredLights : MonoBehaviour
    {
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        [SerializeField] private MonoBehaviour source;
        [Tooltip("Encendidas SIN energía (luces de emergencia).")]
        [SerializeField] private bool invert;
        [SerializeField] private Light[] lights;
        [SerializeField] private Renderer[] indicators;
        [SerializeField] private Color onColor = new Color(1f, 0.85f, 0.4f);
        [SerializeField] private Color offColor = new Color(0.15f, 0.15f, 0.15f);

        private IPowerSource power;
        private MaterialPropertyBlock block;

        public bool IsLit { get; private set; }

        private void Awake()
        {
            power = source as IPowerSource;
            if (power == null)
            {
                Debug.LogError($"[{name}] Falta una fuente de energía válida.", this);
                return;
            }
            power.PowerChanged += Apply;
            Apply(power.IsPowered);
        }

        private void OnDestroy()
        {
            if (power != null) power.PowerChanged -= Apply;
        }

        private void Apply(bool on)
        {
            on ^= invert;
            IsLit = on;
            if (lights != null) foreach (var l in lights) if (l != null) l.enabled = on;
            if (indicators == null) return;
            block ??= new MaterialPropertyBlock();
            foreach (var r in indicators)
            {
                if (r == null) continue;
                r.GetPropertyBlock(block);
                block.SetColor(BaseColor, on ? onColor : offColor);
                r.SetPropertyBlock(block);
            }
        }
    }
}
