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
        private float[] full = System.Array.Empty<float>();
        private float shown = 1f, seed;
        private bool managed; // otro componente (tubo averiado) ya mueve la intensidad

        public bool IsLit { get; private set; }

        private void Awake()
        {
            power = source as IPowerSource;
            managed = TryGetComponent<FlickerLight>(out _);
            seed = transform.position.x * 2.7f + transform.position.z * 5.3f;
            if (lights != null) full = System.Array.ConvertAll(lights, l => l != null ? l.intensity : 0f);
            if (power == null)
            {
                Debug.LogError($"[{name}] Falta una fuente de energía válida.", this);
                return;
            }
            power.PowerChanged += Apply;
            Apply(power.IsPowered);
        }

        private void Update()
        {
            if (managed || !IsLit || full.Length == 0) return;
            float factor = Dread.LampFactor(transform.position, seed);
            if (Mathf.Approximately(factor, shown)) return;
            shown = factor;
            for (int i = 0; i < full.Length; i++) if (lights[i] != null) lights[i].intensity = full[i] * factor;
            Tint(onColor * factor);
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
            shown = 1f;
            for (int i = 0; !managed && i < full.Length; i++) if (lights[i] != null) lights[i].intensity = full[i];
            Tint(on ? onColor : offColor);
        }

        private void Tint(Color color)
        {
            if (indicators == null) return;
            block ??= new MaterialPropertyBlock();
            foreach (var r in indicators)
            {
                if (r == null) continue;
                r.GetPropertyBlock(block);
                block.SetColor(BaseColor, color);
                r.SetPropertyBlock(block);
            }
        }
    }
}
