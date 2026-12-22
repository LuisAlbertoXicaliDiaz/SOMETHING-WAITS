using System.Collections.Generic;
using SomethingWaits.World;
using Unity.Netcode;
using UnityEngine;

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
        [Tooltip("Desde los pies de quien observa: lado, altura y distancia.")]
        [SerializeField] private Vector3 offset = new(0.45f, 2.05f, -2.3f);

        private float diedAt = -1f;
        private Vector3 feet, feetVelocity;
        private float yaw, yawVelocity, room;
        private Vector3 home;
        private readonly RaycastHit[] castHits = new RaycastHit[16];
        private readonly List<PlayerVitals> aliveBuffer = new();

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
            else if (Cursor.lockState == CursorLockMode.Locked && !ControlInput.GameplayBlocked)
            {
                if (ControlInput.Pressed("SpectatorNext")) Switch(1);
                else if (ControlInput.Pressed("SpectatorPrevious")) Switch(-1);
            }
            Follow();
        }

        /// <summary>Pasa al siguiente vivo. Público para pruebas.</summary>
        public void Switch(int step)
        {
            aliveBuffer.Clear();
            foreach (var body in PreyRegistry.All) if (body is PlayerVitals v && v != null && v != vitals && v.IsSpawned && !v.IsDead) aliveBuffer.Add(v);
            var before = Watching;
            Watching = aliveBuffer.Count == 0 ? null : aliveBuffer[(Mathf.Max(0, aliveBuffer.IndexOf(Watching)) + (Watching == null ? 0 : step) + aliveBuffer.Count) % aliveBuffer.Count];
            if (Watching == before || Watching == null) return;
            // Al cambiar de persona, corte limpio: sin barrer el mapa.
            feet = Watching.transform.position;
            yaw = Watching.transform.eulerAngles.y;
            feetVelocity = Vector3.zero;
            yawVelocity = 0f;
            room = 1f;
        }

        /// <summary>
        /// Cámara fija detrás del hombro, mirando a quien se observa. Solo depende del cuerpo, no de su mirada ni del vaivén
        /// de sus pasos, y guarda su propia orientación: la del cuerpo muerto se reescribe en cada fotograma.
        /// </summary>
        private void Follow()
        {
            if (rig == null || rig.PlayerCamera == null) return;
            var view = rig.PlayerCamera.transform;
            if (Watching == null || !Watching.IsSpawned)
            {
                Watching = null;
                view.localPosition = home;
                return;
            }
            float dt = Time.deltaTime;
            feet = Vector3.SmoothDamp(feet, Watching.transform.position, ref feetVelocity, 0.14f);
            yaw = Mathf.SmoothDampAngle(yaw, Watching.transform.eulerAngles.y, ref yawVelocity, 0.30f);
            Vector3 chest = feet + Vector3.up * (Watching.IsDowned ? 0.5f : 1.35f);
            Vector3 to = feet + Quaternion.Euler(0f, yaw, 0f) * offset - chest;
            float len = to.magnitude;
            // Con una pared detrás se acerca enseguida y se aleja despacio: sin saltos al pasar junto a un marco.
            float free = 1f;
            if (len > 0.01f)
            {
                int hitCount = Physics.SphereCastNonAlloc(chest, 0.18f, to / len, castHits, len, ~0, QueryTriggerInteraction.Ignore);
                for (int i = 0; i < hitCount; i++)
                {
                    var hit = castHits[i];
                    if (hit.distance <= 0f || hit.collider is CharacterController || hit.transform.IsChildOf(Watching.transform) || hit.transform.IsChildOf(transform)) continue;
                    free = Mathf.Min(free, hit.distance / len);
                }
            }
            room = free < room ? Mathf.Lerp(room, free, 1f - Mathf.Exp(-18f * dt)) : Mathf.MoveTowards(room, free, dt * 0.7f);
            Vector3 place = chest + to * Mathf.Max(0.18f, room);
            view.SetPositionAndRotation(place, Quaternion.LookRotation(chest + Vector3.up * 0.15f - place));
        }
    }
}
