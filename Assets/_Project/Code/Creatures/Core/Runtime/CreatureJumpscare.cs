using SomethingWaits.World;
using Unity.Netcode;
using UnityEngine;

namespace SomethingWaits.Creatures.Core
{
    /// <summary>
    /// Captura del jugador local, solo en su pantalla: golpe → negro y silencio → la cara encima, gritando → negro → derribado.
    /// El silencio va antes a propósito: hace que el grito parezca el doble de fuerte.
    /// Es presentación: el derribo ya lo ha decidido el host y para los demás la criatura no se mueve de su sitio.
    /// Cada criatura pone su cara, su rugido y su grito.
    /// </summary>
    [DefaultExecutionOrder(110)] // después de los animadores
    public abstract class CreatureJumpscare : MonoBehaviour
    {
        public const float JoltSeconds = 0.12f, BlackSeconds = 0.34f, FaceSeconds = 1.75f, FadeSeconds = 0.35f;
        /// <summary>Desde que golpea hasta que se va la cara.</summary>
        public const float Seconds = JoltSeconds + BlackSeconds + FaceSeconds;

        /// <summary>Lo que queda del resto del sonido durante la captura, y cuánto tarda en volver.</summary>
        private const float DuckLevel = 0.05f, DuckReturnSeconds = 1.2f;

        /// <summary>Capa sin nombre que solo usa la cara mientras está encima: la cámara no dibuja nada más (ni el suelo ni las paredes).</summary>
        public const int FaceLayer = 30;

        [SerializeField] private CreatureAgent agent;
        [SerializeField] private SkinnedMeshRenderer body;

        private AudioSource scream;
        private Light glare;
        private Camera view;
        private Light[] lights;
        private float[] powers;
        private Renderer[] own = System.Array.Empty<Renderer>();
        private Renderer[] face = System.Array.Empty<Renderer>();
        private int[] faceLayers = System.Array.Empty<int>();
        private int baseMask;
        private Color baseBackground;
        private CameraClearFlags baseClear;
        private float clock = -1f, baseFar, baseFov, struckAt = -10f, fellAt = -10f;
        private bool wasDowned, faced, ducked;
        private float fadeFrom = -10f;

        public bool IsPlaying => clock >= 0f;
        /// <summary>La cara está en pantalla (capturas).</summary>
        public bool ShowsFace => clock >= JoltSeconds + BlackSeconds;

        protected abstract AudioClip Roar { get; }
        protected abstract AudioClip Scream { get; }
        /// <summary>Color de la luz que le da en la cara.</summary>
        protected virtual Color Glare => new Color(1f, 0.80f, 0.68f);

        /// <summary>Más allá de esto, negro (m).</summary>
        protected virtual float Depth => 0.95f;
        /// <summary>Dónde está esa luz respecto a los ojos. Si toca el cuerpo, lo quema.</summary>
        protected virtual Vector3 GlareAt => new(0.16f, -0.30f, 0.12f);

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
            scream.ignoreListenerVolume = true; // el volumen general se le aplica aparte
            if (agent != null) agent.Acted += OnActed;
        }

        protected virtual void OnDestroy()
        {
            if (agent != null) agent.Acted -= OnActed;
            Stop();
            if (ducked) AudioMix.Duck = 1f;
            ThreatSense.Blackout = 0f;
        }

        private void OnActed(CreatureAction action)
        {
            if (action == CreatureAction.Strike) struckAt = Time.time;
        }

        private void Update()
        {
            if (!IsPlaying)
            {
                // Solo quien acaba de asustar: con dos criaturas, la otra no debe pisar el negro.
                if (Time.time - fadeFrom <= FadeSeconds + 0.2f) ThreatSense.Blackout = Mathf.Clamp01(1f - (Time.time - fadeFrom) / FadeSeconds);
                if (ducked)
                {
                    float back = Mathf.Clamp01((Time.time - fadeFrom) / DuckReturnSeconds);
                    AudioMix.Duck = Mathf.Lerp(DuckLevel, 1f, back);
                    ducked = back < 1f;
                }
            }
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
            baseFar = camera.farClipPlane;
            baseClear = camera.clearFlags;
            baseBackground = camera.backgroundColor;
            baseMask = camera.cullingMask;
            clock = 0f;
            faced = false;
            ThreatSense.IsScaring = true;
            lights = camera.GetComponentsInChildren<Light>(true);
            powers = System.Array.ConvertAll(lights, l => l.intensity);
            body.updateWhenOffscreen = true;
            ducked = true;
            AudioMix.Duck = DuckLevel;
            scream.volume = AudioMix.ScareGain;
            if (Roar != null) scream.PlayOneShot(Roar, 1f);
        }

        private void Stop()
        {
            if (!IsPlaying) return;
            clock = -1f;
            fadeFrom = Time.time;
            ThreatSense.IsScaring = false;
            if (view != null)
            {
                view.fieldOfView = baseFov;
                view.farClipPlane = baseFar;
                view.clearFlags = baseClear;
                view.backgroundColor = baseBackground;
                view.cullingMask = baseMask;
            }
            for (int i = 0; i < face.Length; i++) if (face[i] != null) face[i].gameObject.layer = faceLayers[i];
            face = System.Array.Empty<Renderer>();
            for (int i = 0; i < lights.Length; i++) if (lights[i] != null) lights[i].intensity = powers[i];
            foreach (var r in own) if (r != null) r.forceRenderingOff = false;
            own = System.Array.Empty<Renderer>();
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
                if (Scream != null) scream.PlayOneShot(Scream, 1f);
                glare = new GameObject("Destello").AddComponent<Light>();
                glare.type = LightType.Point;
                glare.range = 2.4f;
                glare.color = Glare;
                glare.shadows = LightShadows.None;
                // La sala desaparece: solo quedan la cara y la oscuridad. Tampoco estorban las manos.
                view.farClipPlane = Depth;
                view.clearFlags = CameraClearFlags.SolidColor;
                view.backgroundColor = Color.black;
                own = view.GetComponentsInChildren<Renderer>();
                foreach (var r in own) r.forceRenderingOff = true;
                // Solo la criatura: si estaba mirando al suelo o agachado, el suelo cortaba la cara.
                face = (agent != null ? agent.gameObject : gameObject).GetComponentsInChildren<Renderer>(true);
                faceLayers = System.Array.ConvertAll(face, r => r.gameObject.layer);
                foreach (var r in face) r.gameObject.layer = FaceLayer;
                view.cullingMask = 1 << FaceLayer;
            }
            ThreatSense.Blackout = 0f;
            var eye = view.transform;
            // La linterna va más de medio metro por delante de los ojos: ahora mismo toca a la criatura y la quemaría. Solo aquí y ahora.
            foreach (var l in lights) if (l != null) l.intensity = 0f;
            float rush = 1f - Mathf.Pow(1f - Mathf.Clamp01(t / 0.13f), 3f), press = Mathf.Clamp01((t - 0.13f) / (FaceSeconds - 0.13f));
            ShowFace(eye, rush, press, t);
            // Tres embestidas mientras grita, y la vista que no para quieta (respeta opciones locales de sacudida y parpadeo).
            float lunge = 0f, knock = 0f;
            for (int i = 0; i < Hits.Length; i++)
            {
                float hit = Lunge(t - Hits[i]);
                lunge += hit;
                knock += (i % 2 == 0 ? 1f : -1f) * hit;
            }
            float hard = Mathf.Lerp(1f, 0.45f, press) + lunge;
            float motion = AccessibilityPreferences.MotionScale;
            if (motion > 0f)
                eye.localRotation *= Quaternion.Euler(-5f * lunge * motion, 0f, 7f * knock * motion) * Quaternion.Euler((Mathf.PerlinNoise(t * 24f, 1f) - 0.5f) * 5.5f * hard * motion, (Mathf.PerlinNoise(t * 24f, 5f) - 0.5f) * 5.5f * hard * motion, (Mathf.PerlinNoise(t * 17f, 9f) - 0.5f) * 12f * hard * motion);
            glare.transform.position = eye.TransformPoint(GlareAt);
            float glareFlicker = AccessibilityPreferences.ReduceFlicker
                ? Mathf.Lerp(0.75f, 1f, 0.5f + 0.5f * Mathf.Sin(t * 2.4f))
                : (Mathf.PerlinNoise(t * 26f, 3f) > 0.34f ? 1f : 0.15f);
            glareFlicker = Mathf.Max(glareFlicker, Mathf.Clamp01(lunge * 3f)); // el golpe siempre se ve
            glare.intensity = (1.05f + 0.5f * lunge) * glareFlicker;
            view.fieldOfView = baseFov - 14f * rush - 12f * lunge;
        }

        private static float Lunge(float t) => t <= 0f ? 0f : Mathf.Clamp01(t / 0.05f) * Mathf.Exp(-t * 7f);

        /// <summary>Cuándo embiste (s con la cara encima). El golpe de la vista y el de la criatura van a la vez.</summary>
        protected static readonly float[] Hits = { 0.50f, 0.98f, 1.46f };

        /// <summary>Embestidas: coge impulso hacia atrás (negativo), llega de golpe a 1 y se retira.</summary>
        protected static float Slam(float t)
        {
            float sum = 0f;
            foreach (float at in Hits)
            {
                float k = t - at;
                if (k <= -0.16f) continue;
                if (k < 0f) sum -= 0.55f * Mathf.Sin(Mathf.InverseLerp(-0.16f, 0f, k) * Mathf.PI * 0.5f);
                else if (k < 0.06f) sum += Mathf.Lerp(-0.55f, 1f, k / 0.06f);
                else sum += Mathf.Exp(-(k - 0.06f) * 9f);
            }
            return sum;
        }

        /// <summary>Recorrido por puntos: valor en cada momento, suavizado entre uno y otro.</summary>
        protected static float Path(float t, float[] times, float[] values)
        {
            if (t <= times[0]) return values[0];
            for (int i = 1; i < times.Length; i++)
                if (t < times[i]) return Mathf.Lerp(values[i - 1], values[i], Mathf.SmoothStep(0f, 1f, (t - times[i - 1]) / (times[i] - times[i - 1])));
            return values[^1];
        }

        /// <summary>
        /// Una mano entra desde el borde y se agarra a la vista: <paramref name="at"/> es la muñeca respecto a los ojos.
        /// Aprieta en cada embestida. Va después de colocar el cuerpo.
        /// </summary>
        protected static void Claw(Transform upper, Transform lower, Transform hand, Transform eye, Vector3 at, float t, float from)
        {
            float w = Snap(t, from, 0.10f);
            if (w <= 0f) return;
            float side = Mathf.Sign(at.x), squeeze = Slam(t);
            at += new Vector3(side * (0.35f * (1f - w) - 0.05f * squeeze + 0.012f * Mathf.Sin(t * 37f + side)), -0.25f * (1f - w) + 0.02f * Mathf.Sin(t * 23f + side * 2f), 0f);
            Vector3 target = eye.TransformPoint(at), root = upper.position;
            float a = Vector3.Distance(root, lower.position), b = Vector3.Distance(lower.position, hand.position);
            Vector3 to = target - root;
            float d = Mathf.Clamp(to.magnitude, Mathf.Abs(a - b) + 0.01f, (a + b) * 0.995f);
            Vector3 dir = to.normalized, bend = Vector3.ProjectOnPlane(eye.right * side - eye.up * 0.5f, dir).normalized;
            float cos = Mathf.Clamp((a * a + d * d - b * b) / (2f * a * d), -1f, 1f);
            Vector3 elbow = root + dir * (a * cos) + bend * (a * Mathf.Sqrt(1f - cos * cos));
            Quaternion before = upper.rotation, fore = lower.rotation;
            upper.rotation = Quaternion.Slerp(before, Quaternion.FromToRotation(lower.position - root, elbow - root) * before, w);
            lower.rotation = Quaternion.Slerp(fore, Quaternion.FromToRotation(hand.position - lower.position, target - lower.position) * lower.rotation, w);
        }

        // Gestos para que la cara no se quede quieta con la boca abierta: cada criatura los combina a su manera.

        /// <summary>Tic: sale de golpe hacia 1 y vuelve en <paramref name="length"/> segundos. 0 antes de <paramref name="at"/>.</summary>
        protected static float Twitch(float t, float at, float length = 0.14f)
        {
            float k = (t - at) / length;
            return k <= 0f || k >= 1f ? 0f : Mathf.Sin(Mathf.Pow(k, 0.45f) * Mathf.PI);
        }

        /// <summary>Paso seco de 0 a 1 en unas centésimas, sin vuelta.</summary>
        protected static float Snap(float t, float at, float length = 0.06f) => Mathf.SmoothStep(0f, 1f, (t - at) / length);

        /// <summary>Mordiscos: 1 con la boca cerrando, 0 abierta. Rápidos y secos, cada vez más espaciados.</summary>
        protected static float Bites(float t, float from, float perSecond)
        {
            if (t < from) return 0f;
            float s = (t - from) * perSecond * Mathf.Lerp(1f, 0.6f, Mathf.Clamp01((t - from) / 1.2f));
            return Mathf.Pow(Mathf.Max(0f, Mathf.Sin(s * Mathf.PI * 2f)), 3f);
        }

        /// <summary>El tiempo a saltos, como fotogramas que faltan: movimiento entrecortado.</summary>
        protected static float Stutter(float t, float framesPerSecond) => Mathf.Floor(t * framesPerSecond) / framesPerSecond;

        /// <summary>Respira pegado a ti: 0→1→0 despacio.</summary>
        protected static float Breath(float t, float rate = 2.6f) => Mathf.Sin(t * rate * Mathf.PI * 2f) * 0.5f + 0.5f;

        /// <summary>Temblor común: pequeño, rápido y decreciente.</summary>
        protected static Vector3 Jitter(float t, float press)
        {
            float w = t * 47f, shake = Mathf.Lerp(0.040f, 0.018f, press);
            return new Vector3(Mathf.Sin(w * 1.7f), Mathf.Sin(w * 2.3f + 1f), Mathf.Sin(w * 1.3f + 2f)) * shake;
        }
    }
}
