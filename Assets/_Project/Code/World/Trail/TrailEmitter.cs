using Unity.Netcode;
using UnityEngine;

namespace SomethingWaits.World
{
    /// <summary>Deja un rastro de olor al moverse. Lo calcula el host con la posición replicada.</summary>
    public sealed class TrailEmitter : NetworkBehaviour
    {
        private Vector3 lastMark;
        private float washedUntil = float.NegativeInfinity;
        private bool inWater;
        private IVitals vitals;

        /// <summary>Solo host: ahora mismo no deja rastro.</summary>
        public bool IsWashed => inWater || Time.time < washedUntil;

        private void Awake() => vitals = GetComponent<IVitals>();

        public override void OnNetworkSpawn() => lastMark = transform.position;

        private void Update()
        {
            var service = TrailService.Instance;
            if (!IsSpawned || !IsServer || service == null) return;

            Vector3 feet = transform.position;
            bool steam = SteamCloudRegistry.Covers(feet), wet = steam || ScentBreaker.Covers(feet);
            if (wet)
            {
                washedUntil = Time.time + service.Settings.WashedSeconds;
                if (!inWater) WashedRpc(steam, RpcTarget.Single(OwnerClientId, RpcTargetUse.Temp));
            }
            inWater = wet;

            Vector3 moved = feet - lastMark;
            moved.y = 0f;
            if (moved.magnitude < service.Settings.Spacing) return;
            lastMark = feet;
            if (HidingSpot.Of(OwnerClientId) != null) return; // dentro de un escondite
            // Un derribado no deja rastro nuevo: la criatura no debe volver a por él.
            if (!IsWashed && (vitals == null || !vitals.IsDowned)) service.Field.Add(OwnerClientId, feet, Time.timeAsDouble);
        }

        [Rpc(SendTo.SpecifiedInParams)]
        private void WashedRpc(bool steam, RpcParams rpcParams) => PlayerFeedback.ShowLocal(steam ? "El vapor borra tu rastro" : "El agua borra tu rastro");
    }
}
