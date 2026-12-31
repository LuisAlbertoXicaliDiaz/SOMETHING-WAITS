using System;
using SomethingWaits.Net;
using SomethingWaits.World;
using Unity.Netcode;
using UnityEngine;

namespace SomethingWaits.Players
{
    /// <summary>
    /// Derribo, reanimación y muerte definitiva (D-08, D-09). Todo el estado lo escribe el host; las reglas están en <see cref="LifeModel"/>.
    /// Un derribado se arrastra y espera ayuda. En solitario nadie puede darla: se levanta solo una vez (D-18).
    /// </summary>
    [RequireComponent(typeof(PlayerMotor))]
    public sealed class PlayerVitals : NetworkBehaviour, IVitals, IPrey, IDartTarget, IKnockable, IRevivable, IRemembered
    {
        public const ulong Nobody = ulong.MaxValue;

        [SerializeField] private VitalsSettings settings;
        [SerializeField] private Transform eyes;

        private readonly NetworkVariable<LifeState> life = new(LifeState.Standing, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private readonly NetworkVariable<byte> downs = new(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private readonly NetworkVariable<float> bleedLeft = new(0f, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private readonly NetworkVariable<ulong> reviver = new(Nobody, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private readonly NetworkVariable<float> progress = new(0f, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        private PlayerMotor motor;
        private PlayerFlashlight flashlight;
        private LifeModel model;
        private Vector3 reviverFrom;
        private bool secondWindUsed;
        private float protectedUntil = float.NegativeInfinity;
        private float reviveDurationOverride;
        private Func<bool> reviveCanContinue;
        private Action reviveOnCompleted;

        public event Action ServerDowned;
        public event Action ServerDied;
        /// <summary>En todos los equipos: alguien cae (true) o se levanta (false).</summary>
        public static event Action<PlayerVitals, bool> Changed;
        /// <summary>Solo pruebas en host (Editor, Development Build o el .exe compilado con modo Dios; F5): el anfitrión no recibe golpes ni gasta estamina.</summary>
        public static bool GodMode { get; set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetGodMode() => GodMode = false;

        public VitalsSettings Settings => settings;
        public LifeState Life => life.Value;
        public bool IsDowned => life.Value != LifeState.Standing;

        private readonly NetworkVariable<double> dartedUntil = new(0d, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private readonly NetworkVariable<double> stabilisedUntil = new(0d, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        /// <summary>Segundos que le quedan dormido por un dardo (0 si nada).</summary>
        public float DartedSeconds => IsSpawned ? Mathf.Max(0f, (float)(dartedUntil.Value - NetworkManager.ServerTime.Time)) : 0f;
        /// <summary>Sin poder hacer nada: dormido por un dardo o tirado por un escopetazo.</summary>
        public bool IsDarted => DartedSeconds > 0f || IsKnocked;

        // Escopetazo de un compañero: hacia dónde sale despedido (x, z), cuándo cayó y cuándo está otra vez de pie. Lo ven todos los equipos.
        private readonly NetworkVariable<Vector4> knock = new(default, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private float knockSafeUntil;

        public bool IsKnocked => TryGetKnock(out _, out _, out _);

        /// <summary>En todos los equipos: lo que lleva en el suelo, lo que le falta para estar de pie y el empujón (m/s).</summary>
        public bool TryGetKnock(out float elapsed, out float left, out Vector3 push)
        {
            Vector4 k = knock.Value;
            float now = IsSpawned ? NetworkManager.ServerTime.TimeAsFloat : 0f;
            elapsed = Mathf.Max(0f, now - k.z);
            left = k.w - now;
            push = new Vector3(k.x, 0f, k.y);
            return IsSpawned && k.w > 0f && left > 0f && !IsDowned;
        }

        /// <summary>Solo host: lo tira al suelo sin hacerle daño. Ni derribado, ni escondido, ni recién levantado.</summary>
        public bool ServerKnock(Vector3 from, ShotgunSettings s)
        {
            if (!IsServer || IsDowned || IsDead || HidingSpot.Of(OwnerClientId) != null || Time.time < knockSafeUntil) return false;
            Vector3 away = transform.position - from;
            away.y = 0f;
            away = away.sqrMagnitude > 0.0001f ? away.normalized : -transform.forward;
            float now = NetworkManager.ServerTime.TimeAsFloat;
            knock.Value = new Vector4(away.x * s.PlayerPush, away.z * s.PlayerPush, now, now + s.PlayerDownSeconds);
            knockSafeUntil = Time.time + s.PlayerDownSeconds + s.PlayerSafeSeconds;
            if (TryGetComponent(out IDropsHeld hands)) hands.ServerDropHeld();
            return true;
        }

        /// <summary>Un compañero le ha dado con el dardo: no puede moverse unos segundos.</summary>
        public bool ServerDart(DartSettings darts)
        {
            if (!IsServer || IsDead) return false;
            dartedUntil.Value = NetworkManager.ServerTime.Time + darts.PlayerSeconds;
            return true;
        }

        public bool ServerStun(float seconds) => false;
        /// <summary>Segundos que le quedan sin desangrarse.</summary>
        public float StabilisedSeconds => IsSpawned && life.Value == LifeState.Downed ? Mathf.Max(0f, (float)(stabilisedUntil.Value - NetworkManager.ServerTime.Time)) : 0f;
        public bool IsStabilised => StabilisedSeconds > 0f;

        /// <summary>Solo host: durante estos segundos, derribado, no se desangra.</summary>
        public bool ServerStabilise(float seconds)
        {
            if (!IsServer || life.Value != LifeState.Downed) return false;
            stabilisedUntil.Value = NetworkManager.ServerTime.Time + seconds;
            return true;
        }
        public bool IsDead => life.Value == LifeState.Dead;
        /// <summary>Veces que ha caído en esta partida.</summary>
        public int Downs => downs.Value;
        /// <summary>Una captura más y es la última.</summary>
        public bool IsLastChance => downs.Value >= settings.RecoverableDowns;
        /// <summary>Segundos que le quedan derribado (se replica una vez por segundo).</summary>
        public float BleedLeft => bleedLeft.Value;
        public bool IsBeingRevived => reviver.Value != Nobody;
        public ulong ReviverId => reviver.Value;
        public bool WillRecover => life.Value == LifeState.Downed && reviver.Value == OwnerClientId;
        public float ReviveProgress => progress.Value;

        public ulong OwnerId => OwnerClientId;
        public ulong PreyId => OwnerClientId;
        public Transform Root => transform;
        public Vector3 Center => transform.position + Vector3.up * 0.5f;
        public bool IsHidden => Hiding != null;
        private HidingSpot Hiding => HidingSpot.Of(OwnerClientId);
        public Vector3 Feet => IsHidden ? Hiding.ExitPosition : transform.position;
        public Vector3 Eyes => eyes.position;
        public Vector3 Gaze => eyes.forward;
        public bool CanWatch => IsSpawned && !IsDead;
        public float Visibility => (motor.IsCrouching ? settings.CrouchVisibility : 1f) * (flashlight != null && flashlight.IsOn ? settings.FlashlightVisibility : 1f);
        public bool TryGetBeam(out Vector3 origin, out Vector3 direction, out float halfAngle)
        {
            origin = direction = default;
            halfAngle = 0f;
            if (flashlight == null || !flashlight.TryGetLightCone(out origin, out direction, out _, out float angle)) return false;
            halfAngle = angle * 0.5f;
            return true;
        }
        public bool CanBeHunted => IsSpawned && !IsDowned && !IsArriving && Time.time >= protectedUntil;

        private void Awake()
        {
            motor = GetComponent<PlayerMotor>();
            flashlight = GetComponent<PlayerFlashlight>();
        }

        public override void OnNetworkSpawn()
        {
            PreyRegistry.Add(this);
            RevivableRegistry.Add(this);
            DartBodies.Add(this, transform);
            life.OnValueChanged += OnLife;
            if (IsServer) model = new LifeModel(settings.RecoverableDowns, settings.BleedOutSeconds);
        }

        public override void OnNetworkDespawn()
        {
            PreyRegistry.Remove(this);
            RevivableRegistry.Remove(this);
            DartBodies.Remove(this);
            life.OnValueChanged -= OnLife;
            StopArriving();
        }

        private void OnLife(LifeState previous, LifeState current)
        {
            if (restoring) return; // vuelve como estaba: no acaba de caer
            bool was = previous != LifeState.Standing, now = current != LifeState.Standing;
            if (was != now) Changed?.Invoke(this, now);
        }

        // ---------------- Volver tras un corte (T-21) ----------------

        /// <summary>Lo más que se espera a que cargue el mapa: pasado esto vuelve a ser presa, para que tardar no sea un refugio (prototipo).</summary>
        private const float ArriveAtMost = 45f;
        private float arriveBy;
        private bool restoring;
        private NetworkManager arrivingAt;

        /// <summary>Solo host: ya tiene cuerpo, pero su dueño aún está cargando el mapa y no puede defenderse.</summary>
        public bool IsArriving => arrivingAt != null;

        private struct Memory
        {
            public LifeState Life;
            public int Downs;
            public float BleedLeft, Stabilised;
            public double DartedUntil;
            public bool SecondWindUsed;
        }

        void IRemembered.ServerRemember(PlayerRecord record) => record.Put(new Memory
        {
            Life = model.State, Downs = model.Downs, BleedLeft = model.BleedLeft, Stabilised = StabilisedSeconds, DartedUntil = dartedUntil.Value, SecondWindUsed = secondWindUsed,
        });

        /// <summary>Derribado se fue, derribado vuelve. Mientras no está nadie puede ayudarlo, así que tampoco se desangra.</summary>
        void IRemembered.ServerRestore(PlayerRecord record)
        {
            if (!record.TryGet(out Memory was)) return;
            restoring = true;
            model.Restore(was.Life, was.Downs, was.BleedLeft);
            secondWindUsed = was.SecondWindUsed;
            dartedUntil.Value = was.DartedUntil;
            if (was.Stabilised > 0f) stabilisedUntil.Value = NetworkManager.ServerTime.Time + was.Stabilised;
            Publish();
            restoring = false;
            arriveBy = Time.time + ArriveAtMost;
            arrivingAt = NetworkManager;
            arrivingAt.OnClientConnectedCallback += OnArrived;
        }

        private void OnArrived(ulong clientId)
        {
            if (clientId == OwnerClientId) StopArriving();
        }

        private void StopArriving()
        {
            if (arrivingAt == null) return;
            arrivingAt.OnClientConnectedCallback -= OnArrived;
            arrivingAt = null;
            protectedUntil = Time.time + settings.ProtectedSeconds;
        }

        /// <summary>Copia las reglas al estado que ven todos.</summary>
        private void Publish()
        {
            downs.Value = (byte)model.Downs;
            bleedLeft.Value = Mathf.Ceil(model.BleedLeft);
            life.Value = model.State;
        }

        private void ServerStopRevive()
        {
            reviver.Value = Nobody;
            progress.Value = 0f;
            reviveDurationOverride = 0f;
            reviveCanContinue = null;
            reviveOnCompleted = null;
        }

        public bool ServerHit(Vector3 from)
        {
            if (!IsServer || !CanBeHunted || (GodMode && OwnerClientId == NetworkManager.ServerClientId)) return false;
            if (Hiding != null) Hiding.ServerRelease(); // lo saca a rastras
            model.Hit();
            Publish();
            ServerDowned?.Invoke();
            IncidentSignals.NotifyServerDowned();
            if (model.State == LifeState.Dead) ServerDied?.Invoke();
            return true;
        }

        public bool ServerBeginRevive(ulong clientId)
        {
            if (!IsServer || life.Value != LifeState.Downed || IsBeingRevived || clientId == OwnerClientId || !CanRevive(clientId)) return false;
            reviveDurationOverride = settings.ReviveSeconds * RoleTraits.Of(NetworkManager.ConnectedClients[clientId].PlayerObject).ReviveTime;
            reviveCanContinue = null;
            reviveOnCompleted = null;
            progress.Value = 0f;
            reviverFrom = NetworkManager.ConnectedClients[clientId].PlayerObject.transform.position;
            reviver.Value = clientId;
            return true;
        }

        /// <summary>Solo host: reanimación rápida (p. ej. jeringa de adrenalina en 1 s) usando el mismo camino y validación.</summary>
        public bool ServerBeginFastRevive(ulong reviverClientId, float durationSeconds, Func<bool> canContinue, Action onCompleted)
        {
            if (!IsServer || life.Value != LifeState.Downed || IsBeingRevived || reviverClientId == OwnerClientId || !CanRevive(reviverClientId)) return false;
            reviveDurationOverride = Mathf.Max(0.1f, durationSeconds);
            reviveCanContinue = canContinue;
            reviveOnCompleted = onCompleted;
            progress.Value = 0f;
            reviverFrom = NetworkManager.ConnectedClients[reviverClientId].PlayerObject.transform.position;
            reviver.Value = reviverClientId;
            return true;
        }

        private bool CanRevive(ulong clientId)
        {
            if (!NetworkManager.ConnectedClients.TryGetValue(clientId, out var client) || client.PlayerObject == null) return false;
            if (client.PlayerObject.TryGetComponent(out IVitals other) && other.IsDowned) return false;
            return Vector3.Distance(client.PlayerObject.transform.position, transform.position) <= settings.ReviveRange;
        }

        private bool StandsStill(ulong clientId) =>
            Vector3.Distance(NetworkManager.ConnectedClients[clientId].PlayerObject.transform.position, reviverFrom) <= settings.ReviveStandStill;

        private void Update()
        {
            if (!IsSpawned || !IsServer) return;
            if (IsArriving && Time.time > arriveBy) StopArriving();
            if (life.Value != LifeState.Downed) return;
            if (!IsBeingRevived) TrySecondWind();
            if (IsBeingRevived && !WillRecover && !(CanRevive(reviver.Value) && StandsStill(reviver.Value) && (reviveCanContinue == null || reviveCanContinue()))) ServerStopRevive();
            if (model.Tick(Time.deltaTime, IsBeingRevived || IsStabilised || IsArriving))
            {
                Publish();
                ServerDied?.Invoke();
                return;
            }
            if (!Mathf.Approximately(bleedLeft.Value, Mathf.Ceil(model.BleedLeft))) bleedLeft.Value = Mathf.Ceil(model.BleedLeft);
            if (!IsBeingRevived) return;
            float duration = WillRecover ? settings.SecondWindSeconds : (reviveDurationOverride > 0f ? reviveDurationOverride : settings.ReviveSeconds);
            float value = progress.Value + Time.deltaTime / Mathf.Max(0.1f, duration);
            if (value < 1f)
            {
                progress.Value = value;
                return;
            }
            var completed = reviveOnCompleted;
            reviveOnCompleted = null;
            ServerRecover();
            completed?.Invoke();
        }

        /// <summary>Sin compañeros que puedan ayudar, la primera caída no es el final: se levanta por su cuenta, una sola vez.</summary>
        private void TrySecondWind()
        {
            if (secondWindUsed || settings.SecondWindSeconds <= 0f) return;
            if (NetworkManager.ConnectedClientsIds.Count != 1 || !NetworkManager.ConnectedClients.ContainsKey(OwnerClientId)) return;
            secondWindUsed = true;
            progress.Value = 0f;
            reviver.Value = OwnerClientId;
        }

        /// <summary>Solo host: le curan una herida. En solitario le devuelve también la segunda oportunidad.</summary>
        public bool ServerHeal()
        {
            if (!IsServer || !model.Heal()) return false;
            secondWindUsed = false;
            Publish();
            return true;
        }

        /// <summary>Solo host: vuelve a estar en pie.</summary>
        public void ServerRecover()
        {
            if (!IsServer || !model.Recover()) return;
            bool revivedByTeammate = IsBeingRevived && !WillRecover;
            protectedUntil = Time.time + settings.ProtectedSeconds;
            ServerStopRevive();
            stabilisedUntil.Value = 0d;
            Publish();
            if (revivedByTeammate) IncidentSignals.NotifyServerRevived();
        }
    }
}
