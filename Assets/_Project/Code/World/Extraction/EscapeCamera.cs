using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.Rendering;

namespace SomethingWaits.World
{
    /// <summary>
    /// Dibuja la cinemática final en cada equipo, guiada por <see cref="EscapeSequence.Elapsed"/>. Tercera versión, 2027-01-01 (usuario: «no deberían entrar al
    /// ascensor corriendo», «debería explicar un poco más el lore», «se supone que debe salir hacia arriba»). Ya están dentro y las puertas no cierran: el pasillo
    /// se apaga hacia ellos, la criatura llega, mete la mano y golpea; suben y ella trepa detrás. Desde ahí (EscapeCamera.Epilogue.cs), la Central cuenta qué
    /// había abajo; el contador marca uno de más; la trampilla se abre y la cabina sale de la tierra; no cuadran las cuentas; y unas pisadas pasan de largo.
    /// </summary>
    [DefaultExecutionOrder(95)]
    public sealed partial class EscapeCamera : MonoBehaviour
    {
        // Cuándo empieza cada plano (s).
        public const float CabinAt = 4.4f, SlamAt = 7.13f, InsideAt = 8.6f, FacesAt = 11.2f, ShaftAt = 14.0f, PitAt = 17.4f, AskAt = 21.0f, RoomTaleAt = 25.2f, LabTaleAt = 31.0f, NamesAt = 36.6f,
            CountAt = 42.0f, CornerAt = 45.6f, SurfaceAt = 50.0f, YardAt = 56.2f, RadioAt = 63.8f, VisitAt = 71.2f, ChairAt = 78.0f, PrintsAt = 82.8f, EndAt = 88.4f;
        /// <summary>Con los rótulos del final, ya a negro.</summary>
        public const float Length = EndAt + 4.6f;
        public static readonly float[] Cuts = { CabinAt, InsideAt, FacesAt, ShaftAt, PitAt, AskAt, RoomTaleAt, LabTaleAt, NamesAt, CountAt, CornerAt, SurfaceAt, YardAt, RadioAt, VisitAt, ChairAt, PrintsAt };
        public const float DoorsCloseFrom = 4.8f, DoorsCloseTo = 7.15f;
        public const float LungeFrom = 4.75f, ClawFrom = 6.45f, ClawTo = 7.10f;
        public const float RiseFrom = 13.0f, RiseTo = 21.2f, DoorsOpenFrom = YardAt - 0.9f, DoorsOpenTo = YardAt + 0.5f;
        public const float WalkOutFrom = YardAt + 0.3f, WalkOutTo = YardAt + 6.4f;
        /// <summary>La trampilla: cuándo se abre, cuándo asoma la cabina y cuándo se la vuelve a tragar la tierra.</summary>
        public const float HatchFrom = SurfaceAt + 0.7f, HatchTo = SurfaceAt + 2.6f, EmergeFrom = SurfaceAt + 1.9f, EmergeTo = SurfaceAt + 4.9f, SinkFrom = DoorsShutTo + 0.1f, SinkTo = DoorsShutTo + 2.6f;
        /// <summary>Cuánto se queda la cabina por debajo del suelo mientras suben hablando.</summary>
        private const float Below = 3.7f;
        /// <summary>La cabina se queda a oscuras, vuelve la luz con alguien dentro y las puertas se cierran con él.</summary>
        public const float CabinDarkAt = VisitAt + 0.5f, VisitorAt = VisitAt + 1.35f, DoorsShutFrom = VisitAt + 3.9f, DoorsShutTo = VisitAt + 4.9f;
        /// <summary>El contador de la cabina suma a alguien que no se ve.</summary>
        public const float CountsOneMore = CountAt + 1.15f;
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
            (0.35f, "interruptor_salta", 0.5f), (1.15f, "interruptor_salta", 0.55f), (1.55f, "interruptor_salta", 0.6f), // el botón, una y otra vez
            (2.35f, "!far", 0.35f), (3.25f, "!far", 0.5f),
            (1.3f, "!lamp", 0.35f), (1.85f, "!lamp", 0.42f), (2.4f, "!lamp", 0.5f), (2.95f, "!lamp", 0.6f), (3.5f, "!lamp", 0.72f), (4.05f, "!lamp", 0.85f),
            (CabinAt + 0.1f, "!charge", 0.9f),
            (DoorsCloseFrom, "!slide", 0.78f),
            (ClawFrom + 0.05f, "!hit", 0.35f), // la mano contra el canto de las hojas
            (7.25f, "!hit", 0.95f), (9.6f, "!hit", 0.88f), (10.6f, "!hit", 0.96f), (11.7f, "!hit", 0.85f), (12.5f, "!hit", 0.98f),
            (RiseFrom, "!rumble", 0.88f),
            (17.2f, "!rumble", 0.4f),
            (PitAt + 0.25f, "!lost", 0.6f),
            (OnTheWall - 0.1f, "!claws", 0.7f), (OnTheWall + 0.5f, "!claws", 0.6f), (OnTheWall + 1.0f, "!claws", 0.5f), (OnTheWall + 1.45f, "!claws", 0.4f),
            (AskAt + 0.05f, "radio_ruido", 0.16f), (RoomTaleAt, "golpe_mirada", 0.22f), (NamesAt + 1.5f, "radio_ruido", 0.14f), (NamesAt + 3.9f, "golpe_mirada", 0.45f),
            (CountAt + 0.1f, "!rumble", 0.35f), (CountsOneMore, "interruptor_salta", 0.9f),
            (CornerAt + 0.5f, "aturdido_respiracion", 0.5f),
            (HatchFrom - 0.05f, "!hit", 0.55f), (HatchFrom + 0.1f, "ascensor_puertas", 0.9f), (EmergeFrom, "!rumble", 0.7f), (EmergeTo - 0.1f, "!hit", 0.6f),
            (DoorsOpenFrom - 0.25f, "!bell", 0.65f),
            (DoorsOpenFrom, "!slide", 0.55f),
            (RadioAt + 0.05f, "radio_ruido", 0.2f), (RadioAt + 4.5f, "radio_ruido", 0.16f),
            (CabinDarkAt, "!lamp", 0.7f), (VisitorAt, "golpe_mirada", 0.75f), (VisitAt + 3.8f, "radio_ruido", 0.14f), (DoorsShutFrom, "!slide", 0.6f), (SinkFrom, "!rumble", 0.5f), (SinkTo - 0.1f, "!hit", 0.5f),
            (PrintsAt + 1.4f, "radio_ruido", 0.16f),
            (EndAt + 0.5f, "aturdido_respiracion", 0.6f), // ya a negro, a un palmo
        };

        private Transform hatchLeft, hatchRight, armour, armourLamps;
        private readonly Transform[] beacons = new Transform[2];

        /// <summary>Las piezas del exterior (PrototypeAssetBuilder.Installation.cs), por su nombre.</summary>
        private void FindYard()
        {
            if (set == null || film != null) return;
            var yard = set.transform.Find("Exterior");
            if (yard == null) return;
            (hatchLeft, hatchRight) = (yard.Find("Hoja_I"), yard.Find("Hoja_D"));
            (beacons[0], beacons[1]) = (yard.Find("Rotativa_I"), yard.Find("Rotativa_D"));
            (armour, armourLamps) = (cabin.Find("Blindaje"), cabin.Find("Blindaje_Luz"));
        }

        private void Awake()
        {
            FindYard();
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
            bool outside = t >= SurfaceAt, below = t >= ChairAt && t < PrintsAt || t >= RoomTaleAt && t < LabTaleAt;
            look?.Bed(below ? "inquietud_fondo" : outside ? "bosque_lluvia" : "ambiente_fondo", below ? 0.6f
                : outside ? 0.5f * Mathf.Clamp01((t - SurfaceAt) / 0.8f) * Mathf.Clamp01((EndAt - t) / 0.1f) : t < RiseFrom ? 0.45f : t >= AskAt ? 0.3f : 0f);
            Footfalls(t);
        }

        private void Play(string clip, float volume)
        {
            if (audioSource == null) return;
            var voice = ForestEscapeFilm.Voices[Mathf.Clamp(activeCreatureIndex, 0, ForestEscapeFilm.Voices.Length - 1)];
            AudioClip c = clip switch
            {
                "!far" => ProceduralSounds.DuctStep,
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
                FilmCast.Fill(templates);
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
                var actor = FilmCast.Hire(templates[i], slots[slotIdx], i);
                if (actor != null) actors.Add(actor);
            }
            Riders = actors.Count;
            if (film == null) Dress();
            Script = FilmScript.Ending(film != null, actors.ConvertAll(a => a.Person), totalCount);
        }

        /// <summary>El guion de esta huida; null si no hay cinemática en marcha.</summary>
        public static IReadOnlyList<FilmLine> Script { get; private set; }
        /// <summary>Cuántos salen en la película.</summary>
        public static int Riders { get; private set; }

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
            Script = null;
            Undress();
            Hatch(0f, 0f, false);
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
            float shaftVib = t >= ShaftAt && t < PitAt || t >= AskAt && t < SurfaceAt ? Mathf.Sin(t * 28f) * 0.006f * motion : 0f;
            float emerge = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(EmergeFrom, EmergeTo, t)) * Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(SinkFrom, SinkTo, t));
            cabin.localPosition = new Vector3(0f, rise * (shaftHeight - Below) + emerge * Below + lurch + shaftVib, 0f);
            Hatch(Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(HatchFrom, HatchTo, t)) * Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(SinkTo - 0.9f, SinkTo + 0.5f, t)), t, t >= SurfaceAt);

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
                open = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(DoorsOpenFrom, DoorsOpenTo, t)) * Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(DoorsShutFrom, DoorsShutTo, t));
            }

            float jolt = 0f, dent = 0f;
            foreach (float b in Bangs)
            {
                if (t < b) break;
                dent += 1f;
                jolt = Mathf.Max(jolt, Mathf.Exp(-(t - b) * 8.5f));
            }
            float x = Mathf.Lerp(doorClosedX, doorOpenX, open);
            if (t >= AskAt) dent = 0f; // por fuera se ven rectas
            float push = jolt * 0.075f + dent * 0.012f; // abolladura claramente creciente con cada golpe
            leftDoor.localPosition = new Vector3(-x, 0f, push);
            rightDoor.localPosition = new Vector3(x, 0f, push * 0.85f);
            leftDoor.localRotation = leftRest * Quaternion.Euler(-dent * 0.9f - jolt * 2.1f, 0f, 0f);
            rightDoor.localRotation = rightRest * Quaternion.Euler(-dent * 0.75f - jolt * 1.7f, 0f, 0f);

            // Luz de cabina: falla con golpes y arranque, suave si ReduceFlicker. Al final se apaga y vuelve roja, con alguien dentro.
            if (cabinLight != null)
            {
                bool unsteady = jolt > 0.18f || (t > RiseFrom && t < RiseFrom + 0.65f), visit = t >= VisitorAt - 0.2f, corner = t >= CornerAt && t < SurfaceAt;
                float flicker = !unsteady
                    ? 1f
                    : AccessibilityPreferences.ReduceFlicker
                        ? Mathf.Lerp(0.55f, 1f, 0.5f + 0.5f * Mathf.Sin(t * 2.2f))
                        : (Mathf.PerlinNoise(t * 28f, 0.3f) > 0.42f ? 1f : 0.18f);
                if (corner && !AccessibilityPreferences.ReduceFlicker && t > CornerAt + 2.55f && t < CornerAt + 2.67f) flicker = 0.1f;
                if (t >= CabinDarkAt) flicker = visit ? Mathf.Clamp01((t - VisitorAt) / 0.12f) : 1f - Mathf.Clamp01((t - CabinDarkAt) / 0.18f);
                cabinLight.intensity = lightFull * flicker * (visit ? 2.6f : 1f);
                cabinLight.color = visit ? new Color(1f, 0.20f, 0.11f) : lightColor;
                if (cabinTube != null) cabinTube.enabled = flicker > 0.3f && !visit;
            }
            // El pasillo se apaga desde el fondo hacia la puerta: algo viene.
            for (int i = 0; i < landingLamps.Length; i++) Lamp(i, 1f - Mathf.Clamp01((t - LampOutAt(i)) / 0.09f));

            AnimateLunger(t);
            AnimateWatcher(t);
            AnimateActors(t, jolt);
            FilmLook.Rain(drops, t >= SurfaceAt && (t < ChairAt || t >= PrintsAt) ? 1f : 0f, emerge > 0.9f ? new Vector4(root.position.x - 1.8f, root.position.z - 0.1f, root.position.x + 1.8f, root.position.z + 3.0f) : Vector4.zero); // bajo el techo de la cabina no llueve

            // ---- Planos de cámara ----
            Vector3 pos, aim, up = Vector3.up;
            float fov, shake = 0f;
            var cold = new Color(0.62f, 0.80f, 1f);
            look.Begin();
            Props(t);
            if (Epilogue(t, out pos, out aim, out fov, out shake)) { }
            else if (t < CabinAt)
            {
                // 1. Desde el fondo de la cabina, por encima del hombro: la puerta no cierra y el pasillo se apaga hacia ellos.
                float u = Mathf.SmoothStep(0f, 1f, t / CabinAt);
                bool full = actors.Count >= 4;
                pos = Vector3.Lerp(new Vector3(-0.72f, full ? 2.22f : 1.86f, 2.62f), new Vector3(-0.52f, full ? 2.16f : 1.74f, 2.30f), u);
                aim = Vector3.Lerp(new Vector3(0.10f, 1.18f, -5f), new Vector3(0.02f, 1.16f, -7f), u);
                fov = Mathf.Lerp(52f, 44f, u);
                shake = 0.16f;
                look.Focus(Mathf.Lerp(4.5f, 9f, u), 30f);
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
                if (actors.Count >= 4) (pos, aim) = (pos + Vector3.up * 1.30f, aim + Vector3.down * 0.15f); // con la cabina llena, por encima de las cabezas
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
            else if (t < AskAt)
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
            else (pos, aim, fov) = (new Vector3(0f, shaftHeight + 1.5f, -6f), new Vector3(0f, shaftHeight + 1.3f, 0f), 40f);

            pos = At(pos);
            aim = At(aim);
            var rot = Quaternion.LookRotation(aim - pos, root.TransformDirection(up));
            float effectiveShake = (shake + 0.06f) * motion; // cámara en mano, apenas
            if (effectiveShake > 0f)
                rot *= Quaternion.Euler((Mathf.PerlinNoise(t * 25f, 1f) - 0.5f) * 3f * shake * motion + (Mathf.PerlinNoise(t * 0.8f, 7f) - 0.5f) * 0.9f * motion,
                    (Mathf.PerlinNoise(1f, t * 25f) - 0.5f) * 3f * shake * motion + (Mathf.PerlinNoise(7f, t * 0.7f) - 0.5f) * 0.9f * motion, 0f);
            cam.transform.SetPositionAndRotation(pos, rot);
            cam.fieldOfView = fov;

            Vector3 At(Vector3 local) => root.TransformPoint(local);
        }

        /// <summary>La trampilla, las rotativas y el blindaje de la cabina, que solo existe de tierra para arriba: dentro del hueco no cabría la cámara.</summary>
        private void Hatch(float open, float t, bool outside)
        {
            if (hatchLeft == null) return;
            hatchLeft.localRotation = Quaternion.Euler(0f, 0f, 104f * open);
            hatchRight.localRotation = Quaternion.Euler(0f, 0f, -104f * open);
            foreach (var part in new[] { armour, armourLamps }) if (part != null && part.gameObject.activeSelf != outside) part.gameObject.SetActive(outside);
            bool warns = outside && (t < YardAt + 1.2f || t >= SinkFrom - 0.3f && t < SinkTo + 0.9f);
            for (int i = 0; i < 2; i++)
            {
                if (beacons[i] == null) continue;
                if (beacons[i].gameObject.activeSelf != warns) beacons[i].gameObject.SetActive(warns);
                beacons[i].localRotation = Quaternion.Euler(0f, t * (AccessibilityPreferences.ReduceFlicker ? 50f : 190f) * (i == 0 ? 1f : -1f) + i * 90f, 0f);
            }
        }

        /// <summary>La luz de la cabina sale por la puerta y se alarga sobre el suelo mojado.</summary>
        private void CabinSpill()
        {
            float open = Mathf.InverseLerp(doorClosedX, doorOpenX, rightDoor.localPosition.x);
            look.Night();
            look.Back(set.transform.TransformPoint(new Vector3(0f, shaftHeight + 2.45f, 2.4f)), set.transform.TransformPoint(new Vector3(0f, shaftHeight + 0.2f, -3.4f)), cabinLight.color, 120f * open * cabinLight.intensity / lightFull, 62f, 18f);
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
            bool visit = t >= VisitorAt - 0.6f && t < ChairAt, show = t >= 15.9f && t < AskAt || visit;
            if (activeWatcher.gameObject.activeSelf != show) activeWatcher.gameObject.SetActive(show);
            if (!show) return;
            if (visit)
            {
                activeWatcher.SetLocalPositionAndRotation(new Vector3(0.05f, cabin.localPosition.y, 1.15f), Quaternion.Euler(0f, 180f, 0f));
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
    }
}
