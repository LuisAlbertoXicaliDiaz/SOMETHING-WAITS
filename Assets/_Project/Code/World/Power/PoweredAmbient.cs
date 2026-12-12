using UnityEngine;

namespace SomethingWaits.World
{
    /// <summary>Sube la luz ambiental al volver la energía: simula la luz rebotada de las lámparas. Solo presentación.</summary>
    public sealed class PoweredAmbient : MonoBehaviour
    {
        [SerializeField] private MonoBehaviour source;
        [SerializeField, Min(1f)] private float poweredMultiplier = 3f;
        [SerializeField, Min(0.01f)] private float fadeSeconds = 1.5f;

        private IPowerSource power;
        private Color sky, equator, ground;
        private float level;

        private void Awake()
        {
            power = source as IPowerSource;
            sky = RenderSettings.ambientSkyColor;
            equator = RenderSettings.ambientEquatorColor;
            ground = RenderSettings.ambientGroundColor;
        }

        private void Update()
        {
            float target = power != null && power.IsPowered ? 1f : 0f;
            if (Mathf.Approximately(level, target)) return;
            level = Mathf.MoveTowards(level, target, Time.deltaTime / fadeSeconds);
            float k = Mathf.Lerp(1f, poweredMultiplier, level);
            RenderSettings.ambientSkyColor = sky * k;
            RenderSettings.ambientEquatorColor = equator * k;
            RenderSettings.ambientGroundColor = ground * k;
        }
    }
}
