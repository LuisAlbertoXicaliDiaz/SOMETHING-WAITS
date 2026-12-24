using Unity.Netcode;
using UnityEngine;

namespace SomethingWaits.World
{
    /// <summary>
    /// Sobresalto de las cápsulas: quien se queda mirando de cerca la elegida, la despierta. Una vez por partida.
    /// No hace daño, no es una criatura y no emite ningún estímulo. El host elige la cápsula y mide la mirada.
    /// </summary>
    [RequireComponent(typeof(NetworkObject))]
    public sealed class CapsuleScare : NetworkBehaviour
    {
        private const float LungeSeconds = 0.09f, HoldSeconds = 0.85f, ReturnSeconds = 1.35f, NearDistance = 7f;

        [SerializeField] private Transform[] figures = new Transform[0];
        [SerializeField] private GameObject[] sleeping = new GameObject[0];
        [SerializeField] private GameObject[] awake = new GameObject[0];
        [SerializeField] private Light[] lights = new Light[0];
        [SerializeField] private AudioSource audioSource;
        [Header("Prototipo")]
        [SerializeField, Min(0.5f)] private float stareSeconds = 10f;
        [SerializeField, Min(0.5f)] private float maxDistance = 2.2f;
        [SerializeField, Range(1f, 60f)] private float maxAngle = 22f;
        [SerializeField, Min(0f)] private float lunge = 0.05f;

        private int chosen = -1;
        private float stared;
        private int playing = -1;
        private float clock, baseIntensity;
        private Vector3 restPosition, restLight;
        private Quaternion restRotation, facing;
        private Vector3 toViewer;
        private AudioSource scream;
        private bool ducked;

        public int Count => figures.Length;
        public Transform Figure(int index) => figures[index];
        public bool IsAwake(int index) => awake[index].activeSelf;
        public Light Glow(int index) => lights[index];
        /// <summary>Solo host: la cápsula de esta partida, o -1 si ya ocurrió.</summary>
        public int Chosen => chosen;
        public float StareSeconds => stareSeconds;
        /// <summary>Veces que ha ocurrido en este equipo (pruebas).</summary>
        public int Plays { get; private set; }

        public override void OnNetworkSpawn()
        {
            if (IsServer && figures.Length > 0) chosen = new System.Random().Next(figures.Length);
        }

        private void Update()
        {
            if (IsSpawned && IsServer && chosen >= 0) WatchEyes();
            if (playing >= 0) Animate();
        }

        private void WatchEyes()
        {
            Vector3 body = figures[chosen].position + Vector3.up * 1.4f;
            foreach (var prey in PreyRegistry.All)
            {
                if (!prey.CanWatch || prey.IsHidden) continue;
                Vector3 to = body - prey.Eyes;
                if (to.magnitude > maxDistance || Vector3.Angle(prey.Gaze, to) > maxAngle) continue;
                if (!HasLineOfSight(prey.Eyes, body, prey.Root)) continue;
                stared += Time.deltaTime;
                if (stared < stareSeconds) return;
                int index = chosen;
                chosen = -1;
                ScareRpc(index, prey.Eyes);
                return;
            }
            stared = 0f; // hay que aguantarle la mirada
        }

        private static bool HasLineOfSight(Vector3 eyes, Vector3 body, Transform viewerRoot)
        {
            Vector3 to = body - eyes;
            float dist = to.magnitude;
            if (dist <= 0.6f) return true;
            Vector3 target = eyes + (to / dist) * (dist - 0.55f);
            if (!Physics.Linecast(eyes, target, out var hit, ~0, QueryTriggerInteraction.Ignore)) return true;
            return viewerRoot != null && hit.collider.transform.IsChildOf(viewerRoot);
        }

        [Rpc(SendTo.Everyone)]
        private void ScareRpc(int index, Vector3 viewer)
        {
            if (index < 0 || index >= figures.Length) return;
            Plays++;
            playing = index;
            clock = 0f;
            var figure = figures[index];
            restPosition = figure.position;
            restRotation = figure.rotation;
            toViewer = Vector3.ProjectOnPlane(viewer - restPosition, Vector3.up).normalized;
            facing = Quaternion.LookRotation(-toViewer); // la figura mira hacia su -Z
            baseIntensity = lights[index].intensity;
            restLight = lights[index].transform.position;
            lights[index].transform.position = restPosition + toViewer * 0.36f + Vector3.up * 1.48f; // bajo la barbilla; por fuera del cristal lo blanquea entero
            SetAwake(index, true);
            if (audioSource == null) return;
            audioSource.transform.position = restPosition + Vector3.up * 1.5f;
            audioSource.PlayOneShot(ProceduralSounds.GlassThud, 1f);
            Scream();
        }

        /// <summary>Alarido agudo, con el volumen de los sustos. De cerca suena casi dentro de la cabeza y lo demás se aparta un momento.</summary>
        private void Scream()
        {
            if (scream == null)
            {
                scream = audioSource.gameObject.AddComponent<AudioSource>();
                scream.playOnAwake = false;
                scream.priority = 0;
                scream.ignoreListenerVolume = true; // no se agacha con lo demás
                scream.rolloffMode = AudioRolloffMode.Linear;
                scream.minDistance = 3f;
                scream.maxDistance = 26f;
                scream.dopplerLevel = 0f;
            }
            var listener = FindAnyObjectByType<AudioListener>();
            bool near = listener != null && (listener.transform.position - audioSource.transform.position).magnitude < NearDistance;
            scream.spatialBlend = near ? 0.35f : 1f;
            scream.volume = AudioMix.ScareGain;
            scream.clip = SoundFiles.Get("tubo_grito");
            scream.Play();
            if (!near) return;
            ducked = true;
            AudioMix.Duck = 0.25f;
        }

        private void Unduck()
        {
            if (!ducked) return;
            ducked = false;
            AudioMix.Duck = 1f;
        }

        private void OnDisable() => Unduck();

        private void SetAwake(int index, bool value)
        {
            sleeping[index].SetActive(!value);
            awake[index].SetActive(value);
        }

        private void Animate()
        {
            clock += Time.deltaTime;
            float back = Mathf.Clamp01((clock - LungeSeconds - HoldSeconds) / ReturnSeconds);
            float k = Mathf.Clamp01(clock / LungeSeconds) * (1f - Mathf.SmoothStep(0f, 1f, back));
            if (back > 0.5f) Unduck();
            if (back > 0f && awake[playing].activeSelf) // se apaga la luz y, al volver, duerme como si nada
            {
                SetAwake(playing, false);
                lights[playing].transform.position = restLight;
            }
            var figure = figures[playing];
            Vector3 tremble = back <= 0f ? new Vector3(Mathf.Sin(clock * 91f), 0f, Mathf.Sin(clock * 77f)) * 0.008f : Vector3.zero;
            figure.SetPositionAndRotation(restPosition + toViewer * (lunge * k) + tremble * k, Quaternion.Slerp(restRotation, facing, k));
            lights[playing].intensity = baseIntensity * (back >= 1f ? 1f : clock < LungeSeconds + HoldSeconds ? (AccessibilityPreferences.ReduceFlicker || Mathf.Sin(clock * 70f) > 0f ? 1.7f : 0.15f) : Mathf.Lerp(0.15f, 1f, back));
            if (back >= 1f) playing = -1;
        }
    }
}
