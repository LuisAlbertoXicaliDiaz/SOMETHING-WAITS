using UnityEngine;

namespace SomethingWaits.Players
{
    public enum LifeState : byte
    {
        Standing = 0,
        /// <summary>Incapacitado: se arrastra y un compañero puede levantarlo.</summary>
        Downed = 1,
        /// <summary>Muerte definitiva: pasa a espectador (D-09).</summary>
        Dead = 2,
    }

    /// <summary>
    /// Reglas de derribo y muerte, sin red ni escena. Se puede caer un número de veces; la siguiente mata.
    /// Derribado corre el tiempo, menos mientras alguien lo está levantando.
    /// </summary>
    public sealed class LifeModel
    {
        private readonly int recoverable;
        private readonly float bleedOutSeconds;

        public LifeModel(int recoverableDowns, float bleedOutSeconds)
        {
            recoverable = Mathf.Max(0, recoverableDowns);
            this.bleedOutSeconds = bleedOutSeconds;
        }

        public LifeState State { get; private set; }
        /// <summary>Veces que lo han derribado en esta partida.</summary>
        public int Downs { get; private set; }
        public float BleedLeft { get; private set; }

        /// <summary>Recibe un golpe. Falso si ya estaba fuera de combate.</summary>
        public bool Hit()
        {
            if (State != LifeState.Standing) return false;
            Downs++;
            State = Downs > recoverable ? LifeState.Dead : LifeState.Downed;
            BleedLeft = State == LifeState.Downed ? bleedOutSeconds : 0f;
            return true;
        }

        /// <summary>Pasa el tiempo derribado. Verdadero en el instante en que muere.</summary>
        public bool Tick(float dt, bool beingRevived)
        {
            if (State != LifeState.Downed || beingRevived || bleedOutSeconds <= 0f) return false;
            BleedLeft = Mathf.Max(0f, BleedLeft - dt);
            if (BleedLeft > 0f) return false;
            State = LifeState.Dead;
            return true;
        }

        /// <summary>Le curan una herida: vuelve a aguantar una caída más. Falso si no tenía o no está en pie.</summary>
        public bool Heal()
        {
            if (State != LifeState.Standing || Downs == 0) return false;
            Downs--;
            return true;
        }

        /// <summary>Vuelve tras una caída de la conexión tal como estaba.</summary>
        public void Restore(LifeState state, int downs, float bleedLeft)
        {
            State = state;
            Downs = Mathf.Max(0, downs);
            BleedLeft = state == LifeState.Downed ? Mathf.Clamp(bleedLeft, 0.1f, Mathf.Max(0.1f, bleedOutSeconds)) : 0f;
        }

        public bool Recover()
        {
            if (State != LifeState.Downed) return false;
            State = LifeState.Standing;
            BleedLeft = 0f;
            return true;
        }
    }
}
