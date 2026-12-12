using UnityEngine;

namespace SomethingWaits.World
{
    /// <summary>Parpadeo local de un tubo averiado. Solo presentación.</summary>
    public sealed class FlickerLight : MonoBehaviour
    {
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        [SerializeField] private Light target;
        [SerializeField] private Renderer tube;
        [SerializeField, ColorUsage(false, true)] private Color tubeColor = Color.white;
        [SerializeField, Range(0f, 1f)] private float instability = 0.4f;

        private float baseIntensity;
        private float seed;
        private MaterialPropertyBlock block;

        private void Awake()
        {
            baseIntensity = target.intensity;
            seed = transform.position.x * 3.1f + transform.position.z * 7.7f;
            block = new MaterialPropertyBlock();
        }

        private void Update()
        {
            float slow = Mathf.PerlinNoise(Time.time * 0.6f, seed);
            float fast = Mathf.PerlinNoise(Time.time * 22f, seed + 9f);
            float level = slow < instability && fast < 0.55f ? 0.08f : 1f;
            level *= Dread.LampFactor(target.transform.position, seed);
            target.intensity = baseIntensity * level;
            if (!target.enabled) level = 0.04f; // sin energía
            if (tube == null) return;
            block.SetColor(BaseColor, tubeColor * level);
            tube.SetPropertyBlock(block);
        }
    }
}
