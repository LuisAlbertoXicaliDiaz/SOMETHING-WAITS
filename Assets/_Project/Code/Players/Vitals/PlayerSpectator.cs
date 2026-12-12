using System.Collections.Generic;
using SomethingWaits.World;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SomethingWaits.Players
{
    /// <summary>
    /// Tras morir, la cámara del jugador pasa a seguir a un compañero vivo. Solo mira: no habla, no marca ni toca nada (D-16).
    /// No hay cámara libre: ve lo que ya ven los vivos. Qué más puede observar está pendiente de decisión.
    /// </summary>
    [DefaultExecutionOrder(105)] // después de que los personajes se coloquen
    public sealed class PlayerSpectator : NetworkBehaviour
    {
        [SerializeField] private PlayerVitals vitals;
        [SerializeField] private PlayerCameraRig rig;
        [Tooltip("Segundos mirando tu propio final antes de pasar a un compañero (prototipo).")]
        [SerializeField, Min(0f)] private float delaySeconds = 3f;
        [SerializeField] private Vector3 offset = new(0.35f, 0.30f, -1.9f);

        private float diedAt = -1f;
        private Vector3 smooth;
        private Vector3 home;

        /// <summary>A quién sigue, o null si todavía no observa o no queda nadie en pie.</summary>
        public PlayerVitals Watching { get; private set; }
        public bool IsSpectating => Watching != null;

        public override void OnNetworkSpawn() => home = rig.PlayerCamera.transform.localPosition;

        private void LateUpdate()
        {
            if (!IsSpawned || !IsOwner) return;
            if (!vitals.IsDead)
            {
                diedAt = -1f;
                return;
            }
            if (diedAt < 0f)
            {
                diedAt = Time.time;
                rig.ShowOwnBody();
            }
            if (Time.time - diedAt < delaySeconds || ThreatSense.IsScaring) return;

            if (Watching == null || Watching.IsDead || !Watching.IsSpawned) Switch(1);
            else if (Cursor.lockState == CursorLockMode.Locked && Mouse.current != null)
            {
                if (Mouse.current.leftButton.wasPressedThisFrame) Switch(1);
                else if (Mouse.current.rightButton.wasPressedThisFrame) Switch(-1);
            }
            Follow();
        }

        /// <summary>Pasa al siguiente vivo. Público para pruebas.</summary>
        public void Switch(int step)
        {
            var alive = new List<PlayerVitals>();
            foreach (var body in PreyRegistry.All) if (body is PlayerVitals v && v != vitals && v.IsSpawned && !v.IsDead) alive.Add(v);
            var before = Watching;
            Watching = alive.Count == 0 ? null : alive[(Mathf.Max(0, alive.IndexOf(Watching)) + (Watching == null ? 0 : step) + alive.Count) % alive.Count];
            if (Watching != before && Watching != null) smooth = Wanted();
        }

        private Vector3 Wanted()
        {
            // Por detrás del hombro; si hay pared, más cerca.
            Vector3 eyes = Watching.Eyes, to = Quaternion.LookRotation(Watching.Gaze) * offset;
            float room = Physics.SphereCast(eyes, 0.15f, to.normalized, out var hit, to.magnitude, ~0, QueryTriggerInteraction.Ignore) && !hit.transform.IsChildOf(Watching.transform) ? hit.distance : to.magnitude;
            return eyes + to.normalized * room;
        }

        private void Follow()
        {
            var view = rig.PlayerCamera.transform;
            if (Watching == null)
            {
                view.localPosition = home;
                return;
            }
            float k = 1f - Mathf.Exp(-14f * Time.deltaTime);
            smooth = Vector3.Lerp(smooth, Wanted(), k);
            view.SetPositionAndRotation(smooth, Quaternion.Slerp(view.rotation, Quaternion.LookRotation(Watching.Gaze), k));
        }
    }
}
