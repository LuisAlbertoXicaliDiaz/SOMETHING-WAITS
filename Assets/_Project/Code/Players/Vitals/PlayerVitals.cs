using System;
using SomethingWaits.World;
using Unity.Netcode;
using UnityEngine;

namespace SomethingWaits.Players
{
    /// <summary>
    /// Derribo y reanimación (D-08: derribos antes que muertes). Todo el estado lo escribe el host.
    /// Un derribado se arrastra y espera ayuda; no hay muerte en esta fase (reglas de v1.0 en D-09).
    /// </summary>
    [RequireComponent(typeof(PlayerMotor))]
    public sealed class PlayerVitals : NetworkBehaviour, IVitals, IPrey
    {
        public const ulong Nobody = ulong.MaxValue;

        [SerializeField] private VitalsSettings settings;
        [SerializeField] private Transform eyes;

        private readonly NetworkVariable<bool> downed = new(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private readonly NetworkVariable<ulong> reviver = new(Nobody, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private readonly NetworkVariable<float> progress = new(0f, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        private PlayerMotor motor;
        private PlayerFlashlight flashlight;
        private bool secondWindUsed;
        private float protectedUntil = float.NegativeInfinity;

        public event Action ServerDowned;
        /// <summary>En todos los equipos: alguien cae (true) o se levanta (false).</summary>
        public static event Action<PlayerVitals, bool> Changed;

        public VitalsSettings Settings => settings;
        public bool IsDowned => downed.Value;
        public bool IsBeingRevived => reviver.Value != Nobody;
        public ulong ReviverId => reviver.Value;
        public bool WillRecover => downed.Value && reviver.Value == OwnerClientId;
        public float ReviveProgress => progress.Value;

        public ulong PreyId => OwnerClientId;
        public Transform Root => transform;
        public bool IsHidden => Hiding != null;
        private HidingSpot Hiding => HidingSpot.Of(OwnerClientId);
        public Vector3 Feet => IsHidden ? Hiding.ExitPosition : transform.position;
        public Vector3 Eyes => eyes.position;
        public float Visibility => (motor.IsCrouching ? settings.CrouchVisibility : 1f) * (flashlight != null && flashlight.IsOn ? settings.FlashlightVisibility : 1f);
        public bool TryGetBeam(out Vector3 origin, out Vector3 direction, out float halfAngle)
        {
            origin = direction = default;
            halfAngle = 0f;
            if (flashlight == null || !flashlight.TryGetLightCone(out origin, out direction, out _, out float angle)) return false;
            halfAngle = angle * 0.5f;
            return true;
        }
        public bool CanBeHunted => IsSpawned && !downed.Value && Time.time >= protectedUntil;

        private void Awake()
        {
            motor = GetComponent<PlayerMotor>();
            flashlight = GetComponent<PlayerFlashlight>();
        }

        public override void OnNetworkSpawn()
        {
            PreyRegistry.Add(this);
            downed.OnValueChanged += OnDowned;
        }

        public override void OnNetworkDespawn()
        {
            PreyRegistry.Remove(this);
            downed.OnValueChanged -= OnDowned;
        }

        private void OnDowned(bool previous, bool current) => Changed?.Invoke(this, current);

        public bool ServerHit(Vector3 from)
        {
            if (!IsServer || !CanBeHunted) return false;
            if (Hiding != null) Hiding.ServerRelease(); // lo saca a rastras
            downed.Value = true;
            ServerDowned?.Invoke();
            return true;
        }

        public bool ServerBeginRevive(ulong clientId)
        {
            if (!IsServer || !downed.Value || IsBeingRevived || clientId == OwnerClientId || !CanRevive(clientId)) return false;
            progress.Value = 0f;
            reviver.Value = clientId;
            return true;
        }

        private bool CanRevive(ulong clientId)
        {
            if (!NetworkManager.ConnectedClients.TryGetValue(clientId, out var client) || client.PlayerObject == null) return false;
            if (client.PlayerObject.TryGetComponent(out IVitals other) && other.IsDowned) return false;
            return Vector3.Distance(client.PlayerObject.transform.position, transform.position) <= settings.ReviveRange;
        }

        private void Update()
        {
            if (!IsSpawned || !IsServer) return;
            if (!IsBeingRevived) TrySecondWind();
            if (!IsBeingRevived) return;
            if (!WillRecover && !CanRevive(reviver.Value))
            {
                reviver.Value = Nobody;
                progress.Value = 0f;
                return;
            }
            float value = progress.Value + Time.deltaTime / (WillRecover ? settings.SecondWindSeconds : settings.ReviveSeconds);
            if (value < 1f)
            {
                progress.Value = value;
                return;
            }
            ServerRecover();
        }

        /// <summary>Sin compañeros que puedan ayudar, la primera caída no es el final: se levanta por su cuenta, una sola vez.</summary>
        private void TrySecondWind()
        {
            if (!downed.Value || secondWindUsed || settings.SecondWindSeconds <= 0f) return;
            if (NetworkManager.ConnectedClientsIds.Count != 1 || !NetworkManager.ConnectedClients.ContainsKey(OwnerClientId)) return;
            secondWindUsed = true;
            progress.Value = 0f;
            reviver.Value = OwnerClientId;
        }

        /// <summary>Solo host: vuelve a estar en pie.</summary>
        public void ServerRecover()
        {
            if (!IsServer || !downed.Value) return;
            protectedUntil = Time.time + settings.ProtectedSeconds;
            reviver.Value = Nobody;
            progress.Value = 0f;
            downed.Value = false;
        }
    }
}
