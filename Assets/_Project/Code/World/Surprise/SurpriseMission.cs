using System;
using Unity.Netcode;
using UnityEngine;

namespace SomethingWaits.World
{
    /// <summary>
    /// Base de red de una misión sorpresa. El host sortea cuál se activa y replica el estado y las piezas
    /// para que quien vuelve tras desconectarse vea exactamente lo mismo.
    /// </summary>
    [RequireComponent(typeof(NetworkObject))]
    public abstract class SurpriseMission : NetworkBehaviour
    {
        /// <summary>Las pruebas de otros sistemas y el robot automático la apagan para jugar la misión base.</summary>
        public static bool Enabled { get; set; } = true;
        /// <summary>Las pruebas lo apagan para no pisar el historial real del jugador.</summary>
        public static bool PersistHistory { get; set; } = true;
        /// <summary>Solo editor: fuerza una misión concreta al probar.</summary>
        public static SurpriseKind ForcedKind { get; set; }
        /// <summary>La misión sorpresa activa en todos los equipos; null si no hay ninguna.</summary>
        public static SurpriseMission Active { get; private set; }
        public static bool IsPending => Active != null && Active.IsActiveMission && !Active.IsComplete;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Enabled = true;
            PersistHistory = true;
            ForcedKind = SurpriseKind.None;
            Active = null;
        }

        private readonly NetworkVariable<bool> active = new(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private readonly NetworkVariable<byte> foundMask = new(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private readonly NetworkVariable<bool> powered = new(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private readonly NetworkVariable<bool> barrierOpen = new(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private bool hasPendingActivation, pendingActive;
        private int pendingSeed;

        public abstract SurpriseKind Kind { get; }
        public virtual MissionPieceId[] Pieces => SurpriseRules.PiecesOf(Kind);
        public bool IsActiveMission => active.Value;
        public bool IsPowered => powered.Value;
        public bool IsBarrierOpen => barrierOpen.Value;

        public int PiecesFound
        {
            get
            {
                var pieces = Pieces;
                int count = 0;
                for (int i = 0; i < pieces.Length; i++)
                    if (Has(pieces[i])) count++;
                return count;
            }
        }

        public bool Has(MissionPieceId piece) => piece != MissionPieceId.None && (foundMask.Value & Bit(piece)) != 0;

        public abstract bool IsComplete { get; }
        /// <summary>Si es verdadero, no se puede llamar a la extracción hasta completar la misión.</summary>
        public abstract bool BlocksCall { get; }
        /// <summary>Objetivo con la luz ya devuelta («qué · detalle»).</summary>
        public abstract string Objective { get; }

        public override void OnNetworkSpawn()
        {
            active.OnValueChanged += OnActiveChanged;
            foundMask.OnValueChanged += OnFoundChanged;
            powered.OnValueChanged += OnWorldChanged;
            barrierOpen.OnValueChanged += OnWorldChanged;
            if (IsServer && hasPendingActivation)
            {
                hasPendingActivation = false;
                if (pendingActive) ServerActivate(pendingSeed);
                else ServerDeactivate();
            }
            if (active.Value) Active = this;
        }

        public override void OnNetworkDespawn()
        {
            active.OnValueChanged -= OnActiveChanged;
            foundMask.OnValueChanged -= OnFoundChanged;
            powered.OnValueChanged -= OnWorldChanged;
            barrierOpen.OnValueChanged -= OnWorldChanged;
            if (Active == this) Active = null;
        }

        private void OnActiveChanged(bool previous, bool current)
        {
            if (current) Active = this;
            else if (Active == this) Active = null;
            OnActivatedChanged(current);
        }

        private void OnFoundChanged(byte previous, byte current) => OnPiecesChanged(current);
        private void OnWorldChanged(bool previous, bool current) => OnWorldStateChanged();

        protected virtual void OnActivatedChanged(bool isActive) { }
        protected virtual void OnPiecesChanged(byte mask) { }
        protected virtual void OnWorldStateChanged() { }
        protected virtual void OnServerActivate(int seed) { }
        protected virtual void OnServerPieceTaken(MissionPieceId piece) { }

        /// <summary>Solo host: activa esta misión con la semilla de la partida.</summary>
        public void ServerActivate(int seed)
        {
            if (!IsSpawned)
            {
                hasPendingActivation = true;
                pendingActive = true;
                pendingSeed = seed;
                return;
            }
            if (!IsServer) return;
            foundMask.Value = 0;
            active.Value = true;
            Active = this;
            OnServerActivate(seed);
        }

        /// <summary>Solo host: deja esta misión apagada en esta partida.</summary>
        public void ServerDeactivate()
        {
            if (!IsSpawned)
            {
                hasPendingActivation = true;
                pendingActive = false;
                return;
            }
            if (!IsServer) return;
            active.Value = false;
            if (Active == this) Active = null;
        }

        /// <summary>Solo host: actualiza si ya volvió la luz y si la barrera/salida ya se abrió.</summary>
        public void ServerSetWorldState(bool isPowered, bool isBarrierOpen)
        {
            if (!IsServer) return;
            if (powered.Value != isPowered) powered.Value = isPowered;
            if (barrierOpen.Value != isBarrierOpen) barrierOpen.Value = isBarrierOpen;
        }

        /// <summary>Solo host: registra una pieza encontrada por el equipo. Falso si ya la tenían o no toca.</summary>
        public bool ServerTakePiece(MissionPieceId piece)
        {
            if (!IsServer || !active.Value || piece == MissionPieceId.None) return false;
            if (Array.IndexOf(Pieces, piece) < 0) return false;
            byte bit = Bit(piece);
            if ((foundMask.Value & bit) != 0) return false;
            foundMask.Value |= bit;
            OnServerPieceTaken(piece);
            return true;
        }

        protected void ServerSetFoundMask(byte mask)
        {
            if (IsServer && foundMask.Value != mask) foundMask.Value = mask;
        }

        public abstract void ServerForceComplete();

        private static byte Bit(MissionPieceId piece) => (byte)(1 << ((int)piece - 1));
    }
}
