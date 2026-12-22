using SomethingWaits.Net;
using SomethingWaits.World;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace SomethingWaits.Players
{
    /// <summary>
    /// Identidad replicada del jugador. Solo el host escribe el número de jugador (1..6),
    /// derivado de la plaza asignada en la aprobación de conexión.
    /// </summary>
    public sealed class PlayerIdentity : NetworkBehaviour, IPlayerDisplayName
    {
        private static readonly Color[] SlotColors =
        {
            new Color(0.85f, 0.25f, 0.25f),
            new Color(0.25f, 0.55f, 0.90f),
            new Color(0.30f, 0.75f, 0.35f),
            new Color(0.90f, 0.75f, 0.20f),
            new Color(0.65f, 0.35f, 0.85f),
            new Color(0.95f, 0.55f, 0.20f),
        };

        [SerializeField] private Renderer[] tintedRenderers;

        private readonly NetworkVariable<int> playerNumber = new NetworkVariable<int>(
            0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        private readonly NetworkVariable<FixedString32Bytes> displayName = new NetworkVariable<FixedString32Bytes>(
            default, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        private MaterialPropertyBlock block;

        /// <summary>1..6, o 0 si aún no está asignado.</summary>
        public int PlayerNumber => playerNumber.Value;
        public string DisplayName => displayName.Value.ToString();

        public override void OnNetworkSpawn()
        {
            if (IsServer)
            {
                var session = NetworkManager.GetComponent<SessionService>();
                int slot = session != null && session.TryGetSlot(OwnerClientId, out int s) ? s : (int)OwnerClientId;
                playerNumber.Value = slot + 1;
                displayName.Value = new FixedString32Bytes($"Jugador {slot + 1}");
            }

            playerNumber.OnValueChanged += OnNumberChanged;
            ApplyVisuals();
        }

        public override void OnNetworkDespawn()
        {
            playerNumber.OnValueChanged -= OnNumberChanged;
        }

        private void OnNumberChanged(int previous, int current) => ApplyVisuals();

        private void ApplyVisuals()
        {
            gameObject.name = $"Player_{PlayerNumber}_{(IsOwner ? "Local" : "Remote")}";
            if (PlayerNumber <= 0 || tintedRenderers == null) return;

            block ??= new MaterialPropertyBlock();
            var color = SlotColors[(PlayerNumber - 1) % SlotColors.Length];
            foreach (var r in tintedRenderers)
            {
                if (r == null) continue;
                r.GetPropertyBlock(block);
                block.SetColor("_BaseColor", color);
                r.SetPropertyBlock(block);
            }
        }
    }
}
