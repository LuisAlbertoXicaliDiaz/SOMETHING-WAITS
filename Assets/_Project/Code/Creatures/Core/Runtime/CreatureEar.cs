using UnityEngine;

namespace SomethingWaits.Creatures.Core
{
    /// <summary>Cuánto llega el sonido de una criatura a quien escucha en este equipo: 1 sin nada en medio, menos tras una pared.</summary>
    public sealed class CreatureEar
    {
        private readonly float throughWalls;
        private AudioListener ear;
        private float nextCheck, target = 1f;

        public CreatureEar(float throughWalls) => this.throughWalls = throughWalls;

        public float Clarity { get; private set; } = 1f;

        public float Update(Vector3 from, float dt)
        {
            if (Time.time >= nextCheck)
            {
                nextCheck = Time.time + 0.2f;
                if (ear == null || !ear.isActiveAndEnabled) ear = Object.FindAnyObjectByType<AudioListener>();
                if (ear != null)
                {
                    Vector3 to = ear.transform.position;
                    bool muffled = (to - from).sqrMagnitude < 400f && Physics.Linecast(Vector3.MoveTowards(from, to, 0.7f), Vector3.MoveTowards(to, from, 0.5f), ~0, QueryTriggerInteraction.Ignore);
                    target = muffled ? throughWalls : 1f;
                }
            }
            return Clarity = Mathf.MoveTowards(Clarity, target, dt * 1.5f);
        }
    }
}
