using SomethingWaits.World;
using Unity.Netcode;
using UnityEngine;

namespace SomethingWaits.Creatures.Core
{
    /// <summary>
    /// Captura del jugador local, solo en su pantalla: sacudida y rugido → negro → la cara encima → negro → derribado.
    /// Es presentación: el derribo ya lo ha decidido el host y para los demás la criatura no se mueve de su sitio.
    /// Cada criatura pone su cara, su rugido y su grito.
    /// </summary>
    [DefaultExecutionOrder(110)] // después de los animadores
    public abstract class CreatureJumpscare : MonoBehaviour
    {
        public const float JoltSeconds = 0.20f, BlackSeconds = 0.26f, FaceSeconds = 1.15f, FadeSeconds = 0.35f;
        /// <summary>Desde que golpea hasta que se va la cara.</summary>
        public const float Seconds = JoltSeconds + BlackSeconds + FaceSeconds;

        [SerializeField] private CreatureAgent agent;
        [SerializeField] private SkinnedMeshRenderer body;

        private AudioSource scream;
        private Light glare;
        private Camera view;
        private Light[] lights;
        private float clock = -1f, baseFov, struckAt = -10f, fellAt = -10f;
        private bool wasDowned, faced;
        private float fadeFrom = -10f;

        public bool IsPlaying => clock >= 0f;
        /// <summary>La cara está en pantalla (capturas).</summary>
        public bool ShowsFace => clock >= JoltSeconds + BlackSeconds;

        protected abstract AudioClip Roar { get; }
        protected abstract AudioClip Scream { get; }
        /// <summary>Color de la luz que le da en la cara.</summary>
        protected virtual Color Glare => new Color(1f, 0.80f, 0.68f);

        /// <summary>
        /// Coloca la cara delante de los ojos. rush 0→1 al llegar de golpe; press 0→1 mientras aguanta; t, segundos con la cara encima.
        /// </summary>
        protected abstract void ShowFace(Transform eye, float rush, float press, float t);

        protected virtual void Awake()
        {
            scream = gameObject.AddComponent<AudioSource>();
            scream.playOnAwake = false;
            scream.spatialBlend = 0f;
            scream.priority = 0;
            if (agent != null) agent.Acted += OnActed;
        }

        protected virtual void OnDestroy()
        {
            if (agent != null) agent.Acted -= OnActed;
            Stop();
            ThreatSense.Blackout = 0f;
        }

        private void OnActed(CreatureAction action)
        {
            if (action == CreatureAction.Strike) struckAt = Time.time;
        }

        private void Update()
        {
            if (!IsPlaying) ThreatSense.Blackout = Mathf.Clamp01(1f - (Time.time - fadeFrom) / FadeSeconds);
            var nm = NetworkManager.Singleton;
            var local = nm != null ? nm.LocalClient?.PlayerObject : null;
            if (local == null || !local.TryGetComponent(out IVitals vitals)) return;
            if (vitals.IsDowned && !wasDowned) fellAt = Time.time;
            wasDowned = vitals.IsDowned;
            // El golpe y el derribo llegan por canales distintos: en un cliente puede adelantarse cualquiera de los dos.
            if (IsPlaying || Mathf.Abs(struckAt - fellAt) > 0.6f || Time.time - Mathf.Max(struckAt, fellAt) > 0.6f) return;
            struckAt = -10f;
            fellAt = -20f;
            Play(local.GetComponentInChildren<Camera>());
        }

        /// <summary>Público para pruebas y capturas.</summary>
        public void Play(Camera camera)
        {
            if (camera == null || IsPlaying) return;
            view = camera;
            baseFov = camera.fieldOfView;
            clock = 0f;
            faced = false;
            ThreatSense.IsScaring = true;
            lights = camera.GetComponentsInChildren<Light>();
            body.updateWhenOffscreen = true;
            scream.PlayOneShot(Roar, 0.7f);
        }

        private void Stop()
        {
            if (!IsPlaying) return;
            clock = -1f;
            fadeFrom = Time.time;
            ThreatSense.IsScaring = false;
            if (view != null) view.fieldOfView = baseFov;
            if (body != null) body.updateWhenOffscreen = false;
            if (glare != null) Destroy(glare.gameObject);
        }

        private void LateUpdate()
        {
            if (!IsPlaying) return;
            clock += Time.deltaTime;
            if (clock >= Seconds || view == null)
            {
                Stop();
                ThreatSense.Blackout = 1f;
                return;
            }
            if (clock < JoltSeconds)
            {
                // La vista acusa el golpe. El campo de visión vuelve solo: no se toca la orientación del jugador.
                float k = clock / JoltSeconds;
                view.fieldOfView = baseFov + 16f * Mathf.Sin(k * Mathf.PI * 0.5f);
                ThreatSense.Blackout = Mathf.SmoothStep(0f, 1f, (k - 0.55f) / 0.45f);
                return;
            }
            if (clock < JoltSeconds + BlackSeconds)
            {
                ThreatSense.Blackout = 1f;
                return;
            }
            float t = clock - JoltSeconds - BlackSeconds;
            if (!faced)
            {
                faced = true;
                scream.PlayOneShot(Scream, 0.75f);
                glare = new GameObject("Destello").AddComponent<Light>();
                glare.type = LightType.Point;
                glare.range = 2.4f;
                glare.color = Glare;
                glare.shadows = LightShadows.None;
            }
            ThreatSense.Blackout = 0f;
            var eye = view.transform;
            // A esta distancia su propia linterna lo quemaría todo: se atenúa, solo aquí y ahora.
            foreach (var l in lights) if (l != null) l.intensity *= 0.05f;
            float rush = 1f - Mathf.Pow(1f - Mathf.Clamp01(t / 0.13f), 3f), press = Mathf.Clamp01((t - 0.13f) / (FaceSeconds - 0.13f));
            ShowFace(eye, rush, press, t);
            glare.transform.position = eye.position + eye.up * -0.30f + eye.right * 0.16f + eye.forward * 0.12f;
            glare.intensity = 0.75f * (Mathf.PerlinNoise(t * 26f, 3f) > 0.34f ? 1f : 0.15f);
            view.fieldOfView = baseFov - 9f * rush + 4f * press;
        }

        /// <summary>Temblor común: pequeño, rápido y decreciente.</summary>
        protected static Vector3 Jitter(float t, float press)
        {
            float w = t * 47f, shake = Mathf.Lerp(0.030f, 0.012f, press);
            return new Vector3(Mathf.Sin(w * 1.7f), Mathf.Sin(w * 2.3f + 1f), Mathf.Sin(w * 1.3f + 2f)) * shake;
        }
    }
}
