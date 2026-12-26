using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.Rendering;

namespace SomethingWaits.World
{
    /// <summary>
    /// Dibuja la cinemática final en cada equipo, guiada por <see cref="EscapeSequence.Elapsed"/> (máx 34 s).
    /// Planos: 1) escáner con el vial, 2) rellano con la criatura real corriendo, metiendo la garra por la rendija y golpeando,
    /// 3) dentro de la cabina (respiran, se sobresaltan y se miran; la abolladura crece y la luz falla),
    /// 4) subida rápida por el hueco con lámparas y cables pasando, 5) desde el fondo del hueco viendo la criatura entera y la cabina alejándose,
    /// 6) exterior bajo la lluvia donde el grupo sale andando (compañero ayudando a otro si son ≥2, mirando atrás si va solo, con hueco si faltó alguien),
    /// 7) remate lejano del edificio con una ventana roja y silueta moviéndose detrás del cristal.
    /// </summary>
    [DefaultExecutionOrder(95)]
    public sealed class EscapeCamera : MonoBehaviour
    {
        // Tiempos (s) de cada plano y de los sucesos (duración total 34 s, ≤ 38 s).
        public const float CabinAt = 3.2f, InsideAt = 9.2f, ShaftAt = 13.6f, PitAt = 17.4f, SurfaceAt = 20.8f, FinaleAt = 29.4f;
        public const float DoorsCloseFrom = 4.8f, DoorsCloseTo = 7.15f;
        public const float LungeFrom = 5.3f, LungeTo = 6.65f, ClawFrom = 6.45f, ClawTo = 7.10f;
        public const float RiseFrom = 13.0f, RiseTo = 21.2f, DoorsOpenFrom = 21.8f, DoorsOpenTo = 23.2f;
        public const float WalkOutFrom = 24.0f, WalkOutTo = 29.4f;
        public const float FinaleWindowAt = 30.8f;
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
        [SerializeField] private Transform rain;
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private Light finaleWindowLight;
        [SerializeField] private Renderer finaleWindowPane;
        [SerializeField] private Transform finaleSilhouette;
        [SerializeField] private float shaftHeight = 30f;
        [SerializeField] private float doorOpenX = 1.42f, doorClosedX = 0.48f;
        [SerializeField] private float rainSpan = 14f;
        [Tooltip("Orden en que se ocupan los huecos: centro delante primero.")]
        [SerializeField] private int[] slotOrder = { 1, 0, 2, 4, 3, 5 };

        private Camera cam;
        private readonly List<EscapeActor> actors = new();
        private Transform activeLunger, activeWatcher;
        private IEscapeFigure lungerFigure, watcherFigure;
        private Vector3 lungeStart, watcherHome;
        private Quaternion lungeTurn, watcherHomeRot;
        private byte activeCreatureIndex;
        private int escapedCount;
        private int totalCount;
        private bool prepared;
        private int nextCue;
        private float lightFull = 1f;
        private float finaleLightFull = 4.5f;
        private Vector3 rainBase, finaleSilBase;
        private Quaternion leftRest, rightRest;
        private bool forestMode;
        private ForestEscapeSet forestSet;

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

        private static readonly (float at, int clip, float volume)[] Cues =
        {
            (0.25f, 0, 0.55f),
            (1.2f, 1, 0.42f),
            (DoorsCloseFrom, 2, 0.78f),
            (ClawFrom + 0.05f, 3, 0.35f), // la mano contra el canto de las hojas
            (7.25f, 3, 0.95f),
            (9.6f, 3, 0.88f),
            (10.6f, 3, 0.96f),
            (11.7f, 3, 0.85f),
            (12.5f, 3, 0.98f),
            (RiseFrom, 4, 0.88f),
            (PitAt + 0.55f, 7, 0.26f), // sonido suave de la criatura en el fondo (sin grito fuerte)
            (SurfaceAt, 5, 0.34f),
            (DoorsOpenFrom - 0.25f, 6, 0.65f),
            (DoorsOpenFrom, 2, 0.55f),
            (24.2f, 5, 0.34f),
            (27.2f, 5, 0.32f),
            (30.6f, 5, 0.28f),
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
            if (finaleWindowLight != null) finaleLightFull = finaleWindowLight.intensity;
            if (rain != null) rainBase = rain.localPosition;
            if (finaleSilhouette != null) finaleSilBase = finaleSilhouette.localPosition;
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
                5 => ProceduralSounds.Steam,
                6 => ProceduralSounds.ElevatorBell,
                7 => SoftCreatureClip(activeCreatureIndex),
                _ => null,
            };
            if (c != null) audioSource.PlayOneShot(c, volume);
        }

        private static AudioClip SoftCreatureClip(byte index)
        {
            string clipName = index switch
            {
                1 => "huesped_paso_1",
                2 => "observador_alerta",
                3 => "trepador_arrastre",
                4 => "residente_respiracion",
                5 => "cabrio_resoplido_1",
                6 => "cerdo_resoplido_1",
                _ => "rastreador_respiracion",
            };
            return SoundFiles.Get(clipName) ?? ProceduralSounds.DistantClang;
        }

        /// <summary>Monta el decorado, la criatura elegida por el host y los personajes que escaparon.</summary>
        public void Prepare(EscapeSequence seq)
        {
            Clear();
            prepared = true;
            nextCue = 0;
            forestMode = MatchMaps.InForest;
            if (cam != null)
                cam.backgroundColor = forestMode ? new Color(0.025f, 0.042f, 0.058f, 1f) : new Color(0.015f, 0.020f, 0.032f, 1f);
            if (set != null) set.SetActive(true);
            if (forestMode && set != null)
            {
                forestSet = new ForestEscapeSet();
                forestSet.Build(set.transform, cabin, leftDoor, rightDoor);
            }

            activeCreatureIndex = seq != null ? seq.CreatureIndex : (byte)0;
            ActivateCreature(activeCreatureIndex);

            var nm = NetworkManager.Singleton;
            var templates = new List<Transform>();
            if (seq != null && nm != null)
            {
                for (int i = 0; i < seq.EscapedCount && templates.Count < slots.Length; i++)
                {
                    var player = nm.SpawnManager.GetPlayerNetworkObject(seq.EscapedAt(i));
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

        private void ActivateCreature(byte idx)
        {
            DeactivateAllCreatures();
            Transform l = lungers != null && lungers.Length > 0 ? lungers[Mathf.Clamp(idx, 0, lungers.Length - 1)] : lunger;
            Transform w = watchers != null && watchers.Length > 0 ? watchers[Mathf.Clamp(idx, 0, watchers.Length - 1)] : watcher;
            activeLunger = l;
            activeWatcher = w;
            lungerFigure = l != null ? l.GetComponent<IEscapeFigure>() : null;
            watcherFigure = w != null ? w.GetComponent<IEscapeFigure>() : null;
            if (w != null)
            {
                watcherHome = w.localPosition;
                watcherHomeRot = w.localRotation;
            }
            if (l == null) return;
            lungeStart = l.localPosition;
            lungeTurn = l.localRotation;
        }

        private void DeactivateAllCreatures()
        {
            if (activeLunger != null) activeLunger.SetLocalPositionAndRotation(lungeStart, lungeTurn);
            if (activeWatcher != null) activeWatcher.SetLocalPositionAndRotation(watcherHome, watcherHomeRot);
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
            if (finaleWindowLight != null) finaleWindowLight.enabled = false;
            if (finaleWindowPane != null) finaleWindowPane.enabled = false;
            if (finaleSilhouette != null)
            {
                finaleSilhouette.localPosition = finaleSilBase;
                finaleSilhouette.gameObject.SetActive(false);
            }
            if (cabinLight != null) cabinLight.intensity = lightFull;
            if (cabin != null) cabin.localRotation = Quaternion.identity;
            if (leftDoor != null) leftDoor.localRotation = leftRest;
            if (rightDoor != null) rightDoor.localRotation = rightRest;
            if (forestSet != null) { forestSet.Clear(); forestSet = null; }
            if (audioSource != null && audioSource.isPlaying) audioSource.Stop();
            prepared = false;
            if (set != null) set.SetActive(false);
        }

        /// <summary>Coloca cámara, puertas, criatura, personajes y remate para el instante <paramref name="t"/>.</summary>
        public void ApplyPose(float t)
        {
            if (set == null) return;
            var root = set.transform;
            float motion = AccessibilityPreferences.MotionScale;

            float rise = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(RiseFrom, RiseTo, t));
            float lurch = t > RiseFrom && t < RiseFrom + 0.55f ? Mathf.Sin((t - RiseFrom) * 38f) * 0.03f * motion * (1f - (t - RiseFrom) / 0.55f) : 0f;
            float shaftVib = t >= ShaftAt && t < PitAt ? Mathf.Sin(t * 28f) * 0.015f * motion : 0f;

            // En el bosque la góndola cruza en diagonal por el cable aéreo (no sube en vertical como un ascensor) y se balancea.
            if (forestMode)
            {
                Vector3 travel = Vector3.Lerp(Vector3.zero, ForestEscapeSet.CableEnd, rise);
                cabin.localPosition = travel + new Vector3(0f, lurch + shaftVib, 0f);
                float wind = Mathf.Clamp01(Mathf.InverseLerp(RiseFrom, RiseFrom + 1.2f, t)) * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(RiseTo - 1.2f, DoorsOpenFrom, t)));
                float slamSway = 0f;
                foreach (float b in Bangs)
                    if (t >= b) slamSway += Mathf.Sin((t - b) * 6.5f) * Mathf.Exp(-(t - b) * 1.4f) * 2.4f;
                float roll = (Mathf.Sin(t * 1.55f) * 3.0f * wind + slamSway * 0.8f) * motion;
                float pitch = (Mathf.Cos(t * 1.2f) * 1.6f * wind + slamSway) * motion;
                cabin.localRotation = Quaternion.Euler(pitch, 0f, roll);
            }
            else
            {
                cabin.localPosition = new Vector3(0f, rise * shaftHeight + lurch + shaftVib, 0f);
                cabin.localRotation = Quaternion.identity;
            }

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

            // Luz de cabina: falla con golpes y arranque, suave si ReduceFlicker.
            if (cabinLight != null)
            {
                bool unsteady = jolt > 0.18f || (t > RiseFrom && t < RiseFrom + 0.65f);
                float flicker = !unsteady
                    ? 1f
                    : AccessibilityPreferences.ReduceFlicker
                        ? Mathf.Lerp(0.55f, 1f, 0.5f + 0.5f * Mathf.Sin(t * 2.2f))
                        : (Mathf.PerlinNoise(t * 28f, 0.3f) > 0.42f ? 1f : 0.18f);
                cabinLight.intensity = lightFull * flicker;
            }

            // Criatura en el rellano (corre, mete garra por la rendija, golpe) y en el foso (mira hacia arriba).
            AnimateLunger(t);
            AnimateWatcher(t);

            // Personajes (respiran, se sobresaltan, se miran dentro; salen andando a la lluvia fuera).
            AnimateActors(t, jolt);

            // Remate final: en el bosque se enciende la baliza de la cresta y los ojos entre los pinos (sin ventana roja ni silueta plana).
            if (forestMode)
            {
                forestSet?.Animate(t, FinaleWindowAt);
                if (finaleWindowPane != null) finaleWindowPane.enabled = false;
                if (finaleWindowLight != null) finaleWindowLight.enabled = false;
                if (finaleSilhouette != null) finaleSilhouette.gameObject.SetActive(false);
            }
            else
            {
                bool finaleRed = t >= FinaleWindowAt;
                float redAlpha = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(FinaleWindowAt, FinaleWindowAt + 0.65f, t));
                if (finaleWindowPane != null) finaleWindowPane.enabled = finaleRed;
                if (finaleWindowLight != null)
                {
                    finaleWindowLight.enabled = finaleRed;
                    float pulse = AccessibilityPreferences.ReduceFlicker ? 1f : (0.92f + 0.08f * Mathf.Sin(t * 3.5f));
                    finaleWindowLight.intensity = finaleLightFull * redAlpha * pulse;
                }
                if (finaleSilhouette != null)
                {
                    finaleSilhouette.gameObject.SetActive(finaleRed);
                    if (finaleRed)
                    {
                        float slide = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(FinaleWindowAt + 0.25f, FinaleWindowAt + 2.3f, t));
                        finaleSilhouette.localPosition = finaleSilBase + new Vector3(Mathf.Lerp(-0.18f, 0.52f, slide), 0f, 0f);
                    }
                }
            }

            if (rain != null)
            {
                Vector3 rOrigin = forestMode ? cabin.localPosition + new Vector3(0f, 2f, -4f) : rainBase;
                rain.localPosition = rOrigin + Vector3.down * Mathf.Repeat(t * 11f, rainSpan);
            }

            // ---- Planos de cámara ----
            Vector3 pos, look, up = Vector3.up;
            float fov;
            float shake = 0f;
            if (forestMode)
            {
                ApplyForestCamera(t, jolt, motion, out pos, out look, out fov, out shake);
            }
            else if (t < CabinAt)
            {
                // 1. Escáner con el vial.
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
            else if (SeenFromInside(t))
            {
                // 2 bis. Un instante por los ojos de quien va delante: la mano entra por la rendija y las hojas la echan.
                float hand = lungerFigure != null ? Mathf.Clamp(lungerFigure.ShoulderHeight, 0.55f, 1.55f) : 1.3f, u = Mathf.InverseLerp(ClawFrom, ClawTo, t);
                pos = new Vector3(0.10f, Mathf.Lerp(1.5f, hand + 0.12f, 0.5f), Mathf.Lerp(1.02f, 1.22f, u));
                look = new Vector3(-0.01f, hand + 0.06f, 0f);
                fov = 58f;
                shake = 0.7f;
            }
            else if (t < InsideAt)
            {
                // 2. Rellano cerrado (sin vacío azul): puertas cerrándose, criatura corriendo, garra en la rendija y golpe.
                float u = Mathf.InverseLerp(CabinAt, InsideAt, t);
                pos = Vector3.Lerp(new Vector3(1.15f, 1.52f, -4.5f), new Vector3(0.62f, 1.42f, -3.15f), Mathf.SmoothStep(0f, 1f, u));
                look = new Vector3(-0.05f, 1.22f, 0.4f);
                fov = 52f;
                shake = t > Bangs[0] ? Mathf.Exp(-(t - Bangs[0]) * 6f) : 0f;
            }
            else if (t < ShaftAt)
            {
                // 3. Dentro de la cabina: golpes abollan las puertas, personajes reaccionan y se miran, cabina arranca.
                pos = new Vector3(1.22f, 1.88f, 2.48f) + cabin.localPosition;
                look = new Vector3(-0.18f, 1.22f, 0.15f) + cabin.localPosition;
                fov = 62f;
                shake = jolt * 1.15f + (t > RiseFrom ? 0.25f : 0f);
            }
            else if (t < PitAt)
            {
                // 4. Subida por el hueco: acompaña a la cabina desde arriba-delante para ver lámparas y cables pasar rápido.
                float cy = cabin.localPosition.y;
                pos = new Vector3(0.75f, cy + 5.6f, 0.72f);
                look = new Vector3(-0.15f, cy + 1.8f, 1.95f);
                fov = 68f;
                shake = 0.28f;
            }
            else if (t < SurfaceAt)
            {
                // 5. Desde un rincón del foso: la criatura de cuerpo entero y, siguiendo su mirada, la cabina que se aleja.
                float u = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(PitAt + 1.35f, PitAt + 2.65f, t));
                if (motion < 0.5f) u = t < PitAt + 1.9f ? 0f : 1f; // sin barrido: corte
                bool low = activeCreatureIndex == 3;
                pos = new Vector3(1.62f, -1.12f, 2.62f);
                Vector3 body = new Vector3(-0.55f, low ? -0.85f : -0.30f, 0.45f) - pos, above = new Vector3(0.15f, cabin.localPosition.y, 1.25f) - pos;
                look = pos + Vector3.Slerp(body.normalized, above.normalized, u * 0.93f);
                fov = Mathf.Lerp(low ? 52f : 64f, 58f, u);
            }
            else if (t < FinaleAt)
            {
                // 6. Fuera bajo la lluvia: puertas abren, silencio y el grupo sale andando.
                float u = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(SurfaceAt, FinaleAt, t));
                pos = Vector3.Lerp(new Vector3(1.9f, shaftHeight + 1.40f, -6.6f), new Vector3(2.5f, shaftHeight + 1.55f, -8.6f), u);
                look = Vector3.Lerp(new Vector3(0f, shaftHeight + 1.35f, 0.6f), new Vector3(0f, shaftHeight + 1.25f, -3.2f), Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(WalkOutFrom, FinaleAt, t)));
                fov = 42f;
            }
            else
            {
                // 7. Remate: edificio desde lejos bajo la lluvia; se enciende luz roja en la ventana y algo se mueve detrás.
                float u = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(FinaleAt, 34f, t));
                pos = Vector3.Lerp(new Vector3(4.2f, shaftHeight + 2.6f, -17.5f), new Vector3(3.6f, shaftHeight + 3.2f, -15.6f), u);
                look = new Vector3(1.5f, shaftHeight + Mathf.Lerp(3.9f, 4.7f, u), -0.2f);
                fov = Mathf.Lerp(42f, 34f, u);
            }

            pos = root.TransformPoint(pos);
            look = root.TransformPoint(look);
            var rot = Quaternion.LookRotation(look - pos, root.TransformDirection(up));
            float effectiveShake = shake * motion;
            if (effectiveShake > 0f)
                rot *= Quaternion.Euler((Mathf.PerlinNoise(t * 25f, 1f) - 0.5f) * 3f * effectiveShake, (Mathf.PerlinNoise(1f, t * 25f) - 0.5f) * 3f * effectiveShake, 0f);
            cam.transform.SetPositionAndRotation(pos, rot);
            cam.fieldOfView = fov;
        }

        private static bool SeenFromInside(float t) => t >= ClawFrom - 0.12f && t < ClawTo + 0.03f;

        /// <summary>Planos exclusivos del bosque: andén de madera, góndola diagonal sobre el valle de pinos, carretera con camioneta y criatura saliendo de la espesura.</summary>
        private void ApplyForestCamera(float t, float jolt, float motion, out Vector3 pos, out Vector3 look, out float fov, out float shake)
        {
            shake = 0f;
            Vector3 cab = cabin.localPosition;
            Vector3 summit = ForestEscapeSet.CableEnd;
            if (t < CabinAt)
            {
                // 1. Grúa exterior entre los pinos mojados mostrando la góndola colgada del cable diagonal.
                float u = Mathf.SmoothStep(0f, 1f, t / CabinAt);
                pos = Vector3.Lerp(new Vector3(-5.2f, 1.2f, -6.5f), new Vector3(-3.2f, 3.3f, -4.8f), u);
                look = Vector3.Lerp(new Vector3(0.4f, 1.8f, 1.4f), new Vector3(2.2f, 2.7f, 2.4f), u);
                fov = 48f;
            }
            else if (SeenFromInside(t))
            {
                // 2 bis. Desde dentro de la góndola cuando la criatura mete la garra por la rendija.
                float hand = lungerFigure != null ? Mathf.Clamp(lungerFigure.ShoulderHeight, 0.55f, 1.55f) : 1.3f, u = Mathf.InverseLerp(ClawFrom, ClawTo, t);
                pos = new Vector3(-0.10f, Mathf.Lerp(1.5f, hand + 0.12f, 0.5f), Mathf.Lerp(1.02f, 1.22f, u));
                look = new Vector3(0.01f, hand + 0.06f, 0f);
                fov = 58f;
                shake = 0.7f;
            }
            else if (t < InsideAt)
            {
                // 2. Andén de madera abierto a la lluvia: puertas de góndola cerrando y criatura embistiendo.
                float u = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(CabinAt, InsideAt, t));
                pos = Vector3.Lerp(new Vector3(-2.1f, 1.15f, -5.0f), new Vector3(-1.05f, 1.30f, -3.15f), u);
                look = new Vector3(0.05f, 1.28f, 0.45f);
                fov = 54f;
                shake = t > Bangs[0] ? Mathf.Exp(-(t - Bangs[0]) * 6f) : 0f;
            }
            else if (t < ShaftAt)
            {
                // 3. Dentro de la góndola panorámica: se ven los pinos fuera por las ventanas mientras arranca en diagonal.
                pos = cab + new Vector3(-1.18f, 1.55f, 2.42f);
                look = cab + new Vector3(0.16f, 1.26f, 0.12f);
                fov = 64f;
                shake = jolt * 1.15f + (t > RiseFrom ? 0.30f : 0f);
            }
            else if (t < PitAt)
            {
                // 4. Vuelo aéreo lateral acompañando la góndola mientras cruza en diagonal sobre las copas de los pinos.
                float u = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(ShaftAt, PitAt, t));
                pos = cab + Vector3.Lerp(new Vector3(-5.8f, 1.8f, -4.2f), new Vector3(-7.4f, 2.8f, -6.0f), u);
                look = cab + new Vector3(0.4f, 1.6f, 1.4f);
                fov = 50f;
                shake = 0.14f;
            }
            else if (t < SurfaceAt)
            {
                // 5. Desde el suelo del valle entre los pinos: la criatura real levanta la mirada siguiendo la góndola en el cielo.
                float u = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(PitAt + 1.15f, PitAt + 2.65f, t));
                if (motion < 0.5f) u = t < PitAt + 1.9f ? 0f : 1f;
                bool low = activeCreatureIndex == 3;
                Vector3 w = ForestEscapeSet.ValleyWatcherPos;
                pos = w + new Vector3(-2.6f, 1.15f, -2.9f);
                Vector3 body = w + new Vector3(0f, low ? 0.55f : 1.35f, 0f) - pos;
                Vector3 above = cab + new Vector3(0f, 1.4f, 1.4f) - pos;
                look = pos + Vector3.Slerp(body.normalized, above.normalized, u * 0.94f);
                fov = Mathf.Lerp(54f, 48f, u);
            }
            else if (t < FinaleAt)
            {
                // 6. Cresta superior y carretera mojada: los supervivientes bajan del teleférico hacia los faros de la camioneta.
                float u = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(SurfaceAt, FinaleAt, t));
                pos = summit + Vector3.Lerp(new Vector3(-3.8f, 1.35f, -6.6f), new Vector3(-5.0f, 1.55f, -9.8f), u);
                look = summit + Vector3.Lerp(new Vector3(0f, 1.35f, 0.2f), new Vector3(-0.6f, 1.22f, -4.4f), Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(WalkOutFrom, FinaleAt, t)));
                fov = 44f;
            }
            else
            {
                // 7. Remate del bosque (sin ventana roja ni silueta): desde la carretera mirando atrás hacia la estación vacía y los pinos,
                // donde la criatura real sale lentamente de las sombras bajo la baliza roja y ojos brillan en la espesura.
                float u = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(FinaleAt, 34f, t));
                pos = summit + Vector3.Lerp(new Vector3(-4.2f, 1.85f, -12.8f), new Vector3(-2.6f, 2.05f, -10.8f), u);
                look = summit + Vector3.Lerp(new Vector3(1.4f, 1.75f, -2.5f), new Vector3(2.4f, 1.65f, -3.2f), u);
                fov = Mathf.Lerp(46f, 36f, u);
            }
        }

        /// <summary>A qué distancia de las puertas se planta cada una (orden de MatchSetup.Creatures): unas llevan la cabeza muy por delante.</summary>
        private static readonly float[] StandOff = { 1.12f, 0.85f, 0.80f, 1.15f, 0.95f, 0.95f, 1.05f };

        /// <summary>Corre hacia las puertas, mete el brazo por la rendija, las hojas se lo sacan y las golpea con las dos manos.</summary>
        private void AnimateLunger(float t)
        {
            if (activeLunger == null) return;
            bool show = t >= LungeFrom && t < InsideAt;
            if (activeLunger.gameObject.activeSelf != show) activeLunger.gameObject.SetActive(show);
            if (!show) return;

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

        /// <summary>Entera en el foso (laboratorio) o entre los pinos del valle y luego en la cresta final (bosque).</summary>
        private void AnimateWatcher(float t)
        {
            if (activeWatcher == null) return;
            if (forestMode)
            {
                bool inValley = t >= PitAt && t < SurfaceAt;
                bool onRidge = t >= FinaleWindowAt;
                bool show = inValley || onRidge;
                if (activeWatcher.gameObject.activeSelf != show) activeWatcher.gameObject.SetActive(show);
                if (!show) return;
                if (inValley)
                {
                    Vector3 aim = cabin.localPosition + new Vector3(0f, 1.2f, 1.4f);
                    Vector3 flat = new Vector3(aim.x - ForestEscapeSet.ValleyWatcherPos.x, 0f, aim.z - ForestEscapeSet.ValleyWatcherPos.z);
                    activeWatcher.SetLocalPositionAndRotation(ForestEscapeSet.ValleyWatcherPos,
                        flat.sqrMagnitude > 0.01f ? Quaternion.LookRotation(flat) : Quaternion.identity);
                    watcherFigure?.Show(EscapeAct.Watch, cabin.position + set.transform.TransformVector(new Vector3(0f, 0.8f, 1.4f)), default, default);
                }
                else
                {
                    float step = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(FinaleWindowAt, FinaleWindowAt + 2.4f, t));
                    Vector3 at = Vector3.Lerp(ForestEscapeSet.RidgeWatcherStart, ForestEscapeSet.RidgeWatcherEnd, step);
                    Vector3 lookAt = ForestEscapeSet.CableEnd + new Vector3(-3.2f, 1.6f, -11.5f);
                    Vector3 flat = new Vector3(lookAt.x - at.x, 0f, lookAt.z - at.z);
                    activeWatcher.SetLocalPositionAndRotation(at, flat.sqrMagnitude > 0.01f ? Quaternion.LookRotation(flat) : Quaternion.Euler(0f, 200f, 0f));
                    watcherFigure?.Show(step < 0.85f ? EscapeAct.Run : EscapeAct.Watch, set.transform.TransformPoint(lookAt), default, default);
                }
                return;
            }
            bool labShow = t >= PitAt && t < SurfaceAt;
            if (activeWatcher.gameObject.activeSelf != labShow) activeWatcher.gameObject.SetActive(labShow);
            if (labShow) watcherFigure?.Show(EscapeAct.Watch, cabin.position + set.transform.TransformVector(new Vector3(0f, 0f, 1.4f)), default, default);
        }

        /// <summary>Sitio final de cada uno en el muelle (x, z), por orden de salida: delante el herido y quien lo sostiene.</summary>
        private static readonly Vector2[] Dock = { new(0.10f, -4.0f), new(-0.42f, -4.05f), new(1.35f, -4.5f), new(0.75f, -2.7f), new(-1.55f, -3.2f), new(1.75f, -2.9f) };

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
                bool visible = !SeenFromInside(t) && !(forestMode && t >= FinaleAt);
                if (a.Root.gameObject.activeSelf != visible) a.Root.gameObject.SetActive(visible);
                a.Root.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
                if (t < WalkOutFrom)
                {
                    a.Stand(t, jolt, pair ? Mathf.Sin(t * 0.85f + i * 1.37f) * 34f : Mathf.Sin(t * 0.6f) * 9f);
                    continue;
                }

                Vector3 slot = a.Slot.localPosition;
                Vector2 end = Dock[Mathf.Min(i, Dock.Length - 1)];
                if (missing && pair) end.x += i < 2 ? -0.55f : 0.35f; // el sitio de quien falta
                bool backRow = slot.z > 1.3f, solo = actors.Count == 1;
                float from = WalkOutFrom + (backRow ? 1.05f : 0f) + (i > 1 ? 0.10f * i : 0f), until = solo ? WalkOutTo - 1.7f : WalkOutTo;
                float walkedOut = slot.z - end.y, u = Mathf.InverseLerp(from, until, t);
                float z = slot.z - walkedOut * u;
                // Por la puerta van algo más juntos; una vez fuera, cada uno a su sitio.
                float x = z > -0.4f ? Mathf.Lerp(slot.x, slot.x * 0.74f, Mathf.InverseLerp(slot.z, -0.1f, z)) : Mathf.Lerp(slot.x * 0.74f, end.x, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-0.4f, end.y, z)));
                float moving = Mathf.Clamp01((t - from) * 4f) * Mathf.Clamp01((until - t) * 3f + (u < 1f ? 0.15f : 0f)), limp = pair && i == 0 ? 1f : 0f;
                float turn = solo ? Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(until + 0.15f, until + 1.1f, t)) : 0f;
                bool looksBack = missing && pair && i == actors.Count - 1;
                float head = solo ? 48f * turn : looksBack ? 62f * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(WalkOutTo - 1.8f, WalkOutTo - 0.8f, t)) : 0f;
                a.Root.SetPositionAndRotation(cabin.TransformPoint(new Vector3(x, 0f, z)), cabin.rotation * Quaternion.Euler(0f, 180f + 100f * turn, 0f));
                a.Walk(t, walkedOut * u, moving, limp, head);
            }
            if (!pair || t < WalkOutFrom || actors[0].Root == null || actors[1].Root == null) return;
            // El brazo derecho del herido por los hombros del otro, que lo agarra por la cintura.
            float close = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.95f, 0.62f, Vector3.Distance(actors[0].Root.position, actors[1].Root.position)));
            actors[0].Hold(1, actors[1].Shoulder(1) + Vector3.up * 0.09f, close);
            actors[1].Hold(0, Vector3.Lerp(actors[0].Root.position + Vector3.up * 1.02f, actors[0].Chest, 0.2f) - actors[1].Root.forward * 0.14f, close);
        }

        private static Transform ScannerAnchor()
        {
            foreach (var p in FindObjectsByType<NetworkScanner>(FindObjectsInactive.Exclude)) return p.transform;
            return null;
        }
    }
}
