using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.Rendering;

namespace SomethingWaits.World
{
    /// <summary>
    /// Dibuja la cinemática final en cada equipo, guiada por <see cref="EscapeSequence.Elapsed"/> (34 s). Rehecha el 2026-12-26.
    /// Planos: 1) desde la cabina, el grupo llega corriendo y las lámparas del pasillo se apagan detrás, una a una, 2) la criatura pasa junto a la
    /// cámara hacia las puertas, 3) la mano por la rendija, 4) golpea, 5) por dentro, las hojas se abollan, 6) las caras, 7) la cabina sube por el hueco,
    /// 8) la criatura mira arriba y trepa tras ellos, 9) las puertas se abren a la lluvia, 10) el grupo se aleja hacia la cámara; detrás, la cabina se
    /// queda a oscuras y, al volver la luz, ya no está vacía. Corte a negro.
    /// </summary>
    [DefaultExecutionOrder(95)]
    public sealed class EscapeCamera : MonoBehaviour
    {
        // Tiempos (s) de cada plano y de los sucesos (duración total 34 s, ≤ 38 s).
        public const float CabinAt = 4.4f, SlamAt = 7.13f, InsideAt = 8.6f, FacesAt = 11.2f, ShaftAt = 14.0f, PitAt = 17.4f, SurfaceAt = 21.0f, YardAt = 24.0f, EndAt = 30.9f;
        public static readonly float[] Cuts = { CabinAt, InsideAt, FacesAt, ShaftAt, PitAt, SurfaceAt, YardAt };
        public const float DoorsCloseFrom = 4.8f, DoorsCloseTo = 7.15f;
        public const float LungeFrom = 4.75f, ClawFrom = 6.45f, ClawTo = 7.10f;
        public const float RiseFrom = 13.0f, RiseTo = 21.2f, DoorsOpenFrom = 21.8f, DoorsOpenTo = 23.2f;
        public const float WalkOutFrom = 23.5f, WalkOutTo = 30.4f;
        /// <summary>El final: la cabina se queda a oscuras, vuelve la luz con alguien dentro y se va para siempre.</summary>
        public const float CabinDarkAt = 28.8f, VisitorAt = 29.6f, VisitorTo = 30.75f;
        private const float ClimbFrom = 18.75f, OnTheWall = 19.15f;
        public static readonly float[] Bangs = { 7.25f, 9.6f, 10.6f, 11.7f, 12.5f };

        [SerializeField] private GameObject set;
        [SerializeField] private Transform cabin;
        [SerializeField] private Transform leftDoor, rightDoor;
        [SerializeField] private Transform[] slots = new Transform[0];
        [SerializeField] private Light cabinLight;
        [SerializeField] private Transform lunger;
        [SerializeField] private Transform watcher;
        [Tooltip("Copias visuales de las 6 criaturas en orden de MatchSetup.Creatures (lanzándose en el rellano).")]
        [SerializeField] private Transform[] lungers = new Transform[0];
        [Tooltip("Copias visuales de las 6 criaturas en orden de MatchSetup.Creatures (en el fondo del hueco).")]
        [SerializeField] private Transform[] watchers = new Transform[0];
        [Tooltip("Lámparas del pasillo de llegada, de la puerta hacia el fondo, y sus tubos.")]
        [SerializeField] private Light[] landingLamps = new Light[0];
        [SerializeField] private Renderer[] landingTubes = new Renderer[0];
        [SerializeField] private Renderer cabinTube;
        [SerializeField] private Renderer drops;
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private float shaftHeight = 30f;
        [SerializeField] private float doorOpenX = 1.42f, doorClosedX = 0.48f;
        [Tooltip("Orden en que se ocupan los huecos: centro delante primero.")]
        [SerializeField] private int[] slotOrder = { 1, 0, 2, 4, 3, 5 };

        [Tooltip("Bosque: la huida en camioneta tiene su propia película. Si está puesta, dibuja ella.")]
        [SerializeField] private ForestEscapeFilm film;

        private Camera cam;
        private readonly List<EscapeActor> actors = new();
        private Transform activeLunger, activeWatcher;
        private IEscapeFigure lungerFigure, watcherFigure;
        private Vector3 lungeStart;
        private Quaternion lungeTurn;
        private byte activeCreatureIndex;
        private int escapedCount;
        private int totalCount;
        private bool prepared;
        private int nextCue;
        private float lightFull = 1f;
        private float[] landingFull = new float[0];
        private Color lightColor = Color.white;
        private Vector3 watcherStart;
        private Quaternion watcherTurn;
        private FilmLook look;
        private Quaternion leftRest, rightRest;

        public static Camera ActiveCamera { get; private set; }
        public static bool IsActive => ActiveCamera != null && ActiveCamera.enabled;
        public int Statues => actors.Count;
        public GameObject Set => set;
        public byte ActiveCreatureIndex => activeCreatureIndex;
        public Camera Camera => cam;

        /// <summary>Solo pruebas y capturas: fija el instante que se dibuja.</summary>
        public static float? PreviewTime { get; set; }
        /// <summary>Solo pruebas y capturas: fuerza cuántos personajes se muestran (1..6) clonando el local si no hay tantos clientes.</summary>
        public static int? PreviewPlayerCount { get; set; }
        /// <summary>Solo pruebas y capturas: fuerza el total de jugadores de la partida (para probar huecos de caídos).</summary>
        public static int? PreviewTotalCount { get; set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            ActiveCamera = null;
            PreviewTime = null;
            PreviewPlayerCount = null;
            PreviewTotalCount = null;
        }

        private static readonly (float at, string clip, float volume)[] Cues =
        {
            (0.05f, "!step", 0.30f), (0.32f, "!step", 0.34f), (0.6f, "!step", 0.38f), (0.88f, "!step", 0.42f), (1.16f, "!step", 0.46f), (1.44f, "!step", 0.5f), (1.72f, "!step", 0.5f), (2.0f, "!step", 0.5f), (2.3f, "!step", 0.45f),
            (1.3f, "!lamp", 0.35f), (1.85f, "!lamp", 0.42f), (2.4f, "!lamp", 0.5f), (2.95f, "!lamp", 0.6f), (3.5f, "!lamp", 0.72f), (4.05f, "!lamp", 0.85f),
            (CabinAt + 0.1f, "!charge", 0.9f),
            (DoorsCloseFrom, "!slide", 0.78f),
            (ClawFrom + 0.05f, "!hit", 0.35f), // la mano contra el canto de las hojas
            (7.25f, "!hit", 0.95f), (9.6f, "!hit", 0.88f), (10.6f, "!hit", 0.96f), (11.7f, "!hit", 0.85f), (12.5f, "!hit", 0.98f),
            (RiseFrom, "!rumble", 0.88f),
            (17.2f, "!rumble", 0.4f),
            (PitAt + 0.25f, "!lost", 0.6f),
            (OnTheWall - 0.1f, "!claws", 0.7f), (OnTheWall + 0.5f, "!claws", 0.6f), (OnTheWall + 1.0f, "!claws", 0.5f), (OnTheWall + 1.45f, "!claws", 0.4f),
            (DoorsOpenFrom - 0.25f, "!bell", 0.65f),
            (DoorsOpenFrom, "!slide", 0.55f),
            (CabinDarkAt, "!lamp", 0.7f),
            (VisitorAt, "golpe_mirada", 0.75f),
            (VisitorTo, "!lamp", 0.9f),
            (31.7f, "!slide", 0.4f), // ya a negro: las puertas se cierran y la cabina baja
            (32.4f, "!bell", 0.35f),
        };

        private void Awake()
        {
            var go = new GameObject("EscapeCamera");
            go.transform.SetParent(transform, false);
            cam = go.AddComponent<Camera>();
            cam.enabled = false;
            cam.useOcclusionCulling = false;
            cam.depth = 10f;
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 160f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.015f, 0.020f, 0.032f, 1f);
            if (cabinLight != null) lightFull = cabinLight.intensity;
            if (cabinLight != null) lightColor = cabinLight.color;
            landingFull = System.Array.ConvertAll(landingLamps, l => l != null ? l.intensity : 0f);
            if (film == null) look = new FilmLook(transform, cam); // el bosque tiene su propia película
            if (leftDoor != null) leftRest = leftDoor.localRotation;
            if (rightDoor != null) rightRest = rightDoor.localRotation;
            if (set != null) set.SetActive(false);
        }

        private void OnDestroy()
        {
            FilmScreen.Release(cam);
            if (ActiveCamera == cam) ActiveCamera = null;
            Clear();
        }

        private void LateUpdate()
        {
            var seq = EscapeSequence.Instance;
            if (!EscapeSequence.IsPlaying || seq == null)
            {
                if (cam.enabled) cam.enabled = false;
                FilmScreen.Release(cam);
                if (ActiveCamera == cam) ActiveCamera = null;
                if (prepared) Clear();
                return;
            }
            if (!prepared) Prepare(seq);
            if (!cam.enabled) cam.enabled = true;
            ActiveCamera = cam;
            FilmScreen.Hold(cam);
            float t = PreviewTime ?? seq.Elapsed;
            ApplyPose(t);
            if (PreviewTime.HasValue) return;
            if (film != null)
            {
                film.Sound(t, audioSource);
                return;
            }
            while (nextCue < Cues.Length && t >= Cues[nextCue].at)
            {
                if (t - Cues[nextCue].at < 0.4f) Play(Cues[nextCue].clip, Cues[nextCue].volume);
                nextCue++;
            }
            // Abajo zumba el edificio; arriba llueve, también con la pantalla ya en negro.
            bool outside = t >= SurfaceAt;
            look?.Bed(outside ? "bosque_lluvia" : "ambiente_fondo", outside ? 0.55f * Mathf.Clamp01((t - SurfaceAt) / 0.8f) * Mathf.Clamp01((33.8f - t) / 1.4f) : t < RiseFrom ? 0.45f : 0f);
        }

        private void Play(string clip, float volume)
        {
            if (audioSource == null) return;
            var voice = ForestEscapeFilm.Voices[Mathf.Clamp(activeCreatureIndex, 0, ForestEscapeFilm.Voices.Length - 1)];
            AudioClip c = clip switch
            {
                "!step" => ProceduralSounds.Footstep(nextCue),
                "!lamp" => ProceduralSounds.LampCut,
                "!slide" => SoundFiles.Get("ascensor_puertas"),
                "!hit" => ProceduralSounds.MetalPanelHit,
                "!rumble" => SoundFiles.Get("ascensor_sube"),
                "!claws" => ProceduralSounds.DuctStep,
                "!bell" => SoundFiles.Get("ascensor_campana"),
                "!charge" => SoundFiles.Get(voice.charge),
                "!lost" => SoundFiles.Get(voice.lost),
                _ => SoundFiles.Get(clip),
            };
            if (c != null) audioSource.PlayOneShot(c, volume);
        }

        /// <summary>Monta el decorado, la criatura elegida por el host y los personajes que escaparon.</summary>
        public void Prepare(EscapeSequence seq)
        {
            Clear();
            prepared = true;
            nextCue = 0;
            if (set != null) set.SetActive(true);

            activeCreatureIndex = seq != null ? seq.CreatureIndex : (byte)0;
            if (film != null) film.Prepare(activeCreatureIndex, cam);
            else ActivateCreature(activeCreatureIndex);

            var nm = NetworkManager.Singleton;
            var templates = new List<Transform>();
            if (seq != null && nm != null)
            {
                for (int i = 0; i < seq.EscapedCount && templates.Count < slots.Length; i++)
                {
                    var player = PlayerOf(nm, seq.EscapedAt(i));
                    if (player != null) templates.Add(player.transform);
                }
            }

            if (PreviewPlayerCount.HasValue && templates.Count > 0)
            {
                int target = Mathf.Clamp(PreviewPlayerCount.Value, 1, slots.Length);
                while (templates.Count > target) templates.RemoveAt(templates.Count - 1);
                while (templates.Count < target) templates.Add(templates[0]);
            }

            escapedCount = templates.Count;
            totalCount = PreviewTotalCount ?? (seq != null ? seq.TotalPlayersAtEscape : escapedCount);
            if (totalCount < escapedCount) totalCount = escapedCount;

            for (int i = 0; i < templates.Count && i < slots.Length; i++)
            {
                int slotIdx = slotOrder[Mathf.Min(i, slotOrder.Length - 1)];
                var actor = EscapeActor.Create(templates[i], slots[slotIdx], i);
                if (actor != null) actors.Add(actor);
            }
        }

        /// <summary>
        /// El cuerpo de un jugador, también el de otro visto desde un invitado: <c>GetPlayerNetworkObject</c> solo se lo da al anfitrión,
        /// y con él los invitados se veían solos en la cinemática.
        /// </summary>
        public static NetworkObject PlayerOf(NetworkManager nm, ulong clientId)
        {
            foreach (var o in nm.SpawnManager.SpawnedObjectsList)
                if (o != null && o.IsPlayerObject && o.OwnerClientId == clientId) return o;
            return null;
        }

        private void ActivateCreature(byte idx)
        {
            DeactivateAllCreatures();
            Transform l = lungers != null && lungers.Length > 0 ? lungers[Mathf.Clamp(idx, 0, lungers.Length - 1)] : lunger;
            Transform w = watchers != null && watchers.Length > 0 ? watchers[Mathf.Clamp(idx, 0, watchers.Length - 1)] : watcher;
            activeLunger = l;
            activeWatcher = w;
            lungerFigure = l != null ? l.GetComponent<IEscapeFigure>() : null;
            watcherFigure = w != null ? w.GetComponent<IEscapeFigure>() : null;
            if (l == null) return;
            lungeStart = l.localPosition;
            lungeTurn = l.localRotation;
            if (w == null) return;
            watcherStart = w.localPosition;
            watcherTurn = w.localRotation;
        }

        private void DeactivateAllCreatures()
        {
            if (activeLunger != null) activeLunger.SetLocalPositionAndRotation(lungeStart, lungeTurn);
            if (activeWatcher != null) activeWatcher.SetLocalPositionAndRotation(watcherStart, watcherTurn);
            activeLunger = null;
            activeWatcher = null;
            if (lungers != null) foreach (var t in lungers) if (t != null) t.gameObject.SetActive(false);
            if (watchers != null) foreach (var t in watchers) if (t != null) t.gameObject.SetActive(false);
            if (lunger != null) lunger.gameObject.SetActive(false);
            if (watcher != null) watcher.gameObject.SetActive(false);
        }

        /// <summary>Recoge todo el decorado y destruye figuras temporales (llamado al terminar o al omitir por votación).</summary>
        public void Clear()
        {
            foreach (var a in actors) if (a.Root != null) Destroy(a.Root.gameObject);
            actors.Clear();
            DeactivateAllCreatures();
            if (film != null) film.Clear();
            if (cabinLight != null) (cabinLight.intensity, cabinLight.color) = (lightFull, lightColor);
            if (cabinTube != null) cabinTube.enabled = true;
            for (int i = 0; i < landingLamps.Length; i++) Lamp(i, 1f);
            look?.Off();
            if (leftDoor != null) leftDoor.localRotation = leftRest;
            if (rightDoor != null) rightDoor.localRotation = rightRest;
            if (audioSource != null && audioSource.isPlaying) audioSource.Stop();
            prepared = false;
            if (set != null) set.SetActive(false);
        }

        /// <summary>Coloca cámara, puertas, criatura, personajes y remate para el instante <paramref name="t"/>.</summary>
        public void ApplyPose(float t)
        {
            if (set == null) return;
            if (film != null)
            {
                film.Pose(t, cam, actors);
                return;
            }
            var root = set.transform;
            float motion = AccessibilityPreferences.MotionScale;

            float rise = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(RiseFrom, RiseTo, t));
            float lurch = t > RiseFrom && t < RiseFrom + 0.55f ? Mathf.Sin((t - RiseFrom) * 38f) * 0.03f * motion * (1f - (t - RiseFrom) / 0.55f) : 0f;
            float shaftVib = t >= ShaftAt && t < PitAt ? Mathf.Sin(t * 28f) * 0.015f * motion : 0f;
            cabin.localPosition = new Vector3(0f, rise * shaftHeight + lurch + shaftVib, 0f);

            // Puertas: se cierran hasta dejar una rendija donde entra la garra (6,45–7,10 s), la empujan fuera y se cierran del todo.
            float open;
            if (t < DoorsOpenFrom)
            {
                float close = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(DoorsCloseFrom, 6.55f, t));
                float clampGap = t < ClawTo ? Mathf.Lerp(1f, 0.14f, close) : Mathf.Lerp(0.14f, 0f, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(ClawTo, DoorsCloseTo, t)));
                open = clampGap;
            }
            else
            {
                open = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(DoorsOpenFrom, DoorsOpenTo, t));
            }

            float jolt = 0f, dent = 0f;
            foreach (float b in Bangs)
            {
                if (t < b) break;
                dent += 1f;
                jolt = Mathf.Max(jolt, Mathf.Exp(-(t - b) * 8.5f));
            }
            float x = Mathf.Lerp(doorClosedX, doorOpenX, open);
            float push = jolt * 0.075f + dent * 0.012f; // abolladura claramente creciente con cada golpe
            leftDoor.localPosition = new Vector3(-x, 0f, push);
            rightDoor.localPosition = new Vector3(x, 0f, push * 0.85f);
            leftDoor.localRotation = leftRest * Quaternion.Euler(-dent * 0.9f - jolt * 2.1f, 0f, 0f);
            rightDoor.localRotation = rightRest * Quaternion.Euler(-dent * 0.75f - jolt * 1.7f, 0f, 0f);

            // Luz de cabina: falla con golpes y arranque, suave si ReduceFlicker. Al final se apaga y vuelve roja, con alguien dentro.
            if (cabinLight != null)
            {
                bool unsteady = jolt > 0.18f || (t > RiseFrom && t < RiseFrom + 0.65f), visit = t >= VisitorAt - 0.2f;
                float flicker = !unsteady
                    ? 1f
                    : AccessibilityPreferences.ReduceFlicker
                        ? Mathf.Lerp(0.55f, 1f, 0.5f + 0.5f * Mathf.Sin(t * 2.2f))
                        : (Mathf.PerlinNoise(t * 28f, 0.3f) > 0.42f ? 1f : 0.18f);
                if (t >= CabinDarkAt) flicker = visit ? Mathf.Clamp01((t - VisitorAt) / 0.12f) * Mathf.Clamp01((VisitorTo - t) / 0.08f) : 1f - Mathf.Clamp01((t - CabinDarkAt) / 0.18f);
                cabinLight.intensity = lightFull * flicker * (visit ? 2.6f : 1f);
                cabinLight.color = visit ? new Color(1f, 0.20f, 0.11f) : lightColor;
                if (cabinTube != null) cabinTube.enabled = flicker > 0.3f && !visit;
            }
            // El pasillo se apaga desde el fondo hacia la puerta: algo viene.
            for (int i = 0; i < landingLamps.Length; i++) Lamp(i, 1f - Mathf.Clamp01((t - LampOutAt(i)) / 0.09f));

            AnimateLunger(t);
            AnimateWatcher(t);
            AnimateActors(t, jolt);
            FilmLook.Rain(drops, t >= SurfaceAt ? 1f : 0f, new Vector4(root.position.x - 1.9f, root.position.z - 1.85f, root.position.x + 1.9f, root.position.z + 3.1f));

            // ---- Planos de cámara ----
            Vector3 pos, aim, up = Vector3.up;
            float fov, shake = 0f;
            var cold = new Color(0.62f, 0.80f, 1f);
            look.Begin();
            if (t < CabinAt)
            {
                // 1. Desde el fondo de la cabina: llegan corriendo y la oscuridad viene detrás.
                float u = Mathf.SmoothStep(0f, 1f, t / CabinAt);
                pos = Vector3.Lerp(new Vector3(0.62f, 2.22f, 2.62f), new Vector3(0.42f, 2.10f, 2.62f), u);
                aim = Vector3.Lerp(new Vector3(-0.05f, 0.75f, -6f), new Vector3(-0.05f, 0.85f, -5f), u);
                fov = Mathf.Lerp(38f, 46f, u);
                shake = 0.22f;
                look.Focus(Mathf.Lerp(9f, 5f, u), 32f);
            }
            else if (SeenFromInside(t))
            {
                // 3. Un instante por los ojos de quien va delante: la mano entra por la rendija y las hojas la echan.
                float hand = lungerFigure != null ? Mathf.Clamp(lungerFigure.ShoulderHeight, 0.55f, 1.55f) : 1.3f, u = Mathf.InverseLerp(ClawFrom, ClawTo, t);
                pos = new Vector3(0.10f, Mathf.Lerp(1.5f, hand + 0.12f, 0.5f), Mathf.Lerp(1.02f, 1.22f, u));
                aim = new Vector3(-0.01f, hand + 0.06f, 0f);
                fov = 58f;
                shake = 0.7f;
                look.Key(At(new Vector3(0.9f, 2.9f, -3.6f)), At(new Vector3(-0.1f, 1f, -0.9f)), new Color(1f, 0.30f, 0.18f), 26f, 70f, 8f);
            }
            else if (t < SlamAt)
            {
                // 2. A ras de suelo en el pasillo oscuro: pasa rozando la cámara hacia la única luz.
                float u = Mathf.InverseLerp(CabinAt, SlamAt, t);
                pos = Vector3.Lerp(new Vector3(-1.45f, 0.52f, -6.4f), new Vector3(-1.25f, 0.6f, -5.7f), u);
                aim = new Vector3(0.12f, 1.12f, 0.2f);
                fov = 46f;
                shake = 0.35f * Mathf.Exp(-Mathf.Abs(t - 5.7f) * 4f);
                look.Focus(6.2f, 38f);
                look.Key(At(new Vector3(0f, 2.8f, -11.5f)), At(new Vector3(0.1f, 0.3f, -5f)), cold, 34f, 80f, 14f);
            }
            else if (t < InsideAt)
            {
                // 4. Golpea las hojas ya cerradas.
                float u = Mathf.InverseLerp(SlamAt, InsideAt, t);
                pos = Vector3.Lerp(new Vector3(1.35f, 1.12f, -3.9f), new Vector3(1.1f, 1.18f, -3.3f), u);
                aim = new Vector3(-0.1f, 1.25f, 0.2f);
                fov = 50f;
                shake = Mathf.Exp(-Mathf.Max(0f, t - Bangs[0]) * 6f);
                look.Key(At(new Vector3(-1.9f, 2.8f, -4.2f)), At(new Vector3(0f, 1f, -0.6f)), cold, 24f, 60f, 9f);
            }
            else if (t < FacesAt)
            {
                // 5. Detrás del grupo, bajo: las hojas se hunden hacia dentro.
                float u = Mathf.InverseLerp(InsideAt, FacesAt, t);
                pos = Vector3.Lerp(new Vector3(-1.36f, 0.95f, 2.66f), new Vector3(-1.28f, 1.05f, 2.4f), u) + cabin.localPosition;
                aim = new Vector3(0.22f, 1.28f, 0f) + cabin.localPosition;
                fov = 56f;
                shake = jolt * 1.3f;
                look.Focus(2.9f, 28f);
            }
            else if (t < ShaftAt)
            {
                // 6. Las caras, desde la puerta: dos golpes más, el tirón del motor y todos miran hacia arriba.
                float u = Mathf.InverseLerp(FacesAt, ShaftAt, t);
                pos = Vector3.Lerp(new Vector3(1.36f, 1.42f, 0.16f), new Vector3(1.26f, 1.34f, 0.18f), u) + cabin.localPosition;
                aim = new Vector3(-0.42f, 1.46f, 1.42f) + cabin.localPosition;
                fov = 58f;
                shake = jolt * 1.15f + (t > RiseFrom ? 0.25f : 0f);
                look.Fill(At(new Vector3(0.5f, 1.1f, 0.35f) + cabin.localPosition), new Color(1f, 0.55f, 0.38f), 0.9f, 3.5f);
                look.Focus(1.75f, 28f);
            }
            else if (t < PitAt)
            {
                // 7. Encajada en una esquina del hueco: la cabina sube, llena la imagen, pasa a un palmo y deja el pozo abierto.
                pos = new Vector3(1.86f, 13f, 2.88f);
                aim = Vector3.Lerp(new Vector3(-0.3f, 3f, 1.1f), new Vector3(0.2f, 0f, 1.2f), Mathf.InverseLerp(16f, PitAt, t));
                up = new Vector3(-1f, 0f, -1f);
                fov = 72f;
                shake = Mathf.Exp(-Mathf.Abs(t - 16.4f) * 3f) * 0.9f;
                look.Fill(At(new Vector3(-0.6f, Mathf.Min(cabin.localPosition.y + 4.2f, 14.5f), 0.6f)), new Color(1f, 0.74f, 0.46f), 5f, 9f);
                look.Key(At(new Vector3(1.4f, 4.5f, 2.6f)), At(new Vector3(-0.5f, -1.4f, 0.7f)), new Color(1f, 0.26f, 0.16f), 90f, 70f, 9f); // en el fondo, algo mira
            }
            else if (t < SurfaceAt)
            {
                // 8. Desde un rincón del foso: mira hacia arriba, salta a la pared y trepa tras la cabina.
                bool low = activeCreatureIndex == 3;
                pos = new Vector3(1.55f, -1.12f, 0.22f);
                Vector3 body = activeWatcher != null ? activeWatcher.localPosition : new Vector3(-0.55f, -1.4f, 0.45f);
                float onWall = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(ClimbFrom, OnTheWall + 0.25f, t));
                aim = body + Vector3.Lerp(Vector3.up * (low ? 0.6f : 1.12f), new Vector3(0f, 0.9f, -0.35f), onWall);
                fov = Mathf.Lerp(low ? 52f : 62f, 58f, onWall);
                shake = 0.4f * onWall;
                look.Key(At(new Vector3(1.7f, 2.2f, 0.3f)), At(new Vector3(-0.5f, -0.4f, 1.4f)), new Color(1f, 0.34f, 0.22f), 22f, 86f, 9f);
                look.Fill(At(new Vector3(0.6f, body.y + 1.4f, 0.9f)), new Color(1f, 0.70f, 0.45f), 2.6f * onWall, 6f);
            }
            else if (t < YardAt)
            {
                // 9. A ras de agua en el patio: suena la campana y la luz de la cabina se abre sobre el suelo mojado.
                float u = Mathf.InverseLerp(SurfaceAt, YardAt, t);
                pos = Vector3.Lerp(new Vector3(1.5f, 0.26f, -6.4f), new Vector3(1.2f, 0.42f, -5.8f), u) + Vector3.up * shaftHeight;
                aim = new Vector3(0f, shaftHeight + 1.25f, 0f);
                fov = 44f;
                look.Focus(6.2f, 45f);
                look.Key(At(new Vector3(-9f, shaftHeight + 9f, -11f)), At(new Vector3(0f, shaftHeight, -2f)), cold, 300f, 60f, 34f);
                CabinSpill();
            }
            else
            {
                // 10. La cámara retrocede delante de ellos; la cabina iluminada queda detrás, desenfocada, hasta que deja de estar vacía.
                float u = Mathf.InverseLerp(YardAt, WalkOutTo, t), turnTo = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(CabinDarkAt + 0.1f, VisitorAt, t));
                pos = Vector3.Lerp(new Vector3(1.25f, 1.22f, -5.6f), new Vector3(1.75f, 1.38f, -11.6f), Mathf.SmoothStep(0f, 1f, u * 0.5f + 0.5f) * 2f - 1f) + Vector3.up * shaftHeight;
                float walkers = Mathf.Lerp(0.4f, -7.2f, u);
                aim = Vector3.Lerp(new Vector3(0.1f, 1.2f, walkers), new Vector3(0.35f, 1.35f, 0f), Mathf.Lerp(0.35f, 0.75f, turnTo)) + Vector3.up * shaftHeight;
                fov = Mathf.Lerp(40f, 30f, Mathf.Max(u * 0.5f, turnTo));
                look.Key(At(new Vector3(8f, shaftHeight + 4.6f, -10.5f)), At(new Vector3(-0.3f, shaftHeight + 1.2f, walkers)), new Color(0.80f, 0.88f, 1f), 190f * (1f - 0.7f * turnTo), 48f, 30f);
                CabinSpill();
                look.Focus(Mathf.Lerp(Mathf.Abs(pos.z - walkers), Mathf.Abs(pos.z), turnTo), 70f);
            }

            pos = At(pos);
            aim = At(aim);
            var rot = Quaternion.LookRotation(aim - pos, root.TransformDirection(up));
            float effectiveShake = (shake + 0.06f) * motion; // cámara en mano, apenas
            if (effectiveShake > 0f)
                rot *= Quaternion.Euler((Mathf.PerlinNoise(t * 25f, 1f) - 0.5f) * 3f * shake * motion + (Mathf.PerlinNoise(t * 0.8f, 7f) - 0.5f) * 0.9f * motion,
                    (Mathf.PerlinNoise(1f, t * 25f) - 0.5f) * 3f * shake * motion + (Mathf.PerlinNoise(7f, t * 0.7f) - 0.5f) * 0.9f * motion, 0f);
            cam.transform.SetPositionAndRotation(pos, rot);
            cam.fieldOfView = fov;

            // La luz de la cabina sale por la puerta y se alarga sobre el suelo mojado.
            void CabinSpill()
            {
                look.Night();
                look.Back(At(new Vector3(0f, shaftHeight + 2.45f, 2.4f)), At(new Vector3(0f, shaftHeight + 0.2f, -3.4f)), cabinLight.color, 120f * cabinLight.intensity / lightFull, 62f, 18f);
            }

            Vector3 At(Vector3 local) => root.TransformPoint(local);
        }

        private void Lamp(int i, float on)
        {
            if (landingLamps[i] != null && i < landingFull.Length) landingLamps[i].intensity = landingFull[i] * on;
            if (i < landingTubes.Length && landingTubes[i] != null) landingTubes[i].enabled = on > 0.4f;
        }

        /// <summary>La más lejana primero; la última, la de la puerta.</summary>
        private float LampOutAt(int i) => 1.3f + 0.55f * (landingLamps.Length - 1 - i);

        private static bool SeenFromInside(float t) => t >= ClawFrom - 0.12f && t < ClawTo + 0.03f;

        /// <summary>A qué distancia de las puertas se planta cada una (orden de MatchSetup.Creatures): unas llevan la cabeza muy por delante.</summary>
        private static readonly float[] StandOff = { 1.12f, 0.85f, 0.80f, 1.15f, 0.95f, 0.95f, 1.05f };

        /// <summary>Corre hacia las puertas, mete el brazo por la rendija, las hojas se lo sacan y las golpea con las dos manos.</summary>
        private void AnimateLunger(float t)
        {
            if (activeLunger == null) return;
            bool show = t >= 2.2f && t < InsideAt;
            if (activeLunger.gameObject.activeSelf != show) activeLunger.gameObject.SetActive(show);
            if (!show) return;

            if (t < LungeFrom)
            {
                // Al fondo, bajo la luz roja: viene andando mientras se apagan las lámparas.
                activeLunger.SetLocalPositionAndRotation(Vector3.Lerp(new Vector3(0.2f, 0f, -19.4f), lungeStart, Mathf.InverseLerp(2.2f, LungeFrom, t)), Quaternion.identity);
                lungerFigure?.Show(EscapeAct.Run, set.transform.TransformPoint(new Vector3(0f, 1.4f, 1f)), default, default);
                return;
            }

            float back = StandOff[Mathf.Clamp(activeCreatureIndex, 0, StandOff.Length - 1)];
            Vector3 atDoor = new Vector3(activeCreatureIndex == 4 ? -0.24f : -0.10f, 0f, -back), away = atDoor + Vector3.back * 0.22f;
            float run = Mathf.InverseLerp(LungeFrom, ClawFrom, t), reach = Mathf.Sin(Mathf.InverseLerp(ClawFrom - 0.12f, ClawTo, t) * Mathf.PI);
            float slam = 0f;
            foreach (float b in Bangs) if (t >= b - 0.14f) slam = Mathf.Max(Mathf.InverseLerp(b - 0.14f, b, t) * Mathf.Exp(-Mathf.Max(0f, t - b) * 1.6f), 0f);
            Vector3 at = t < ClawFrom ? Vector3.Lerp(lungeStart, atDoor, Mathf.Pow(run, 1.25f)) : Vector3.Lerp(away, atDoor, Mathf.Max(slam, Mathf.InverseLerp(ClawTo, ClawFrom, t)));
            Quaternion facing = Quaternion.LookRotation(new Vector3(0f, 1f, 0.6f) - new Vector3(lungeStart.x, 1f, lungeStart.z));
            activeLunger.SetLocalPositionAndRotation(at, Quaternion.Slerp(facing, Quaternion.identity, Mathf.InverseLerp(0.55f, 1f, run)));
            if (lungerFigure == null) return;

            var root = set.transform;
            float shoulder = Mathf.Clamp(lungerFigure.ShoulderHeight, 0.55f, 1.55f);
            float door = leftDoor.localPosition.z - 0.27f; // la muñeca: los dedos van por delante
            Vector3 gap = new Vector3(0.0f, shoulder + 0.02f, 0.24f), rightOn = new Vector3(0.30f, shoulder + 0.12f, door), leftOn = new Vector3(-0.32f, shoulder + 0.16f, door);
            bool shut = t >= ClawTo;
            Hand(root.TransformPoint(shut ? rightOn : gap), shut ? slam : reach, out var right);
            Hand(root.TransformPoint(shut ? leftOn : leftOn + new Vector3(0.04f, 0f, -0.16f)), shut ? slam : reach * 0.9f, out var left);
            lungerFigure.Show(t < ClawFrom - 0.12f ? EscapeAct.Run : shut ? EscapeAct.Slam : EscapeAct.Reach, root.TransformPoint(new Vector3(0f, 1.45f, 1f)), right, left);
        }

        private static void Hand(Vector3 at, float weight, out Vector4 hand) => hand = new Vector4(at.x, at.y, at.z, Mathf.Clamp01(weight));

        /// <summary>En el foso mira la cabina, salta a la pared y trepa; al final, quieta dentro de la cabina que creían vacía.</summary>
        private void AnimateWatcher(float t)
        {
            if (activeWatcher == null) return;
            bool visit = t >= VisitorAt - 0.6f && t < EndAt, show = t >= 15.9f && t < SurfaceAt || visit;
            if (activeWatcher.gameObject.activeSelf != show) activeWatcher.gameObject.SetActive(show);
            if (!show) return;
            if (visit)
            {
                activeWatcher.SetLocalPositionAndRotation(new Vector3(0.05f, shaftHeight, 1.15f), Quaternion.Euler(0f, 180f, 0f));
                watcherFigure?.Show(EscapeAct.Watch, cam.transform.position, default, default);
                return;
            }
            var wall = Quaternion.LookRotation(Vector3.up, Vector3.back);
            Vector3 foot = new Vector3(-0.3f, -0.35f, 2.90f);
            float jump = Mathf.InverseLerp(ClimbFrom, OnTheWall, t), climb = Mathf.Max(0f, t - OnTheWall);
            Vector3 at = Vector3.Lerp(watcherStart, foot, jump) + Vector3.up * (Mathf.Sin(jump * Mathf.PI) * 0.35f + climb * (2.3f + 1.1f * climb));
            activeWatcher.SetLocalPositionAndRotation(at, Quaternion.Slerp(watcherTurn, wall, Mathf.SmoothStep(0f, 1f, jump)));
            watcherFigure?.Show(jump > 0f ? EscapeAct.Run : EscapeAct.Watch, cabin.position + set.transform.TransformVector(new Vector3(0f, 0f, 1.4f)), default, default);
        }

        /// <summary>Hasta dónde llega cada uno en el patio (x, z): delante el herido y quien lo sostiene. A la derecha del todo queda libre la vista de la cabina.</summary>
        private static readonly Vector2[] Dock = { new(-0.45f, -7.5f), new(-0.97f, -7.55f), new(0.40f, -6.7f), new(-1.75f, -6.6f), new(-1.05f, -5.9f), new(-0.10f, -5.6f) };

        /// <summary>Uno tras otro: primero los que se ponen al fondo.</summary>
        private float ArrivesAt(int i, bool backRow) => 2.5f + 0.3f * (backRow ? i - 3 : i + Mathf.Max(0, actors.Count - 3));

        /// <summary>Entra corriendo en la cabina y se da la vuelta. Falso cuando ya está en su sitio.</summary>
        private bool RunIn(EscapeActor a, int i, float t)
        {
            const float speed = 4.4f;
            Vector3 slot = a.Slot.localPosition;
            float left = ArrivesAt(i, slot.z > 1.3f) - t;
            if (left < -0.5f) return false;
            float gap = speed * (left <= 0f ? 0f : left < 0.5f ? left * left : left - 0.25f), z = slot.z - gap;
            float x = Mathf.Lerp(slot.x * 0.68f, slot.x, Mathf.InverseLerp(-0.2f, slot.z, z)), turn = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.12f, -0.5f, left));
            a.Root.SetPositionAndRotation(cabin.TransformPoint(new Vector3(x, 0f, z)), cabin.rotation * Quaternion.Euler(0f, a.Slot.localEulerAngles.y * turn, 0f));
            float back = i == actors.Count - 1 ? -58f * Mathf.Sin(Mathf.InverseLerp(1.2f, 2.3f, t) * Mathf.PI) : 0f;
            a.Walk(t, -gap, Mathf.Clamp01(left * 3f), 0f, back, Mathf.Clamp01(left * 2.2f));
            return true;
        }

        /// <summary>
        /// Dentro respiran, se encogen con cada golpe y se miran. Fuera salen andando: el primero cojea apoyado en el segundo;
        /// quien sale solo se para y mira atrás. Si falta alguien, el grupo deja su sitio vacío y uno se vuelve hacia la puerta.
        /// </summary>
        private void AnimateActors(float t, float jolt)
        {
            bool missing = totalCount > escapedCount, pair = actors.Count >= 2;
            for (int i = 0; i < actors.Count; i++)
            {
                var a = actors[i];
                if (a.Root == null) continue;
                bool visible = !SeenFromInside(t);
                if (a.Root.gameObject.activeSelf != visible) a.Root.gameObject.SetActive(visible);
                if (RunIn(a, i, t)) continue;
                a.Root.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
                if (t < WalkOutFrom)
                {
                    a.Stand(t, jolt, pair ? Mathf.Sin(t * 0.85f + i * 1.37f) * 34f : Mathf.Sin(t * 0.6f) * 9f,
                        Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(RiseFrom + 0.2f, RiseFrom + 0.8f, t)) * (t < SurfaceAt ? 1f : 0f));
                    continue;
                }

                Vector3 slot = a.Slot.localPosition;
                Vector2 end = Dock[Mathf.Min(i, Dock.Length - 1)];
                if (missing && pair) end.x += i < 2 ? -0.55f : 0.35f; // el sitio de quien falta
                bool backRow = slot.z > 1.3f, solo = actors.Count == 1;
                float from = WalkOutFrom + (backRow ? 1.05f : 0f) + (i > 1 ? 0.10f * i : 0f), until = solo ? WalkOutTo - 1.9f : WalkOutTo;
                float walkedOut = slot.z - end.y, u = Mathf.InverseLerp(from, until, t);
                float z = slot.z - walkedOut * u;
                // Por la puerta van algo más juntos; una vez fuera, cada uno a su sitio.
                float x = z > -0.4f ? Mathf.Lerp(slot.x, slot.x * 0.74f, Mathf.InverseLerp(slot.z, -0.1f, z)) : Mathf.Lerp(slot.x * 0.74f, end.x, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-0.4f, end.y, z)));
                float moving = Mathf.Clamp01((t - from) * 4f) * Mathf.Clamp01((until - t) * 3f + (u < 1f ? 0.15f : 0f)), limp = pair && i == 0 ? 1f : 0f;
                float turn = solo ? Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(until + 0.35f, until + 1.5f, t)) : 0f;
                bool looksBack = missing && pair && i == actors.Count - 1;
                float head = solo ? 48f * turn : looksBack ? 62f * Mathf.Sin(Mathf.InverseLerp(26.6f, 28.6f, t) * Mathf.PI) : 0f;
                a.Root.SetPositionAndRotation(cabin.TransformPoint(new Vector3(x, 0f, z)), cabin.rotation * Quaternion.Euler(0f, 180f + 100f * turn, 0f));
                a.Walk(t, walkedOut * u, moving, limp, head);
            }
            if (!pair || t < WalkOutFrom || actors[0].Root == null || actors[1].Root == null) return;
            // El brazo derecho del herido por los hombros del otro, que lo agarra por la cintura.
            float close = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.95f, 0.62f, Vector3.Distance(actors[0].Root.position, actors[1].Root.position)));
            actors[0].Hold(1, actors[1].Shoulder(1) + Vector3.up * 0.09f, close);
            actors[1].Hold(0, Vector3.Lerp(actors[0].Root.position + Vector3.up * 1.02f, actors[0].Chest, 0.2f) - actors[1].Root.forward * 0.14f, close);
        }
    }
}
