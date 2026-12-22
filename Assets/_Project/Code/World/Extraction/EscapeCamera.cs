using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.Rendering;

namespace SomethingWaits.World
{
    /// <summary>
    /// Dibuja la cinemática final en cada equipo, guiada por <see cref="EscapeSequence.Elapsed"/>. Cinco planos:
    /// el escáner con el vial, la cabina cerrándose con la criatura encima, los golpes desde dentro, la subida por el hueco
    /// y la llegada al muelle exterior bajo la lluvia. Lo que se ve está en un decorado aparte (inactivo fuera de la escena);
    /// en la cabina van copias quietas de los personajes de quienes escaparon, y el hueco de los caídos queda vacío.
    /// Renderiza encima de la cámara del jugador (depth 10) sin quitarle el control de audio ni de entrada.
    /// </summary>
    [DefaultExecutionOrder(95)]
    public sealed class EscapeCamera : MonoBehaviour
    {
        // Tiempos (s) de cada plano y de los sucesos.
        public const float CabinAt = 3.4f, InsideAt = 9.0f, ShaftAt = 13.8f, PitAt = 17.2f, SurfaceAt = 20.6f;
        public const float DoorsCloseFrom = 5.2f, DoorsCloseTo = 6.8f, LungeFrom = 6.25f, LungeTo = 6.8f;
        public const float RiseFrom = 13.4f, RiseTo = 21.6f, DoorsOpenFrom = 22.4f, DoorsOpenTo = 24.0f;
        public static readonly float[] Bangs = { 6.9f, 9.6f, 10.5f, 11.6f, 12.4f };

        [SerializeField] private GameObject set;
        [SerializeField] private Transform cabin;
        [SerializeField] private Transform leftDoor, rightDoor;
        [SerializeField] private Transform[] slots = new Transform[0];
        [SerializeField] private Light cabinLight;
        [SerializeField] private Transform lunger;
        [Tooltip("La criatura en el fondo del hueco, mirando hacia arriba (solo en el plano del hueco).")]
        [SerializeField] private Transform watcher;
        [SerializeField] private Transform rain;
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private float shaftHeight = 30f;
        [SerializeField] private float doorOpenX = 1.42f, doorClosedX = 0.48f;
        [SerializeField] private float rainSpan = 14f;
        [Tooltip("Orden en que se ocupan los huecos: el del centro, delante, primero. Si escapa uno solo, va ahí.")]
        [SerializeField] private int[] slotOrder = { 1, 0, 2, 4, 3, 5 };

        private Camera cam;
        private readonly List<GameObject> statues = new();
        private bool prepared;
        private int nextCue;
        private float lightFull = 1f;
        private Vector3 lungerFrom, rainBase;
        private Quaternion leftRest, rightRest;

        public static Camera ActiveCamera { get; private set; }
        public static bool IsActive => ActiveCamera != null && ActiveCamera.enabled;
        public int Statues => statues.Count;
        public GameObject Set => set;

        /// <summary>Solo pruebas y capturas: fija el instante que se dibuja.</summary>
        public static float? PreviewTime { get; set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            ActiveCamera = null;
            PreviewTime = null;
        }

        private static readonly (float at, int clip, float volume)[] Cues =
        {
            (0.25f, 0, 0.6f), (1.2f, 1, 0.45f), (DoorsCloseFrom, 2, 0.8f), (6.9f, 3, 1f), (9.6f, 3, 0.9f), (10.5f, 3, 1f), (11.6f, 3, 0.85f),
            (12.4f, 3, 1f), (RiseFrom, 4, 0.9f), (17.5f, 4, 0.6f), (SurfaceAt, 5, 0.35f), (DoorsOpenFrom - 0.25f, 6, 0.7f), (DoorsOpenFrom, 2, 0.6f),
            (23.0f, 5, 0.35f), (25.4f, 5, 0.35f), (27.8f, 5, 0.3f),
        };

        private void Awake()
        {
            var go = new GameObject("EscapeCamera");
            go.transform.SetParent(transform, false);
            cam = go.AddComponent<Camera>();
            cam.enabled = false;
            cam.depth = 10f;
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 140f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.012f, 0.016f, 0.026f, 1f);
            if (cabinLight != null) lightFull = cabinLight.intensity;
            if (lunger != null) lungerFrom = lunger.localPosition;
            if (rain != null) rainBase = rain.localPosition;
            if (leftDoor != null) leftRest = leftDoor.localRotation;
            if (rightDoor != null) rightRest = rightDoor.localRotation;
            if (set != null) set.SetActive(false);
        }

        private void OnDestroy()
        {
            if (ActiveCamera == cam) ActiveCamera = null;
            Clear();
        }

        private void LateUpdate()
        {
            var seq = EscapeSequence.Instance;
            if (!EscapeSequence.IsPlaying || seq == null)
            {
                if (cam.enabled) cam.enabled = false;
                if (ActiveCamera == cam) ActiveCamera = null;
                if (prepared) Clear();
                return;
            }
            if (!prepared) Prepare(seq);
            if (!cam.enabled) cam.enabled = true;
            ActiveCamera = cam;
            float t = PreviewTime ?? seq.Elapsed;
            ApplyPose(t);
            if (PreviewTime.HasValue) return;
            while (nextCue < Cues.Length && t >= Cues[nextCue].at)
            {
                if (t - Cues[nextCue].at < 0.4f) Play(Cues[nextCue].clip, Cues[nextCue].volume);
                nextCue++;
            }
        }

        private void Play(int clip, float volume)
        {
            if (audioSource == null) return;
            AudioClip c = clip switch
            {
                0 => ProceduralSounds.ConsoleBeep,
                1 => ProceduralSounds.GeneratorStart,
                2 => ProceduralSounds.DoorSlide,
                3 => ProceduralSounds.MetalPanelHit,
                4 => ProceduralSounds.ElevatorRumble,
                5 => ProceduralSounds.Steam, // lluvia
                6 => ProceduralSounds.ElevatorBell,
                _ => null,
            };
            if (c != null) audioSource.PlayOneShot(c, volume);
        }

        /// <summary>Monta el decorado y las figuras de quienes escaparon. Público para pruebas y capturas.</summary>
        public void Prepare(EscapeSequence seq)
        {
            Clear();
            prepared = true;
            nextCue = 0;
            if (set != null) set.SetActive(true);
            var nm = NetworkManager.Singleton;
            int placed = 0;
            for (int i = 0; seq != null && i < seq.EscapedCount && placed < slots.Length; i++)
            {
                var player = nm != null ? nm.SpawnManager.GetPlayerNetworkObject(seq.EscapedAt(i)) : null;
                if (player == null) continue;
                var statue = Statue(player.transform, slots[slotOrder[Mathf.Min(placed, slotOrder.Length - 1)]]);
                if (statue != null) { statues.Add(statue); placed++; }
            }
        }

        /// <summary>Copia quieta del personaje tal como está (mismo aspecto, color y postura), sin ningún comportamiento.</summary>
        private static GameObject Statue(Transform player, Transform slot)
        {
            var model = player.Find("Character");
            if (model == null || slot == null) return null;
            var copy = Instantiate(model.gameObject, slot, false);
            copy.name = "Figura_" + player.name;
            copy.transform.localPosition = Vector3.zero;
            copy.transform.localRotation = Quaternion.identity;
            foreach (var b in copy.GetComponentsInChildren<MonoBehaviour>(true)) Destroy(b);
            var from = model.GetComponentsInChildren<Renderer>(true);
            var to = copy.GetComponentsInChildren<Renderer>(true);
            var block = new MaterialPropertyBlock();
            for (int i = 0; i < to.Length; i++)
            {
                if (i < from.Length)
                {
                    from[i].GetPropertyBlock(block);
                    to[i].SetPropertyBlock(block);
                }
                to[i].enabled = true; // el propio cuerpo está oculto para su dueño
                to[i].forceRenderingOff = false;
                to[i].shadowCastingMode = ShadowCastingMode.On;
                if (to[i] is SkinnedMeshRenderer skin) skin.updateWhenOffscreen = true;
            }
            return copy;
        }

        private void Clear()
        {
            foreach (var s in statues) if (s != null) Destroy(s);
            statues.Clear();
            prepared = false;
            if (set != null) set.SetActive(false);
        }

        /// <summary>Coloca la cámara y anima el decorado para el instante <paramref name="t"/> (público para pruebas y capturas).</summary>
        public void ApplyPose(float t)
        {
            if (set == null) return;
            var root = set.transform;
            float rise = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(RiseFrom, RiseTo, t));
            float lurch = t > RiseFrom && t < RiseFrom + 0.5f ? Mathf.Sin((t - RiseFrom) * 40f) * 0.03f * (1f - (t - RiseFrom) / 0.5f) : 0f;
            cabin.localPosition = new Vector3(0f, rise * shaftHeight + lurch, 0f);

            // Puertas: abiertas, se cierran, aguantan los golpes (cada uno las abolla un poco) y se abren arriba.
            float open = t < DoorsOpenFrom ? 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(DoorsCloseFrom, DoorsCloseTo, t)) : Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(DoorsOpenFrom, DoorsOpenTo, t));
            float jolt = 0f, dent = 0f;
            foreach (float b in Bangs)
            {
                if (t < b) break;
                dent += 1f;
                jolt = Mathf.Max(jolt, Mathf.Exp(-(t - b) * 9f));
            }
            float x = Mathf.Lerp(doorClosedX, doorOpenX, open);
            float push = jolt * 0.06f + dent * 0.006f;
            leftDoor.localPosition = new Vector3(-x, 0f, push);
            rightDoor.localPosition = new Vector3(x, 0f, push * 0.8f);
            leftDoor.localRotation = leftRest * Quaternion.Euler(-dent * 0.5f - jolt * 1.5f, 0f, 0f);
            rightDoor.localRotation = rightRest * Quaternion.Euler(-dent * 0.4f - jolt * 1.2f, 0f, 0f);

            // La luz de la cabina parpadea con los golpes y al arrancar (suave si ReduceFlicker).
            if (cabinLight != null)
            {
                bool unsteady = jolt > 0.2f || (t > RiseFrom && t < RiseFrom + 0.6f);
                float flicker = !unsteady
                    ? 1f
                    : AccessibilityPreferences.ReduceFlicker
                        ? Mathf.Lerp(0.55f, 1f, 0.5f + 0.5f * Mathf.Sin(t * 2.2f))
                        : (Mathf.PerlinNoise(t * 30f, 0.3f) > 0.45f ? 1f : 0.15f);
                cabinLight.intensity = lightFull * flicker;
            }

            // La criatura se lanza contra las puertas justo cuando se cierran.
            if (lunger != null)
            {
                float u = Mathf.InverseLerp(LungeFrom, LungeTo, t);
                bool show = t >= LungeFrom && t < 7.6f;
                if (lunger.gameObject.activeSelf != show) lunger.gameObject.SetActive(show);
                lunger.localPosition = Vector3.Lerp(lungerFrom, new Vector3(0.1f, 0f, -0.55f), u * u);
            }
            bool watching = t >= PitAt && t < SurfaceAt;
            if (watcher != null && watcher.gameObject.activeSelf != watching) watcher.gameObject.SetActive(watching);
            if (rain != null) rain.localPosition = rainBase + Vector3.down * Mathf.Repeat(t * 11f, rainSpan);

            // Planos.
            Vector3 pos, look, up = Vector3.up;
            float fov;
            float shake = 0f;
            if (t < CabinAt)
            {
                // 1. El escáner de Dirección con el vial: la luz verde que enciende el ascensor.
                var scanner = ScannerAnchor();
                float u = t / CabinAt;
                if (scanner != null)
                {
                    pos = scanner.TransformPoint(new Vector3(Mathf.Lerp(0.55f, 0.35f, u), 1.55f, Mathf.Lerp(1.15f, 0.85f, u)));
                    look = scanner.TransformPoint(new Vector3(-0.04f, 1.06f, 0f));
                    cam.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(look - pos));
                    cam.fieldOfView = 46f;
                    return;
                }
                pos = new Vector3(0.6f, 1.5f, -3.6f);
                look = new Vector3(0f, 1.2f, 1.2f);
                fov = 50f;
            }
            else if (t < InsideAt)
            {
                // 2. Desde el rellano: el grupo dentro, las puertas cerrándose y algo que se lanza contra ellas.
                float u = Mathf.InverseLerp(CabinAt, InsideAt, t);
                pos = Vector3.Lerp(new Vector3(0.95f, 1.55f, -4.4f), new Vector3(0.55f, 1.45f, -3.3f), Mathf.SmoothStep(0f, 1f, u));
                look = new Vector3(0f, 1.25f, 1.3f);
                fov = 52f;
                shake = t > Bangs[0] ? Mathf.Exp(-(t - Bangs[0]) * 6f) : 0f;
            }
            else if (t < ShaftAt)
            {
                // 3. Dentro: los golpes en las puertas por encima de los hombros del grupo; la cabina arranca.
                pos = new Vector3(1.25f, 1.9f, 2.45f) + cabin.localPosition;
                look = new Vector3(-0.15f, 1.25f, 0f) + cabin.localPosition;
                fov = 62f;
                shake = jolt * 1.2f + (t > RiseFrom ? 0.25f : 0f);
            }
            else if (t < PitAt)
            {
                // 4. Desde lo alto del hueco: la cabina sube hacia la cámara entre las lámparas.
                pos = new Vector3(0.15f, shaftHeight + 3.9f, 1.3f);
                look = new Vector3(0f, 0f, 1.45f);
                up = Vector3.forward;
                fov = 70f;
                shake = 0.15f;
            }
            else if (t < SurfaceAt)
            {
                // 5. Desde el fondo: la cabina se aleja hacia arriba y algo se queda mirándola.
                pos = new Vector3(1.65f, -1.2f, -0.05f);
                look = new Vector3(-0.3f, 1.2f, 1.2f);
                fov = 74f;
            }
            else
            {
                // 6. Fuera: de noche, con lluvia; la cabina llega, suena la campana y se abren las puertas.
                float u = Mathf.InverseLerp(SurfaceAt, 30f, t);
                pos = Vector3.Lerp(new Vector3(2.2f, shaftHeight + 1.25f, -8.5f), new Vector3(0.7f, shaftHeight + 1.45f, -5.2f), Mathf.SmoothStep(0f, 1f, u));
                look = new Vector3(0f, shaftHeight + 1.35f, 1.0f);
                fov = 50f;
            }
            pos = root.TransformPoint(pos);
            look = root.TransformPoint(look);
            var rot = Quaternion.LookRotation(look - pos, root.TransformDirection(up));
            float effectiveShake = shake * AccessibilityPreferences.MotionScale;
            if (effectiveShake > 0f) rot *= Quaternion.Euler((Mathf.PerlinNoise(t * 25f, 1f) - 0.5f) * 3f * effectiveShake, (Mathf.PerlinNoise(1f, t * 25f) - 0.5f) * 3f * effectiveShake, 0f);
            cam.transform.SetPositionAndRotation(pos, rot);
            cam.fieldOfView = fov;
        }

        private static Transform ScannerAnchor()
        {
            foreach (var p in FindObjectsByType<NetworkScanner>(FindObjectsInactive.Exclude)) return p.transform;
            return null;
        }

        public Camera Camera => cam;
    }
}
