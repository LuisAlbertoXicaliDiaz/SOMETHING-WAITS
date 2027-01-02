using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.Rendering;

namespace SomethingWaits.World
{
    /// <summary>Lo que un jugador lleva en la mano y también debe verse en la cinemática (su linterna).</summary>
    public interface ICarriedInFilm
    {
        bool IsCarried(Renderer r);

        /// <summary>La misma linterna, para ponérsela a los actores de la película.</summary>
        FilmTorchParts Torch { get; }
    }

    /// <summary>
    /// Cámara local de la cinemática de inicio: cine de principio a fin, sin cámaras de seguridad (usuario, 2026-12-26). Los planos van
    /// guiados por <see cref="IntroSequence.Elapsed"/> para que todos los jugadores vean lo mismo a la vez; después se corta a primera persona.
    /// No añade AudioListener. Mientras dura, la cámara del jugador no dibuja (<see cref="FilmScreen"/>); su brazo y su linterna no salen.
    /// Al terminar o omitir, se desactiva al instante devolviendo el control limpio a PlayerCameraRig. Bandas y fundidos los dibuja IntroHud.
    /// </summary>
    [DefaultExecutionOrder(95)]
    public sealed partial class IntroCamera : MonoBehaviour
    {
        public readonly struct Shot
        {
            public readonly string Name;
            public readonly float Start, End, Fov;
            public readonly Vector3 FromPos, ToPos, FromLook, ToLook;
            /// <summary>Punto por el que se curva el recorrido y niebla propia del plano (0 = la del mapa).</summary>
            public readonly Vector3 Through;
            public readonly float Fog;
            public Shot(string name, float start, float end, Vector3 fromPos, Vector3 through, Vector3 toPos, Vector3 fromLook, Vector3 toLook, float fov, float fog)
            {
                Name = name; Start = start; End = end; Fov = fov; Fog = fog;
                FromPos = fromPos; Through = through; ToPos = toPos; FromLook = fromLook; ToLook = toLook;
            }
            /// <summary>Dónde está la cámara a esa altura del plano (0–1): una curva suave.</summary>
            public Vector3 At(float u) => Vector3.Lerp(Vector3.Lerp(FromPos, Through, u), Vector3.Lerp(Through, ToPos, u), u);
        }

        public static Shot[] Shots => MatchMaps.InForest ? forestShots : labShots;

        /// <summary>Cuándo empieza el último plano en cada mapa.</summary>
        private const float LabRun = 42.8f, ForestRun = 55.9f;

        /// <summary>El patio de la superficie, en el decorado de la cinemática final (PrototypeAssetBuilder.Escape.cs).</summary>
        private static readonly Vector3 Yard = new(300f, 30f, 0f);

        /// <summary>
        /// El laboratorio, unos 47 s (usuario, 2027-01-01: «no parece un laboratorio secreto, parece una bodega»): un cartel de estación meteorológica en una
        /// valla, el portón blindado en la montaña al que llega el grupo bajo la lluvia, tres caras con lo que trae cada uno, la habitación sin puerta, el
        /// ascensor que cuenta a un pasajero que no está, el control vacío, el tubo roto de Criogenia, el grupo ante la compuerta y el pasillo central, donde
        /// se lanza hacia la cámara y corta a negro. Las escenas, en IntroCamera.Scenes.cs.
        /// </summary>
        private static readonly Shot[] labShots =
        {
            new("valla",      0.0f,  4.4f,  Yard + new Vector3(3.3f, 1.35f, -20.6f), Yard + new Vector3(3.5f, 1.45f, -20.1f), Yard + new Vector3(3.5f, 1.58f, -19.4f), Yard + new Vector3(4.7f, 1.62f, -17.05f), Yard + new Vector3(3.3f, 1.95f, -17.05f), 40f, 0.016f),
            new("superficie", 4.4f,  10.6f, Yard + new Vector3(-9.9f, 4.4f, -16.3f), Yard + new Vector3(-9.4f, 3.8f, -15.6f), Yard + new Vector3(-8.7f, 3.3f, -14.8f), Yard + new Vector3(0.6f, 2.0f, 2f), Yard + new Vector3(0.9f, 2.7f, 6f), 48f, 0.014f),
            new("caras_1",    10.6f, 14.0f,  Yard + new Vector3(0.4f, 1.6f, -1.2f), Yard + new Vector3(0.4f, 1.6f, -1.2f), Yard + new Vector3(0.4f, 1.6f, -1.2f), Yard + new Vector3(0f, 1.6f, -2.5f), Yard + new Vector3(0f, 1.6f, -2.5f), 34f, 0.013f),
            new("caras_2",    14.0f, 17.4f, Yard + new Vector3(0.4f, 1.6f, -1.2f), Yard + new Vector3(0.4f, 1.6f, -1.2f), Yard + new Vector3(0.4f, 1.6f, -1.2f), Yard + new Vector3(0f, 1.6f, -2.5f), Yard + new Vector3(0f, 1.6f, -2.5f), 34f, 0.013f),
            new("caras_3",    17.4f, 20.8f, Yard + new Vector3(0.4f, 1.6f, -1.2f), Yard + new Vector3(0.4f, 1.6f, -1.2f), Yard + new Vector3(0.4f, 1.6f, -1.2f), Yard + new Vector3(0f, 1.6f, -2.5f), Yard + new Vector3(0f, 1.6f, -2.5f), 34f, 0.013f),
            new("habitacion", 20.8f, 26.6f, RoomAt + new Vector3(2.3f, 1.7f, -1.7f), RoomAt + new Vector3(1.5f, 1.5f, -1.3f), RoomAt + new Vector3(0.6f, 1.2f, -0.9f), RoomAt, RoomAt, 42f, 0.02f),
            new("ascensor",   26.6f, 30.8f, new Vector3(11.0f, 0.55f, 19.0f), new Vector3(11.0f, 1.0f, 20.9f), new Vector3(11.0f, 1.75f, 22.6f), new Vector3(11.0f, 1.55f, 26f), new Vector3(10.1f, 1.86f, 26f), 46f, 0.026f),
            new("seguridad",  30.8f, 35.0f, new Vector3(5.2f, 1.28f, -17.2f), new Vector3(3.6f, 1.22f, -16.7f), new Vector3(1.9f, 1.2f, -16.9f), new Vector3(-0.6f, 0.95f, -19.8f), new Vector3(-3.6f, 0.95f, -19.4f), 44f, 0.03f),
            new("criogenia",  35.0f, 38.2f, new Vector3(-13.4f, 1.34f, 23.0f), new Vector3(-14.4f, 1.3f, 21.6f), new Vector3(-16.0f, 1.22f, 20.3f), new Vector3(-18.9f, 1.25f, 17.6f), new Vector3(-18.95f, 1.2f, 18.9f), 46f, 0.03f),
            new("grupo",      38.2f, LabRun, new Vector3(-1.7f, 1.35f, -24.7f), new Vector3(-1.5f, 1.35f, -25f), new Vector3(-1.3f, 1.35f, -25.3f), new Vector3(0f, 1.3f, -28.8f), new Vector3(0f, 1.3f, -28.8f), 42f, 0.02f), // la cámara busca las caras: ver GroupPose
            new("avance",     LabRun, LabRun + 4.7f, new Vector3(-0.35f, 1.0f, -8.2f), new Vector3(-0.3f, 1.02f, -6.8f), new Vector3(-0.2f, 1.08f, -5.4f), new Vector3(0.1f, 1.15f, 6f), new Vector3(0f, 1.2f, 6f), 48f, 0.03f),
        };

        /// <summary>
        /// El bosque (usuario, 2026-12-24: «mucho más enfocada al bosque, no estilo cámaras»). Abre con un recuerdo de Vanesa (usuario, 2027-01-01: «debería
        /// sentirse como un flashback de Vanesa adulta y una transición de hace años»): hoy, sola en la torre, vuelve a ver el humo; los años corren hacia atrás
        /// y en el mismo sitio y con el mismo encuadre está ella con ocho, al lado de su abuelo; y vuelta a hoy. Después, todo en plano de cine: la carretera a
        /// ras de suelo con la camioneta recién llegada (usuario, 2026-12-26), las caras, la hoguera encendida sin nadie, las cabañas espiadas desde los
        /// árboles, el grupo ante la verja visto desde lejos y la carretera, donde algo la cruza.
        /// </summary>
        private static readonly Shot[] forestShots =
        {
            new("recuerdo_hoy",      0.0f,  5.6f,  Lookout, Lookout, Lookout, Lookout, Lookout, 46f, 0.014f),
            new("recuerdo_hoy_cara", 5.6f,  10.2f, Lookout, Lookout, Lookout, Lookout, Lookout, 36f, 0.014f),
            new("recuerdo",          10.2f, 15.8f, Lookout, Lookout, Lookout, Lookout, Lookout, 46f, 0.014f),
            new("recuerdo_cara",     15.8f, 25.2f, Lookout, Lookout, Lookout, Lookout, Lookout, 36f, 0.014f),
            new("recuerdo_vuelta",   25.2f, 29.8f, Lookout, Lookout, Lookout, Lookout, Lookout, 36f, 0.014f),
            new("carretera", 29.8f, 33.8f, new Vector3(1.9f, 0.62f, -57.2f), new Vector3(1.7f, 0.8f, -54.2f), new Vector3(1.0f, 1.05f, -51.6f), new Vector3(-1.5f, 1.9f, -41f), new Vector3(-1.9f, 1.6f, -41f), 44f, 0.042f),
            new("caras_1", 33.8f, 37.1f, RoadStand, RoadStand, RoadStand, RoadStand, RoadStand, 34f, 0.026f),
            new("caras_2", 37.1f, 40.4f, RoadStand, RoadStand, RoadStand, RoadStand, RoadStand, 34f, 0.026f),
            new("caras_3", 40.4f, 43.7f, RoadStand, RoadStand, RoadStand, RoadStand, RoadStand, 34f, 0.026f),
            new("hoguera",  43.7f, 47.2f, new Vector3(-13.2f, 0.75f, -22.2f), new Vector3(-16.4f, 0.85f, -23.0f), new Vector3(-20.6f, 1.0f, -25.2f), new Vector3(-24f, 0.75f, -27f), new Vector3(-24f, 0.65f, -27f), 46f, 0.024f),
            new("cabanas",  47.2f, 49.9f, new Vector3(-20.6f, 1.5f, 12.4f), new Vector3(-21.3f, 1.5f, 11.8f), new Vector3(-22.0f, 1.5f, 11.0f), new Vector3(-34.0f, 1.6f, 8.6f), new Vector3(-33.0f, 1.5f, 8.2f), 44f, 0.024f),
            new("grupo",    49.9f, ForestRun, new Vector3(4.6f, 1.5f, -50.5f), new Vector3(3.2f, 1.6f, -48.6f), new Vector3(1.9f, 1.7f, -46.0f), new Vector3(-0.2f, 1.3f, -36.5f), new Vector3(0.0f, 1.25f, -36.0f), 48f, 0.022f),
            new("avance",   ForestRun, ForestRun + 5.4f, new Vector3(1.7f, 1.5f, -31.0f), new Vector3(2.1f, 1.5f, -27.4f), new Vector3(1.7f, 1.5f, -24.2f), new Vector3(1.1f, 1.3f, -14f), new Vector3(0.9f, 1.3f, -12f), 50f, 0.024f),
        };

        /// <summary>
        /// La criatura en el último plano. Laboratorio: las luces fallan y, al volver, está al fondo; se queda quieta, se lanza y otro apagón corta
        /// a negro con ella encima. Nunca cruza puertas. Las patas las mueve su animación según la velocidad.
        /// </summary>
        /// En el bosque no hay apagón: cruza la carretera de un lado a otro, se para en medio, mira y desaparece entre los pinos.
        public static float GlimpseFrom => MatchMaps.InForest ? ForestRun + 1.1f : LabRun + 0.55f;
        public static float GlimpseStop => MatchMaps.InForest ? ForestRun + 3.0f : LabRun + 1.05f;
        public static float GlimpseBolt => MatchMaps.InForest ? ForestRun + 3.8f : LabRun + 1.45f;
        public static float GlimpseTo => MatchMaps.InForest ? ForestRun + 4.6f : LabRun + 2.45f;
        /// <summary>El primer objetivo, en pantalla: en el laboratorio, ya a negro.</summary>
        public static float ObjectiveAt => MatchMaps.InForest ? ForestRun + 2.7f : LabRun + 2.5f;
        public static Vector3 GlimpseStart => MatchMaps.InForest ? new(6.6f, 0f, -15.2f) : new(0.35f, 0f, 4.4f);
        public static Vector3 GlimpseHalt => MatchMaps.InForest ? new(1.3f, 0f, -15.8f) : new(0.05f, 0f, 3.2f);
        public static Vector3 GlimpseEnd => MatchMaps.InForest ? new(-5.6f, 0f, -17.0f) : new(-0.2f, 0f, -5.75f);

        // Solo se la ve en el último plano: en Criogenia salía de la nada (usuario, 2026-12-26) y basta con el tubo vacío.
        private static bool GlimpseVisible(float t) => t >= GlimpseFrom && t < GlimpseTo;

        /// <summary>En el plano del grupo las linternas van encendidas, estén como estén en la partida.</summary>
        public static bool TorchesLit => IntroSequence.IsPlaying && IntroSequence.Instance != null && Shots[ShotAt(PreviewTime ?? IntroSequence.Instance.Elapsed)].Name == "grupo";

        /// <summary>Dónde está y hacia dónde mira la criatura en ese instante de la cinemática.</summary>
        public static (Vector3 position, Quaternion rotation) GlimpsePose(float elapsed)
        {
            var toward = Quaternion.LookRotation(Vector3.back);
            if (MatchMaps.InForest) return CrossingPose(elapsed);
            if (elapsed < GlimpseStop) // un par de pasos lentos hacia la cámara
                return (Vector3.Lerp(GlimpseStart, GlimpseHalt, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(GlimpseFrom, GlimpseStop, elapsed))), toward);
            if (elapsed < GlimpseBolt) return (GlimpseHalt, toward); // quieta, mirando
            float b = Mathf.InverseLerp(GlimpseBolt, GlimpseTo, elapsed);
            return (Vector3.Lerp(GlimpseHalt, GlimpseEnd, b * b * (1.5f - 0.5f * b)), Quaternion.LookRotation((GlimpseEnd - GlimpseHalt).normalized));
        }

        private static (Vector3, Quaternion) CrossingPose(float t)
        {
            var across = Quaternion.LookRotation(GlimpseHalt - GlimpseStart);
            var face = Quaternion.LookRotation(new Vector3(0.05f, 0f, -1f));
            var away = Quaternion.LookRotation(GlimpseEnd - GlimpseHalt);
            if (t < GlimpseStop) return (Vector3.Lerp(GlimpseStart, GlimpseHalt, Mathf.Sin(Mathf.InverseLerp(GlimpseFrom, GlimpseStop, t) * Mathf.PI * 0.5f)), across);
            if (t < GlimpseBolt) return (GlimpseHalt, Quaternion.Slerp(across, face, Mathf.SmoothStep(0f, 1f, (t - GlimpseStop) / 0.35f)));
            float b = Mathf.InverseLerp(GlimpseBolt, GlimpseTo, t);
            return (Vector3.Lerp(GlimpseHalt, GlimpseEnd, b * b * (1.5f - 0.5f * b)), Quaternion.Slerp(face, away, b * 4f));
        }

        /// <summary>Negro del apagón (0–1): las luces fallan justo antes de que aparezca y se cortan del todo cuando llega.</summary>
        public static float Blackout(float elapsed) => MatchMaps.InForest ? 0f : elapsed >= GlimpseTo ? 1f : Mathf.Max(Flicker(elapsed, GlimpseFrom), 1f - Mathf.Clamp01((GlimpseTo - elapsed) / 0.05f));

        private static float Flicker(float t, float at)
        {
            if (t < at - 0.2f || t > at + 0.14f) return 0f;
            if (AccessibilityPreferences.ReduceFlicker)
                return Mathf.SmoothStep(0f, 1f, Mathf.Sin(Mathf.InverseLerp(at - 0.2f, at + 0.14f, t) * Mathf.PI));
            if (t > at - 0.1f && t < at - 0.06f) return 0.35f; // un destello a medias
            return 1f;
        }

        /// <summary>Toma que corresponde a <paramref name="elapsed"/>.</summary>
        public static int ShotAt(float elapsed)
        {
            for (int i = 0; i < Shots.Length; i++) if (elapsed < Shots[i].End) return i;
            return Shots.Length - 1;
        }

        public static Shot ShotNamed(string name)
        {
            foreach (var s in Shots) if (s.Name == name) return s;
            return Shots[0];
        }

        [Tooltip("Lo que cruza el pasillo al final (copia quieta del modelo de la criatura; inactiva fuera de ese instante).")]
        [SerializeField] private Transform glimpse;
        [Header("Laboratorio: el plano de la superficie")]
        [Tooltip("Decorado de la cinemática final, donde está el patio.")]
        [SerializeField] private GameObject yard;
        [Tooltip("Persiana bajada en la salida del ascensor: solo en esta cinemática.")]
        [SerializeField] private GameObject shutter;
        [SerializeField] private Renderer yardRain;
        [Header("Bosque: el plano de la carretera")]
        [SerializeField] private IntroHeadlights headlights;

        /// <summary>Cuándo se apagan los faros de la camioneta, desde que empieza su plano.</summary>
        public const float HeadlightsOff = 3.55f;

        private Camera cam;
        // El cuerpo del jugador local (sobre todo el brazo con linterna pegado a su vista) se oculta a esta cámara:
        // visto desde fuera saldría flotando delante de los planos.
        private readonly List<Renderer> hidden = new();
        private readonly List<Renderer> shown = new();
        private FilmLook film; // solo en el laboratorio: el bosque ya tiene el suyo aprobado
        private readonly List<(Light lamp, float full)> alarms = new(); // las de emergencia bajan: si no, lo tiñen todo de rojo
        private readonly List<Renderer> outlines = new(); // el contorno de los objetos es una ayuda de juego: en cine estorba
        private int groupShot = -1;
        private Vector3 groupEye, groupLook;
        private float mapFog = -1f; // la del mapa, para dejarla como estaba
        public static Camera ActiveCamera { get; private set; }
        public static bool IsActive => ActiveCamera != null && ActiveCamera.enabled;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => ActiveCamera = null;

        private void Awake()
        {
            var go = new GameObject("IntroCamera");
            go.transform.SetParent(transform, false);
            cam = go.AddComponent<Camera>();
            cam.enabled = false;
            cam.depth = 10f;
            cam.nearClipPlane = 0.08f;
            cam.farClipPlane = MatchMaps.InForest ? 260f : 60f; // el cielo y la antena, de lejos
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.005f, 0.006f, 0.008f, 1f);
            if (!MatchMaps.InForest) film = new FilmLook(transform, cam);
        }

        private void OnEnable()
        {
            RenderPipelineManager.beginCameraRendering += BeforeRender;
            RenderPipelineManager.endCameraRendering += AfterRender;
        }

        private void OnDisable()
        {
            RenderPipelineManager.beginCameraRendering -= BeforeRender;
            RenderPipelineManager.endCameraRendering -= AfterRender;
            ShowLocalBody();
            FilmScreen.Release(cam);
            Leave();
        }

        /// <summary>Deja la sala como estaba: niebla, luces de emergencia, patio y sonido.</summary>
        private void Leave()
        {
            RestoreFog();
            foreach (var (lamp, full) in alarms) if (lamp != null) lamp.intensity = full;
            alarms.Clear();
            foreach (var r in outlines) if (r != null) r.enabled = true;
            outlines.Clear();
            groupShot = -1;
            film?.Off();
            Dismiss();
            if (headlights != null) headlights.Set(-1f, cam);
            ShowYard(false);
        }

        private void ShowYard(bool on)
        {
            if (yard == null || shutter == null || yard.activeSelf == on || !on && !shutter.activeSelf) return; // el final también usa el decorado: no se le quita
            shutter.SetActive(on);
            yard.SetActive(on);
        }

        private void RestoreFog()
        {
            if (mapFog < 0f) return;
            RenderSettings.fogDensity = mapFog;
            mapFog = -1f;
        }

        private void OnDestroy()
        {
            FilmScreen.Release(cam);
            if (ActiveCamera == cam) ActiveCamera = null;
        }

        private readonly List<Renderer> own = new(); // los del jugador local, para no pedir memoria en cada fotograma

        private void BeforeRender(ScriptableRenderContext context, Camera rendering)
        {
            if (rendering != cam) return;
            ShowLocalBody();
            var nm = NetworkManager.Singleton;
            var local = nm != null && nm.LocalClient != null ? nm.LocalClient.PlayerObject : null;
            if (local == null) return;
            // Sí sale el propio personaje con su linterna (con el grupo); el brazo de primera persona, nunca.
            var carried = local.GetComponent<ICarriedInFilm>();
            var body = local.transform.Find("Character");
            local.GetComponentsInChildren(true, own);
            foreach (var r in own)
            {
                if (body != null && r.transform.IsChildOf(body))
                {
                    if (!r.enabled && r.gameObject.activeInHierarchy) { r.enabled = true; shown.Add(r); }
                    continue;
                }
                if (carried != null && carried.IsCarried(r)) continue;
                if (!r.enabled || !r.gameObject.activeInHierarchy || r.forceRenderingOff) continue; // ya oculto por otro motivo (escondite): no lo tocamos
                r.forceRenderingOff = true;
                hidden.Add(r);
            }
        }

        private void AfterRender(ScriptableRenderContext context, Camera rendering)
        {
            if (rendering == cam) ShowLocalBody();
        }

        private void ShowLocalBody()
        {
            foreach (var r in hidden) if (r != null) r.forceRenderingOff = false;
            hidden.Clear();
            foreach (var r in shown) if (r != null) r.enabled = false;
            shown.Clear();
        }

        private void LateUpdate()
        {
            if (!IntroSequence.IsPlaying || IntroSequence.Instance == null)
            {
                if (cam.enabled) cam.enabled = false;
                FilmScreen.Release(cam);
                if (ActiveCamera == cam) ActiveCamera = null;
                if (glimpse != null && glimpse.gameObject.activeSelf) glimpse.gameObject.SetActive(false);
                if (dressed) Leave();
                dressed = false;
                return;
            }
            if (!cam.enabled) cam.enabled = true;
            ActiveCamera = cam;
            FilmScreen.Hold(cam);
            float t = PreviewTime ?? IntroSequence.Instance.Elapsed;
            ApplyPose(t, IntroSequence.Instance.Duration);
            if (film == null) return;
            // Fuera, la lluvia; abajo, casi nada; dentro, el zumbido del edificio, que se calla antes del susto.
            string now = Shots[ShotAt(t)].Name;
            if (now is "valla" or "superficie" || now.StartsWith("caras")) film.Bed("bosque_lluvia", 0.5f * Mathf.Clamp01(t / 0.8f));
            else if (now == "habitacion") film.Bed("inquietud_fondo", 0.55f);
            else film.Bed("ambiente_fondo", t < GlimpseFrom - 0.2f ? 0.6f : 0f);
        }

        private bool dressed; // algún plano ha tocado la niebla o las luces: hay que devolverlas

        /// <summary>Solo pruebas: fija el instante de la cinemática en lugar del reloj real.</summary>
        public static float? PreviewTime;

        /// <summary>Coloca la cámara en la toma que corresponde a <paramref name="elapsed"/> (público para pruebas/capturas).</summary>
        public void ApplyPose(float elapsed, float duration)
        {
            dressed = true;
            Shot shot = Shots[ShotAt(elapsed)];
            float u = Mathf.Clamp01((elapsed - shot.Start) / Mathf.Max(0.01f, shot.End - shot.Start));
            Vector3 look = Vector3.Lerp(shot.FromLook, shot.ToLook, Mathf.SmoothStep(0f, 1f, u));
            Vector3 pos = shot.At(u);
            float fov = shot.Fov;
            Hire();
            Stage(shot.Name);
            if (headlights != null) headlights.Set(elapsed >= ShotNamed("carretera").Start ? elapsed - ShotNamed("carretera").Start : -1f, cam);
            if (film != null) DressLab(shot, elapsed, ref pos, ref look, ref fov);
            else if (shot.Name.StartsWith("recuerdo") || shot.Name.StartsWith("caras"))
            {
                FilmedLook();
                if (shot.Name.StartsWith("recuerdo")) Remember(shot, elapsed, ref pos, ref look, ref fov);
                else Faces(shot, elapsed, RoadStand, memory, ref pos, ref look, ref fov);
            }
            else PlainLook();
            if (shot.Fog > 0f)
            {
                if (mapFog < 0f) mapFog = RenderSettings.fogDensity;
                RenderSettings.fogDensity = shot.Fog;
            }
            if (AccessibilityPreferences.MotionScale > 0f)
                pos += new Vector3(Mathf.PerlinNoise(elapsed * 0.7f, 0f) - 0.5f, Mathf.PerlinNoise(0f, elapsed * 0.9f) - 0.5f, 0f) * (0.04f * AccessibilityPreferences.MotionScale); // cámara en mano, apenas
            cam.fieldOfView = fov;
            cam.transform.SetPositionAndRotation(pos, Quaternion.LookRotation((look - pos).normalized, Vector3.up));

            // La criatura asoma al fondo del pasillo, mira y huye.
            if (glimpse != null)
            {
                bool show = GlimpseVisible(elapsed);
                if (glimpse.gameObject.activeSelf != show) glimpse.gameObject.SetActive(show);
                if (show)
                {
                    var (at, facing) = GlimpsePose(elapsed);
                    // Fuera del sendero el suelo no es llano.
                    if (MatchMaps.InForest && Physics.Raycast(at + Vector3.up * 3f, Vector3.down, out var ground, 6f, ~0, QueryTriggerInteraction.Ignore)) at.y = ground.point.y;
                    glimpse.SetPositionAndRotation(at, facing);
                }
            }
        }

        /// <summary>Luz, enfoque y decorado de cada plano del laboratorio.</summary>
        private void DressLab(in Shot shot, float t, ref Vector3 pos, ref Vector3 look, ref float fov)
        {
            bool outside = shot.Name is "valla" or "superficie" || shot.Name.StartsWith("caras");
            var cold = new Color(0.62f, 0.80f, 1f);
            film.Begin();
            ShowYard(outside);
            cam.useOcclusionCulling = !outside && shot.Name != "habitacion"; // no están en la oclusión calculada del laboratorio
            if (alarms.Count == 0)
            {
                foreach (var lamp in FindObjectsByType<Light>(FindObjectsInactive.Include))
                    if (lamp.transform.parent != null && lamp.transform.parent.name.StartsWith("Emergencia_")) alarms.Add((lamp, lamp.intensity));
                foreach (var r in FindObjectsByType<MeshRenderer>())
                    if (r.enabled && r.name == "Contorno") { r.enabled = false; outlines.Add(r); }
            }
            foreach (var (lamp, full) in alarms) if (lamp != null) lamp.intensity = full * (shot.Name == "avance" ? 0.14f : 0.3f);

            float distance = Vector3.Distance(pos, look);
            switch (shot.Name)
            {
                case "valla":
                    FilmLook.Rain(yardRain, 1f, Vector4.zero);
                    film.Key(Yard + new Vector3(12f, 9f, -33f), Yard + new Vector3(4.6f, 1.6f, -17f), cold, 620f, 46f, 42f);
                    film.Night();
                    film.Focus(Mathf.Lerp(Vector3.Distance(pos, Yard + new Vector3(5.2f, 1.6f, -17f)), 26f, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(2.7f, 3.5f, t))), 58f); // del cartel a lo que esconde
                    break;
                case "superficie":
                    FilmLook.Rain(yardRain, 1f, Vector4.zero);
                    film.Key(Yard + new Vector3(19f, 19f, -20f), Yard + new Vector3(-1f, 3f, 5f), cold, 7800f, 70f, 70f); // la luna, de lado: la montaña y el patio tienen que verse
                    film.Night();
                    Arrive(t - shot.Start);
                    break;
                case "caras_1":
                case "caras_2":
                case "caras_3":
                    FilmLook.Rain(yardRain, 1f, Vector4.zero);
                    film.Night();
                    Faces(shot, t, Yard + new Vector3(0f, 0f, -2.55f), film, ref pos, ref look, ref fov);
                    break;
                case "habitacion":
                    BrickRoom(shot, t, ref pos, ref look);
                    break;
                case "seguridad":
                    // La única luz entra desde el fondo y la mesa vacía queda recortada; la lámpara averiada tiembla.
                    film.Key(new Vector3(-5.5f, 2.95f, -15.0f), new Vector3(-1.6f, 0.4f, -19.6f), cold, 90f * Tremble(t), 88f, 16f);
                    film.Fill(new Vector3(-3.7f, 1.25f, -19.9f), new Color(0.45f, 1f, 0.68f), 2.6f, 3.6f); // el monitor sigue encendido
                    film.Focus(distance, 60f);
                    break;
                case "ascensor":
                    film.Key(new Vector3(11f, 3.05f, 24.3f), new Vector3(11f, 0f, 25.1f), new Color(1f, 0.82f, 0.60f), 30f, 96f, 9f);
                    counter.Show(t < shot.Start + CountsSomeone ? 0 : 1);
                    film.Focus(distance, 45f);
                    break;
                case "criogenia":
                    // Contraluz azul desde los tubos; el tercero está roto y no queda nadie dentro.
                    film.Key(new Vector3(-19.7f, 2.9f, 15.4f), new Vector3(-15.2f, 0.2f, 18.6f), new Color(0.35f, 0.72f, 1f), 60f, 104f, 14f);
                    film.Fill(new Vector3(-19.3f, 1.3f, 17.8f), new Color(0.35f, 0.75f, 1f), 3.4f, 5f);
                    film.Focus(distance, 50f);
                    break;
                case "grupo":
                    GroupPose(ref pos, ref look, Mathf.InverseLerp(shot.Start, shot.End, t));
                    film.Fill(pos + new Vector3(0f, 0.7f, 0f), new Color(1f, 0.80f, 0.62f), 1.5f, 7f);
                    film.Focus(Vector3.Distance(pos, look), 60f);
                    break;
                case "avance":
                    film.Key(new Vector3(0f, 3.05f, 8.2f), new Vector3(0f, 0.2f, 2.4f), cold, 150f * Tremble(t), 96f, 18f);
                    film.Fill(new Vector3(0.5f, 2.6f, -4.6f), new Color(1f, 0.42f, 0.28f), 1.3f, 5f);
                    film.Focus(t < GlimpseBolt ? 10f : Mathf.Max(1.2f, GlimpsePose(t).position.z - pos.z), 45f);
                    break;
            }
        }

        /// <summary>Tubo averiado: casi siempre encendido, con caídas cortas; sin parpadeo si así se ha pedido.</summary>
        private static float Tremble(float t) =>
            AccessibilityPreferences.ReduceFlicker ? 0.85f + 0.15f * Mathf.Sin(t * 1.7f) : Mathf.PerlinNoise(t * 7f, 4.2f) > 0.34f ? 1f : 0.35f;

        /// <summary>El grupo puede estar en cualquier sitio de la esclusa: de cuatro rincones se elige el que ve más caras sin nadie pegado al objetivo.</summary>
        private void GroupPose(ref Vector3 pos, ref Vector3 look, float u)
        {
            if (groupShot < 0)
            {
                groupShot = 0;
                groupEye = pos;
                groupLook = look;
                var people = new List<Transform>();
                var nm = NetworkManager.Singleton;
                if (nm != null && nm.SpawnManager != null)
                    foreach (var o in nm.SpawnManager.SpawnedObjectsList)
                        if (o != null && o.IsPlayerObject && o.transform.position.z is > -32f and < -24f && Mathf.Abs(o.transform.position.x) < 4f) people.Add(o.transform);
                if (people.Count > 0)
                {
                    Vector3 middle = Vector3.zero;
                    foreach (var p in people) middle += p.position;
                    middle /= people.Count;
                    float best = float.NegativeInfinity;
                    foreach (var corner in new[] { new Vector3(-1.9f, 1.35f, -24.6f), new Vector3(1.5f, 1.35f, -24.6f), new Vector3(-2.9f, 1.4f, -31.5f), new Vector3(3.0f, 1.4f, -31.5f) })
                    {
                        float score = 0f;
                        foreach (var p in people)
                        {
                            Vector3 to = corner - p.position;
                            to.y = 0f;
                            score += Vector3.Dot(p.forward, to.normalized) - (to.magnitude < 1.7f ? 4f : 0f);
                        }
                        if (score <= best) continue;
                        best = score;
                        groupEye = corner;
                    }
                    groupLook = new Vector3(middle.x, 1.28f, middle.z);
                    // Con poca gente, más cerca: que se vean las caras.
                    float spread = 0f;
                    foreach (var p in people) spread = Mathf.Max(spread, Vector3.Distance(p.position, middle));
                    Vector3 away = groupEye - groupLook;
                    groupEye = groupLook + away * Mathf.Min(1f, (2.5f + spread * 1.5f) / Mathf.Max(0.1f, away.magnitude));
                }
            }
            look = groupLook;
            Vector3 closer = groupLook - groupEye;
            pos = groupEye + closer.normalized * (Mathf.Min(0.7f, closer.magnitude * 0.12f) * u);
        }
    }
}
