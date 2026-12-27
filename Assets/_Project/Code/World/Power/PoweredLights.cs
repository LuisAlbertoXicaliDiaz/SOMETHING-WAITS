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
        [Tooltip("Fundida desde el principio: no se enciende aunque vuelva la corriente.")]
        [SerializeField] private bool burntOut;
        [SerializeField] private Color onColor = new Color(1f, 0.85f, 0.4f);
        [SerializeField] private Color offColor = new Color(0.15f, 0.15f, 0.15f);

        private IPowerSource power;
        private MaterialPropertyBlock block;
        private float[] full = System.Array.Empty<float>();
        private float shown = 1f, seed;
        private const float SurgeSeconds = 1.6f;
        private float litAt = float.NegativeInfinity;
        private bool managed; // otro componente (tubo averiado) ya mueve la intensidad
        private bool isDead;  // variación por partida: bombilla fundida (solo visual)

        public bool IsLit { get; private set; }
        public bool IsDead => isDead || burntOut;

        /// <summary>Solo visual: apaga esta lámpara para toda la partida (variación por semilla).</summary>
        public void SetDead(bool dead)
        {
            if (isDead == dead) return;
            isDead = dead;
            Apply(power != null && power.IsPowered);
        }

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
            litAt = float.NegativeInfinity; // ya estaban encendidas al cargar
        }

        private bool wasCut;

        private void Update()
        {
            if (managed || !IsLit || full.Length == 0) return;
            float factor = Dread.LampFactor(transform.position, seed) * Surge(Time.time - litAt);
            bool cut = Dread.IsCut(transform.position);
            if (cut && !wasCut) Dread.Clunk(transform.position);
            wasCut = cut;
            if (Mathf.Approximately(factor, shown)) return;
            shown = factor;
            for (int i = 0; i < full.Length; i++) if (lights[i] != null) lights[i].intensity = full[i] * factor;
            Tint(onColor * factor);
        }

        /// <summary>
        /// Al volver la corriente la lámpara arranca, cae dos veces y se queda. Cada una a su ritmo.
        /// Son dos caídas en más de un segundo a propósito: no es un destello rápido.
        /// </summary>
        private float Surge(float age)
        {
            if (invert || age > SurgeSeconds) return 1f;
            age -= Mathf.Repeat(seed * 0.37f, 1f) * 0.3f;
            return age is (> 0.14f and < 0.42f) or (> 0.72f and < 1.12f) ? 0.12f : 1f;
        }

        private void OnDestroy()
        {
            if (power != null) power.PowerChanged -= Apply;
        }

        private void Apply(bool on)
        {
            on = !IsDead && (on ^ invert);
            if (on && !IsLit) litAt = Time.time;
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
