using UnityEngine;

namespace SomethingWaits.Creatures.Core
{
    /// <summary>
    /// Decisiones de una criatura. C# puro y determinista con semilla: recibe percepciones y devuelve a dónde ir,
    /// a qué velocidad y qué hacer. No conoce escenas, red ni jugadores.
    /// </summary>
    public abstract class CreatureBrain
    {
        private CreatureAction pending;

        public CreatureState State { get; private set; }
        /// <summary>Por qué está en este estado (depuración).</summary>
        public string Reason { get; private set; } = "inicio";
        public float SecondsInState { get; private set; }
        public Vector3 Goal { get; protected set; }
        public float Speed { get; protected set; }
        /// <summary>Hacia dónde mirar cuando está parada (null = hacia donde avanza).</summary>
        public Vector3? Facing { get; protected set; }
        /// <summary>Presa a la que dirige el golpe.</summary>
        public ulong TargetId { get; protected set; }
        /// <summary>Presa escondida a la que ha descubierto al registrar su escondite.</summary>
        public ulong? Unmasked { get; protected set; }
        /// <summary>Rejilla por la que saldrá al viajar por los conductos.</summary>
        public Vector3 DuctExit { get; protected set; }
        /// <summary>m/s² al cambiar de velocidad.</summary>
        public float Acceleration { get; protected set; } = 16f;
        /// <summary>m/s² al pararse. Muy alto = se queda clavada en el sitio.</summary>
        public float Braking { get; protected set; } = 14f;
        /// <summary>Con las luces ahogadas solo se la distingue de muy cerca o alumbrándola.</summary>
        public virtual bool IsVeiled => false;

        /// <summary>Marca del rastro a partir de la cual buscar la siguiente.</summary>
        public double TrailCursor { get; protected set; } = double.NegativeInfinity;
        public ulong? TrailScent { get; protected set; }

        public void Tick(float dt, in Percepts percepts)
        {
            SecondsInState += dt;
            Think(dt, percepts);
        }

        protected abstract void Think(float dt, in Percepts p);

        /// <summary>El host informa de si el golpe alcanzó.</summary>
        public abstract void OnStrikeResolved(bool hit);

        protected void Enter(CreatureState state, string reason)
        {
            State = state;
            Reason = reason;
            SecondsInState = 0f;
        }

        protected void Do(CreatureAction action) => pending = action;

        public CreatureAction TakeAction()
        {
            var a = pending;
            pending = CreatureAction.None;
            return a;
        }
    }
}
