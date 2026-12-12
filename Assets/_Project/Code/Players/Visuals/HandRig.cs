using Unity.Netcode;
using UnityEngine;

namespace SomethingWaits.Players
{
    /// <summary>
    /// Soporte de la linterna delante de la cámara. Se retrae ante las paredes (para que la luz no las atraviese),
    /// se balancea al andar y baja al cambiar la batería. El propietario ve además su guante y antebrazo.
    /// Es igual en todos los equipos: la mano del personaje va a <see cref="Grip"/>.
    /// </summary>
    [DefaultExecutionOrder(50)]
    public sealed class HandRig : NetworkBehaviour
    {
        [SerializeField] private Transform pivot;
        [SerializeField] private Transform rig;
        [SerializeField] private Transform grip;
        [SerializeField] private GameObject torch;
        [SerializeField] private GameObject firstPersonArm;
        [SerializeField] private Light bounce;
        [SerializeField] private PlayerFlashlight flashlight;
        [SerializeField] private Vector3 holdPosition = new Vector3(0.22f, -0.23f, 0.46f);
        [Tooltip("Distancia libre que necesita la linterna por delante de los ojos.")]
        [SerializeField] private float clearance = 0.85f;

        private Vector3 lastPosition;
        private float speed;
        private float bobTime;
        private float lowered;
        private float retract;
        private Vector2 lag;
        private Quaternion lastLook;

        public Transform Pivot => pivot;
        public Transform Grip => grip;

        public override void OnNetworkSpawn()
        {
            lastPosition = transform.position;
            lastLook = pivot.rotation;
            firstPersonArm.SetActive(false);
        }

        private void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (!IsSpawned || dt <= 0f) return;

            bool equipped = flashlight.IsEquipped;
            if (torch.activeSelf != equipped) torch.SetActive(equipped);
            bool arm = equipped && IsOwner;
            if (firstPersonArm.activeSelf != arm) firstPersonArm.SetActive(arm);

            bounce.enabled = flashlight.Beam.enabled;

            Vector3 delta = transform.position - lastPosition;
            lastPosition = transform.position;
            delta.y = 0f;
            if (delta.magnitude > 2f) delta = Vector3.zero;
            speed = Mathf.Lerp(speed, delta.magnitude / dt, 1f - Mathf.Exp(-10f * dt));
            bobTime += speed * dt * 4.3f;

            // Retracción ante paredes.
            float room = clearance;
            if (Physics.SphereCast(pivot.position, 0.06f, pivot.forward, out var hit, clearance, ~0, QueryTriggerInteraction.Ignore)) room = hit.distance;
            retract = Mathf.Lerp(retract, Mathf.Clamp(clearance - room, 0f, 0.5f), 1f - Mathf.Exp(-18f * dt));

            lowered = Mathf.MoveTowards(lowered, flashlight.IsRecharging ? 1f : 0f, dt * 4f);
            float down = Mathf.SmoothStep(0f, 1f, lowered);

            // Retraso al girar la mirada (solo se nota en primera persona).
            Quaternion turn = Quaternion.Inverse(lastLook) * pivot.rotation;
            lastLook = pivot.rotation;
            Vector3 e = turn.eulerAngles;
            var target = new Vector2(Mathf.DeltaAngle(0f, e.y), Mathf.DeltaAngle(0f, e.x)) / dt * 0.00010f;
            lag = Vector2.Lerp(lag, Vector2.ClampMagnitude(target, 0.03f), 1f - Mathf.Exp(-9f * dt));

            float amount = Mathf.Clamp01(speed / 3.2f) * 0.011f;
            Vector3 offset = new Vector3(Mathf.Sin(bobTime) * amount - lag.x, -Mathf.Abs(Mathf.Cos(bobTime)) * amount + lag.y, -retract);
            // Mirando hacia abajo, la mano ajena se adelanta: si no, la linterna quedaría dentro del cuerpo.
            if (!IsOwner) offset.y += 0.34f * Mathf.Max(0f, -pivot.forward.y);
            rig.localPosition = holdPosition + offset + new Vector3(-0.08f, -0.06f, -0.06f) * down;
            rig.localRotation = Quaternion.Euler(Mathf.Sin(bobTime * 2f) * amount * 30f + 38f * down, -30f * down + lag.x * 120f, 0f);
        }
    }
}
