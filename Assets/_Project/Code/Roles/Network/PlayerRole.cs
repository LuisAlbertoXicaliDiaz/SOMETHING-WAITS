using System.Collections.Generic;
using SomethingWaits.Inventory;
using SomethingWaits.Players;
using SomethingWaits.World;
using Unity.Netcode;
using UnityEngine;

namespace SomethingWaits.Roles
{
    /// <summary>
    /// El rol del jugador: sale del personaje elegido. El propietario pide usar la habilidad; el host comprueba y la aplica.
    /// Ventajas, no llaves: nada de la misión necesita un rol concreto (Docs/design/ROLES.md).
    /// </summary>
    [RequireComponent(typeof(PlayerAppearance))]
    public sealed class PlayerRole : NetworkBehaviour, IRoleTraits
    {
        /// <summary>Tiempo para que llegue el personaje que pidió quien entra con la partida empezada.</summary>
        private const float LoadoutDelay = 1f;

        [SerializeField] private RoleSettings settings;

        private readonly NetworkVariable<double> readyAt = new(0d, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private readonly NetworkVariable<double> activeUntil = new(0d, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private readonly NetworkVariable<byte> used = new(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        /// <summary>Dónde ha dejado faroles. Va replicado: quien entra tarde también los ve.</summary>
        private readonly NetworkList<Vector3> lanterns = new(null, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private readonly List<GameObject> lit = new();

        private static readonly List<PlayerRole> all = new();
        private static readonly CreatureTracks tracks = new();
        private static readonly Dictionary<ulong, Vector3> seen = new(); // solo host: dónde está ahora mismo cada criatura
        private static EvidenceLog evidence = new();
        private static bool listening;

        private PlayerAppearance appearance;
        private PlayerIdentity identity;
        private PlayerVitals vitals;
        private PlayerInventory inventory;
        private PlayerFlashlight flashlight;
        private bool equipped;
        private float insideSince, senseAt;

        public static IReadOnlyList<PlayerRole> All => all;
        public RoleSettings Settings => settings;
        public PlayerLook Look => appearance.Look;
        public string DisplayName => identity != null ? identity.DisplayName : string.Empty;
        public PlayerVitals Vitals => vitals;
        private double Now => NetworkManager.ServerTime.Time;
        public float CooldownLeft => IsSpawned ? Mathf.Max(0f, (float)(readyAt.Value - Now)) : 0f;
        public float ActiveLeft => IsSpawned ? Mathf.Max(0f, (float)(activeUntil.Value - Now)) : 0f;
        public bool IsActive => ActiveLeft > 0f;
        /// <summary>Usos que le quedan, o -1 si no tienen límite.</summary>
        public int UsesLeft { get { int max = settings.Of(Look).Uses; return max > 0 ? Mathf.Max(0, max - used.Value) : -1; } }
        /// <summary>Nombre de la última criatura identificada por el equipo; vacío si ninguna.</summary>
        public static string Identified { get; private set; } = string.Empty;

        /// <summary>Alguien ha llamado a posición: todo el equipo se ve.</summary>
        public static bool TeamCall
        {
            get
            {
                foreach (var r in all) if (r.Look == PlayerLook.Comunicador && r.IsActive) return true;
                return false;
            }
        }

        /// <summary>Segundos que le quedan a la llamada; 0 si no hay ninguna.</summary>
        public static float TeamCallLeft
        {
            get
            {
                float left = 0f;
                foreach (var r in all) if (r.Look == PlayerLook.Comunicador) left = Mathf.Max(left, r.ActiveLeft);
                return left;
            }
        }

        public RoleTraits Traits
        {
            get
            {
                if (settings == null) return RoleTraits.Neutral;
                var t = settings.Of(Look).Traits;
                if (Look == PlayerLook.Explorador && IsActive) t.StepNoise *= settings.QuietNoise;
                if (Look == PlayerLook.Logistica && inventory != null && inventory.IsFull) t.Speed *= settings.LoadedSpeed;
                return t;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            all.Clear();
            listening = false; // IncidentSignals se vacía al arrancar
            ForgetMatch();
        }

        private static void ForgetMatch()
        {
            tracks.Clear();
            seen.Clear();
            evidence = new EvidenceLog();
            Identified = string.Empty;
        }

        private void Awake()
        {
            appearance = GetComponent<PlayerAppearance>();
            identity = GetComponent<PlayerIdentity>();
            vitals = GetComponent<PlayerVitals>();
            inventory = GetComponent<PlayerInventory>();
            flashlight = GetComponent<PlayerFlashlight>();
        }

        public override void OnNetworkSpawn()
        {
            lanterns.OnListChanged += OnLanterns;
            ShowLanterns();
            if (all.Count == 0) ForgetMatch();
            all.Add(this);
            equipped = false;
            insideSince = -1f;
            if (!IsServer || listening) return;
            listening = true;
            IncidentSignals.ServerCreatureSampled += OnCreature;
        }

        public override void OnNetworkDespawn()
        {
            lanterns.OnListChanged -= OnLanterns;
            ClearLanterns();
            all.Remove(this);
            if (all.Count > 0 || !listening) return;
            listening = false;
            IncidentSignals.ServerCreatureSampled -= OnCreature;
        }

        public override void OnDestroy()
        {
            ClearLanterns();
            lanterns.Dispose();
            base.OnDestroy();
        }

        private static void OnCreature(ulong id, Vector3 position, bool seesAnyone, bool isPresent)
        {
            if (isPresent) seen[id] = position;
            else seen.Remove(id);
            if (isPresent && all.Count > 0) tracks.Step(id, position, Time.timeAsDouble, all[0].settings.TrackSpacing);
        }

        private void Update()
        {
            if (!IsSpawned || !RoleTraits.Enabled) return;
            if (IsOwner && Cursor.lockState == CursorLockMode.Locked && !ControlInput.GameplayBlocked && ControlInput.Pressed("Ability")) RequestUse();
            if (!IsServer) return;
            ServerLoadout();
            if (Look == PlayerLook.Investigador) ServerSense();
        }

        /// <summary>Al bajar, una vez: baterías de más o de menos según el rol.</summary>
        private void ServerLoadout()
        {
            if (equipped) return;
            if (TeamLobby.IsOpen) { insideSince = -1f; return; }
            if (insideSince < 0f) insideSince = Time.time;
            if (Time.time - insideSince < LoadoutDelay) return;
            equipped = true;
            int extra = settings.Of(Look).ExtraBatteries, id = SupplyId;
            for (; extra > 0; extra--) inventory.ServerTryAdd(id);
            for (; extra < 0; extra++) inventory.ServerTryConsume(id);
        }

        private int SupplyId => settings.Supply != null ? inventory.Catalog.IdOf(settings.Supply) : 0;

        private void ServerSense()
        {
            if (Time.time < senseAt || !CanAct) return;
            senseAt = Time.time + 1f;
            if (!tracks.TryFind(transform.position, settings.SenseRadius, Time.timeAsDouble, settings.SenseFreshSeconds, out _)) return;
            senseAt = Time.time + settings.SensePause;
            Tell(OwnerClientId, "Algo ha pasado por aquí hace muy poco");
        }

        private bool CanAct => !TeamLobby.IsOpen && !vitals.IsDowned && !vitals.IsDarted && HidingSpot.Of(OwnerClientId) == null;

        /// <summary>Jugador local: pide usar su habilidad. No cambia nada aquí.</summary>
        public void RequestUse()
        {
            if (IsSpawned) UseRpc();
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        private void UseRpc()
        {
            if (!ServerUse(out string message) && !string.IsNullOrEmpty(message)) RefuseRpc(message, RpcTarget.Single(OwnerClientId, RpcTargetUse.Temp));
        }

        /// <summary>Solo host: comprueba y aplica. Si no se puede, <paramref name="message"/> dice por qué y no se gasta. Público para pruebas.</summary>
        public bool ServerUse(out string message)
        {
            message = null;
            if (!IsServer || settings == null || !RoleTraits.Enabled || !CanAct) return false;
            if (CooldownLeft > 0f) { message = $"{RoleText.Ability(Look)}: lista en {Mathf.CeilToInt(CooldownLeft)} s"; return false; }
            if (UsesLeft == 0 && Look != PlayerLook.Medico) { message = Look == PlayerLook.Guardabosques ? "No te quedan faroles" : "No te quedan suministros"; return false; }
            spends = true;
            bool done = Look switch
            {
                PlayerLook.Tecnico => ServerRecharge(out message),
                PlayerLook.Medico => ServerFirstAid(out message),
                PlayerLook.Investigador => ServerAnalyse(),
                PlayerLook.Explorador => ServerQuiet(),
                PlayerLook.Comunicador => ServerCall(out message),
                PlayerLook.Guardabosques => ServerLantern(out message),
                PlayerLook.Vigia => ServerLookout(),
                _ => ServerSupply(out message),
            };
            if (!done) return false;
            var role = settings.Of(Look);
            readyAt.Value = Now + role.Cooldown;
            if (role.Uses > 0 && spends) used.Value++;
            UsedRpc();
            return true;
        }

        // ---------------- Habilidades (solo host) ----------------

        private bool ServerRecharge(out string message)
        {
            int helped = 0;
            foreach (var other in all)
            {
                var torch = other.flashlight;
                if (other.vitals.IsDead || !torch.IsEquipped || torch.IsRecharging || torch.Charge01 > 0.98f || Far(other, settings.RechargeRadius)) continue;
                torch.ServerSetCharge(Mathf.Min(1f, torch.Charge01 + settings.RechargeAmount));
                helped++;
                if (other != this) Tell(other.OwnerClientId, $"{DisplayName} ha recargado tu linterna");
            }
            message = helped > 0 ? null : "Aquí ninguna linterna necesita carga";
            if (helped > 0) Tell(OwnerClientId, helped == 1 ? "Una linterna recargada" : $"{helped} linternas recargadas");
            return helped > 0;
        }

        private bool spends; // si esta vez la habilidad gasta uno de sus usos

        /// <summary>Primero, quien se desangra; si nadie ha caído, una herida: la de quien peor esté, y a igualdad la de un compañero.</summary>
        private bool ServerFirstAid(out string message)
        {
            if (ServerStabilise(out message)) { spends = false; return true; }
            PlayerRole worst = null;
            foreach (var other in all)
            {
                if (other.vitals.Life != LifeState.Standing || other.vitals.Downs == 0 || Far(other, settings.HealRadius)) continue;
                if (worst == null || other.vitals.Downs > worst.vitals.Downs || other.vitals.Downs == worst.vitals.Downs && worst == this) worst = other;
            }
            message = worst == null ? "Nadie necesita curas por aquí" : UsesLeft == 0 ? "No te quedan vendajes" : null;
            if (message != null || !worst.vitals.ServerHeal()) return false;
            if (worst != this) Tell(worst.OwnerClientId, $"{DisplayName} te ha curado una herida");
            Tell(OwnerClientId, worst == this ? "Te has curado una herida" : $"Has curado una herida a {worst.DisplayName}");
            return true;
        }

        private bool ServerStabilise(out string message)
        {
            PlayerRole nearest = null;
            float best = settings.StabiliseRadius;
            foreach (var other in all)
            {
                if (other == this || other.vitals.Life != LifeState.Downed || other.vitals.IsStabilised) continue;
                float d = Vector3.Distance(transform.position, other.transform.position);
                if (d > best) continue;
                best = d;
                nearest = other;
            }
            message = null;
            if (nearest == null) return false;
            nearest.vitals.ServerStabilise(settings.StabiliseSeconds);
            Tell(nearest.OwnerClientId, $"{DisplayName} te mantiene con vida: aguanta");
            Tell(OwnerClientId, $"{nearest.DisplayName} aguantará {settings.StabiliseSeconds:0} s más");
            return true;
        }

        private bool ServerAnalyse()
        {
            StimulusService.TryEmit(StimulusType.Switch, transform.position, OwnerClientId, settings.AnalysisNoise);
            ServerReveal();
            if (!tracks.TryFind(transform.position, settings.TrackRadius, Time.timeAsDouble, settings.TrackLifetime, out var track))
            {
                Tell(OwnerClientId, near.Count > 0 ? "Hay huellas algo más lejos: acércate a ellas para tomar una prueba" : "Ningún rastro: por aquí no ha pasado nada hace poco");
                return true;
            }
            string trail = $"Pasó hace {Mathf.Max(1, (int)(Time.timeAsDouble - track.Time))} s, {CreatureTracks.Direction(track.Heading, transform.forward)}";
            string name = NameOf(track.Creature);
            var result = name == null ? EvidenceLog.Result.SamePlace : evidence.Add(track.Creature, track.Position, settings.EvidenceSeparation);
            Tell(OwnerClientId, result switch
            {
                EvidenceLog.Result.First => trail + ". Primera prueba: busca otra en otro sitio",
                EvidenceLog.Result.AlreadyKnown => $"{trail}. Es {name}",
                EvidenceLog.Result.SamePlace => trail + ". La segunda prueba tiene que ser de otro sitio",
                _ => trail,
            });
            if (result == EvidenceLog.Result.Identified) IdentifiedRpc(name);
            return true;
        }

        private const int MaxPrints = 48; // caben en un mensaje de alrededor de 1 KB
        private readonly List<CreatureTrack> near = new();

        /// <summary>Manda las huellas cercanas a quien usa el aparato, y solo a él.</summary>
        private void ServerReveal()
        {
            double now = Time.timeAsDouble;
            tracks.Collect(transform.position, settings.TrailRadius, now, settings.TrackLifetime, MaxPrints, near);
            var at = new Vector3[near.Count];
            var marks = new Vector2[near.Count];
            var kinds = new byte[near.Count];
            for (int i = 0; i < near.Count; i++)
            {
                var t = near[i];
                at[i] = t.Position;
                marks[i] = new Vector2(Mathf.Atan2(t.Heading.x, t.Heading.z) * Mathf.Rad2Deg, 1f - (float)((now - t.Time) / settings.TrackLifetime));
                kinds[i] = NetworkManager.SpawnManager.SpawnedObjects.TryGetValue(t.Creature, out var body) && body.TryGetComponent(out ICreatureIdentity who)
                    ? TrailPrints.KindOf(who.CreatureId) : TrailPrints.Unknown;
            }
            RevealRpc(at, marks, kinds, RpcTarget.Single(OwnerClientId, RpcTargetUse.Temp));
        }

        [Rpc(SendTo.SpecifiedInParams)]
        private void RevealRpc(Vector3[] at, Vector2[] marks, byte[] kinds, RpcParams rpcParams) =>
            TrailView.Show(transform.position, settings.TrailRadius, settings.TrailSeconds, settings.TrackSpacing, at, marks, kinds);

        private string NameOf(ulong creature) =>
            NetworkManager.SpawnManager.SpawnedObjects.TryGetValue(creature, out var body) && body.TryGetComponent(out ICreatureIdentity who) && !string.IsNullOrEmpty(who.CreatureId)
                ? MatchSetup.CreatureName(who.CreatureId) : null;

        private bool ServerQuiet()
        {
            activeUntil.Value = Now + settings.QuietSeconds;
            return true;
        }

        private bool ServerCall(out string message)
        {
            message = null;
            if (!flashlight.IsEquipped || flashlight.IsRecharging || flashlight.Charge01 < settings.CallCharge)
            {
                message = "La radio necesita batería en tu linterna";
                return false;
            }
            int others = 0;
            foreach (var r in all) if (r != this && !r.vitals.IsDead) others++;
            if (others == 0)
            {
                // A solas no hay a quién situar: la radio capta la maquinaria parada (la partida en solitario también cuenta con ella).
                float metres = NetworkGenerator.NearestPending(transform.position), jar = NetworkSpecimen.NearestWaiting(transform.position);
                if (!float.IsInfinity(jar))
                {
                    Tell(OwnerClientId, $"Nadie contesta. En la radio se oye un latido, a unos {jar:0} m");
                    flashlight.ServerSetCharge(flashlight.Charge01 - settings.CallCharge);
                    return true;
                }
                if (float.IsInfinity(metres)) { message = "Nadie contesta"; return false; }
                Tell(OwnerClientId, $"Nadie contesta. Interferencias de un generador parado, a unos {metres:0} m");
            }
            else
            {
                activeUntil.Value = Now + settings.CallSeconds;
                foreach (var r in all) if (r != this) Tell(r.OwnerClientId, $"{DisplayName} pide posiciones");
            }
            flashlight.ServerSetCharge(flashlight.Charge01 - settings.CallCharge);
            return true;
        }

        private bool ServerSupply(out string message)
        {
            message = null;
            if (inventory.ServerSpawnInFront(SupplyId) != null) return true;
            message = "Aquí no se puede";
            return false;
        }

        // ---------------- Ojo de venado ----------------

        private const int MaxWarned = 12;

        /// <summary>
        /// Lo que se mueve cerca de la vigía: a cada uno se le dice por dónde tiene lo más próximo a ella, y todos ven una luz sobre cada cosa.
        /// </summary>
        private bool ServerLookout()
        {
            float best = settings.LookoutRadius;
            Vector3? found = null;
            var marks = new List<Vector3>();
            foreach (var pair in seen)
            {
                if (!NetworkManager.SpawnManager.SpawnedObjects.ContainsKey(pair.Key)) continue;
                float d = Vector3.Distance(transform.position, pair.Value);
                if (d <= settings.LookoutRadius && marks.Count < MaxWarned) marks.Add(pair.Value);
                if (d > best) continue;
                best = d;
                found = pair.Value;
            }
            if (marks.Count > 0) activeUntil.Value = Now + settings.LookoutSeconds;
            WatchRpc(transform.position, marks.ToArray());
            foreach (var r in all)
            {
                if (r.vitals.IsDead) continue;
                string who = r == this ? string.Empty : $"{DisplayName}: ";
                Tell(r.OwnerClientId, found == null ? who + "nada se mueve por aquí cerca" : who + "¡ojo! " + Bearing(r.transform.position, r.transform.forward, found.Value, settings.LookoutStep));
            }
            return true;
        }

        /// <summary>Todos ven la onda que sale de la vigía y, si la hay, la luz sobre cada cosa que se mueve.</summary>
        [Rpc(SendTo.ClientsAndHost)]
        private void WatchRpc(Vector3 from, Vector3[] at) => WatchView.Show(from, at, settings.LookoutRadius, settings.LookoutSeconds);

        /// <summary>«algo se mueve a tu izquierda, a unos 35 m». Público para pruebas.</summary>
        public static string Bearing(Vector3 from, Vector3 forward, Vector3 to, float step)
        {
            Vector3 way = to - from;
            way.y = forward.y = 0f;
            float metres = Mathf.Max(step, Mathf.Round(way.magnitude / step) * step), angle = Vector3.SignedAngle(forward, way, Vector3.up), wide = Mathf.Abs(angle);
            string where = wide < 35f ? "delante de ti" : wide > 145f ? "a tu espalda" : angle < 0f ? "a tu izquierda" : "a tu derecha";
            return $"algo se mueve {where}, a unos {metres:0} m";
        }

        // ---------------- Faroles ----------------

        private const int Solid = ~((1 << 1) | (1 << 2));

        /// <summary>Delante de los pies, sobre lo que haya; contra una pared, más cerca.</summary>
        private bool ServerLantern(out string message)
        {
            message = "Aquí no se puede dejar";
            Vector3 from = transform.position + Vector3.up * 0.9f, ahead = transform.forward;
            float reach = Physics.SphereCast(from, 0.14f, ahead, out var wall, 0.75f, Solid, QueryTriggerInteraction.Ignore) ? wall.distance : 0.75f;
            if (reach < 0.35f || !Physics.Raycast(from + ahead * reach, Vector3.down, out var floor, 1.6f, Solid, QueryTriggerInteraction.Ignore) || floor.normal.y < 0.7f) return false;
            lanterns.Add(floor.point);
            message = null;
            return true;
        }

        public int LanternCount => lanterns.Count;
        public Vector3 LanternAt(int i) => lanterns[i];

        private void OnLanterns(NetworkListEvent<Vector3> _) => ShowLanterns();

        private void ShowLanterns()
        {
            if (settings == null || settings.Lantern == null) return;
            for (int i = lit.Count; i < lanterns.Count; i++) lit.Add(Instantiate(settings.Lantern, lanterns[i], Quaternion.Euler(0f, i * 77f, 0f)));
        }

        private void ClearLanterns()
        {
            foreach (var go in lit) if (go != null) Destroy(go);
            lit.Clear();
        }

        private bool Far(PlayerRole other, float radius) => Vector3.Distance(transform.position, other.transform.position) > radius;

        // ---------------- Avisos ----------------

        private void Tell(ulong clientId, string text) => TellRpc(text, RpcTarget.Single(clientId, RpcTargetUse.Temp));

        [Rpc(SendTo.SpecifiedInParams)]
        private void TellRpc(string text, RpcParams rpcParams) => PlayerFeedback.ShowInfo(text);

        [Rpc(SendTo.SpecifiedInParams)]
        private void RefuseRpc(string text, RpcParams rpcParams) => PlayerFeedback.ShowLocal(text);

        [Rpc(SendTo.ClientsAndHost)]
        private void IdentifiedRpc(string creature)
        {
            Identified = creature;
            PlayerFeedback.ShowInfo($"{DisplayName} lo ha identificado: es {creature}");
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void UsedRpc()
        {
            var clip = Look switch
            {
                PlayerLook.Tecnico => ProceduralSounds.Spark,
                PlayerLook.Medico => ProceduralSounds.SyringeUse,
                PlayerLook.Investigador => ProceduralSounds.ConsoleBeep,
                PlayerLook.Explorador => ProceduralSounds.Bandage,
                PlayerLook.Comunicador => ProceduralSounds.CctvStatic,
                PlayerLook.Guardabosques => ProceduralSounds.Click,
                PlayerLook.Vigia => ProceduralSounds.Whistle,
                _ => ProceduralSounds.Thunk,
            };
            AudioSource.PlayClipAtPoint(clip, transform.position + Vector3.up * 1.2f, 0.5f);
        }
    }
}
