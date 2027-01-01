using System;
using Unity.Netcode;
using UnityEngine;

namespace SomethingWaits.World
{
    /// <summary>Lo implementa el jugador: dónde quedan sus manos con la cápsula, en el equipo que lo dibuja. World no conoce Players.</summary>
    public interface ICapsuleCarrier
    {
        /// <summary>Centro y giro de la cápsula tal como la lleva. Falso si todavía no la tiene cogida.</summary>
        bool TryGetCapsule(out Pose at);
    }

    /// <summary>
    /// Misión sorpresa «El traslado» (laboratorio): soltar la cápsula de la pared con dos llaves y llevarla a su base junto al ascensor.
    /// La lleva una persona con las dos manos y late cada vez más deprisa hasta que la pasa o la deja un rato en el suelo.
    /// El host decide quién la lleva y dónde queda; cada equipo la dibuja en esas manos.
    /// </summary>
    [DefaultExecutionOrder(120)] // después de CharacterSkeleton (110): la cápsula va donde han quedado las manos
    public sealed class TransferMission : SurpriseMission
    {
        private const ulong Nobody = ulong.MaxValue;
        /// <summary>Del suelo al centro de la cápsula tumbada, y del anclaje y de la base a su sitio (Docs/design/MISIONES_SORPRESA_PLAN.md).</summary>
        public const float OnFloor = 0.170f;
        private static readonly Vector3 OnWall = new(0f, 0f, -0.215f), OnBase = new(0f, 0.640f, 0f);
        private const float DropDown = 3.5f, InFront = 0.62f;

        [SerializeField] private SurpriseSettings settings;
        [SerializeField] private PieceSpot[] spots = Array.Empty<PieceSpot>();
        [Tooltip("Base junto al ascensor: solo está cuando toca esta misión.")]
        [SerializeField] private GameObject[] props = Array.Empty<GameObject>();
        [Tooltip("Uno por sitio posible. El host elige uno cada partida; los demás no se ven.")]
        [SerializeField] private CapsuleAnchor[] anchors = Array.Empty<CapsuleAnchor>();
        [SerializeField] private CapsuleBody capsule;
        [SerializeField] private Transform stand;
        [SerializeField] private Renderer standPilot;
        [SerializeField] private Material pilotRed, pilotGreen;
        [SerializeField] private AudioSource standAudio;

        private readonly NetworkVariable<byte> anchor = new(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private readonly NetworkVariable<byte> state = new(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private readonly NetworkVariable<bool> free = new(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private readonly NetworkVariable<ulong> holder = new(Nobody, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private readonly NetworkVariable<Vector3> restAt = new(default, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private readonly NetworkVariable<float> restYaw = new(0f, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private readonly NetworkVariable<byte> beat = new(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        private readonly TransferModel model = new();
        private Vector3 lastFeet;
        private float lastYaw, nextBeat;

        private SurpriseSettings Config => SurpriseSettings.Or(settings);

        public override SurpriseKind Kind => SurpriseKind.Transfer;
        public override bool IsComplete => (CapsuleState)state.Value == CapsuleState.Delivered;
        public override bool BlocksCall => true;
        public PieceSpot[] Spots => spots;
        public CapsuleAnchor[] Anchors => anchors;
        public CapsuleBody Capsule => capsule;
        public Transform Stand => stand;
        public CapsuleState State => (CapsuleState)state.Value;
        /// <summary>Ya no la sujeta la pared.</summary>
        public bool IsFree => free.Value;
        public ulong HolderId => holder.Value;
        /// <summary>0 tranquilo, 1 acelerado, 2 desbocado.</summary>
        public int Beat => beat.Value;
        public float BeatInterval => Mathf.Max(0.2f, Config.HeartInterval[Mathf.Clamp(Beat, 0, 2)]);
        public float BeatRange => Config.HeartRange[Mathf.Clamp(Beat, 0, 2)];
        public float ReleaseSeconds => Config.ReleaseSeconds;
        public float NoiseScale => Config.CapsuleNoiseScale;
        public bool HasKeys => PiecesFound == Pieces.Length;
        public CapsuleAnchor Anchor => anchor.Value < anchors.Length ? anchors[anchor.Value] : null;

        /// <summary>Esta persona lleva la cápsula ahora mismo. Igual en todos los equipos.</summary>
        public static bool IsCarrying(ulong clientId) => Active is TransferMission t && t.IsSpawned && t.holder.Value == clientId;
        /// <summary>Lo más deprisa que va quien la lleva (m/s).</summary>
        public static float CarrySpeed => Active is TransferMission t ? t.Config.CarrySpeed : float.MaxValue;
        /// <summary>El cuerpo de la cápsula que lleva el jugador local: su mira lo atraviesa.</summary>
        public static bool IsOwnCapsule(Collider c, ulong clientId) => IsCarrying(clientId) && Active is TransferMission t && t.capsule != null && c.transform.IsChildOf(t.capsule.transform);

        private (int, byte, bool) told = (-1, 0, false);
        private string objective;
        public override string Objective
        {
            get
            {
                var now = (Pieces.Length - PiecesFound, state.Value, free.Value);
                if (objective != null && now == told) return objective;
                told = now;
                return objective = TransferModel.Describe(now.Item1, State, now.Item3);
            }
        }

        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();
            anchor.OnValueChanged += OnByte;
            state.OnValueChanged += OnState;
            holder.OnValueChanged += OnHolder;
            free.OnValueChanged += OnFree;
            Draw();
        }

        public override void OnNetworkDespawn()
        {
            anchor.OnValueChanged -= OnByte;
            state.OnValueChanged -= OnState;
            holder.OnValueChanged -= OnHolder;
            free.OnValueChanged -= OnFree;
            base.OnNetworkDespawn();
        }

        protected override void OnActivatedChanged(bool isActive) => Draw();

        protected override void OnServerActivate(int seed)
        {
            model.Reset();
            anchor.Value = (byte)(anchors.Length > 0 ? new System.Random(seed ^ 0x77E1).Next(anchors.Length) : 0);
            Publish();
            ServerPlacePieces(spots, new[] { Anchor != null ? Anchor.transform.position : transform.position }, Config.MinPieceDistance, seed);
            Draw();
        }

        private void Publish()
        {
            if (state.Value != (byte)model.State) state.Value = (byte)model.State;
            if (free.Value != model.IsFree) free.Value = model.IsFree;
            ulong who = model.Holder ?? Nobody;
            if (holder.Value != who) holder.Value = who;
        }

        /// <summary>Solo host y pruebas: fija el sitio de esta partida.</summary>
        public void ServerSetAnchor(int index)
        {
            if (IsServer && index >= 0 && index < anchors.Length) anchor.Value = (byte)index;
        }

        // ---------------- Solo host ----------------

        public bool CanRelease => IsActiveMission && !IsComplete && !free.Value && HasKeys && IsPowered;

        /// <summary>Con las dos llaves giradas: queda en las manos de quien la ha soltado.</summary>
        public bool ServerRelease(ulong clientId)
        {
            if (!IsServer || !CanRelease || !model.Release(clientId)) return false;
            Publish();
            return true;
        }

        /// <summary>La coge del suelo, del anclaje abierto o de las manos de un compañero.</summary>
        public bool ServerTake(ulong clientId)
        {
            if (!IsServer || !IsActiveMission || !CanCarry(clientId) || !model.Take(clientId)) return false;
            Publish();
            return true;
        }

        /// <summary>En pie, fuera de un escondite y sin cambiar la batería.</summary>
        public bool CanCarry(ulong clientId)
        {
            if (!NetworkManager.ConnectedClients.TryGetValue(clientId, out var client) || client.PlayerObject == null) return false;
            var body = client.PlayerObject;
            if (body.TryGetComponent(out IVitals vitals) && (vitals.IsDowned || vitals.IsDead || vitals.IsDarted || vitals.IsKnocked)) return false;
            return HidingSpot.Of(clientId) == null && !(body.TryGetComponent(out IRechargeable torch) && torch.IsRecharging);
        }

        public bool ServerDeliver(ulong clientId)
        {
            if (!IsServer || !IsActiveMission || !model.Deliver(clientId)) return false;
            StimulusService.TryEmit(StimulusType.DoorSlow, stand.position, clientId);
            Publish();
            return true;
        }

        /// <summary>El jugador local la deja en el suelo.</summary>
        public void RequestPutDown()
        {
            if (IsSpawned) PutDownRpc();
        }

        [Rpc(SendTo.Server)]
        private void PutDownRpc(RpcParams rpcParams = default) => ServerPutDown(rpcParams.Receive.SenderClientId);

        public bool ServerPutDown(ulong clientId)
        {
            if (!IsServer || model.Holder != clientId) return false;
            TrackHolder(clientId);
            Drop(clientId, fell: false);
            return true;
        }

        private bool TrackHolder(ulong clientId)
        {
            if (!NetworkManager.ConnectedClients.TryGetValue(clientId, out var client) || client.PlayerObject == null) return false;
            lastFeet = client.PlayerObject.transform.position;
            lastYaw = client.PlayerObject.transform.eulerAngles.y;
            return true;
        }

        private void Drop(ulong who, bool fell)
        {
            if (!model.PutDown(who)) return;
            if (FindFloor(lastFeet, lastYaw, fell ? 0.35f : InFront, out var at))
            {
                restAt.Value = at;
                restYaw.Value = lastYaw;
                StimulusService.TryEmit(StimulusType.Machinery, at, who, Config.CapsuleNoiseScale * (fell ? 1f : 0.3f));
            }
            else model.ReturnToAnchor();
            Publish();
        }

        private static readonly RaycastHit[] Hits = new RaycastHit[16];

        /// <summary>Delante de quien la deja, sin atravesar la pared, y con suelo debajo.</summary>
        private bool FindFloor(Vector3 feet, float yaw, float ahead, out Vector3 floor)
        {
            Vector3 waist = feet + Vector3.up * 0.6f, way = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
            if (Nearest(Physics.SphereCastNonAlloc(waist, 0.17f, way, Hits, ahead, ~0, QueryTriggerInteraction.Ignore), out var wall)) ahead = Mathf.Max(0f, wall.distance - 0.03f);
            foreach (float far in new[] { ahead, 0f })
                if (Nearest(Physics.RaycastNonAlloc(waist + way * far, Vector3.down, Hits, DropDown, ~0, QueryTriggerInteraction.Ignore), out var ground))
                {
                    floor = ground.point;
                    return true;
                }
            floor = default;
            return false;
        }

        private static bool Nearest(int count, out RaycastHit nearest)
        {
            nearest = default;
            float best = float.MaxValue;
            for (int i = 0; i < count; i++)
            {
                if (Hits[i].distance >= best || Hits[i].distance <= 0f && Hits[i].point == default || Hits[i].collider.GetComponentInParent<IVitals>() != null) continue; // las personas no son suelo
                best = Hits[i].distance;
                nearest = Hits[i];
            }
            return best < float.MaxValue;
        }

        public override void ServerForceComplete()
        {
            if (!IsServer) return;
            ServerFindAll(spots);
            model.ForceDelivered();
            Publish();
        }

        private void Update()
        {
            if (!IsSpawned || !IsServer || !IsActiveMission || IsComplete) return;
            if (model.Holder is { } who && (!TrackHolder(who) || !CanCarry(who))) Drop(who, fell: true); // derribado, muerto o desconectado
            model.Tick(Time.deltaTime, Config.CalmSeconds);
            var level = Config.For(MatchSetup.Difficulty);
            byte now = (byte)model.Beat(level.HeartFast, level.HeartWild);
            if (beat.Value != now) beat.Value = now;
            if (!free.Value || model.State == CapsuleState.Anchored || Time.time < nextBeat) return;
            // Un estímulo por segundo como mucho: a más, solo llenaría el registro.
            nextBeat = Time.time + Mathf.Max(1f, BeatInterval);
            StimulusService.TryEmitAudible(StimulusType.Machinery, CapsuleAt, BeatRange, model.Holder ?? Stimulus.NoSource);
        }

        private Vector3 CapsuleAt => capsule != null ? capsule.transform.position : transform.position;

        // ---------------- Lo que se ve ----------------

        private void LateUpdate()
        {
            if (!IsSpawned || capsule == null || !IsActiveMission) return;
            capsule.Place(Where());
        }

        private Pose Where()
        {
            switch (State)
            {
                case CapsuleState.Delivered when stand != null:
                    return new Pose(stand.TransformPoint(OnBase), stand.rotation);
                case CapsuleState.Resting:
                    return new Pose(restAt.Value + Vector3.up * OnFloor, Quaternion.Euler(0f, restYaw.Value, 0f));
                case CapsuleState.Carried when BodyOf(holder.Value) is { } body:
                    if (body.TryGetComponent(out ICapsuleCarrier hands) && hands.TryGetCapsule(out var held)) return held;
                    return new Pose(body.transform.TransformPoint(0f, 1.05f, 0.36f), body.transform.rotation);
            }
            return Anchor != null ? new Pose(Anchor.transform.TransformPoint(OnWall), Anchor.transform.rotation) : new Pose(CapsuleAt, capsule.transform.rotation);
        }

        /// <summary>El cuerpo de ese jugador, también en los equipos que no son el host.</summary>
        private static NetworkBehaviour BodyOf(ulong clientId)
        {
            foreach (var prey in PreyRegistry.All)
                if (prey is NetworkBehaviour net && net != null && net.OwnerClientId == clientId && net is IVitals) return net;
            return null;
        }

        private void OnByte(byte previous, byte current) => Draw();

        private void OnFree(bool previous, bool current)
        {
            if (current && Anchor != null) Anchor.ShowOpen();
            Draw();
        }

        private void OnState(byte previous, byte current)
        {
            if (previous == current) return;
            if (State == CapsuleState.Resting)
            {
                capsule.Thump();
                SoundSubtitles.ReportSpatial("La cápsula golpea el suelo", CapsuleAt, 14f);
            }
            else if (State == CapsuleState.Delivered)
            {
                SurpriseSounds.Play(standAudio, SurpriseSounds.Dock);
                SurpriseSounds.Play(standAudio, SurpriseSounds.Ready);
                PlayerFeedback.ShowInfo("La cápsula está en su base", NoticeTopic.Errand);
            }
            Draw();
        }

        private void OnHolder(ulong previous, ulong current)
        {
            if (current == NetworkManager.LocalClientId) PlayerFeedback.ShowInfo($"Llevas la cápsula · {ControlInput.Prompt("Drop")} para dejarla", NoticeTopic.Errand);
        }

        private void Draw()
        {
            bool on = IsActiveMission;
            ShowAll(props, on);
            for (int i = 0; i < anchors.Length; i++) if (anchors[i] != null) anchors[i].Show(on && i == anchor.Value);
            if (capsule != null) capsule.Show(on);
            if (standPilot != null) standPilot.sharedMaterial = IsComplete ? pilotGreen : pilotRed;
        }
    }
}
