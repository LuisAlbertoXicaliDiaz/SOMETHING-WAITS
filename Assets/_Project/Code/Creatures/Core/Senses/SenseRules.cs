using SomethingWaits.World;
using UnityEngine;

namespace SomethingWaits.Creatures.Core
{
    /// <summary>Reglas puras de percepción (sin físicas): testeables en EditMode.</summary>
    public static class SenseRules
    {
        /// <summary>
        /// Atención que gana por segundo al ver algo a esta distancia y ángulo. 0 = no lo ve.
        /// La visibilidad alarga o acorta la distancia de visión (linterna, agachado).
        /// </summary>
        public static float AttentionPerSecond(float distance, float angle, float visibility, CreatureDefinition d)
        {
            if (distance <= d.TouchDistance) return 1f / Mathf.Max(0.05f, d.CertaintySeconds.x);
            float reach = d.ViewDistance * visibility;
            if (reach <= 0f || distance > reach || angle > d.PeripheralHalfAngle) return 0f;
            float rate = 1f / Mathf.Max(0.05f, Mathf.Lerp(d.CertaintySeconds.x, d.CertaintySeconds.y, distance / reach));
            return angle <= d.ViewHalfAngle ? rate : rate * 0.35f;
        }

        /// <summary>Un estruendo retumba por pasillos y huecos: a partir de aquí, más paredes ya no lo apagan.</summary>
        public const int GunshotWalls = 3;

        /// <summary>Intensidad que llega tras la distancia y los obstáculos.</summary>
        public static float Loudness(in Stimulus stimulus, Vector3 ear, int walls, IStimulusAttenuation attenuation, CreatureDefinition d) =>
            attenuation.Perceived(stimulus, ear) * Mathf.Pow(d.WallTransmission, stimulus.Type == StimulusType.Gunshot ? Mathf.Min(walls, GunshotWalls) : walls);
    }
}
