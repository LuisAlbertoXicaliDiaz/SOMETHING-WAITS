using System;
using Unity.Netcode;
using UnityEngine;

namespace SomethingWaits.World
{
    /// <summary>
    /// Un frasco con una muestra del 07. El host elige cuáles hay en cada partida; los demás ni se ven. No ocupa hueco:
    /// al cogerlo cuenta para todo el equipo. Late, y golpea el cristal cuando alguien se acerca: se encuentra de oído.
    /// </summary>
    public sealed class NetworkSpecimen : NetworkInteractable
    {
        private enum State : byte { Absent = 0, Waiting = 1, Taken = 2 }

        [Tooltip("Índice en SpecimenHunt.Areas.")]
        [SerializeField, Range(0, 5)] private int area;
        [Tooltip("Está tras una puerta con llave o herramienta.")]
        [SerializeField] private bool locked;
        [Tooltip("Todo lo que se ve del frasco.")]
        [SerializeField] private GameObject jar;
        [Tooltip("Lo que se mueve dentro.")]
        [SerializeField] private Transform content;
        [SerializeField] private Light glow;
        [Header("Prototipo")]
        [Tooltip("A esta distancia del jugador local empieza a golpear el cristal.")]
        [SerializeField, Min(1f)] private float wakeDistance = 9f;
        [Tooltip("Cuánto se oye al cogerlo respecto a recoger un objeto normal.")]
        [SerializeField, Min(0f)] private float takeNoiseScale = 1.6f;

        [Tooltip("Cómo se llama el sitio exacto, para cuando la antena lo dice.")]
        [SerializeField] private string place = string.Empty;

        private static readonly System.Collections.Generic.List<NetworkSpecimen> spawned = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => spawned.Clear();

        /// <summary>Metros hasta la muestra sin coger más cercana; infinito si no queda ninguna.</summary>
        public static float NearestWaiting(Vector3 from)
        {
            float best = float.PositiveInfinity;
            foreach (var s in spawned) if (s != null && s.IsWaiting) best = Mathf.Min(best, Vector3.Distance(from, s.transform.position));
            return best;
        }

        /// <summary>Añade a <paramref name="results"/> las muestras sin coger dentro de <paramref name="radius"/>.</summary>
        public static void CollectWaiting(Vector3 from, float radius, System.Collections.Generic.List<Vector3> results)
        {
            float r2 = radius * radius;
            foreach (var s in spawned)
                if (s != null && s.IsWaiting && (s.transform.position - from).sqrMagnitude <= r2)
                    results.Add(s.transform.position);
        }

        private readonly NetworkVariable<byte> state = new(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private Collider[] solids;
        private Vector3 contentHome;
        private float baseGlow, nextKnock, kick;

        /// <summary>Solo host: alguien la acaba de coger.</summary>
        public event Action<NetworkSpecimen> ServerTaken;

        public int Area => area;
        public bool Locked => locked;
        public string Place => place;
        public bool IsWaiting => state.Value == (byte)State.Waiting;
        public override bool IsAvailable => IsWaiting;
        public override string GetPrompt() => "Coger la muestra del 07";

        protected override void Awake()
        {
            base.Awake();
            solids = GetComponentsInChildren<Collider>(true);
            if (content != null) contentHome = content.localPosition;
            if (glow != null) baseGlow = glow.intensity;
            Show();
        }

        public override void OnNetworkSpawn()
        {
            spawned.Add(this);
            state.OnValueChanged += OnState;
            Show();
        }

        public override void OnNetworkDespawn()
        {
            spawned.Remove(this);
            state.OnValueChanged -= OnState;
        }

        /// <summary>Solo host: si esta partida la usa.</summary>
        public void ServerSetPresent(bool present) => state.Value = (byte)(present ? State.Waiting : State.Absent);

        private void OnState(byte previous, byte current)
        {
            Show();
            if (current != (byte)State.Taken) return;
            PlaySound(ProceduralSounds.VialClink);
            PlaySound(ProceduralSounds.GlassThud, 0.6f);
            SoundSubtitles.ReportSpatial("Tintineo de cristal", transform.position, audioSource != null ? audioSource.maxDistance : 12f);
        }

        private void Show()
        {
            bool visible = IsWaiting;
            if (jar != null && jar.activeSelf != visible) jar.SetActive(visible);
            foreach (var c in solids) if (c != null) c.enabled = visible;
        }

        protected override InteractionResult ServerCanInteract(ulong clientId) => IsWaiting ? InteractionResult.Ok : InteractionResult.Busy;

        protected override void ServerInteract(ulong clientId)
        {
            state.Value = (byte)State.Taken;
            StimulusService.TryEmit(StimulusType.PickupItem, transform.position, clientId, takeNoiseScale);
            ServerTaken?.Invoke(this);
        }

        private void Update()
        {
            if (!IsSpawned || !IsWaiting) return;
            var local = NetworkManager.LocalClient != null ? NetworkManager.LocalClient.PlayerObject : null;
            float near = local != null ? 1f - Mathf.Clamp01(Vector3.Distance(local.transform.position, transform.position) / wakeDistance) : 0f;
            float t = Time.time;
            if (near > 0f && t >= nextKnock)
            {
                nextKnock = t + Mathf.Lerp(3.4f, 0.9f, near) * UnityEngine.Random.Range(0.75f, 1.25f);
                kick = 1f;
                PlaySound(ProceduralSounds.VialClink, Mathf.Lerp(0.35f, 0.8f, near));
                SoundSubtitles.ReportSpatial("Golpecitos en un cristal", transform.position, wakeDistance);
            }
            kick = Mathf.MoveTowards(kick, 0f, Time.deltaTime * 3f);
            if (content != null)
            {
                float sway = 0.004f + 0.010f * near;
                content.localPosition = contentHome + new Vector3(Mathf.Sin(t * 1.3f) * sway + kick * 0.022f * Mathf.Sin(t * 40f), Mathf.Sin(t * 0.9f) * 0.008f, Mathf.Cos(t * 1.1f) * sway);
                content.localRotation = Quaternion.Euler(Mathf.Sin(t * 0.7f) * 12f, t * 14f + kick * 40f, 0f);
                content.localScale = Vector3.one * (1f + 0.06f * Mathf.Sin(t * 2.4f) + 0.12f * kick);
            }
            if (glow != null) glow.intensity = baseGlow * (0.7f + 0.2f * Mathf.Sin(t * 2.4f) + 0.6f * kick);
        }
    }
}
