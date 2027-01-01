using System.Collections.Generic;
using UnityEngine;

namespace SomethingWaits.World
{
    public enum TruckChargeState : byte { None = 0, Charging = 1, Charged = 2 }

    /// <summary>
    /// Reglas puras de «La camioneta no arranca»: encontrar las tres piezas, cargar la batería con corriente
    /// y montar todo en la camioneta. Nunca dice dónde está nada.
    /// </summary>
    public sealed class TruckRepairModel
    {
        private const byte BatteryBit = 1 << ((int)MissionPieceId.Battery - 1);
        private const byte HoseBit = 1 << ((int)MissionPieceId.Hose - 1);
        private const byte JerrycanBit = 1 << ((int)MissionPieceId.Jerrycan - 1);
        private const byte AllBits = BatteryBit | HoseBit | JerrycanBit;

        private byte foundMask;
        private byte mountedMask;
        private TruckChargeState chargeState;
        private double chargeStart;
        private float chargeSeconds = 25f;

        public TruckChargeState ChargeState => chargeState;
        public bool IsComplete => (mountedMask & AllBits) == AllBits;
        public bool IsFound(MissionPieceId piece) => piece != MissionPieceId.None && (foundMask & Bit(piece)) != 0;
        public bool IsMounted(MissionPieceId piece) => piece != MissionPieceId.None && (mountedMask & Bit(piece)) != 0;

        public void Reset()
        {
            foundMask = 0;
            mountedMask = 0;
            chargeState = TruckChargeState.None;
            chargeStart = 0d;
            chargeSeconds = 25f;
        }

        public void Sync(byte found, byte mounted, TruckChargeState state, double startedAt, float duration)
        {
            foundMask = found;
            mountedMask = mounted;
            chargeState = state;
            chargeStart = startedAt;
            chargeSeconds = duration > 0.01f ? duration : 0.01f;
        }

        public void Found(MissionPieceId piece)
        {
            if (piece is MissionPieceId.Battery or MissionPieceId.Hose or MissionPieceId.Jerrycan)
                foundMask |= Bit(piece);
        }

        /// <summary>Pide batería encontrada, luz devuelta y cargador libre.</summary>
        public bool BeginCharge(bool powered, double now, float seconds)
        {
            if (!powered || !IsFound(MissionPieceId.Battery) || IsMounted(MissionPieceId.Battery) || chargeState != TruckChargeState.None)
                return false;
            chargeState = TruckChargeState.Charging;
            chargeStart = now;
            chargeSeconds = seconds > 0.01f ? seconds : 0.01f;
            return true;
        }

        public float Charge(double now)
        {
            if (chargeState == TruckChargeState.Charged || IsMounted(MissionPieceId.Battery)) return 1f;
            if (chargeState != TruckChargeState.Charging) return 0f;
            return Mathf.Clamp01((float)((now - chargeStart) / chargeSeconds));
        }

        /// <summary>Solo con la carga completa.</summary>
        public bool TakeCharged(double now)
        {
            if (chargeState != TruckChargeState.Charging || Charge(now) < 1f) return false;
            chargeState = TruckChargeState.Charged;
            return true;
        }

        /// <summary>Siguiente pieza lista para montar: manguera, bidón y batería cargada, en ese orden.</summary>
        public MissionPieceId NextToMount
        {
            get
            {
                if (IsFound(MissionPieceId.Hose) && !IsMounted(MissionPieceId.Hose)) return MissionPieceId.Hose;
                if (IsFound(MissionPieceId.Jerrycan) && !IsMounted(MissionPieceId.Jerrycan)) return MissionPieceId.Jerrycan;
                if (chargeState == TruckChargeState.Charged && !IsMounted(MissionPieceId.Battery)) return MissionPieceId.Battery;
                return MissionPieceId.None;
            }
        }

        public bool Mount(MissionPieceId piece)
        {
            if (piece == MissionPieceId.None || IsMounted(piece)) return false;
            if (piece == MissionPieceId.Battery)
            {
                if (chargeState != TruckChargeState.Charged) return false;
            }
            else if (piece is MissionPieceId.Hose or MissionPieceId.Jerrycan)
            {
                if (!IsFound(piece)) return false;
            }
            else return false;

            mountedMask |= Bit(piece);
            return true;
        }

        public string MissingShortList()
        {
            var missing = new List<string>(3);
            if (!IsMounted(MissionPieceId.Battery)) missing.Add(SurpriseRules.NameOf(MissionPieceId.Battery));
            if (!IsMounted(MissionPieceId.Hose)) missing.Add(SurpriseRules.NameOf(MissionPieceId.Hose));
            if (!IsMounted(MissionPieceId.Jerrycan)) missing.Add(SurpriseRules.NameOf(MissionPieceId.Jerrycan));
            return missing.Count == 0 ? string.Empty : $"Le falta: {JoinList(missing)}";
        }

        public string Describe(double now, bool barrierOpen)
        {
            string tail = barrierOpen ? " La barrera ya está abierta." : string.Empty;
            if (IsComplete) return "Camioneta lista." + tail;

            var toFind = new List<string>(3);
            if (!IsFound(MissionPieceId.Battery)) toFind.Add("la batería");
            if (!IsFound(MissionPieceId.Hose)) toFind.Add("la manguera");
            if (!IsFound(MissionPieceId.Jerrycan)) toFind.Add("el bidón");

            var toMount = new List<string>(3);
            if (IsFound(MissionPieceId.Hose) && !IsMounted(MissionPieceId.Hose)) toMount.Add("la manguera");
            if (IsFound(MissionPieceId.Jerrycan) && !IsMounted(MissionPieceId.Jerrycan)) toMount.Add("el bidón");
            if (chargeState == TruckChargeState.Charged && !IsMounted(MissionPieceId.Battery)) toMount.Add("la batería");

            var clauses = new List<string>(3);
            if (toFind.Count > 0) clauses.Add("encontrar " + JoinList(toFind));
            if (IsFound(MissionPieceId.Battery) && !IsMounted(MissionPieceId.Battery))
            {
                if (chargeState == TruckChargeState.None)
                    clauses.Add("cargar la batería");
                else if (chargeState == TruckChargeState.Charging)
                    clauses.Add(Charge(now) >= 1f
                        ? "coger la batería cargada"
                        : $"cargar la batería ({Mathf.RoundToInt(Charge(now) * 100f)} %)");
            }
            if (toMount.Count > 0) clauses.Add("montar " + JoinList(toMount));

            return $"Deja lista la camioneta · Falta {JoinList(clauses)}.{tail}";
        }

        private static string JoinList(IReadOnlyList<string> items)
        {
            if (items.Count == 0) return string.Empty;
            if (items.Count == 1) return items[0];
            string text = items[0];
            for (int i = 1; i < items.Count; i++)
                text += (i == items.Count - 1 ? " y " : ", ") + items[i];
            return text;
        }

        private static byte Bit(MissionPieceId piece) => (byte)(1 << ((int)piece - 1));
    }
}
