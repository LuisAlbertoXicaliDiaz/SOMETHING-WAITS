using UnityEngine;

namespace SomethingWaits.World
{
    /// <summary>
    /// Luz ambiental: sube al volver la energía (la luz rebotada de las lámparas) y, en el bosque, baja al entrar en un edificio.
    /// Solo presentación, cada equipo la suya.
    /// </summary>
    public sealed class PoweredAmbient : MonoBehaviour
    {
        [SerializeField] private MonoBehaviour source;
        [SerializeField, Min(1f)] private float poweredMultiplier = 3f;
        [SerializeField, Min(0.01f)] private float fadeSeconds = 1.5f;

        /// <summary>Parte de la luz de la noche que llega a donde está la cámara: 1 al aire libre. La pone <see cref="FogBanks"/>.</summary>
        public static float Reaching { get; set; } = 1f;

        private IPowerSource power;
        private Color sky, equator, ground;
        private float level, reflection, shown = 1f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Reaching = 1f;

        private void Awake()
        {
            power = source as IPowerSource;
            sky = RenderSettings.ambientSkyColor;
            equator = RenderSettings.ambientEquatorColor;
            ground = RenderSettings.ambientGroundColor;
            reflection = RenderSettings.reflectionIntensity;
            Reaching = 1f;
        }

        private void LateUpdate()
        {
            float target = power != null && power.IsPowered ? 1f : 0f;
            if (Mathf.Approximately(level, target) && Mathf.Approximately(shown, Reaching)) return;
            level = Mathf.MoveTowards(level, target, Time.deltaTime / fadeSeconds);
            shown = Reaching;
            float k = Mathf.Lerp(1f, poweredMultiplier, level) * shown;
            RenderSettings.ambientSkyColor = sky * k;
            RenderSettings.ambientEquatorColor = equator * k;
            RenderSettings.ambientGroundColor = ground * k;
            RenderSettings.reflectionIntensity = reflection * shown;
        }
    }
}
