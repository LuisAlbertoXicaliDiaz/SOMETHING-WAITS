using UnityEngine;

namespace SomethingWaits.World
{
    /// <summary>Mantiene el polvo en suspensión alrededor de la cámara activa. Solo estética, en cada equipo.</summary>
    public sealed class AirDust : MonoBehaviour
    {
        [Tooltip("Distancia por delante de la cámara.")]
        [SerializeField] private float ahead = 2f;
        [Tooltip("Gira con la mirada: para el polvo denso del haz de la linterna.")]
        [SerializeField] private bool followView;

        private readonly Camera[] cameras = new Camera[8];
        private ParticleSystem system;
        private float fullRate;
        private int fullMax;

        private void Awake()
        {
            system = GetComponent<ParticleSystem>();
            if (system == null) return;
            fullRate = system.emission.rateOverTimeMultiplier;
            fullMax = system.main.maxParticles;
            EffectsQuality.Changed += ApplyQuality;
            ApplyQuality();
        }

        private void OnDestroy() => EffectsQuality.Changed -= ApplyQuality;

        /// <summary>En equipos modestos, menos motas; el polvo del haz solo con efectos medios o altos.</summary>
        private void ApplyQuality()
        {
            float share = followView && !EffectsQuality.BeamDust ? 0f : EffectsQuality.DustShare;
            var emission = system.emission;
            emission.rateOverTimeMultiplier = fullRate * share;
            var main = system.main;
            main.maxParticles = UnityEngine.Mathf.Max(1, UnityEngine.Mathf.RoundToInt(fullMax * share));
            var renderer = GetComponent<ParticleSystemRenderer>();
            if (renderer != null) renderer.enabled = share > 0f;
        }

        private void LateUpdate()
        {
            int n = Camera.allCamerasCount <= cameras.Length ? Camera.GetAllCameras(cameras) : 0;
            for (int i = 0; i < n; i++)
            {
                if (cameras[i].targetTexture != null && n > 1) continue;
                var view = cameras[i].transform;
                transform.position = view.position + view.forward * ahead;
                if (followView) transform.rotation = view.rotation;
                return;
            }
        }
    }
}
