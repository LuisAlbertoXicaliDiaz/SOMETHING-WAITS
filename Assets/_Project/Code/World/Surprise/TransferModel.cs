namespace SomethingWaits.World
{
    public enum CapsuleState : byte { Anchored = 0, Carried = 1, Resting = 2, Delivered = 3 }

    /// <summary>
    /// El traslado. C# puro: dónde está la cápsula, quién la lleva y cómo de deprisa late. Late más cuanto más rato la lleva la misma
    /// persona; se calma al pasarla o al dejarla un rato en el suelo.
    /// </summary>
    public sealed class TransferModel
    {
        private float carried, rested;
        private ulong? last; // quien la llevaba: si la vuelve a coger antes de que se calme, sigue donde iba

        public CapsuleState State { get; private set; }
        /// <summary>Ya no la sujeta el anclaje: se coge sin mantener pulsado.</summary>
        public bool IsFree { get; private set; }
        public ulong? Holder { get; private set; }

        public void Reset()
        {
            State = CapsuleState.Anchored;
            IsFree = false;
            Holder = last = null;
            carried = rested = 0f;
        }

        /// <summary>0 tranquilo, 1 acelerado, 2 desbocado.</summary>
        public int Beat(float fast, float wild) => State is CapsuleState.Anchored or CapsuleState.Delivered ? 0 : carried >= wild ? 2 : carried >= fast ? 1 : 0;

        /// <summary>Se suelta de la pared y queda en las manos de quien lo ha hecho.</summary>
        public bool Release(ulong who)
        {
            if (State != CapsuleState.Anchored || IsFree) return false;
            IsFree = true;
            return Take(who);
        }

        /// <summary>La coge del suelo, del anclaje ya abierto o de las manos de otro.</summary>
        public bool Take(ulong who)
        {
            if (!IsFree || State == CapsuleState.Delivered || Holder == who) return false;
            if (last != who) carried = 0f;
            State = CapsuleState.Carried;
            Holder = last = who;
            rested = 0f;
            return true;
        }

        /// <summary>La deja en el suelo. Solo quien la lleva.</summary>
        public bool PutDown(ulong who)
        {
            if (State != CapsuleState.Carried || Holder != who) return false;
            State = CapsuleState.Resting;
            Holder = null;
            rested = 0f;
            return true;
        }

        /// <summary>No había suelo donde dejarla: vuelve a su anclaje, ya abierto.</summary>
        public void ReturnToAnchor()
        {
            if (State == CapsuleState.Delivered) return;
            State = CapsuleState.Anchored;
            Holder = last = null;
            carried = rested = 0f;
        }

        public bool Deliver(ulong who)
        {
            if (State != CapsuleState.Carried || Holder != who) return false;
            ForceDelivered();
            return true;
        }

        public void ForceDelivered()
        {
            State = CapsuleState.Delivered;
            IsFree = true;
            Holder = null;
        }

        public void Tick(float dt, float calmSeconds)
        {
            if (State == CapsuleState.Carried) carried += dt;
            else if (State == CapsuleState.Resting && carried > 0f && (rested += dt) >= calmSeconds)
            {
                carried = 0f;
                last = null;
            }
        }

        public static string Describe(int missingKeys, CapsuleState state, bool free)
        {
            const string what = "Saca la cápsula · ";
            if (missingKeys > 0) return what + (missingKeys == 1 ? "Falta encontrar una llave de anclaje." : "Faltan las dos llaves de anclaje.");
            if (!free) return what + "Con las dos llaves, suéltala de su anclaje.";
            return what + (state == CapsuleState.Carried ? "Llévala a su base, junto al ascensor." : "Recógela y llévala a su base, junto al ascensor.");
        }
    }
}
