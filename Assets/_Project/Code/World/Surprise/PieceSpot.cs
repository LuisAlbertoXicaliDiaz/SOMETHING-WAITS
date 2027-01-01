using Unity.Netcode;
using UnityEngine;

namespace SomethingWaits.World
{
    /// <summary>
    /// Sitio donde puede aparecer una pieza de la misión sorpresa. El host decide qué pieza hay (None = vacío, ni se ve ni se toca).
    /// No ocupa hueco: al cogerla cuenta para todo el equipo y avisa a todos.
    /// </summary>
    public sealed class PieceSpot : NetworkInteractable
    {
        [Tooltip("Zona abierta a la que pertenece este sitio (para repartir las piezas en zonas distintas).")]
        [SerializeField] private string zone = string.Empty;
        [Tooltip("Modelos indexados por MissionPieceId (0, vacío). Los de las misiones del otro mapa pueden faltar.")]
        [SerializeField] private GameObject[] looks = System.Array.Empty<GameObject>();

        private readonly NetworkVariable<byte> piece = new(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private Collider[] solids;
        private bool hasPendingPiece;
        private byte pendingPiece;
        private int outlined;

        public string Zone => zone;
        public MissionPieceId Piece => (MissionPieceId)piece.Value;
        public override bool IsAvailable => Piece != MissionPieceId.None;
        /// <summary>Un modelo por pieza, en el índice de <see cref="MissionPieceId"/>.</summary>
        public GameObject LookOf(MissionPieceId id) => (int)id < looks.Length ? looks[(int)id] : null;

        public override string GetPrompt() => IsAvailable ? "Coger " + SurpriseRules.TheNameOf(Piece) : string.Empty;

        protected override void Awake()
        {
            base.Awake();
            solids = GetComponentsInChildren<Collider>(true);
            Show();
        }

        public override void OnNetworkSpawn()
        {
            piece.OnValueChanged += OnPieceChanged;
            if (IsServer && hasPendingPiece)
            {
                hasPendingPiece = false;
                piece.Value = pendingPiece;
            }
            Show();
        }

        public override void OnNetworkDespawn() => piece.OnValueChanged -= OnPieceChanged;

        /// <summary>Solo host: coloca una pieza en este sitio (None para dejarlo vacío).</summary>
        public void ServerSet(MissionPieceId next)
        {
            if (!IsSpawned)
            {
                hasPendingPiece = true;
                pendingPiece = (byte)next;
                return;
            }
            if (!IsServer) return;
            piece.Value = (byte)next;
        }

        /// <summary>Solo host, para probar (F4): trae este sitio, con su pieza, a otro punto en todos los equipos.</summary>
        public void ServerBring(Vector3 to)
        {
            if (IsServer && IsSpawned) BringRpc(to);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void BringRpc(Vector3 to) => transform.position = to;

        private void OnPieceChanged(byte previous, byte current) => Show();

        private void Show()
        {
            int index = piece.Value;
            bool visible = index != (int)MissionPieceId.None;
            for (int i = 0; i < looks.Length; i++)
                if (looks[i] != null && looks[i].activeSelf != (visible && i == index))
                    looks[i].SetActive(visible && i == index);
            if (IsSpawned && visible && LookOf(Piece) is { } look && (outlined & 1 << index) == 0)
            {
                outlined |= 1 << index;
                // Las pequeñas van encima de una caja: el contorno, solo en la pieza.
                var top = look.transform.Find("Encima");
                OutlineRequests.Ask(top != null ? top.gameObject : look);
            }
            if (solids != null)
                foreach (var c in solids)
                    if (c != null) c.enabled = visible;
        }

        protected override InteractionResult ServerCanInteract(ulong clientId)
        {
            var current = Piece;
            if (current == MissionPieceId.None) return InteractionResult.Busy;
            var active = SurpriseMission.Active;
            if (active == null || !active.IsActiveMission || active.Has(current)) return InteractionResult.Busy;
            return InteractionResult.Ok;
        }

        protected override void ServerInteract(ulong clientId)
        {
            var taken = Piece;
            var active = SurpriseMission.Active;
            if (taken == MissionPieceId.None || active == null || !active.ServerTakePiece(taken)) return;
            piece.Value = (byte)MissionPieceId.None;
            StimulusService.TryEmit(StimulusType.PickupItem, transform.position, clientId);
            TakenRpc(taken, active.PiecesFound, active.Pieces.Length);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void TakenRpc(MissionPieceId taken, int found, int total)
        {
            var clip = SoundFiles.Get("pieza_coger");
            PlaySound(clip);
            SoundSubtitles.ReportSpatial("Pieza recogida", transform.position, audioSource != null ? audioSource.maxDistance : 12f);
            string name = SurpriseRules.NameOf(taken);
            if (name.Length > 0) name = char.ToUpper(name[0]) + name.Substring(1);
            PlayerFeedback.ShowInfo($"{name} · {found} de {total}", NoticeTopic.Errand);
        }
    }
}
