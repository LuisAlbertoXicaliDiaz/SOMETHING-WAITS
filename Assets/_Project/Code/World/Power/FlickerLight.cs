using UnityEngine;

namespace SomethingWaits.World
{
    /// <summary>
    /// Parpadeo local de un tubo averiado. Solo presentación.
    /// Si de verdad falla (<see cref="instability"/> &gt; 0) zumba mientras luce y, a veces, al cortarse suelta chispas.
    /// </summary>
    public sealed class FlickerLight : MonoBehaviour
    {
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private const float BuzzVolume = 0.10f;
        private const float SparkChance = 0.3f;
        private const float SparkCooldown = 5f;

        [SerializeField] private Light target;
        [SerializeField] private Renderer tube;
        [SerializeField, ColorUsage(false, true)] private Color tubeColor = Color.white;
        [SerializeField, Range(0f, 1f)] private float instability = 0.4f;
        [Tooltip("Chispas que caen del tubo al cortarse. Opcional.")]
        [SerializeField] private ParticleSystem sparks;

        private float baseIntensity;
        private float seed;
        private Vector3 cachedPos;
        private MaterialPropertyBlock block;
        private AudioSource buzz, crackle;
        private float lastLevel = 1f, nextSpark, nextDistCheck;
        private bool wasCut, isFar, buzzStopped, painted, wasOn;

        private void Awake()
        {
            baseIntensity = target.intensity;
            cachedPos = target.transform.position;
            seed = transform.position.x * 3.1f + transform.position.z * 7.7f;
            block = new MaterialPropertyBlock();
            if (instability <= 0f) return;
            buzz = MakeSource(ProceduralSounds.TubeBuzz, true);
            crackle = MakeSource(ProceduralSounds.Spark, false);
            nextSpark = Mathf.Repeat(seed, SparkCooldown);
        }

        private AudioSource MakeSource(AudioClip clip, bool loop)
        {
            var source = gameObject.AddComponent<AudioSource>();
            source.clip = clip;
            source.loop = loop;
            source.playOnAwake = false;
            source.spatialBlend = 1f;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.minDistance = 0.8f;
            source.maxDistance = loop ? 6f : 12f;
            source.dopplerLevel = 0f;
            source.volume = loop ? 0f : 0.55f;
            if (loop)
            {
                source.time = Mathf.Repeat(seed, 1f) * clip.length;
                source.Play();
            }
            return source;
        }

        private void Update()
        {
            float now = Time.time;
            if (now >= nextDistCheck)
            {
                nextDistCheck = now + 0.25f;
                var cam = ActiveCameraCache.Get();
                if (cam != null)
                {
                    float sqrDist = (cachedPos - cam.transform.position).sqrMagnitude;
                    isFar = sqrDist > 32f * 32f;
                    if (buzz != null)
                    {
                        // Detener, nunca pausar: una fuente en pausa sigue ocupando una de las 32 voces reales
                        // y las lámparas lejanas dejaban mudo el juego entero.
                        bool silent = sqrDist > 11f * 11f || !target.enabled;
                        if (silent && !buzzStopped) { buzz.Stop(); buzzStopped = true; }
                        else if (!silent && buzzStopped) { buzz.Play(); buzzStopped = false; }
                    }
                }
            }

            // De lejos no hace falta que tiemble, pero sí que el tubo se vea encendido o apagado como está su luz.
            if (isFar && painted && target.enabled == wasOn && !Dread.IsCut(cachedPos)) return;
            painted = true;
            wasOn = target.enabled;

            float level;
            if (AccessibilityPreferences.ReduceFlicker)
            {
                // Variación lenta y suave en lugar de destellos rápidos.
                float wave = 0.5f + 0.5f * Mathf.Sin(now * 1.4f + seed);
                level = Mathf.Lerp(1f - instability * 0.55f, 1f, wave);
            }
            else
            {
                float slow = Mathf.PerlinNoise(now * 0.6f, seed);
                float fast = Mathf.PerlinNoise(now * 22f, seed + 9f);
                level = slow < instability && fast < 0.55f ? 0.08f : 1f;
            }
            level *= Dread.LampFactor(cachedPos, seed);
            bool cut = target.enabled && Dread.IsCut(cachedPos);
            if (cut && !wasCut) Dread.Clunk(cachedPos);
            wasCut = cut;
            target.intensity = baseIntensity * level;
            if (!target.enabled) level = 0.04f; // sin energía
            Feedback(level);
            if (tube == null) return;
            block.SetColor(BaseColor, tubeColor * level);
            tube.SetPropertyBlock(block);
        }

        /// <summary>El zumbido sigue a la luz; al cortarse de golpe, de vez en cuando, chispas.</summary>
        private void Feedback(float level)
        {
            if (buzz == null) return;
            if (!buzzStopped)
                buzz.volume = BuzzVolume * Mathf.Clamp01((level - 0.04f) / 0.96f) * (1f - ThreatSense.Silence);
            bool cut = lastLevel > 0.5f && level < 0.2f && target.enabled;
            lastLevel = level;
            if (!cut || Time.time < nextSpark || isFar) return;
            nextSpark = Time.time + SparkCooldown;
            if (Random.value > SparkChance) return;
            crackle.pitch = Random.Range(0.9f, 1.15f);
            crackle.Play();
            if (sparks != null) sparks.Emit(Random.Range(10, 22));
        }
    }
}
