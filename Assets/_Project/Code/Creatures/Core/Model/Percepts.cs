using UnityEngine;

namespace SomethingWaits.Creatures.Core
{
    /// <summary>
    /// Todo lo que una criatura sabe en un instante, y nada más: lo que ve, oye y huele, y sobre su propio cuerpo.
    /// La toma de decisiones solo recibe esto; nunca consulta jugadores, inventario, misión ni interfaz.
    /// </summary>
    public struct Percepts
    {
        public Vector3 Self;
        public bool Arrived;

        // Vista: solo si ahora mismo hay línea de visión.
        public bool SeesPrey;
        /// <summary>Ha reunido atención suficiente para estar segura.</summary>
        public bool Certain;
        public ulong PreyId;
        public Vector3 PreyPosition;
        public float PreyDistance;

        // Oído: el ruido más fuerte desde el último instante.
        public bool Heard;
        public Vector3 NoisePosition;
        public float NoiseLoudness;

        // Olfato: siguiente marca del rastro.
        public bool SmellsTrail;
        public Vector3 TrailPosition;
        public double TrailTime;
        public ulong TrailScent;
    }
}
