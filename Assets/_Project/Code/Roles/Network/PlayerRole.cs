using System.Collections.Generic;
using SomethingWaits.Inventory;
using SomethingWaits.Net;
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
    public sealed class PlayerRole : NetworkBehaviour, IRoleTraits, IRemembered
    {
        /// <summary>Tiempo para que llegue el personaje que pidió quien entra con la partida empezada.</summary>
        private const float LoadoutDelay = 1f;

        [SerializeField] private RoleSettings settings;

        private readonly NetworkVariable<double> readyAt = new(0d, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private readonly NetworkVariable<double> activeUntil = new(0d, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private readonly NetworkVariable<double> adrenalineUntil = new(0d, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private readonly NetworkVariable<byte> used = new(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        /// <summary>Cepos colocados: xyz = posición, w = 0 armado / 1 saltado. Va replicado: quien entra tarde también los ve.</summary>
        private readonly NetworkList<Vector4> traps = new(null, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private readonly List<BearTrapVisual> trapVisuals = new();
        /// <summary>Cajas tácticas abiertas de Logística. Va replicado para todos los clientes.</summary>
        private readonly NetworkList<Vector3> supplyBoxes = new(null, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private readonly List<GameObject> supplyBoxVisuals = new();
        private int lastSupplyIndex = -1;
        private readonly List<Vector3> signalBuffer = new();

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
        private bool IsGodHost => IsServer && PlayerVitals.GodMode && OwnerClientId == NetworkManager.ServerClientId;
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
                if (Look == PlayerLook.Explorador && IsActive)
                {
                    t.StepNoise *= settings.QuietNoise;
                    t.Speed *= settings.BoostSpeed;
                    t.StaminaDrain = 0f;
                }
                if (IsSpawned && adrenalineUntil.Value > Now)
                {
                    t.Speed = Mathf.Max(t.Speed, settings.HealBoostSpeed);
                    t.StaminaDrain = 0f;
                }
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
            traps.OnListChanged += OnTraps;
            supplyBoxes.OnListChanged += OnSupplyBoxes;
            ShowTraps();
            ShowSupplyBoxes();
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
            traps.OnListChanged -= OnTraps;
            supplyBoxes.OnListChanged -= OnSupplyBoxes;
            ClearTraps();
            ClearSupplyBoxes();
            all.Remove(this);
            if (all.Count > 0 || !listening) return;
            listening = false;
            IncidentSignals.ServerCreatureSampled -= OnCreature;
        }

        public override void OnDestroy()
        {
            ClearTraps();
            ClearSupplyBoxes();
            traps.Dispose();
            supplyBoxes.Dispose();
            base.OnDestroy();
        }

        // ---------------- Volver tras un corte (T-21) ----------------

        private struct Memory
        {
            public PlayerLook Look;
            public double ReadyAt, ActiveUntil, AdrenalineUntil;
            public byte Used;
            public bool Equipped;
            public Vector4[] Traps;
            public Vector3[] Boxes;
        }

        void IRemembered.ServerRemember(PlayerRecord record)
        {
            var was = new Memory
            {
                Look = Look, ReadyAt = readyAt.Value, ActiveUntil = activeUntil.Value, AdrenalineUntil = adrenalineUntil.Value, Used = used.Value, Equipped = equipped,
                Traps = new Vector4[traps.Count], Boxes = new Vector3[supplyBoxes.Count],
            };
            for (int i = 0; i < was.Traps.Length; i++) was.Traps[i] = traps[i];
            for (int i = 0; i < was.Boxes.Length; i++) was.Boxes[i] = supplyBoxes[i];
            record.Put(was);
        }

        /// <summary>Usos, esperas y lo que dejó puesto. La espera siguió corriendo mientras no estaba: va con la hora del host.</summary>
        void IRemembered.ServerRestore(PlayerRecord record)
        {
            if (!record.TryGet(out Memory was)) return;
            equipped = was.Equipped; // las baterías y huecos de más ya se le dieron al bajar
            if (was.Look != Look) return; // solo en la sala previa: otro ha cogido su personaje
            readyAt.Value = was.ReadyAt;
            activeUntil.Value = was.ActiveUntil;
            adrenalineUntil.Value = was.AdrenalineUntil;
            used.Value = was.Used;
            foreach (var trap in was.Traps) traps.Add(trap);
            foreach (var box in was.Boxes) supplyBoxes.Add(box);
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
            if (traps.Count > 0) ServerTickTraps();
        }

        /// <summary>Al bajar, una vez: huecos extra y baterías de más o de menos según el rol.</summary>
        private void ServerLoadout()
        {
            if (equipped) return;
            if (TeamLobby.IsOpen) { insideSince = -1f; return; }
            if (insideSince < 0f) insideSince = Time.time;
            if (Time.time - insideSince < LoadoutDelay) return;
            equipped = true;
            int targetCap = InventoryModel.DefaultCapacity + (Look == PlayerLook.Logistica ? settings.ExtraSlots : 0);
            inventory.ServerSetCapacity(targetCap);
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
            bool god = IsGodHost;
            if (!god && CooldownLeft > 0f) { message = $"{RoleText.Ability(Look)}: lista en {Mathf.CeilToInt(CooldownLeft)} s"; return false; }
            if (!god && UsesLeft == 0 && Look != PlayerLook.Medico) { message = Look == PlayerLook.Guardabosques ? "No te quedan cepos" : "No te quedan suministros"; return false; }
            spends = true;
            cooldownOverride = -1f;
            bool done = Look switch
            {
                PlayerLook.Tecnico => ServerShock(out message),
                PlayerLook.Medico => ServerFirstAid(out message),
                PlayerLook.Investigador => ServerAnalyse(),
                PlayerLook.Explorador => ServerQuiet(),
                PlayerLook.Comunicador => ServerCall(out message),
                PlayerLook.Guardabosques => ServerTrap(out message),
                PlayerLook.Vigia => ServerLookout(),
                _ => ServerSupply(out message),
            };
            if (!done) return false;
            var role = settings.Of(Look);
            float cd = cooldownOverride >= 0f ? cooldownOverride : role.Cooldown;
            readyAt.Value = god ? 0d : Now + cd;
            if (!god && role.Uses > 0 && spends) used.Value++;
            UsedRpc();
            return true;
        }

        // ---------------- Habilidades (solo host) ----------------

        /// <summary>Cortocircuito defensivo: chispazo eléctrico a corto alcance que aturde a las criaturas cercanas.</summary>
        private bool ServerShock(out string message)
        {
            int stunned = 0;
            float r2 = settings.ShockRadius * settings.ShockRadius;
            foreach (var body in CreaturePresenceRegistry.All)
            {
                if (body == null || (body.position - transform.position).sqrMagnitude > r2) continue;
                var target = body.GetComponentInParent<IDartTarget>();
                if (target != null && target.ServerStun(settings.ShockStunSeconds)) stunned++;
            }
            if (stunned == 0 && !IsGodHost) { message = "Ninguna criatura al alcance"; return false; }
            message = null;
            StimulusService.TryEmit(StimulusType.Switch, transform.position, OwnerClientId, 1.5f);
            ShockRpc(transform.position, settings.ShockRadius);
            Tell(OwnerClientId, stunned == 0 ? "Cortocircuito descargado" : stunned == 1 ? $"Cortocircuito: criatura aturdida {settings.ShockStunSeconds:0} s" : $"Cortocircuito: {stunned} criaturas aturdidas");
            return true;
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void ShockRpc(Vector3 at, float radius)
        {
            ShockFlash.Spawn(at, radius);
            SoundSubtitles.ReportSpatial("Chispazo eléctrico", at, 14f);
        }

        private bool spends; // si esta vez la habilidad gasta uno de sus usos
        private float cooldownOverride;

        /// <summary>Primero estabiliza a un caído (sin gastar vendaje y con espera corta); si no hay caídos, cura en área (6 m) y da adrenalina.</summary>
        private bool ServerFirstAid(out string message)
        {
            if (ServerStabilise(out message)) { spends = false; cooldownOverride = settings.StabiliseCooldown; return true; }
            var wounded = new List<PlayerRole>();
            foreach (var other in all)
                if (other.vitals.Life == LifeState.Standing && other.vitals.Downs > 0 && !Far(other, settings.HealRadius))
                    wounded.Add(other);
            message = wounded.Count == 0 ? "Nadie necesita curas por aquí" : UsesLeft == 0 ? "No te quedan vendajes" : null;
            if (message != null) return false;
            int healed = 0;
            double boostEnd = Now + settings.HealBoostSeconds;
            foreach (var target in wounded)
            {
                if (!target.vitals.ServerHeal()) continue;
                healed++;
                if (settings.HealBoostSeconds > 0f) target.adrenalineUntil.Value = boostEnd;
                if (target != this) Tell(target.OwnerClientId, $"{DisplayName} te ha curado una herida y te da adrenalina");
            }
            if (healed == 0) return false;
            if (settings.HealBoostSeconds > 0f)
            {
                adrenalineUntil.Value = boostEnd;
                activeUntil.Value = boostEnd;
            }
            Tell(OwnerClientId, healed == 1
                ? (wounded[0] == this ? "Te has curado una herida · adrenalina" : $"Has curado a {wounded[0].DisplayName} · adrenalina")
                : $"Has curado a {healed} personas en área · adrenalina");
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
            signalBuffer.Clear();
            NetworkSpecimen.CollectWaiting(transform.position, settings.SignalRadius, signalBuffer);
            NetworkPickup.CollectKeyItems(transform.position, settings.SignalRadius, signalBuffer);
            SignalPingRpc(signalBuffer.ToArray(), settings.SignalSeconds, RpcTarget.Single(OwnerClientId, RpcTargetUse.Temp));
            string signalNote = signalBuffer.Count == 0 ? null
                : signalBuffer.Count == 1 ? "Señal clave detectada cerca" : $"{signalBuffer.Count} señales clave detectadas cerca";

            if (!tracks.TryFind(transform.position, settings.TrackRadius, Time.timeAsDouble, settings.TrackLifetime, out var track))
            {
                Tell(OwnerClientId, signalNote != null ? signalNote
                    : near.Count > 0 ? "Hay huellas algo más lejos: acércate a ellas para tomar una prueba" : "Ningún rastro ni señal por aquí cerca");
                return true;
            }
            string trail = $"Pasó hace {Mathf.Max(1, (int)(Time.timeAsDouble - track.Time))} s, {CreatureTracks.Direction(track.Heading, transform.forward)}";
            string name = NameOf(track.Creature);
            var result = name == null ? EvidenceLog.Result.SamePlace : evidence.Add(track.Creature, track.Position, settings.EvidenceSeparation);
            string msg = result switch
            {
                EvidenceLog.Result.First => trail + ". Primera prueba: busca otra en otro sitio",
                EvidenceLog.Result.AlreadyKnown => $"{trail}. Es {name}",
                EvidenceLog.Result.SamePlace => trail + ". La segunda prueba tiene que ser de otro sitio",
                _ => trail,
            };
            Tell(OwnerClientId, signalNote != null ? $"{msg} · {signalNote}" : msg);
            if (result == EvidenceLog.Result.Identified) IdentifiedRpc(name);
            return true;
        }

        [Rpc(SendTo.SpecifiedInParams)]
        private void SignalPingRpc(Vector3[] spots, float seconds, RpcParams rpcParams) => SignalPings.Show(spots, seconds);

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
            message = "Aquí no se puede colocar la caja";
            Vector3 from = transform.position + Vector3.up * 0.9f, ahead = transform.forward;
            float reach = Physics.SphereCast(from, 0.16f, ahead, out var wall, 0.9f, Solid, QueryTriggerInteraction.Ignore) ? wall.distance : 0.9f;
            if (reach < 0.35f || !Physics.Raycast(from + ahead * reach, Vector3.down, out var floor, 1.6f, Solid, QueryTriggerInteraction.Ignore) || floor.normal.y < 0.7f)
                return false;

            ItemDefinition chosen = PickSupply();
            int id = chosen != null && inventory.Catalog != null ? inventory.Catalog.IdOf(chosen) : SupplyId;
            if (inventory.ServerSpawnItemAt(id, floor.point + Vector3.up * 0.14f) == null) return false;
            supplyBoxes.Add(floor.point);
            message = null;
            if (chosen != null)
            {
                bool rare = chosen == settings.RareSupply;
                Tell(OwnerClientId, rare ? $"¡Caja táctica rara! {chosen.DisplayName}" : $"Caja táctica desplegada: {chosen.DisplayName}");
            }
            return true;
        }

        private ItemDefinition PickSupply()
        {
            if (settings.RareSupply != null && UnityEngine.Random.value < settings.RareSupplyChance)
                return settings.RareSupply;
            var pool = settings.TacticalSupplies;
            if (pool == null || pool.Length == 0) return settings.Supply;
            int idx = UnityEngine.Random.Range(0, pool.Length);
            if (pool.Length > 1 && idx == lastSupplyIndex) idx = (idx + 1 + UnityEngine.Random.Range(0, pool.Length - 1)) % pool.Length;
            lastSupplyIndex = idx;
            return pool[idx];
        }

        private void OnSupplyBoxes(NetworkListEvent<Vector3> _) => ShowSupplyBoxes();

        private void ShowSupplyBoxes()
        {
            for (int i = supplyBoxVisuals.Count; i < supplyBoxes.Count; i++)
                supplyBoxVisuals.Add(SupplyBoxVisual.Create(supplyBoxes[i], i * 63f));
        }

        private void ClearSupplyBoxes()
        {
            foreach (var b in supplyBoxVisuals) if (b != null) Destroy(b);
            supplyBoxVisuals.Clear();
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

        // ---------------- Cepos ----------------

        private const int Solid = ~((1 << 1) | (1 << 2));

        /// <summary>Coloca un cepo delante de los pies, sobre el suelo.</summary>
        private bool ServerTrap(out string message)
        {
            message = "Aquí no se puede colocar";
            Vector3 from = transform.position + Vector3.up * 0.9f, ahead = transform.forward;
            float reach = Physics.SphereCast(from, 0.14f, ahead, out var wall, 0.75f, Solid, QueryTriggerInteraction.Ignore) ? wall.distance : 0.75f;
            if (reach < 0.35f || !Physics.Raycast(from + ahead * reach, Vector3.down, out var floor, 1.6f, Solid, QueryTriggerInteraction.Ignore) || floor.normal.y < 0.7f) return false;
            traps.Add(new Vector4(floor.point.x, floor.point.y, floor.point.z, 0f));
            message = null;
            return true;
        }

        private void ServerTickTraps()
        {
            float r2 = settings.TrapRadius * settings.TrapRadius;
            for (int i = 0; i < traps.Count; i++)
            {
                Vector4 t = traps[i];
                if (t.w > 0.5f) continue;
                Vector3 pos = new(t.x, t.y, t.z);
                foreach (var body in CreaturePresenceRegistry.All)
                {
                    if (body == null) continue;
                    Vector3 d = body.position - pos;
                    if (Mathf.Abs(d.y) > 1.5f || d.x * d.x + d.z * d.z > r2) continue;
                    var target = body.GetComponentInParent<IDartTarget>();
                    if (target == null || !target.ServerStun(settings.TrapStunSeconds)) continue;
                    traps[i] = new Vector4(t.x, t.y, t.z, 1f);
                    StimulusService.TryEmit(StimulusType.DoorFast, pos, OwnerClientId, 1.5f);
                    TrapSprungRpc(pos, settings.TrapStunSeconds);
                    break;
                }
            }
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void TrapSprungRpc(Vector3 pos, float stunSeconds)
        {
            AudioSource.PlayClipAtPoint(ProceduralSounds.MetalPanelHit, pos + Vector3.up * 0.4f, 0.9f);
            SoundSubtitles.ReportSpatial("Chasquido metálico de cepo", pos, 20f);
            TrapAlert.Trigger(pos, stunSeconds);
        }

        public int TrapCount => traps.Count;
        public Vector3 TrapAt(int i) => new(traps[i].x, traps[i].y, traps[i].z);
        public int LanternCount => traps.Count;
        public Vector3 LanternAt(int i) => TrapAt(i);

        private void OnTraps(NetworkListEvent<Vector4> _) => ShowTraps();

        private void ShowTraps()
        {
            for (int i = trapVisuals.Count; i < traps.Count; i++)
                trapVisuals.Add(BearTrapVisual.Create(TrapAt(i), i * 77f, traps[i].w > 0.5f));
            for (int i = 0; i < trapVisuals.Count && i < traps.Count; i++)
                if (trapVisuals[i] != null) trapVisuals[i].SetSprung(traps[i].w > 0.5f);
        }

        private void ClearTraps()
        {
            foreach (var v in trapVisuals) if (v != null) Destroy(v.gameObject);
            trapVisuals.Clear();
        }

        private bool Far(PlayerRole other, float radius) => Vector3.Distance(transform.position, other.transform.position) > radius;

        // ---------------- Avisos ----------------

        private void Tell(ulong clientId, string text) => TellRpc(text, RpcTarget.Single(clientId, RpcTargetUse.Temp));

        [Rpc(SendTo.SpecifiedInParams)]
        private void TellRpc(string text, RpcParams rpcParams) => PlayerFeedback.ShowInfo(text, NoticeTopic.Ability, (int)Look);

        [Rpc(SendTo.SpecifiedInParams)]
        private void RefuseRpc(string text, RpcParams rpcParams) => PlayerFeedback.ShowLocal(text);

        [Rpc(SendTo.ClientsAndHost)]
        private void IdentifiedRpc(string creature)
        {
            Identified = creature;
            PlayerFeedback.ShowInfo($"{DisplayName} lo ha identificado: es {creature}", NoticeTopic.Ability, (int)Look);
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
