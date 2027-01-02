using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

namespace SomethingWaits.World
{
    /// <summary>
    /// Puerta abatible. Estado (abierta, con llave) replicado y escrito solo por el host;
    /// cada equipo anima la hoja localmente a partir de ese estado.
    /// Estructura: raíz en la bisagra (este componente) → "Hinge" (gira) → hoja con collider.
    /// </summary>
    public sealed class NetworkDoor : NetworkInteractable, ILockable
    {
        [SerializeField] private Transform hinge;
        [SerializeField] private Vector2 doorSize = new Vector2(1.2f, 2.2f);
        [SerializeField] private float openAngle = -100f;
        [SerializeField, Min(0.05f)] private float swingSeconds = 0.6f;
        [Tooltip("Giro al abrir/cerrar con cuidado (agachado): más lento y silencioso.")]
        [SerializeField, Min(0.05f)] private float slowSwingSeconds = 1.4f;
        [SerializeField] private bool startLocked;
        [Header("Puerta corredera (opcional)")]
        [Tooltip("Mayor que 0: las hojas se deslizan esta distancia en lugar de girar.")]
        [SerializeField, Min(0f)] private float slideDistance;
        [SerializeField] private Transform secondLeaf;
        [Tooltip("Hacia dónde se desliza la hoja (local). Una persiana sube: (0, 1, 0).")]
        [SerializeField] private Vector3 slideAxis = Vector3.left;
        [Tooltip("Ruido al moverla. Vacío (0) = el de una puerta, según se abra con cuidado o no.")]
        [SerializeField] private StimulusType moveStimulus;
        [Tooltip("Persiana enrollable: la hoja (con el pivote arriba) se recoge hacia arriba en vez de girar.")]
        [SerializeField] private bool rollUp;
        [Tooltip("Texto de la acción (p. ej. «persiana»). Vacío = puerta.")]
        [SerializeField] private string noun = "";
        [Tooltip("Solo la abre la misión o una consola, no los jugadores.")]
        [SerializeField] private bool remoteControlled;

        private readonly NetworkVariable<bool> isOpen = new(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private readonly NetworkVariable<bool> isLocked = new(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private readonly NetworkVariable<bool> movedSlowly = new(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private readonly NetworkVariable<bool> isWedged = new(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private readonly NetworkVariable<ulong> wedgeRemover = new(ulong.MaxValue, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private readonly NetworkVariable<float> wedgeRemoveProgress = new(0f, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        private Quaternion closedRotation;
        private Vector3 firstClosed, secondClosed;
        private float openness;
        private float serverWedgeExtraSeconds = 5f;
        private float serverWedgeRemoveSeconds = 1f;
        private GameObject wedgeVisual;
        private ILockPromptProvider lockPrompt;
        private DoorLeafPassage passage; // solo las de bisagra
        private static readonly Collider[] OverlapBuffer = new Collider[32];
        private static readonly List<NetworkDoor> Spawned = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Spawned.Clear();

        /// <summary>Puertas activas en la partida.</summary>
        public static IReadOnlyList<NetworkDoor> All => Spawned;
        /// <summary>Una criatura puede cruzarla, abierta o forzándola. Con llave, sin energía o remota y cerrada, no.</summary>
        public bool CreatureCanPass => isOpen.Value || (!IsLocked && HasPower && !remoteControlled);

        /// <summary>Una criatura puede cerrarla: es de las que abren los jugadores, así que nadie se queda encerrado.</summary>
        public bool CreatureCanClose => !remoteControlled && HasPower && !IsLocked;

        public bool IsOpen => isOpen.Value;
        /// <summary>Abierta y con la hoja ya quieta.</summary>
        public bool IsFullyOpen => isOpen.Value && openness >= 1f;
        /// <summary>El último movimiento fue cuidadoso (agachado): giro lento y estímulo "puerta lenta".</summary>
        public bool MovedSlowly => movedSlowly.Value;
        public override bool IsLocked => isLocked.Value;
        public Vector2 DoorSize => doorSize;
        /// <summary>Bisagra de la hoja (puertas batientes) y cuánto gira al abrirse; 0 si es corredera.</summary>
        public Transform Hinge => hinge;
        public float SwingAngle => slideDistance > 0f || rollUp ? 0f : openAngle;
        /// <summary>Puerta de bisagra (no corredera, persiana ni remota) donde se puede encajar una cuña.</summary>
        public bool IsHingedDoor => !remoteControlled && slideDistance <= 0f && !rollUp && Mathf.Abs(openAngle) > 1f;
        public bool IsWedged => isWedged.Value;
        public bool CanBeWedged => DoorWedgeRules.CanPlace(IsHingedDoor, isOpen.Value, IsLocked, HasPower, remoteControlled, isWedged.Value);
        public float WedgeExtraSeconds => isWedged.Value ? serverWedgeExtraSeconds : 0f;
        public bool IsRemovingWedge => wedgeRemover.Value != ulong.MaxValue;
        public float WedgeRemoveProgress => wedgeRemoveProgress.Value;

        protected override void Awake()
        {
            base.Awake();
            lockPrompt = GetComponent<ILockPromptProvider>();
            if (hinge == null) hinge = transform;
            closedRotation = hinge.localRotation;
            firstClosed = hinge.localPosition;
            if (secondLeaf != null) secondClosed = secondLeaf.localPosition;
            if (slideDistance <= 0f && !rollUp) passage = new DoorLeafPassage(hinge);
        }

        public override void OnNetworkSpawn()
        {
            if (!Spawned.Contains(this)) Spawned.Add(this);
            if (IsServer) isLocked.Value = startLocked;
            openness = isOpen.Value ? 1f : 0f;
            ApplyPose();
            UpdateWedgeVisual(isWedged.Value);
            isOpen.OnValueChanged += OnOpenChanged;
            isWedged.OnValueChanged += OnWedgeChanged;
        }

        public override void OnNetworkDespawn()
        {
            Spawned.Remove(this);
            isOpen.OnValueChanged -= OnOpenChanged;
            isWedged.OnValueChanged -= OnWedgeChanged;
        }

        private void OnWedgeChanged(bool previous, bool current)
        {
            UpdateWedgeVisual(current);
            if (current)
            {
                PlaySound(ProceduralSounds.WedgePlace, 0.7f);
            }
            else if (isOpen.Value)
            {
                PlaySound(ProceduralSounds.WedgeBreak, 0.85f);
            }
            else
            {
                PlaySound(ProceduralSounds.Click, 0.65f);
            }
        }

        private void OnOpenChanged(bool previous, bool current)
        {
            PlaySound(slideDistance > 0f || rollUp ? ProceduralSounds.DoorSlide : ProceduralSounds.DoorSwing, movedSlowly.Value ? 0.35f : 1f);
            float range = audioSource != null ? audioSource.maxDistance : 16f;
            if (movedSlowly.Value) range *= 0.55f;
            SoundSubtitles.ReportSpatial(current ? "Puerta abriéndose" : "Puerta cerrándose", DoorwayCenter, range);
        }

        private void Update()
        {
            if (IsServer && IsSpawned && isWedged.Value && wedgeRemover.Value != ulong.MaxValue)
                UpdateWedgeRemoval(Time.deltaTime);

            float target = isOpen.Value ? 1f : 0f;
            bool moving = !Mathf.Approximately(openness, target);
            passage?.Tick(moving);
            if (!moving) return;
            float seconds = movedSlowly.Value ? slowSwingSeconds : swingSeconds;
            openness = Mathf.MoveTowards(openness, target, Time.deltaTime / seconds);
            ApplyPose();
        }

        private void UpdateWedgeRemoval(float dt)
        {
            ulong clientId = wedgeRemover.Value;
            if (!NetworkManager.ConnectedClients.TryGetValue(clientId, out var client) || client.PlayerObject == null)
            {
                CancelWedgeRemoval();
                return;
            }
            if (client.PlayerObject.TryGetComponent(out IVitals vitals) && (vitals.IsDowned || vitals.IsDarted))
            {
                CancelWedgeRemoval();
                return;
            }
            Vector3 origin = client.PlayerObject.transform.position + Vector3.up * PlayerCenterHeight;
            if (DistanceFrom(origin) > InteractionRange + ServerSlack + 0.6f)
            {
                CancelWedgeRemoval();
                return;
            }
            float next = wedgeRemoveProgress.Value + dt / Mathf.Max(0.1f, serverWedgeRemoveSeconds);
            if (next < 1f)
            {
                wedgeRemoveProgress.Value = next;
                return;
            }
            CancelWedgeRemoval();
            isWedged.Value = false;
            if (client.PlayerObject.TryGetComponent(out IWedgeCarrier carrier))
                carrier.ServerRecoverWedge(DoorwayCenter);
        }

        private void CancelWedgeRemoval()
        {
            wedgeRemover.Value = ulong.MaxValue;
            wedgeRemoveProgress.Value = 0f;
        }

        /// <summary>Solo host: coloca una cuña en la base de esta puerta de bisagra cerrada.</summary>
        public bool ServerPlaceWedge(float extraForceSeconds, float removeSeconds, ulong clientId)
        {
            if (!IsServer || !CanBeWedged) return false;
            serverWedgeExtraSeconds = Mathf.Max(0.5f, extraForceSeconds);
            serverWedgeRemoveSeconds = Mathf.Max(0.1f, removeSeconds);
            CancelWedgeRemoval();
            isWedged.Value = true;
            StimulusService.TryEmit(StimulusType.Switch, DoorwayCenter, clientId);
            return true;
        }

        private void UpdateWedgeVisual(bool visible)
        {
            if (!visible)
            {
                if (wedgeVisual != null) wedgeVisual.SetActive(false);
                return;
            }
            if (wedgeVisual == null) wedgeVisual = BuildWedgeVisual();
            wedgeVisual.SetActive(true);
        }

        /// <summary>Cuña doble bajo el borde libre de la hoja, visible claramente desde los dos lados de la puerta.</summary>
        private GameObject BuildWedgeVisual()
        {
            var root = new GameObject("CunaPuerta");
            root.transform.SetParent(transform, false);
            root.transform.localPosition = new Vector3(doorSize.x * 0.78f, 0.01f, 0f);

            var mat = CreateWedgeMaterial();
            void AddSide(float zSign)
            {
                var piece = GameObject.CreatePrimitive(PrimitiveType.Cube);
                piece.name = zSign > 0f ? "Cuna_Frente" : "Cuna_Dorso";
                if (piece.TryGetComponent(out Collider c)) Destroy(c);
                piece.transform.SetParent(root.transform, false);
                piece.transform.localPosition = new Vector3(0f, 0.025f, zSign * 0.11f);
                piece.transform.localRotation = Quaternion.Euler(zSign * -18f, 0f, 0f);
                piece.transform.localScale = new Vector3(0.08f, 0.045f, 0.17f);
                var r = piece.GetComponent<Renderer>();
                if (r != null && mat != null) r.sharedMaterial = mat;
            }
            AddSide(1f);
            AddSide(-1f);
            return root;
        }

        private static Material cachedWedgeMaterial;
        private static Material CreateWedgeMaterial()
        {
            if (cachedWedgeMaterial != null) return cachedWedgeMaterial;
            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            if (shader == null) return null;
            cachedWedgeMaterial = new Material(shader) { name = "DoorWedge_Runtime", hideFlags = HideFlags.HideAndDontSave };
            cachedWedgeMaterial.color = new Color(0.82f, 0.28f, 0.10f, 1f);
            return cachedWedgeMaterial;
        }

        private void ApplyPose()
        {
            float eased = Mathf.SmoothStep(0f, 1f, openness);
            if (rollUp)
            {
                hinge.localScale = new Vector3(1f, Mathf.Lerp(1f, 0.05f, eased), 1f);
                return;
            }
            if (slideDistance <= 0f)
            {
                hinge.localRotation = closedRotation * Quaternion.Euler(0f, openAngle * eased, 0f);
                return;
            }
            hinge.localPosition = firstClosed + slideAxis * (slideDistance * eased);
            if (secondLeaf != null) secondLeaf.localPosition = secondClosed - slideAxis * (slideDistance * eased);
        }

        public override string GetPrompt()
        {
            if (remoteControlled) return isOpen.Value ? null : "Control de acceso";
            if (isWedged.Value)
                return IsRemovingWedge ? $"Quitando cuña... ({Mathf.RoundToInt(wedgeRemoveProgress.Value * 100f)}%)" : "Quitar cuña (1 s)";
            string what = string.IsNullOrEmpty(noun) ? "puerta" : noun;
            if (IsLocked) return lockPrompt != null ? lockPrompt.GetLockedPrompt() : $"{char.ToUpper(what[0])}{what.Substring(1)} cerrada con llave";
            return isOpen.Value ? $"Cerrar {what}" : $"Abrir {what}";
        }

        protected override InteractionResult ServerCanInteract(ulong clientId)
        {
            if (remoteControlled) return InteractionResult.RemoteControlled;
            if (isWedged.Value) return IsRemovingWedge ? InteractionResult.Busy : InteractionResult.Ok;
            // No se cierra sobre un jugador que está en el umbral.
            if (isOpen.Value && IsDoorwayOccupied()) return InteractionResult.Blocked;
            return InteractionResult.Ok;
        }

        protected override void ServerInteract(ulong clientId)
        {
            if (isWedged.Value)
            {
                wedgeRemover.Value = clientId;
                wedgeRemoveProgress.Value = 0f;
                return;
            }
            // Con cuidado (agachado) la puerta se mueve despacio y hace menos ruido (handoff 003: 8 frente a 20).
            bool slow = IsSneaking(clientId);
            movedSlowly.Value = slow;
            isOpen.Value = !isOpen.Value;
            var noise = moveStimulus != 0 ? moveStimulus : slow ? StimulusType.DoorSlow : StimulusType.DoorFast;
            StimulusService.TryEmit(noise, DoorwayCenter, clientId);
        }

        private bool IsSneaking(ulong clientId)
        {
            if (!NetworkManager.ConnectedClients.TryGetValue(clientId, out var client) || client.PlayerObject == null) return false;
            var stealth = client.PlayerObject.GetComponent<IStealthMovement>();
            return stealth != null && stealth.IsSneaking;
        }

        public Vector3 DoorwayCenter => transform.TransformPoint(new Vector3(doorSize.x * 0.5f, doorSize.y * 0.5f, 0f));

        /// <summary>Solo host: cerrar/abrir la cerradura (lo usarán llaves y misiones).</summary>
        public void ServerSetLocked(bool locked)
        {
            if (IsServer) isLocked.Value = locked;
        }

        /// <summary>Solo host: fuerza el estado (misiones, pruebas). Al abrirse a la fuerza, rompe la cuña si tenía una.</summary>
        public void ServerSetOpen(bool open)
        {
            if (!IsServer) return;
            movedSlowly.Value = false;
            isOpen.Value = open;
            if (open && isWedged.Value)
            {
                CancelWedgeRemoval();
                isWedged.Value = false;
            }
        }

        public bool IsDoorwayOccupied()
        {
            Vector3 center = transform.TransformPoint(new Vector3(doorSize.x * 0.5f, doorSize.y * 0.5f, 0f));
            // Solo el hueco de la hoja cerrada: quien está detrás, pegado a la pared, tiene que poder cerrarla (usuario, 2027-01-01).
            Vector3 half = new Vector3(doorSize.x * 0.5f - 0.02f, doorSize.y * 0.5f, 0.16f);
            int n = Physics.OverlapBoxNonAlloc(center, half, OverlapBuffer, transform.rotation, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                if (OverlapBuffer[i] is CharacterController || OverlapBuffer[i].GetComponentInParent<IBlocksDoors>() != null) return true;
            }
            // Los jugadores remotos no tienen colisión activa en el host: se comprueba su posición.
            var box = new Bounds(new Vector3(doorSize.x * 0.5f, 0.9f, 0f), new Vector3(doorSize.x + 0.3f, 2.4f, 0.84f));
            foreach (var body in PreyRegistry.All) if (box.Contains(transform.InverseTransformPoint(body.Feet + Vector3.up * 0.5f))) return true;
            return false;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireCube(new Vector3(doorSize.x * 0.5f, doorSize.y * 0.5f, 0f), new Vector3(doorSize.x, doorSize.y, 0.9f));
        }
    }
}
