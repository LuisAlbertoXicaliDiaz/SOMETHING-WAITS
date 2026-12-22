using System.Collections.Generic;
using SomethingWaits.World;
using Unity.Netcode;
using UnityEngine;

namespace SomethingWaits.Inventory
{
    /// <summary>
    /// Bengala de emergencia encendida en el mundo (lanzada, soltada o caída al ser derribado).
    /// Conserva la hora del servidor a la que se encendió para que lanzar, soltar o reconectarse nunca reinicie
    /// los 30 s totales. Cuando se apaga queda un tubo inútil en el suelo que no se puede recoger.
    /// </summary>
    public sealed class NetworkFlare : NetworkBehaviour, IFlareLight
    {
        [SerializeField] private FlareSettings settings;
        [SerializeField] private Transform tip;
        [SerializeField] private Light flareLight;
        [SerializeField] private Renderer flameRenderer;
        [SerializeField] private ParticleSystem sparks;
        [SerializeField] private ParticleSystem smoke;
        [SerializeField] private AudioSource burnSource;

        private static readonly List<NetworkFlare> active = new();
        public static IReadOnlyList<NetworkFlare> Active => active;

        /// <summary>Hora del servidor a la que se encendió la bengala (igual en host, clientes y reconexiones).</summary>
        private readonly NetworkVariable<double> ignitedAt = new(double.NegativeInfinity, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private readonly NetworkVariable<bool> landed = new(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        private Vector3 velocity;
        private Transform thrower;
        private float flightTime;
        private float baseRange;
        private MaterialPropertyBlock flameBlock;
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        public FlareSettings Settings => FlareSettings.Or(settings);
        public bool Landed => landed.Value;
        public float Elapsed => double.IsFinite(ignitedAt.Value) && IsSpawned
            ? Mathf.Max(0f, (float)(NetworkManager.ServerTime.Time - ignitedAt.Value))
            : 0f;
        public bool IsBurning => IsSpawned && double.IsFinite(ignitedAt.Value) && Settings.IsBurning(Elapsed);
        public Vector3 Position => tip != null ? tip.position : transform.position + Vector3.up * 0.08f;
        public float LightRadius => Settings.LightRadius;
        public float AttractRadius => Settings.AttractRadius;
        public float AttractCooldown => Settings.AttractCooldown;
        public Transform IgnoreRoot => transform;

        private void Awake()
        {
            if (flareLight != null) baseRange = flareLight.range > 0.1f ? flareLight.range : Settings.VisualRange;
        }

        public override void OnNetworkSpawn()
        {
            if (!active.Contains(this)) active.Add(this);
            FlareLightRegistry.Add(this);
            UpdateVisuals();
        }

        public override void OnNetworkDespawn()
        {
            active.Remove(this);
            FlareLightRegistry.Remove(this);
            if (burnSource != null && burnSource.isPlaying) burnSource.Stop();
        }

        /// <summary>Solo host: lanza o deja caer la bengala conservando la hora exacta de encendido.</summary>
        public void ServerLaunch(double serverIgnitedAt, Vector3 startVelocity, Transform from)
        {
            if (!IsServer) return;
            ignitedAt.Value = serverIgnitedAt;
            velocity = startVelocity;
            thrower = from;
            flightTime = 0f;
            landed.Value = false;
        }

        /// <summary>Solo host (pruebas o caída instantánea): coloca la bengala directamente en el suelo.</summary>
        public void ServerPlaceOnGround(double serverIgnitedAt, Vector3 point)
        {
            if (!IsServer) return;
            ignitedAt.Value = serverIgnitedAt;
            transform.SetPositionAndRotation(point + Vector3.up * 0.024f, Quaternion.Euler(0f, transform.eulerAngles.y, 90f));
            velocity = Vector3.zero;
            landed.Value = true;
        }

        private void Update()
        {
            if (!IsSpawned) return;
            if (IsServer && !landed.Value) Fly(Time.deltaTime);
            UpdateVisuals();
        }

        private void Fly(float dt)
        {
            var s = Settings;
            flightTime += dt;
            velocity += Physics.gravity * dt;
            Vector3 from = transform.position, step = velocity * dt;
            transform.Rotate(Vector3.right, 480f * dt, Space.Self);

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
                velocity = Vector3.Reflect(velocity, hit.normal) * s.Bounce;
                float left = step.magnitude - hit.distance;
                from = at + hit.normal * 0.005f;
                step = velocity.normalized * left * s.Bounce;
            }
            transform.position = from;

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
                if (hit.collider is CharacterController) continue; // no se queda flotando sobre la cabeza de nadie
                if (hit.distance <= 0f && hit.point == Vector3.zero) continue;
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
            float yaw = flat.sqrMagnitude > 0.01f ? Mathf.Atan2(flat.x, flat.z) * Mathf.Rad2Deg : transform.eulerAngles.y;
            transform.SetPositionAndRotation(point + Vector3.up * 0.024f, Quaternion.Euler(0f, yaw, 90f));
            velocity = Vector3.zero;
            landed.Value = true;
        }

        private void UpdateVisuals()
        {
            var s = Settings;
            float intensity = double.IsFinite(ignitedAt.Value) ? s.Intensity(Elapsed) : 0f;
            bool burning = intensity > 0.001f;

            // Con «Reducir parpadeos», la luz roja varía despacio en vez de chisporrotear rápido.
            float pulse;
            if (AccessibilityPreferences.ReduceFlicker)
                pulse = 0.90f + 0.10f * Mathf.Sin(Time.time * 1.9f);
            else
                pulse = 0.78f + 0.22f * Mathf.PerlinNoise(Time.time * 17f, NetworkObjectId * 0.37f);

            if (flareLight != null)
            {
                flareLight.enabled = burning;
                if (burning)
                {
                    flareLight.intensity = s.LightIntensity * intensity * pulse;
                    flareLight.range = (baseRange > 0.1f ? baseRange : s.VisualRange) * Mathf.Lerp(0.45f, 1f, intensity);
                }
            }

            if (flameRenderer != null)
            {
                flameRenderer.enabled = burning;
                if (burning)
                {
                    flameBlock ??= new MaterialPropertyBlock();
                    flameRenderer.GetPropertyBlock(flameBlock);
                    Color c = new Color(1f, 0.22f, 0.12f, 1f) * (2.6f * intensity * pulse);
                    flameBlock.SetColor(BaseColorId, new Color(1f, 0.32f, 0.20f, 1f));
                    flameBlock.SetColor(EmissionColorId, c);
                    flameRenderer.SetPropertyBlock(flameBlock);
                }
            }

            ToggleParticles(sparks, burning);
            ToggleParticles(smoke, burning);

            if (burnSource != null)
            {
                if (burning)
                {
                    if (!burnSource.isPlaying)
                    {
                        burnSource.clip = ProceduralSounds.FlareBurn;
                        burnSource.loop = true;
                        if (burnSource.clip != null) burnSource.Play();
                    }
                    burnSource.volume = 0.55f * intensity;
                }
                else if (burnSource.isPlaying)
                {
                    burnSource.Stop();
                }
            }
        }

        private static void ToggleParticles(ParticleSystem ps, bool on)
        {
            if (ps == null) return;
            var emission = ps.emission;
            if (emission.enabled != on) emission.enabled = on;
            if (on && !ps.isPlaying) ps.Play();
            else if (!on && ps.isPlaying) ps.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }
    }
}
