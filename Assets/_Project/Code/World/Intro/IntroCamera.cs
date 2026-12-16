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
            public readonly float Start, End;
            public readonly Vector3 FromPos, ToPos, FromLook, ToLook;
            public Shot(string name, string label, float start, float end, Vector3 pos, Vector3 fromLook, Vector3 toLook)
            {
                Name = name; Label = label; Start = start; End = end;
                FromPos = ToPos = pos; FromLook = fromLook; ToLook = toLook;
            }
        }

        /// <summary>
        /// Seis cámaras de seguridad en salas sin criaturas a la vista. Se evitan Generador y Bombas: ahí pueden caer
        /// los generadores que sortea la semilla. Extracción (el ascensor) sale mientras se lee «ÚNICA SALIDA: EL ASCENSOR…».
        /// </summary>
        public static readonly Shot[] Shots =
        {
            new("pasillo",    "CAM 07 · PASILLO CENTRAL", 0.0f, 1.9f, new Vector3(1.2f, 2.85f, -13.2f), new Vector3(-0.5f, 0.8f, 4.0f), new Vector3(0.3f, 0.8f, 4.0f)),
            new("criogenia",  "CAM 12 · CRIOGENIA",       1.9f, 3.8f, new Vector3(-14.3f, 2.75f, 25.2f), new Vector3(-18.7f, 1.0f, 18.4f), new Vector3(-18.7f, 1.0f, 15.8f)),
            new("contencion", "CAM 09 · CONTENCIÓN",      3.8f, 5.6f, new Vector3(-0.6f, 2.8f, 15.2f), new Vector3(-4.0f, 1.1f, 24.2f), new Vector3(-5.8f, 1.1f, 24.2f)),
            new("extraccion", "CAM 15 · EXTRACCIÓN",      5.6f, 7.4f, new Vector3(8.6f, 2.6f, 20.2f), new Vector3(11.0f, 1.3f, 25.8f), new Vector3(12.6f, 1.3f, 25.6f)),
            new("seguridad",  "CAM 03 · SEGURIDAD",       7.4f, 9.3f, new Vector3(5.4f, 2.95f, -14.6f), new Vector3(-2.6f, 0.8f, -19.6f), new Vector3(-1.4f, 0.8f, -21.0f)),
            new("esclusa",    "CAM 01 · ESCLUSA",         9.3f, 11.2f, new Vector3(1.5f, 2.6f, -24.6f), new Vector3(-0.4f, 0.8f, -29.6f), new Vector3(-1.0f, 0.8f, -29.9f)),
        };

        /// <summary>La última toma es la esclusa en directo, con los jugadores esperando.</summary>
        public static bool IsLive(float elapsed) => elapsed >= Shots[Shots.Length - 1].Start;

        /// <summary>Toma que corresponde a <paramref name="elapsed"/>.</summary>
        public static int ShotAt(float elapsed)
        {
            for (int i = 0; i < Shots.Length; i++) if (elapsed < Shots[i].End) return i;
            return Shots.Length - 1;
        }

        private const float Fov = 70f; // gran angular de cámara de vigilancia

        private Camera cam;
        // El cuerpo del jugador local (sobre todo el brazo con linterna pegado a su vista) se oculta a esta cámara:
        // visto desde fuera saldría flotando delante de los planos.
        private readonly List<Renderer> hidden = new();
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
            cam.fieldOfView = Fov;
            cam.nearClipPlane = 0.08f;
            cam.farClipPlane = 60f;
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
            foreach (var r in local.GetComponentsInChildren<Renderer>(false))
            {
                if (r.forceRenderingOff) continue; // ya oculto por otro motivo (escondite): no lo tocamos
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
        }

        private void LateUpdate()
        {
            if (!IntroSequence.IsPlaying || IntroSequence.Instance == null)
            {
                if (cam.enabled) cam.enabled = false;
                if (ActiveCamera == cam) ActiveCamera = null;
                return;
            }
            if (!cam.enabled) cam.enabled = true;
            ActiveCamera = cam;
            ApplyPose(IntroSequence.Instance.Elapsed, IntroSequence.Instance.Duration);
        }

        /// <summary>Coloca la cámara en la toma que corresponde a <paramref name="elapsed"/> (público para pruebas/capturas).</summary>
        public void ApplyPose(float elapsed, float duration)
        {
            Shot shot = Shots[ShotAt(elapsed)];
            float u = Mathf.Clamp01((elapsed - shot.Start) / Mathf.Max(0.01f, shot.End - shot.Start));
            Vector3 look = Vector3.Lerp(shot.FromLook, shot.ToLook, Mathf.SmoothStep(0f, 1f, u));
            cam.fieldOfView = Fov;
            cam.transform.SetPositionAndRotation(shot.FromPos, Quaternion.LookRotation((look - shot.FromPos).normalized, Vector3.up));
        }
    }
}
