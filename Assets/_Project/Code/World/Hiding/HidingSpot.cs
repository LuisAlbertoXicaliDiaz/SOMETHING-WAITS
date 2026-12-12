using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

namespace SomethingWaits.World
{
    /// <summary>Tipo de escondite: cambia lo que se ve desde dentro y los textos.</summary>
    public enum HidingKind : byte
    {
        Locker = 0,
        Bin = 1,
        Bed = 2,
    }

    /// <summary>
    /// Lo implementa el jugador: el host lo coloca dentro o fuera de un escondite.
    /// World no conoce al módulo Players.
    /// </summary>
    public interface IHides
    {
        /// <summary>Solo host.</summary>
        void ServerPlace(Vector3 position);
    }

    /// <summary>
    /// Taquilla, contenedor o hueco bajo una cama donde cabe una persona. El host decide quién está dentro.
    /// Dentro no se ve ni se huele a nadie, pero si algo lo vio entrar, sabe dónde está.
    /// </summary>
    public sealed class HidingSpot : NetworkInteractable
    {
        public const ulong Nobody = ulong.MaxValue;

        [SerializeField] private HidingKind kind;
        [Tooltip("Desde dónde se mira estando dentro. Su frente es hacia fuera.")]
        [SerializeField] private Transform view;
        [Tooltip("Dónde se queda de pie al salir. Debe estar despejado.")]
        [SerializeField] private Transform exit;

        private readonly NetworkVariable<ulong> occupant = new(Nobody, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        private static readonly List<HidingSpot> Spots = new();
        public static IReadOnlyList<HidingSpot> All => Spots;

        public HidingKind Kind => kind;
        public Transform View => view;
        public Vector3 ExitPosition => exit.position;
        public bool IsOccupied => occupant.Value != Nobody;
        public ulong OccupantId => occupant.Value;

        /// <summary>El escondite en el que está esta persona, o null. Igual en todos los equipos.</summary>
        public static HidingSpot Of(ulong clientId)
        {
            foreach (var s in Spots) if (s.occupant.Value == clientId) return s;
            return null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Spots.Clear();

        public override void OnNetworkSpawn()
        {
            Spots.Add(this);
            occupant.OnValueChanged += OnOccupant;
        }

        public override void OnNetworkDespawn()
        {
            Spots.Remove(this);
            occupant.OnValueChanged -= OnOccupant;
        }

        private void OnOccupant(ulong previous, ulong current) =>
            PlaySound(kind == HidingKind.Bed ? ProceduralSounds.Footstep(2) : ProceduralSounds.Hatch, 0.6f);

        public override string GetPrompt()
        {
            bool mine = IsOccupied && occupant.Value == NetworkManager.LocalClientId;
            if (mine) return "Salir";
            if (IsOccupied) return "Ocupado";
            return kind switch
            {
                HidingKind.Locker => "Esconderse en la taquilla",
                HidingKind.Bin => "Esconderse en el contenedor",
                _ => "Esconderse debajo",
            };
        }

        protected override InteractionResult ServerCanInteract(ulong clientId)
        {
            if (occupant.Value == clientId) return InteractionResult.Ok;
            return IsOccupied || Of(clientId) != null ? InteractionResult.NotAllowed : InteractionResult.Ok;
        }

        protected override void ServerInteract(ulong clientId)
        {
            StimulusService.TryEmit(StimulusType.DoorSlow, transform.position, clientId);
            if (occupant.Value == clientId)
            {
                ServerRelease();
                return;
            }
            occupant.Value = clientId;
            Body(clientId)?.ServerPlace(transform.position);
        }

        /// <summary>Solo host: quien esté dentro sale (por su pie o a rastras).</summary>
        public void ServerRelease()
        {
            if (!IsServer || !IsOccupied) return;
            ulong who = occupant.Value;
            occupant.Value = Nobody;
            Body(who)?.ServerPlace(exit.position);
        }

        private IHides Body(ulong clientId) =>
            NetworkManager.ConnectedClients.TryGetValue(clientId, out var client) && client.PlayerObject != null
                ? client.PlayerObject.GetComponent<IHides>() : null;

        private void Update()
        {
            // Quien se desconecta escondido no deja el sitio ocupado.
            if (IsSpawned && IsServer && IsOccupied && !NetworkManager.ConnectedClients.ContainsKey(occupant.Value)) occupant.Value = Nobody;
        }
    }
}
