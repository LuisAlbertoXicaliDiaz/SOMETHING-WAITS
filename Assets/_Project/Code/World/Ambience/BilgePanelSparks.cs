using UnityEngine;
using UnityEngine.Rendering;

namespace SomethingWaits.World
{
    /// <summary>
    /// Lógica pura de los chispazos visuales del panel de achique cuando el agua baja del 50 %.
    /// Solo presentación local: sin destellos rápidos y jamás emite estímulos para las criaturas.
    /// </summary>
    public static class BilgePanelSparkLogic
    {
        public const float ActivationWaterThreshold = 0.50f;

        public static bool ShouldSpark(float waterLevel01) => waterLevel01 < ActivationWaterThreshold;

        /// <summary>
        /// Envolvente suave de cada chispazo (curva de campana lenta, sin estrobo).
        /// </summary>
        public static float GlowIntensity(float normalizedAge, float peakIntensity)
        {
            if (normalizedAge <= 0f || normalizedAge >= 1f || peakIntensity <= 0f) return 0f;
            float s = Mathf.Sin(normalizedAge * Mathf.PI);
            return s * s * peakIntensity;
        }
    }

    /// <summary>
    /// Chispazos locales y suaves en el panel de achique cuando el nivel de agua baja del 50 %.
    /// No produce estímulos en <see cref="StimulusService"/> y nunca afecta a la IA.
    /// </summary>
    public sealed class BilgePanelSparks : MonoBehaviour
    {
        [SerializeField] private BilgePumpPanel panel;
        [SerializeField] private Light sparkLight;
        [SerializeField] private ParticleSystem sparkParticles;
        [SerializeField, Min(0.2f)] private float burstDurationSeconds = 0.48f;
        [SerializeField] private Vector2 intervalSeconds = new Vector2(2.6f, 4.8f);
        [SerializeField, Min(0f)] private float peakLightIntensity = 1.6f;

        private Vector3 cachedPos;
        private float nextBurstAt;
        private float burstAge = -1f;
        private float nextDistCheck;
        private bool isFar;

        public bool IsActive => panel != null && BilgePanelSparkLogic.ShouldSpark(panel.WaterLevel01);

        private void Awake()
        {
            cachedPos = transform.position;
            if (panel == null) panel = GetComponent<BilgePumpPanel>();
            if (sparkLight != null)
            {
                sparkLight.intensity = 0f;
                sparkLight.enabled = false;
            }
            nextBurstAt = Time.time + Random.Range(intervalSeconds.x, intervalSeconds.y);
        }

        private void Update()
        {
            if (!IsActive)
            {
                if (sparkLight != null && sparkLight.enabled)
                {
                    sparkLight.intensity = 0f;
                    sparkLight.enabled = false;
                }
                burstAge = -1f;
                return;
            }

            float now = Time.time;
            if (now >= nextDistCheck)
            {
                nextDistCheck = now + 0.35f;
                var cam = ActiveCameraCache.Get();
                isFar = cam != null && (cachedPos - cam.transform.position).sqrMagnitude > 30f * 30f;
            }
            if (isFar)
            {
                if (sparkLight != null && sparkLight.enabled)
                {
                    sparkLight.intensity = 0f;
                    sparkLight.enabled = false;
                }
                burstAge = -1f;
                return;
            }

            if (burstAge < 0f && now >= nextBurstAt)
            {
                burstAge = 0f;
                nextBurstAt = now + burstDurationSeconds + Random.Range(intervalSeconds.x, intervalSeconds.y);
                if (sparkParticles != null) sparkParticles.Emit(Random.Range(5, 10));
            }

            if (burstAge >= 0f)
            {
                burstAge += Time.deltaTime;
                float t = burstAge / Mathf.Max(0.2f, burstDurationSeconds);
                if (t >= 1f)
                {
                    burstAge = -1f;
                    if (sparkLight != null)
                    {
                        sparkLight.intensity = 0f;
                        sparkLight.enabled = false;
                    }
                }
                else if (sparkLight != null)
                {
                    sparkLight.enabled = true;
                    sparkLight.intensity = BilgePanelSparkLogic.GlowIntensity(t, peakLightIntensity);
                }
            }
        }
    }
}
