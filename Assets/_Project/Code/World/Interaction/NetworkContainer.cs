using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

namespace SomethingWaits.World
{
    /// <summary>
    /// Mueble que se abre (D-20): taquilla, armario, nicho, cuadro eléctrico, nevera, jaula, caja fuerte...
    /// Lo que hay dentro lo decide el host con el reparto; cerrado, su puerta tapa el objeto y no se puede coger.
    /// Puede tener cerradura (tarjeta de color, herramienta o código): la abren los ganchos de Inventario con
    /// <see cref="ILockable"/>. Abrirlo hace ruido según el tipo, y la criatura lo oye si está a su alcance (C-05).
    /// Estructura: raíz (este componente) → "Hinge" (gira o se desliza) → puerta con colisión.
    /// </summary>
    public sealed class NetworkContainer : NetworkInteractable, ILockable
    {
        [Tooltip("Nombre en minúsculas para el texto de la acción: «taquilla», «nevera»...")]
        [SerializeField] private string noun = "armario";
        [SerializeField] private Transform hinge;
        [Tooltip("Eje local de giro de la puerta: (0,1,0) puerta lateral, (1,0,0) tapa.")]
        [SerializeField] private Vector3 hingeAxis = Vector3.up;
        [SerializeField] private float openAngle = -105f;
        [Tooltip("Mayor que 0: la puerta se desliza esta distancia por el eje local en vez de girar (cajón).")]
        [SerializeField, Min(0f)] private float slideDistance;
        [SerializeField] private Vector3 slideAxis = Vector3.forward;
        [SerializeField, Min(0.05f)] private float swingSeconds = 0.5f;
        [SerializeField] private bool startLocked;
        [Tooltip("Ruido al abrirlo: un cajón poco, una taquilla algo más, forzarlo mucho.")]
        [SerializeField] private StimulusType openStimulus = StimulusType.DoorSlow;
        [SerializeField, Range(0f, 1f)] private float soundVolume = 0.7f;
        [Tooltip("Una vez abierto ya no se cierra (cadena cortada, cerradura forzada).")]
        [SerializeField] private bool staysOpen;
        [Tooltip("Sonido: 0 bisagra, 1 tapa que golpea, 2 puerta blindada.")]
        [SerializeField, Range(0, 2)] private int sound;

        private readonly NetworkVariable<bool> isOpen = new(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private readonly NetworkVariable<bool> isLocked = new(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        private static readonly List<NetworkContainer> Spawned = new();
        private Quaternion closedRotation;
        private Vector3 closedPosition;
        private float openness;
        private ILockPromptProvider lockPrompt;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Spawned.Clear();

        public static IReadOnlyList<NetworkContainer> All => Spawned;
        public bool IsOpen => isOpen.Value;
        public override bool IsLocked => isLocked.Value;
        public string Noun => noun;
        public bool StartsLocked => startLocked;
        /// <summary>Centro del hueco interior, donde el reparto deja el objeto.</summary>
        public Vector3 Inside => transform.TransformPoint(insideLocal);
        [SerializeField] private Vector3 insideLocal = new(0f, 0.5f, 0f);
        [Tooltip("Medidas del mueble (ancho, alto, fondo) desde la base: lo que hay dentro no se apunta mientras esté cerrado.")]
        [SerializeField] private Vector3 bodySize = new(0.6f, 1.8f, 0.5f);

        /// <summary>
        /// Hay un mueble cerrado alrededor de este punto. La zona de apuntado de un objeto es más grande que el hueco
        /// y asoma por la puerta: sin esto se cogería con el mueble cerrado. Igual en todos los equipos (estado replicado).
        /// </summary>
        public static bool Hides(Vector3 point)
        {
            foreach (var c in Spawned)
            {
                if (c == null || c.isOpen.Value) continue;
                var local = c.transform.InverseTransformPoint(point);
                var half = c.bodySize * 0.5f;
                if (Mathf.Abs(local.x) <= half.x && local.y >= -0.05f && local.y <= c.bodySize.y && Mathf.Abs(local.z) <= half.z) return true;
            }
            return false;
        }

        protected override void Awake()
        {
            base.Awake();
            lockPrompt = GetComponent<ILockPromptProvider>();
            if (hinge == null) hinge = transform;
            closedRotation = hinge.localRotation;
            closedPosition = hinge.localPosition;
        }

        public override void OnNetworkSpawn()
        {
            if (!Spawned.Contains(this)) Spawned.Add(this);
            if (IsServer) isLocked.Value = startLocked;
            openness = isOpen.Value ? 1f : 0f;
            ApplyPose();
            isOpen.OnValueChanged += OnOpenChanged;
        }

        public override void OnNetworkDespawn()
        {
            Spawned.Remove(this);
            isOpen.OnValueChanged -= OnOpenChanged;
        }

        private void OnOpenChanged(bool previous, bool current) => PlaySound(sound switch
        {
            1 => ProceduralSounds.Hatch,
            2 => ProceduralSounds.Thunk,
            _ => slideDistance > 0f ? ProceduralSounds.DoorSlide : ProceduralSounds.DoorSwing,
        }, soundVolume);

        private void Update()
        {
            float target = isOpen.Value ? 1f : 0f;
            if (Mathf.Approximately(openness, target)) return;
            openness = Mathf.MoveTowards(openness, target, Time.deltaTime / swingSeconds);
            ApplyPose();
        }

        private void ApplyPose()
        {
            float eased = Mathf.SmoothStep(0f, 1f, openness);
            if (slideDistance > 0f) hinge.localPosition = closedPosition + slideAxis * (slideDistance * eased);
            else hinge.localRotation = closedRotation * Quaternion.AngleAxis(openAngle * eased, hingeAxis);
        }

        public override bool IsAvailable => !(staysOpen && isOpen.Value);

        public override string GetPrompt()
        {
            if (IsLocked) return lockPrompt != null ? lockPrompt.GetLockedPrompt() : $"{Capital(noun)} cerrada con llave";
            return isOpen.Value ? $"Cerrar {noun}" : $"Abrir {noun}";
        }

        private static string Capital(string s) => string.IsNullOrEmpty(s) ? s : char.ToUpper(s[0]) + s.Substring(1);

        protected override InteractionResult ServerCanInteract(ulong clientId) =>
            staysOpen && isOpen.Value ? InteractionResult.Busy : InteractionResult.Ok;

        protected override void ServerInteract(ulong clientId)
        {
            isOpen.Value = !isOpen.Value;
            if (isOpen.Value) StimulusService.TryEmit(openStimulus, Inside, clientId);
        }

        public void ServerSetLocked(bool locked)
        {
            if (IsServer) isLocked.Value = locked;
        }

        /// <summary>Solo host: pruebas y misión.</summary>
        public void ServerSetOpen(bool open)
        {
            if (IsServer) isOpen.Value = open;
        }
    }
}
