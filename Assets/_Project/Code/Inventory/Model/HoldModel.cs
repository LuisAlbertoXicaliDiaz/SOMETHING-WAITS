namespace SomethingWaits.Inventory
{
    /// <summary>Acción que se mantiene pulsada unos segundos. C# puro. Soltar o dejar de cumplir las condiciones empieza de cero.</summary>
    public sealed class HoldModel
    {
        private readonly float seconds;
        private float held;

        public HoldModel(float seconds) => this.seconds = seconds > 0.01f ? seconds : 0.01f;

        /// <summary>De 0 a 1.</summary>
        public float Progress => held >= seconds ? 1f : held / seconds;
        public ulong? Holder { get; private set; }

        /// <summary>Falso si ya lo está haciendo otra persona.</summary>
        public bool Begin(ulong who)
        {
            if (Holder.HasValue) return Holder == who;
            Holder = who;
            held = 0f;
            return true;
        }

        /// <summary>Solo corta quien lo está haciendo.</summary>
        public void Cancel(ulong who)
        {
            if (Holder == who) Clear();
        }

        /// <summary>Devuelve true una sola vez, al completarse.</summary>
        public bool Tick(float dt, bool stillValid)
        {
            if (!Holder.HasValue) return false;
            if (!stillValid) { Clear(); return false; }
            held += dt;
            if (held < seconds) return false;
            Clear();
            return true;
        }

        private void Clear()
        {
            Holder = null;
            held = 0f;
        }
    }
}
