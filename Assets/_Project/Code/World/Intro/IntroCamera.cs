using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.Rendering;

namespace SomethingWaits.World
{
    /// <summary>
    /// Cámara local de la cinemática de inicio: las cámaras de seguridad del laboratorio. Seis tomas fijas, altas, con un
    /// barrido lento, guiadas por <see cref="IntroSequence.Elapsed"/> para que todos los jugadores vean lo mismo a la vez.
    /// La última es la esclusa en directo; después se corta a la vista en primera persona.
    /// No añade AudioListener ni desactiva la cámara del jugador: solo renderiza encima (depth 10) y oculta el cuerpo del
    /// jugador local. Al terminar o omitir, se desactiva al instante devolviendo el control limpio a PlayerCameraRig.
    /// El aspecto de vídeo de vigilancia (rótulos, grano, estática entre tomas) lo dibuja IntroHud.
    /// </summary>
    [DefaultExecutionOrder(95)]
    public sealed class IntroCamera : MonoBehaviour
    {
        public readonly struct Shot
        {
            public readonly string Name, Label;
            public readonly float Start, End, Fov;
            public readonly Vector3 FromPos, ToPos, FromLook, ToLook;
            /// <summary>Plano de cine (D-20), no de cámara de vigilancia: se mueve, sin rótulos ni grano, y se ve al propio jugador.</summary>
            public readonly bool Cinema;
            /// <summary>Punto por el que se curva el recorrido y niebla propia del plano (0 = la del mapa).</summary>
            public readonly Vector3 Through;
            public readonly float Fog;
            public Shot(string name, string label, float start, float end, Vector3 pos, Vector3 fromLook, Vector3 toLook)
            {
                Name = name; Label = label; Start = start; End = end; Fov = CctvFov; Cinema = false;
                FromPos = ToPos = Through = pos; FromLook = fromLook; ToLook = toLook; Fog = 0f;
            }
            public Shot(string name, float start, float end, Vector3 fromPos, Vector3 toPos, Vector3 fromLook, Vector3 toLook, float fov)
            {
                Name = name; Label = ""; Start = start; End = end; Fov = fov; Cinema = true;
                FromPos = fromPos; ToPos = toPos; FromLook = fromLook; ToLook = toLook; Through = (fromPos + toPos) * 0.5f; Fog = 0f;
            }
            public Shot(string name, float start, float end, Vector3 fromPos, Vector3 through, Vector3 toPos, Vector3 fromLook, Vector3 toLook, float fov, float fog)
                : this(name, start, end, fromPos, toPos, fromLook, toLook, fov)
            {
                Through = through; Fog = fog;
            }
            /// <summary>Dónde está la cámara a esa altura del plano (0–1): una curva suave.</summary>
            public Vector3 At(float u) => Vector3.Lerp(Vector3.Lerp(FromPos, Through, u), Vector3.Lerp(Through, ToPos, u), u);
        }

        /// <summary>
        /// D-20, unos 24 s. Primero las cámaras de seguridad en salas sin criaturas a la vista (se evitan Generador y Bombas: ahí
        /// pueden caer los generadores que sortea la semilla); Extracción sale mientras la radio habla del ascensor. Después,
        /// en plano de cine: el grupo ante la compuerta, visto desde el fondo de la esclusa con los personajes reales, y la cámara
        /// avanzando por el pasillo central, donde algo cruza un instante al fondo. Luego, primera persona.
        /// </summary>
        public static Shot[] Shots => MatchMaps.InForest ? forestShots : labShots;

        private static readonly Shot[] labShots =
        {
            new("pasillo",    "CAM 07 · PASILLO CENTRAL", 0.0f, 2.4f, new Vector3(1.2f, 2.85f, -13.2f), new Vector3(-0.5f, 0.8f, 4.0f), new Vector3(0.3f, 0.8f, 4.0f)),
            new("criogenia",  "CAM 12 · CRIOGENIA",       2.4f, 4.8f, new Vector3(-14.3f, 2.75f, 25.2f), new Vector3(-18.7f, 1.0f, 18.4f), new Vector3(-18.7f, 1.0f, 15.8f)),
            new("contencion", "CAM 09 · CONTENCIÓN",      4.8f, 7.0f, new Vector3(-0.6f, 2.8f, 15.2f), new Vector3(-4.0f, 1.1f, 24.2f), new Vector3(-5.8f, 1.1f, 24.2f)),
            new("extraccion", "CAM 15 · EXTRACCIÓN",      7.0f, 10.2f, new Vector3(8.6f, 2.6f, 20.2f), new Vector3(11.0f, 1.3f, 25.8f), new Vector3(12.6f, 1.3f, 25.6f)),
            new("seguridad",  "CAM 03 · SEGURIDAD",       10.2f, 12.4f, new Vector3(5.4f, 2.95f, -14.6f), new Vector3(-2.6f, 0.8f, -19.6f), new Vector3(-1.4f, 0.8f, -21.0f)),
            new("esclusa",    "CAM 01 · ESCLUSA",         12.4f, 14.2f, new Vector3(1.5f, 2.6f, -24.6f), new Vector3(-0.4f, 0.8f, -29.6f), new Vector3(-1.0f, 0.8f, -29.9f)),
            new("grupo",  14.2f, 18.6f, new Vector3(-3.1f, 2.2f, -31.45f), new Vector3(-2.55f, 2.0f, -30.8f), new Vector3(0.3f, 1.05f, -25.4f), new Vector3(0.5f, 1.15f, -25.0f), 56f),
            new("avance", 18.6f, 24.3f, new Vector3(0.35f, 1.6f, -7.4f), new Vector3(0.0f, 1.5f, 1.2f), new Vector3(0.1f, 1.4f, 10f), new Vector3(0f, 1.3f, 12f), 58f),
        };

        /// <summary>
        /// El bosque (usuario, 2026-12-24: «mucho más enfocada al bosque, no estilo cámaras»). Todo en plano de cine y sin rótulos:
        /// las copas hasta la antena, la hoguera encendida sin nadie, el lago a ras de agua, las cabañas espiadas desde los
        /// árboles, el grupo ante la verja visto desde lejos y la carretera, donde algo la cruza.
        /// </summary>
        private static readonly Shot[] forestShots =
        {
            new("copas",    0.0f,  4.8f,  new Vector3(-15f, 25f, -63f), new Vector3(-6f, 27f, -46f), new Vector3(1f, 23f, -30f), new Vector3(20f, 17f, 6f), new Vector3(27f, 19f, 9f), 52f, 0.0095f),
            new("hoguera",  4.8f,  9.0f,  new Vector3(-13.2f, 0.75f, -22.2f), new Vector3(-16.4f, 0.85f, -23.0f), new Vector3(-20.6f, 1.0f, -25.2f), new Vector3(-24f, 0.75f, -27f), new Vector3(-24f, 0.65f, -27f), 46f, 0.024f),
            new("lago",     9.0f,  12.6f, new Vector3(9.5f, 0.35f, 42.0f), new Vector3(6.0f, 0.4f, 40.6f), new Vector3(2.6f, 0.55f, 38.4f), new Vector3(-6.5f, 1.6f, 30.0f), new Vector3(-5.6f, 1.4f, 29.0f), 50f, 0.016f),
            new("cabanas",  12.6f, 15.2f, new Vector3(-20.6f, 1.5f, 12.4f), new Vector3(-21.3f, 1.5f, 11.8f), new Vector3(-22.0f, 1.5f, 11.0f), new Vector3(-34.0f, 1.6f, 8.6f), new Vector3(-33.0f, 1.5f, 8.2f), 44f, 0.024f),
            new("grupo",    15.2f, 18.9f, new Vector3(4.6f, 1.5f, -50.5f), new Vector3(3.2f, 1.6f, -48.6f), new Vector3(1.9f, 1.7f, -46.0f), new Vector3(-0.2f, 1.3f, -36.5f), new Vector3(0.0f, 1.25f, -36.0f), 48f, 0.022f),
            new("avance",   18.9f, 24.3f, new Vector3(1.7f, 1.5f, -31.0f), new Vector3(2.1f, 1.5f, -27.4f), new Vector3(1.7f, 1.5f, -24.2f), new Vector3(1.1f, 1.3f, -14f), new Vector3(0.9f, 1.3f, -12f), 50f, 0.024f),
        };

        /// <summary>Cuándo cruza la criatura al fondo del pasillo (plano «avance») y por dónde.</summary>
        /// <summary>
        /// Las luces del pasillo parpadean y, al volver, la criatura está ahí: avanza despacio, se lanza corriendo hacia la
        /// cámara y otro apagón se la lleva. Nunca cruza puertas. Las patas las mueve su animación según la velocidad.
        /// </summary>
        /// En el bosque no hay apagón: cruza la carretera de un lado a otro, se para en medio, mira y desaparece entre los pinos.
        public static float GlimpseFrom => MatchMaps.InForest ? 20.0f : 19.8f;
        public static float GlimpseStop => MatchMaps.InForest ? 21.9f : 20.5f;
        public static float GlimpseBolt => MatchMaps.InForest ? 22.7f : 20.85f;
        public static float GlimpseTo => MatchMaps.InForest ? 23.5f : 21.5f;
        public static Vector3 GlimpseStart => MatchMaps.InForest ? new(6.6f, 0f, -15.2f) : new(0.25f, 0f, 9.6f);
        public static Vector3 GlimpseHalt => MatchMaps.InForest ? new(1.3f, 0f, -15.8f) : new(0.05f, 0f, 8.9f);
        public static Vector3 GlimpseEnd => MatchMaps.InForest ? new(-5.6f, 0f, -17.0f) : new(-0.2f, 0f, 4.6f);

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

        /// <summary>Negro del apagón (0–1): las luces fallan justo antes de que aparezca y justo cuando se lanza.</summary>
        public static float Blackout(float elapsed) => MatchMaps.InForest ? 0f : Mathf.Max(Flicker(elapsed, GlimpseFrom), Flicker(elapsed, GlimpseTo));

        private static float Flicker(float t, float at)
        {
            if (t < at - 0.2f || t > at + 0.14f) return 0f;
            if (AccessibilityPreferences.ReduceFlicker)
                return Mathf.SmoothStep(0f, 1f, Mathf.Sin(Mathf.InverseLerp(at - 0.2f, at + 0.14f, t) * Mathf.PI));
            if (t > at - 0.1f && t < at - 0.06f) return 0.35f; // un destello a medias
            return 1f;
        }

        /// <summary>La esclusa en directo, con los jugadores esperando.</summary>
        public static bool IsLive(float elapsed) => Shots[ShotAt(elapsed)].Name == "esclusa";

        /// <summary>Toma que corresponde a <paramref name="elapsed"/>.</summary>
        public static int ShotAt(float elapsed)
        {
            for (int i = 0; i < Shots.Length; i++) if (elapsed < Shots[i].End) return i;
            return Shots.Length - 1;
        }

        private const float CctvFov = 70f; // gran angular de cámara de vigilancia

        [Tooltip("Lo que cruza el pasillo al final (copia quieta del modelo de la criatura; inactiva fuera de ese instante).")]
        [SerializeField] private Transform glimpse;

        private Camera cam;
        // El cuerpo del jugador local (sobre todo el brazo con linterna pegado a su vista) se oculta a esta cámara:
        // visto desde fuera saldría flotando delante de los planos.
        private readonly List<Renderer> hidden = new();
        private readonly List<Renderer> shown = new();
        private bool cinemaPose;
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
            cam.fieldOfView = CctvFov;
            cam.nearClipPlane = 0.08f;
            cam.farClipPlane = MatchMaps.InForest ? 260f : 60f; // el cielo y la antena, de lejos
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.005f, 0.006f, 0.008f, 1f);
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
            RestoreFog();
        }

        private void RestoreFog()
        {
            if (mapFog < 0f) return;
            RenderSettings.fogDensity = mapFog;
            mapFog = -1f;
        }

        private void OnDestroy()
        {
            if (ActiveCamera == cam) ActiveCamera = null;
        }

        private void BeforeRender(ScriptableRenderContext context, Camera rendering)
        {
            if (rendering != cam) return;
            ShowLocalBody();
            var nm = NetworkManager.Singleton;
            var local = nm != null && nm.LocalClient != null ? nm.LocalClient.PlayerObject : null;
            if (local == null) return;
            // En los planos de cine sí sale el propio personaje (con el grupo); el brazo y la linterna de primera persona, nunca.
            var body = cinemaPose ? local.transform.Find("Character") : null;
            foreach (var r in local.GetComponentsInChildren<Renderer>(true))
            {
                if (body != null && r.transform.IsChildOf(body))
                {
                    if (!r.enabled && r.gameObject.activeInHierarchy) { r.enabled = true; shown.Add(r); }
                    continue;
                }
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
                if (ActiveCamera == cam) ActiveCamera = null;
                if (glimpse != null && glimpse.gameObject.activeSelf) glimpse.gameObject.SetActive(false);
                RestoreFog();
                return;
            }
            if (!cam.enabled) cam.enabled = true;
            ActiveCamera = cam;
            ApplyPose(PreviewTime ?? IntroSequence.Instance.Elapsed, IntroSequence.Instance.Duration);
        }

        /// <summary>Solo pruebas: fija el instante de la cinemática en lugar del reloj real.</summary>
        public static float? PreviewTime;

        /// <summary>Coloca la cámara en la toma que corresponde a <paramref name="elapsed"/> (público para pruebas/capturas).</summary>
        public void ApplyPose(float elapsed, float duration)
        {
            Shot shot = Shots[ShotAt(elapsed)];
            cinemaPose = shot.Cinema;
            float u = Mathf.Clamp01((elapsed - shot.Start) / Mathf.Max(0.01f, shot.End - shot.Start));
            float ease = shot.Cinema ? u : Mathf.SmoothStep(0f, 1f, u); // el avance va a paso constante
            Vector3 look = Vector3.Lerp(shot.FromLook, shot.ToLook, Mathf.SmoothStep(0f, 1f, u));
            Vector3 pos = shot.At(ease);
            if (shot.Fog > 0f)
            {
                if (mapFog < 0f) mapFog = RenderSettings.fogDensity;
                RenderSettings.fogDensity = shot.Fog;
            }
            if (shot.Cinema && AccessibilityPreferences.MotionScale > 0f)
                pos += new Vector3(Mathf.PerlinNoise(elapsed * 0.7f, 0f) - 0.5f, Mathf.PerlinNoise(0f, elapsed * 0.9f) - 0.5f, 0f) * (0.04f * AccessibilityPreferences.MotionScale); // cámara en mano, apenas
            cam.fieldOfView = shot.Fov;
            cam.transform.SetPositionAndRotation(pos, Quaternion.LookRotation((look - pos).normalized, Vector3.up));

            // La criatura asoma al fondo del pasillo, mira y huye.
            if (glimpse != null)
            {
                bool show = elapsed >= GlimpseFrom && elapsed < GlimpseTo;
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
    }
}
