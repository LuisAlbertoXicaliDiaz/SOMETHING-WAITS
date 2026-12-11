using UnityEngine;

namespace SomethingWaits.World
{
    /// <summary>
    /// Punto de extensión para las reglas de percepción: cuánto de un estímulo llega a un oyente.
    /// Las futuras reglas de distancia y obstáculos (y por criatura) implementarán esta interfaz.
    /// En la Fase 1 nadie la consume salvo la depuración.
    /// </summary>
    public interface IStimulusAttenuation
    {
        /// <summary>Intensidad percibida (0–100) en la posición del oyente.</summary>
        float Perceived(in Stimulus stimulus, Vector3 listener);
    }

    /// <summary>Sin atenuación: la intensidad llega entera a cualquier distancia.</summary>
    public sealed class NoAttenuation : IStimulusAttenuation
    {
        public float Perceived(in Stimulus stimulus, Vector3 listener) => stimulus.Intensity;
    }

    /// <summary>
    /// Regla provisional solo por distancia (sin obstáculos): baja linealmente hasta 0 en
    /// alcance = intensidad × metros por punto. Ejemplo con 0.6 m: caminar 6 m, correr 15 m, maquinaria 27 m.
    /// </summary>
    public sealed class LinearDistanceAttenuation : IStimulusAttenuation
    {
        public LinearDistanceAttenuation(float metersPerIntensityPoint) => MetersPerPoint = Mathf.Max(0f, metersPerIntensityPoint);

        public float MetersPerPoint { get; }

        public float RangeOf(float intensity) => intensity * MetersPerPoint;

        public float Perceived(in Stimulus stimulus, Vector3 listener)
        {
            float range = RangeOf(stimulus.Intensity);
            if (range <= 0f) return 0f;
            float d = Vector3.Distance(stimulus.Position, listener);
            return d >= range ? 0f : stimulus.Intensity * (1f - d / range);
        }
    }
}
