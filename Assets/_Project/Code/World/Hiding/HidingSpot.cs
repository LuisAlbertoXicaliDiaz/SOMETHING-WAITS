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
        /// <param name="hurry">Lo sacan a rastras: más rápido.</param>
        void ServerPlace(Vector3 position, bool hurry);
    }

    /// <summary>
    /// Taquilla, contenedor o hueco bajo una cama donde cabe una persona. El host decide quién está dentro.
    /// Dentro no se ve ni se huele a nadie, pero si algo lo vio entrar, sabe dónde está.
    /// </summary>
    public sealed class HidingSpot : NetworkInteractable
    {
        public const ulong Nobody = ulong.MaxValue;
        /// <summary>Lo que se tarda en entrar o salir (prototipo).</summary>
        public const float MoveSeconds = 1.15f;
        public const float DragSeconds = 0.28f;

        [SerializeField] private HidingKind kind;
        [Tooltip("Cómo se llama («el ropero»). Vacío: taquilla o contenedor.")]
        [SerializeField] private string place = string.Empty;
        [Tooltip("Desde dónde se mira estando dentro. Su frente es hacia fuera.")]
        [SerializeField] private Transform view;
        [Tooltip("Dónde se queda de pie al salir. Debe estar despejado.")]
        [SerializeField] private Transform exit;
        [Tooltip("Puerta o tapa que se abre al entrar y salir. Vacío en las camas.")]
        [SerializeField] private Transform lid;
        [SerializeField] private Vector3 lidOpen = new Vector3(0f, 105f, 0f);

        private readonly NetworkVariable<ulong> occupant = new(Nobody, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        private float lidClock = float.PositiveInfinity;
        private Quaternion lidClosed;
        private bool shutLater;
        private float ajar;

        private static readonly List<HidingSpot> Spots = new();
        public static IReadOnlyList<HidingSpot> All => Spots;

        public HidingKind Kind => kind;
        public Transform View => view;
        /// <summary>Dónde se sale. Si algo lo tapa en esta partida (un generador elegido), el hueco libre más cercano.</summary>
        public Vector3 ExitPosition
        {
            get
            {
                Vector3 at = exit.position;
                if (Fits(at)) return at;
                for (float away = 0.4f; away <= 2f; away += 0.2f)
                    for (int i = 0; i < 16; i++)
                    {
                        Vector3 to = at + Quaternion.Euler(0f, i * 22.5f, 0f) * exit.forward * away;
                        if (Fits(to) && Physics.Raycast(to + Vector3.up * 0.5f, Vector3.down, 0.7f, ~0, QueryTriggerInteraction.Ignore)
                            && !Physics.Linecast(at + Vector3.up * 1.6f, to + Vector3.up * 1.6f, ~0, QueryTriggerInteraction.Ignore)) return to;
                    }
                return at;
            }
        }

        /// <summary>No se ofrece si una máquina de esta partida lo tapa y desde dentro no se vería nada. Para salir, siempre.</summary>
        public override bool IsAvailable => IsOccupied || !Physics.CheckSphere(view.position, 0.04f, ~0, QueryTriggerInteraction.Ignore);

        private static readonly Collider[] InTheWay = new Collider[16];

        private static bool Fits(Vector3 feet)
        {
            int n = Physics.OverlapCapsuleNonAlloc(feet + Vector3.up * 0.42f, feet + Vector3.up * 1.4f, 0.36f, InTheWay, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
                if (InTheWay[i].GetComponentInParent<IVitals>() == null) return false; // las personas se apartan
            return true;
        }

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

        private void OnOccupant(ulong previous, ulong current)
        {
            lidClock = 0f;
            namedFor = Nobody;
            shutLater = kind != HidingKind.Bed;
            PlaySound(kind == HidingKind.Bed ? ProceduralSounds.Footstep(2) : ProceduralSounds.Hatch, 0.35f);
        }

        protected override void Awake()
        {
            base.Awake();
            if (lid != null) lidClosed = lid.localRotation;
        }

        /// <summary>Se abre, deja pasar y se cierra. Cada equipo lo anima a partir del ocupante replicado.</summary>
        private void AnimateLid()
        {
            // Con alguien dentro no cierra del todo: por ahí lo ven sus compañeros. En su propia pantalla sí, o taparía la vista.
            float wanted = IsSpawned && IsOccupied && occupant.Value != NetworkManager.LocalClientId ? (kind == HidingKind.Locker ? 0.10f : 0.16f) : 0f;
            if (lidClock > MoveSeconds + 0.5f && ajar == wanted) return;
            ajar = Mathf.MoveTowards(ajar, wanted, Time.deltaTime * 0.5f);
            lidClock += Time.deltaTime;
            float open = Mathf.SmoothStep(0f, 1f, lidClock / 0.26f) * (1f - Mathf.SmoothStep(0f, 1f, (lidClock - MoveSeconds * 0.72f) / 0.34f));
            if (lid != null) lid.localRotation = lidClosed * Quaternion.Euler(lidOpen * Mathf.Max(open, ajar));
            if (!shutLater || lidClock < MoveSeconds) return;
            shutLater = false;
            PlaySound(ProceduralSounds.Click, 0.25f);
        }

        public override string GetPrompt()
        {
            bool mine = IsOccupied && occupant.Value == NetworkManager.LocalClientId;
            if (mine) return "Salir";
            if (IsOccupied) return OccupiedPrompt();
            if (!string.IsNullOrEmpty(place)) return "Esconderse en " + place;
            return kind switch
            {
                HidingKind.Locker => "Esconderse en la taquilla",
                HidingKind.Bin => "Esconderse en el contenedor",
                _ => "Esconderse debajo",
            };
        }

        private ulong namedFor = Nobody;
        private string occupiedText;

        private string OccupiedPrompt()
        {
            if (namedFor == occupant.Value) return occupiedText;
            occupiedText = "Ocupado";
            foreach (var body in PreyRegistry.All)
                if (body is NetworkBehaviour net && net.OwnerClientId == occupant.Value && net.TryGetComponent(out IPlayerDisplayName who) && !string.IsNullOrEmpty(who.DisplayName))
                {
                    occupiedText = $"Aquí se esconde {who.DisplayName}";
                    namedFor = occupant.Value;
                }
            return occupiedText;
        }

        protected override InteractionResult ServerCanInteract(ulong clientId)
        {
            if (occupant.Value == clientId) return InteractionResult.Ok;
            if (!IsAvailable) return InteractionResult.NotAllowed;
            return IsOccupied || Of(clientId) != null ? InteractionResult.NotAllowed : InteractionResult.Ok;
        }

        protected override void ServerInteract(ulong clientId)
        {
            StimulusService.TryEmit(StimulusType.DoorSlow, transform.position, clientId);
            if (occupant.Value == clientId)
            {
                ServerRelease(hurry: false);
                return;
            }
            occupant.Value = clientId;
            Body(clientId)?.ServerPlace(transform.position, hurry: false);
        }

        /// <summary>Solo host: quien esté dentro sale (por su pie o a rastras).</summary>
        public void ServerRelease(bool hurry = true)
        {
            if (!IsServer || !IsOccupied) return;
            ulong who = occupant.Value;
            occupant.Value = Nobody;
            Body(who)?.ServerPlace(ExitPosition, hurry);
        }

        private IHides Body(ulong clientId) =>
            NetworkManager.ConnectedClients.TryGetValue(clientId, out var client) && client.PlayerObject != null
                ? client.PlayerObject.GetComponent<IHides>() : null;

        private void Update()
        {
            AnimateLid();
            // Quien se desconecta escondido no deja el sitio ocupado.
            if (IsSpawned && IsServer && IsOccupied && !NetworkManager.ConnectedClients.ContainsKey(occupant.Value)) occupant.Value = Nobody;
        }
    }
}
