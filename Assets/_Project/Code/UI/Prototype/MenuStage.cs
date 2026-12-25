using SomethingWaits.World;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

namespace SomethingWaits.UI
{
    /// <summary>
    /// Pantalla de inicio en vivo (usuario, 2026-12-24: «algo mas dinamico»): el mono de cuerda en un tocón del bosque, bajo un farol que se
    /// balancea en la niebla. El mono sigue con la cabeza al cursor, da un golpe de platillos al elegir y, de vez en cuando, algo pasa por detrás.
    /// Se carga de Resources solo mientras se ve el menú, lejos del mapa, y al irse deja el aire de la escena como estaba.
    /// </summary>
    public sealed class MenuStage : MonoBehaviour
    {
        private const string Path = "UI/MenuStage";
        private static readonly Vector3 Place = new(600f, 0f, 600f);

        [SerializeField] private Camera view;
        [SerializeField] private Transform lantern, head, armLeft, armRight, key, figure, eyes;
        [Tooltip("«fill» acompaña a la llama: enseña la cara del mono.")]
        [SerializeField] private Light flame, fill, moon;
        [SerializeField] private Renderer[] glowing = System.Array.Empty<Renderer>();
        [SerializeField] private Transform[] hanging = System.Array.Empty<Transform>();
        [Header("Aire")]
        [SerializeField] private Color fog = Color.grey, sky = Color.grey, equator = Color.grey, ground = Color.black;
        [SerializeField, Min(0f)] private float density = 0.09f;
        [Header("Lo que pasa")]
        [SerializeField] private Vector2 everySeconds = new(8f, 14f);
        [Tooltip("Recorrido de la sombra por la niebla, y dónde aparece de pie tras un apagón.")]
        [SerializeField] private Vector3 walkFrom, walkTo, standAt;
        [SerializeField] private Vector3[] eyesAt = System.Array.Empty<Vector3>();
        [SerializeField, Range(0f, 90f)] private float armsOpen = 34f;

        private enum Event { None, Walk, Eyes, Blackout }

        private static MenuStage current;
        private static bool missing;

        private WatcherPose pose;
        private Camera[] others = System.Array.Empty<Camera>();
        private AmbientMode oldMode;
        private Color oldFog, oldSky, oldEquator, oldGround;
        private float oldDensity, oldAmbient;
        private bool oldFogOn;
        private Quaternion restLeft, restRight, viewRest;
        private Vector3 viewHome;
        private AudioSource sound;
        private Event now;
        private int turn;
        private float born, nextEvent, eventAt, flameHome, claps, nextClaps, fillHome, yaw, pitch, goalYaw, goalPitch, nextTic, lean, stillSince;
        private Vector2 lastPointer, drift;
        private bool lit;

        /// <summary>Luz del farol, de 0 a 1: el rótulo late con ella. Sin escena, 1.</summary>
        public static float Power { get; private set; } = 1f;
        public static MenuStage Current => current;
        /// <summary>No hay escena que cargar: el menú usa la imagen fija.</summary>
        public static bool IsMissing => missing;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            current = null;
            missing = false;
            Power = 1f;
        }

        /// <summary>Se llama en cada fotograma: la crea, la enseña o la quita. Devuelve si se está viendo.</summary>
        public static bool Show(bool visible)
        {
            if (!visible)
            {
                if (current != null) Destroy(current.gameObject);
                current = null;
                return false;
            }
            if (current != null) return true;
            if (missing) return false;
            var prefab = Resources.Load<MenuStage>(Path);
            missing = prefab == null;
            if (!missing) current = Instantiate(prefab, Place, Quaternion.identity);
            return !missing;
        }

        private void OnEnable()
        {
            born = Time.unscaledTime;
            (oldFogOn, oldFog, oldDensity) = (RenderSettings.fog, RenderSettings.fogColor, RenderSettings.fogDensity);
            (oldMode, oldSky, oldEquator, oldGround, oldAmbient) = (RenderSettings.ambientMode, RenderSettings.ambientSkyColor, RenderSettings.ambientEquatorColor, RenderSettings.ambientGroundColor, RenderSettings.ambientIntensity);
            RenderSettings.fog = true;
            RenderSettings.fogColor = view.backgroundColor = fog;
            RenderSettings.fogDensity = density;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = sky;
            RenderSettings.ambientEquatorColor = equator;
            RenderSettings.ambientGroundColor = ground;
            // Las demás cámaras no pintan nada mientras tanto, y una sola luna basta.
            others = System.Array.FindAll(Camera.allCameras, c => c != view && c.targetTexture == null);
            foreach (var c in others) c.enabled = false;
            foreach (var l in FindObjectsByType<Light>()) if (l != moon && l.type == LightType.Directional) moon.enabled = false;
            GraphicsPreferences.ApplyTo(view);
            viewHome = view.transform.localPosition;
            viewRest = view.transform.localRotation;
            restLeft = armLeft.localRotation;
            restRight = armRight.localRotation;
            flameHome = flame.intensity;
            fillHome = fill.intensity;
            // Apagado desde el primer fotograma: antes salía uno con el farol a plena luz.
            Power = flame.intensity = fill.intensity = 0f;
            foreach (var r in glowing) if (r != null) r.enabled = false;
            sound = gameObject.AddComponent<AudioSource>();
            sound.playOnAwake = false;
            sound.spatialBlend = 0f;
            pose = figure.GetComponent<WatcherPose>();
            figure.gameObject.SetActive(false);
            eyes.gameObject.SetActive(false);
            nextEvent = born + 6f;
            nextClaps = born + 11f;
        }

        private void OnDisable()
        {
            foreach (var c in others) if (c != null) c.enabled = true;
            (RenderSettings.fog, RenderSettings.fogColor, RenderSettings.fogDensity) = (oldFogOn, oldFog, oldDensity);
            (RenderSettings.ambientMode, RenderSettings.ambientSkyColor, RenderSettings.ambientEquatorColor, RenderSettings.ambientGroundColor) = (oldMode, oldSky, oldEquator, oldGround);
            RenderSettings.ambientIntensity = oldAmbient;
            Power = 1f;
        }

        /// <summary>Golpes de platillos: uno al elegir en el menú.</summary>
        public static void Clap(int times)
        {
            if (current != null) current.claps = Mathf.Max(current.claps, times);
        }

        /// <summary>Inclina la mirada de la cámara hacia el panel abierto (-1…1).</summary>
        public static void Lean(float side)
        {
            if (current != null) current.lean = side;
        }

        /// <summary>Capturas y pruebas: fuerza lo que pasa («Walk», «Eyes», «Blackout») y en qué segundo está.</summary>
        public void Preview(string what, float seconds)
        {
            Done(0f);
            born = Time.unscaledTime - 60f;
            now = System.Enum.Parse<Event>(what);
            eventAt = Time.unscaledTime - seconds;
            nextEvent = float.PositiveInfinity;
        }

        private void Update()
        {
            float t = Time.unscaledTime, dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f), motion = AccessibilityPreferences.MotionScale;
            Happen(t);
            Lantern(t, motion);
            Monkey(t, dt);
            Look(t, dt, motion);
            for (int i = 0; i < hanging.Length; i++)
                hanging[i].localRotation = Quaternion.Euler(Mathf.Sin(t * 0.9f + i * 2.1f) * 3.5f * motion, Mathf.Sin(t * 0.31f + i) * 24f * motion, Mathf.Sin(t * 1.1f + i * 1.3f) * 4f * motion);
        }

        // ---------------- El farol ----------------

        private void Lantern(float t, float motion)
        {
            float gust = 0.55f + 0.45f * Mathf.PerlinNoise(t * 0.13f, 4f);
            lantern.localRotation = Quaternion.Euler(Mathf.Sin(t * 1.55f + 0.6f) * 4.5f * gust * motion, Mathf.Sin(t * 0.4f) * 12f * motion, Mathf.Sin(t * 1.75f) * 10f * gust * motion);
            float age = t - born, power;
            if (age < 0.7f) power = 0f;
            else if (!lit)
            {
                lit = true;
                power = 0f;
                sound.PlayOneShot(SoundFiles.Get("mono_cuerda"), 0.18f);
            }
            else power = Mathf.Clamp01((age - 0.7f) * 1.4f) * (1f + 0.5f * Mathf.Exp(-(age - 0.7f) * 2.6f));
            bool calm = AccessibilityPreferences.ReduceFlicker;
            power *= 0.84f + 0.22f * Mathf.PerlinNoise(t * (calm ? 0.6f : 3.4f), 7f) + (calm ? 0f : 0.10f * (Mathf.PerlinNoise(t * 13f, 2f) - 0.5f));
            if (now == Event.Blackout) power *= Dip(t - eventAt, calm);
            Power = Mathf.Clamp01(power);
            flame.intensity = flameHome * power;
            fill.intensity = fillHome * power;
            foreach (var r in glowing) if (r != null) r.enabled = power > 0.12f;
        }

        /// <summary>El farol se ahoga dos veces y se apaga casi un segundo. Con menos parpadeo, baja y sube despacio.</summary>
        private static float Dip(float s, bool calm)
        {
            if (calm) return 1f - 0.92f * Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(s / 1.2f)) * (1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((s - 2.0f) / 1.2f)));
            if (s < 0.10f) return 0.35f;
            if (s < 0.45f) return 0.85f;
            if (s < 0.58f) return 0.20f;
            if (s < 0.80f) return 0.60f;
            if (s < Dark) return 0f;
            return Mathf.Clamp01((s - Dark) * 5f);
        }

        private const float Dark = 1.75f;

        // ---------------- Lo que pasa por detrás ----------------

        private void Happen(float t)
        {
            if (now == Event.None)
            {
                if (t < nextEvent) return;
                now = (Event)(1 + turn++ % 3); // primero cruza, luego los ojos, luego el apagón
                eventAt = t;
            }
            float s = t - eventAt;
            switch (now)
            {
                case Event.Walk:
                    const float walk = 7.5f;
                    figure.gameObject.SetActive(s < walk);
                    float along = s / walk;
                    figure.localPosition = Vector3.Lerp(walkFrom, walkTo, along);
                    figure.localRotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(walkTo - walkFrom, Vector3.up));
                    pose.Walk((walkTo - walkFrom).magnitude * along);
                    if (s >= walk) Done(t);
                    break;
                case Event.Eyes:
                    const float stare = 5.2f;
                    if (eyesAt.Length == 0) { Done(t); break; }
                    eyes.gameObject.SetActive(s < stare);
                    eyes.localPosition = eyesAt[turn / 3 % eyesAt.Length];
                    eyes.rotation = Quaternion.LookRotation(view.transform.position - eyes.position);
                    bool shut = s < 0.08f || s > stare - 0.10f || Mathf.Abs(s - 1.9f) < 0.07f || Mathf.Abs(s - 2.2f) < 0.06f || Mathf.Abs(s - 4.1f) < 0.07f;
                    eyes.localScale = new Vector3(1f, shut ? 0.06f : 1f, 1f);
                    if (s >= stare) Done(t);
                    break;
                case Event.Blackout:
                    // Vuelve la luz y hay alguien detrás del mono. Otro parpadeo y ya no está.
                    bool there = s > Dark - 0.2f && s < Dark + 2.6f;
                    figure.gameObject.SetActive(there);
                    figure.localPosition = standAt;
                    figure.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(view.transform.position - figure.position, Vector3.up));
                    pose.Stand(Mathf.Clamp01((s - Dark - 0.5f) / 1.7f), t); // tuerce la cabeza al notar que se la mira
                    if (s > Dark + 2.7f) Done(t);
                    break;
            }
        }

        private void Done(float t)
        {
            figure.gameObject.SetActive(false);
            eyes.gameObject.SetActive(false);
            now = Event.None;
            nextEvent = t + Random.Range(everySeconds.x, everySeconds.y);
        }

        // ---------------- El mono ----------------

        private void Monkey(float t, float dt)
        {
            if (claps <= 0f && t > nextClaps)
            {
                claps = 3f;
                nextClaps = t + Random.Range(17f, 30f);
            }
            float open = 0.62f;
            if (claps > 0f)
            {
                float before = claps;
                claps = Mathf.Max(0f, claps - dt * 2.5f);
                float phase = Mathf.Ceil(before) - before; // 0: abiertos; se cierran de golpe a mitad y se abren despacio
                open = phase < 0.30f ? Mathf.Lerp(0.62f, 1f, phase / 0.30f) : phase < 0.42f ? Mathf.Lerp(1f, 0f, (phase - 0.30f) / 0.12f) : Mathf.SmoothStep(0f, 0.62f, (phase - 0.42f) / 0.58f);
                float after = Mathf.Ceil(before) - claps;
                if (phase < 0.42f && after >= 0.42f) sound.PlayOneShot(SoundFiles.Get(Random.value < 0.5f ? "mono_platillos_1" : "mono_platillos_2"), 0.16f);
                key.Rotate(Vector3.forward, -260f * dt, Space.Self);
            }
            armLeft.localRotation = restLeft * Quaternion.Euler(0f, -armsOpen * open, 0f);
            armRight.localRotation = restRight * Quaternion.Euler(0f, armsOpen * open, 0f);

            // La cabeza va al cursor a tirones, como un mecanismo; si nadie lo mueve, mira a quien está delante.
            Vector2 pointer = Mouse.current != null ? Mouse.current.position.ReadValue() : new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
            if ((pointer - lastPointer).sqrMagnitude > 9f) stillSince = t;
            lastPointer = pointer;
            bool stare = t - stillSince > 5f || now == Event.Blackout && t - eventAt > 0.8f;
            pointer = new Vector2(Mathf.Clamp(pointer.x, 0f, Screen.width), Mathf.Clamp(pointer.y, 0f, Screen.height));
            Vector3 at = stare ? view.transform.position : view.ScreenToWorldPoint(new Vector3(pointer.x, pointer.y, 0.62f));
            Vector3 way = head.parent.InverseTransformPoint(at) - head.localPosition;
            float wantYaw = Mathf.Clamp(Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg, -72f, 72f), wantPitch = Mathf.Clamp(-Mathf.Atan2(way.y - 0.06f, new Vector2(way.x, way.z).magnitude) * Mathf.Rad2Deg, -26f, 22f);
            if (t >= nextTic)
            {
                goalYaw = Mathf.MoveTowards(goalYaw, wantYaw, stare ? 80f : 26f);
                goalPitch = Mathf.MoveTowards(goalPitch, wantPitch, 16f);
                nextTic = t + Random.Range(0.07f, 0.20f);
            }
            yaw = Mathf.MoveTowards(yaw, goalYaw, 330f * dt);
            pitch = Mathf.MoveTowards(pitch, goalPitch, 160f * dt);
            head.localRotation = Quaternion.Euler(pitch, yaw, stare ? 11f : -yaw * 0.06f);
        }

        // ---------------- La cámara ----------------

        private void Look(float t, float dt, float motion)
        {
            var size = new Vector2(Mathf.Max(1, Screen.width), Mathf.Max(1, Screen.height));
            Vector2 aim = new(Mathf.Clamp(lastPointer.x / size.x * 2f - 1f, -1f, 1f), Mathf.Clamp(lastPointer.y / size.y * 2f - 1f, -1f, 1f));
            drift = Vector2.Lerp(drift, aim, 1f - Mathf.Exp(-2.2f * dt));
            float enter = Mathf.Exp(-(t - born) * 0.9f);
            Vector3 offset = new(drift.x * 0.055f + Mathf.Sin(t * 0.21f) * 0.018f, drift.y * 0.030f + Mathf.Sin(t * 0.29f) * 0.010f, -0.38f * enter + Mathf.Sin(t * 0.17f) * 0.03f);
            view.transform.localPosition = viewHome + offset * motion;
            view.transform.localRotation = viewRest * Quaternion.Euler(-drift.y * 0.7f * motion, (drift.x * 1.1f + lean * 5f) * motion, Mathf.Sin(t * 0.23f) * 0.35f * motion);
        }
    }
}
