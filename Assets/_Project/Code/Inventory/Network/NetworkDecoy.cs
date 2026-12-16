using System.Collections.Generic;
using SomethingWaits.World;
using Unity.Netcode;
using UnityEngine;

namespace SomethingWaits.Inventory
{
    /// <summary>
    /// Mono de cuerda lanzado. El host lo mueve (arco corto con choques, sin atravesar paredes) y, al caer, hace ruido sin dueño
    /// para las criaturas mientras toca. Los platillos, el engranaje y la llave se animan en cada equipo a partir de la hora del
    /// servidor a la que cayó: todos lo ven y lo oyen igual. Al pararse se queda en el suelo; no se puede recoger.
    /// </summary>
    public sealed class NetworkDecoy : NetworkBehaviour
    {
        [SerializeField] private DecoySettings settings;
        [Tooltip("Hombros: giran hacia dentro para chocar los platillos.")]
        [SerializeField] private Transform leftArm;
        [SerializeField] private Transform rightArm;
        [SerializeField] private Transform key;
        [SerializeField] private Transform head;
        [SerializeField] private AudioSource clapSource;
        [SerializeField] private AudioSource gearSource;
        [Tooltip("Grados que se abre cada brazo entre golpe y golpe.")]
        [SerializeField] private float armOpen = 38f;

        private static readonly List<NetworkDecoy> active = new();
        /// <summary>Monos lanzados en esta partida (también los que ya se han parado).</summary>
        public static IReadOnlyList<NetworkDecoy> Active => active;

        /// <summary>Hora del servidor a la que cayó; negativa mientras vuela.</summary>
        private readonly NetworkVariable<double> landedAt = new(-1d, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        private Vector3 velocity;
        private Transform thrower;
        private float flightTime;
        private float nextNoise;
        private int lastBeat = -1;
        private Quaternion armRestL, armRestR;
        private float headYaw, headPitch, nextTic;

        public DecoySettings Settings => DecoySettings.Or(settings);
        public bool Landed => landedAt.Value >= 0d;
        /// <summary>Segundos desde que cayó (negativo mientras vuela).</summary>
        public float Elapsed => Landed && IsSpawned ? (float)(NetworkManager.ServerTime.Time - landedAt.Value) : -1f;
        public bool IsPlaying => Landed && Settings.IsPlaying(Elapsed);
        /// <summary>Solo host: veces que ha hecho ruido para las criaturas.</summary>
        public int NoisesEmitted { get; private set; }

        private void Awake()
        {
            if (leftArm != null) armRestL = leftArm.localRotation;
            if (rightArm != null) armRestR = rightArm.localRotation;
        }

        public override void OnNetworkSpawn() => active.Add(this);

        public override void OnNetworkDespawn() => active.Remove(this);

        /// <summary>Solo host, justo después de aparecer: sale disparado. El que lo lanza no lo frena con su propio cuerpo.</summary>
        public void ServerLaunch(Vector3 startVelocity, Transform from)
        {
            if (!IsServer) return;
            velocity = startVelocity;
            thrower = from;
            flightTime = 0f;
        }

        private void Update()
        {
            if (!IsSpawned) return;
            if (IsServer && !Landed) Fly(Time.deltaTime);
            if (IsServer && Landed) MakeNoise();
            Animate();
        }

        // ---------------- Vuelo (host) ----------------

        private void Fly(float dt)
        {
            var s = Settings;
            flightTime += dt;
            velocity += Physics.gravity * dt;
            Vector3 from = transform.position, step = velocity * dt;
            // Da vueltas en el aire; al caer se endereza.
            transform.Rotate(Vector3.right, 540f * dt, Space.Self);

            for (int bounce = 0; bounce < 3 && step.sqrMagnitude > 1e-8f; bounce++)
            {
                if (!Cast(from, step, s.Radius, out var hit))
                {
                    from += step;
                    break;
                }
                Vector3 at = from + step.normalized * hit.distance;
                if (hit.normal.y > 0.55f)
                {
                    Land(hit.point, velocity);
                    return;
                }
                // Pared o techo: rebota y pierde fuerza.
                velocity = Vector3.Reflect(velocity, hit.normal) * s.Bounce;
                float left = step.magnitude - hit.distance;
                from = at + hit.normal * 0.005f;
                step = velocity.normalized * left * s.Bounce;
            }
            transform.position = from;

            // Por si se queda atascado: al cabo de un rato se deja caer al suelo que tenga debajo.
            if (flightTime > 4f && Physics.Raycast(from + Vector3.up * 0.2f, Vector3.down, out var ground, 10f, ~0, QueryTriggerInteraction.Ignore))
                Land(ground.point, velocity);
        }

        private bool Cast(Vector3 from, Vector3 step, float radius, out RaycastHit first)
        {
            first = default;
            float best = float.MaxValue;
            bool any = false;
            foreach (var hit in Physics.SphereCastAll(from, radius, step.normalized, step.magnitude, ~0, QueryTriggerInteraction.Ignore))
            {
                if (hit.collider.transform.IsChildOf(transform)) continue;
                if (thrower != null && hit.collider.transform.IsChildOf(thrower)) continue;
                if (hit.distance <= 0f && hit.point == Vector3.zero) continue; // empezaba dentro: lo ignora para no quedarse pegado
                if (hit.distance >= best) continue;
                best = hit.distance;
                first = hit;
                any = true;
            }
            return any;
        }

        private void Land(Vector3 point, Vector3 lastVelocity)
        {
            Vector3 flat = Vector3.ProjectOnPlane(lastVelocity, Vector3.up);
            float yaw = flat.sqrMagnitude > 0.01f ? Mathf.Atan2(-flat.x, -flat.z) * Mathf.Rad2Deg : transform.eulerAngles.y; // mira hacia quien lo lanzó
            transform.SetPositionAndRotation(point, Quaternion.Euler(0f, yaw, 0f));
            velocity = Vector3.zero;
            landedAt.Value = NetworkManager.ServerTime.Time;
            nextNoise = 0f;
        }

        // ---------------- Ruido para las criaturas (host) ----------------

        private void MakeNoise()
        {
            float t = Elapsed;
            if (!Settings.IsPlaying(t) || t < nextNoise) return;
            nextNoise = t + Settings.NoiseInterval;
            // Sin dueño: el ruido no dice dónde está nadie, solo dónde está el mono.
            if (StimulusService.TryEmit(StimulusType.Toy, transform.position, Stimulus.NoSource)) NoisesEmitted++;
        }

        // ---------------- Animación y sonido (todos) ----------------

        /// <summary>
        /// La cabeza se gira a tirones hacia quien lo mira en este equipo y se queda observándolo, también parado. Es solo imagen:
        /// cada jugador lo ve mirándole a él y no cambia nada de lo que perciben las criaturas.
        /// </summary>
        private void Watch(bool playing, float beats)
        {
            float targetYaw = 0f, targetPitch = 0f;
            var viewer = NetworkManager != null && NetworkManager.LocalClient != null ? NetworkManager.LocalClient.PlayerObject : null;
            if (Landed && viewer != null)
            {
                Vector3 eye = viewer.transform.position + Vector3.up * 1.55f;
                Vector3 local = transform.InverseTransformPoint(eye) - head.localPosition;
                float flat = new Vector2(local.x, local.z).magnitude;
                if (local.sqrMagnitude < 14f * 14f)
                {
                    targetYaw = Mathf.Clamp(Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg, -80f, 80f);
                    targetPitch = Mathf.Clamp(-Mathf.Atan2(local.y, Mathf.Max(flat, 0.01f)) * Mathf.Rad2Deg, -35f, 15f);
                }
            }
            // A tirones, como un mecanismo que se engancha: salta un trozo y se queda quieto un momento.
            if (Time.time >= nextTic)
            {
                headYaw = Mathf.MoveTowards(headYaw, targetYaw, playing ? 22f : 9f);
                nextTic = Time.time + (playing ? Random.Range(0.25f, 0.7f) : Random.Range(0.6f, 1.6f));
            }
            headPitch = Mathf.MoveTowards(headPitch, targetPitch, 40f * Time.deltaTime);
            float nod = playing ? 7f * Mathf.Sin(beats * Mathf.PI) : 0f;
            float tilt = Landed && !playing ? 14f : 4f * Mathf.Sin(beats * Mathf.PI * 0.5f); // parado, ladea la cabeza
            head.localRotation = Quaternion.Euler(headPitch + nod, headYaw, tilt);
        }

        private void Animate()
        {
            var s = Settings;
            float t = Elapsed;
            bool playing = Landed && s.IsPlaying(t);
            float beats = Landed ? s.Beats(t) : 0f;
            float speed = playing ? s.Speed(t) : 0f;

            // Cada golpe: los brazos se cierran de golpe y se abren despacio.
            float phase = beats - Mathf.Floor(beats);
            float open = Landed ? Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(phase / 0.75f)) : 1f;
            if (!playing && Landed) open = 0.55f; // parado a medio abrir
            float angle = armOpen * open;
            if (leftArm != null) leftArm.localRotation = armRestL * Quaternion.Euler(0f, -angle, 0f);
            if (rightArm != null) rightArm.localRotation = armRestR * Quaternion.Euler(0f, angle, 0f);
            if (key != null && playing) key.Rotate(Vector3.forward, -220f * speed * Time.deltaTime, Space.Self);
            if (head != null) Watch(playing, beats);

            int beat = Mathf.FloorToInt(beats);
            if (playing)
            {
                if (lastBeat >= 0 && beat > lastBeat && clapSource != null)
                {
                    var clip = SoundFiles.Get(beat % 2 == 0 ? "mono_platillos_1" : "mono_platillos_2");
                    if (clip != null)
                    {
                        clapSource.pitch = 0.94f + 0.06f * speed + (beat % 3) * 0.015f;
                        clapSource.PlayOneShot(clip, 0.55f + 0.45f * speed);
                    }
                }
                lastBeat = beat;
            }

            if (gearSource == null) return;
            if (playing && !gearSource.isPlaying)
            {
                gearSource.clip = SoundFiles.Get("mono_engranaje");
                gearSource.loop = true;
                if (gearSource.clip != null) gearSource.Play();
            }
            if (gearSource.isPlaying)
            {
                gearSource.pitch = Mathf.Lerp(0.55f, 1f, speed);
                gearSource.volume = Mathf.Lerp(0.25f, 0.6f, speed);
                if (!playing) gearSource.Stop();
            }
        }
    }
}
