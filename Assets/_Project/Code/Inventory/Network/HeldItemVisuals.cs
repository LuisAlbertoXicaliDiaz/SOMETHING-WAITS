using System.Collections.Generic;
using SomethingWaits.World;
using UnityEngine;
using UnityEngine.Rendering;

namespace SomethingWaits.Inventory
{
    /// <summary>
    /// Enseña en la mano izquierda el objeto del hueco elegido, en el equipo del propietario y en los demás.
    /// Solo dibuja lo que dice el inventario replicado: nunca hay más de un objeto visible y cambiar de hueco no toca el contenido.
    /// </summary>
    [RequireComponent(typeof(PlayerInventory))]
    [DefaultExecutionOrder(40)] // antes que HandRig
    public sealed class HeldItemVisuals : MonoBehaviour, IHeldItem
    {
        [Tooltip("Palma de la mano izquierda: los modelos se colocan aquí.")]
        [SerializeField] private Transform palm;
        [SerializeField] private Transform grip;
        [SerializeField] private GameObject firstPersonArm;
        [Tooltip("Luz mínima para que el propietario distinga a oscuras lo que lleva.")]
        [SerializeField] private Light fill;
        [Tooltip("Cámara del propietario: al apuntar, la mira del arma se pone en su centro.")]
        [SerializeField] private Camera view;

        private readonly Dictionary<int, GameObject> models = new();
        private PlayerInventory inventory;
        private IVitals vitals;
        private int shown = InventoryModel.Empty;
        private Light handFlareLight;
        private AudioSource handFlareAudio;
        private GameObject handFlareGlow;
        private Material handFlareGlowMat;
        private ParticleSystem handFlareSparks;
        private ParticleSystem handFlareSmoke;
        private static Material cachedHandSparkMat;
        private static Material cachedHandSmokeMat;
        private static Texture2D cachedSoftParticleTex;
        private Vector3 palmRest;
        private Quaternion palmTurn;
        private float drawn, used = 9f;
        private const float DrawSeconds = 0.22f, UseSeconds = 0.45f;
        /// <summary>Guardar lo que lleva antes de sacar otra cosa, y alargar la mano para dejarlo en el suelo.</summary>
        public const float StowSeconds = 0.16f, ReleaseSeconds = 0.34f;
        private float leaving = -1f;  // tiempo desde que empezó a guardar o soltar; negativo si no
        private bool releasing;       // ya no está en el inventario: se suelta, no se guarda
        /// <summary>Apuntar: tiempo en llevar el arma al centro, distancia de la mira al ojo (m) y cuánto se cierra la vista.</summary>
        private const float AimSeconds = 0.16f, AimDistance = 0.26f, AimZoom = 0.82f;
        private float aim, baseFov;
        private bool zoomed;

        /// <summary>Pruebas: apunta sin pulsar nada.</summary>
        public bool AimForTests { get; set; }
        /// <summary>0 = a la cadera, 1 = con la mira en el centro de la vista (solo el propietario).</summary>
        public float AimAmount => aim;
        /// <summary>Al usar algo la mano se adelanta esto (m). Cabe en el margen que HandRig guarda ante las paredes.</summary>
        private static readonly Vector3 UseReach = new(0.02f, 0.015f, 0.055f);

        /// <summary>Haciendo el gesto de usar (pruebas).</summary>
        public bool IsUsing => used < UseSeconds;

        /// <summary>Id del objeto que se ve en la mano izquierda (0 = ninguno).</summary>
        public int ShownId => shown;
        public bool ShowsItem => shown != InventoryModel.Empty;
        public Transform ItemGrip => grip;
        public bool EquipmentSelected => Selected() is { Kind: ItemKind.Flashlight };

        /// <summary>Modelos activos a la vez (pruebas: como mucho uno).</summary>
        public int ActiveModels
        {
            get
            {
                int n = 0;
                foreach (var m in models.Values) if (m != null && m.activeSelf) n++;
                return n;
            }
        }

        private ItemDefinition Selected() => inventory.Catalog != null ? inventory.Catalog.Get(inventory.HeldItemId) : null;

        private void Awake()
        {
            inventory = GetComponent<PlayerInventory>();
            vitals = GetComponent<IVitals>();
            palmRest = palm.localPosition;
            palmTurn = palm.localRotation;
            gameObject.AddComponent<HeldItemAim>();
            firstPersonArm.SetActive(false);
            fill.enabled = false;
        }

        private void LateUpdate()
        {
            bool fallen = vitals != null && vitals.IsDowned;
            var item = inventory.IsSpawned && !fallen ? Selected() : null;
            int wanted = item != null && item.Kind != ItemKind.Flashlight ? item.Id : InventoryModel.Empty;
            // Primero se guarda (o se suelta) lo que hay en la mano y solo después sale lo nuevo. Derribado, se cae al momento.
            if (wanted != shown && shown != InventoryModel.Empty && !fallen && inventory.IsSpawned)
            {
                if (leaving < 0f)
                {
                    leaving = 0f;
                    releasing = !Carries(shown);
                }
                leaving += Time.deltaTime;
                if (leaving < (releasing ? ReleaseSeconds : StowSeconds))
                {
                    var held = inventory.Catalog != null ? inventory.Catalog.Get(shown) : null;
                    if (held != null)
                    {
                        Pose(held);
                        if (releasing && leaving > ReleaseSeconds * 0.55f && models.TryGetValue(shown, out var gone) && gone != null) gone.SetActive(false);
                        Finish(null);
                        StopHandFlare();
                        return;
                    }
                }
            }
            leaving = -1f;
            if (wanted != shown)
            {
                if (models.TryGetValue(shown, out var old) && old != null) old.SetActive(false);
                shown = wanted;
                if (wanted != InventoryModel.Empty) ModelOf(item).SetActive(true);
                drawn = 0f;
                used = 9f;
            }
            Pose(item);
            Finish(item);
            UpdateHandFlare(item);
        }

        /// <summary>Luz roja, brillo, chispas, humo y chisporroteo cuando el jugador lleva una bengala encendida en la mano.</summary>
        private void UpdateHandFlare(ItemDefinition item)
        {
            GameObject go = null;
            bool lit = item != null && item.Kind == ItemKind.Flare && inventory.IsHoldingLitFlare && models.TryGetValue(shown, out go) && go != null && go.activeSelf;
            if (!lit)
            {
                StopHandFlare();
                return;
            }

            if (handFlareLight == null)
            {
                var tip = new GameObject("BengalaMano_Llama");
                tip.transform.SetParent(palm, false);
                handFlareGlow = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                handFlareGlow.name = "Llama";
                if (handFlareGlow.TryGetComponent(out Collider c)) Destroy(c);
                handFlareGlow.transform.SetParent(tip.transform, false);
                handFlareGlow.transform.localScale = Vector3.one * 0.042f;
                var shader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color");
                if (shader != null)
                {
                    handFlareGlowMat = new Material(shader) { name = "HandFlareGlow", hideFlags = HideFlags.HideAndDontSave };
                    handFlareGlowMat.color = new Color(1f, 0.30f, 0.18f, 1f);
                    handFlareGlow.GetComponent<Renderer>().sharedMaterial = handFlareGlowMat;
                }
                handFlareGlow.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;

                handFlareLight = tip.AddComponent<Light>();
                handFlareLight.type = LightType.Point;
                handFlareLight.color = new Color(1f, 0.20f, 0.12f, 1f);
                handFlareLight.shadows = LightShadows.None;

                handFlareAudio = tip.AddComponent<AudioSource>();
                handFlareAudio.playOnAwake = false;
                handFlareAudio.spatialBlend = 1f;
                handFlareAudio.rolloffMode = AudioRolloffMode.Linear;
                handFlareAudio.minDistance = 1f;
                handFlareAudio.maxDistance = 12f;
                handFlareAudio.loop = true;

                // Pocas chispas y poco humo saliendo de la punta (+Y de la malla), sin tapar la vista en primera persona.
                handFlareSparks = CreateHandParticles(tip.transform, "ChispasMano", EnsureHandSparkMaterial(),
                    new Color(1f, 0.38f, 0.18f, 1f), rate: 12f, lifetime: 0.30f, size: 0.015f, speed: 0.72f, gravity: 0.35f, maxParticles: 24);
                handFlareSmoke = CreateHandParticles(tip.transform, "HumoMano", EnsureHandSmokeMaterial(),
                    new Color(0.76f, 0.66f, 0.66f, 0.18f), rate: 4.5f, lifetime: 0.90f, size: 0.055f, speed: 0.22f, gravity: -0.07f, maxParticles: 16);
            }

            // Punta de la bengala: delante y arriba respecto a la palma, lejos de la cara.
            Transform flareTip = handFlareLight.transform;
            flareTip.SetParent(go.transform.childCount > 0 ? go.transform.GetChild(0) : go.transform, false); // la malla va girada dentro del modelo
            flareTip.localPosition = new Vector3(0f, 0.165f, 0f);
            flareTip.localRotation = Quaternion.Euler(-90f, 0f, 0f); // eje +Z del cono apunta hacia +Y de la bengala (fuera de la punta)
            inventory.HeldFlareWorldPosition = flareTip.position;

            var s = inventory.FlareConfig;
            float intensity = inventory.LitFlareIntensity;
            bool burning = intensity > 0.001f;
            float pulse = AccessibilityPreferences.ReduceFlicker
                ? 0.90f + 0.10f * Mathf.Sin(Time.time * 1.9f)
                : 0.78f + 0.22f * Mathf.PerlinNoise(Time.time * 17f, 1.37f);

            handFlareLight.enabled = burning;
            handFlareLight.intensity = s.LightIntensity * intensity * pulse;
            handFlareLight.range = s.VisualRange * Mathf.Lerp(0.45f, 1f, intensity);
            handFlareGlow.SetActive(burning);
            handFlareGlow.transform.localScale = Vector3.one * (0.042f * Mathf.Lerp(0.45f, 1.05f, intensity * pulse));
            ToggleHandParticles(handFlareSparks, burning);
            ToggleHandParticles(handFlareSmoke, burning);

            if (!handFlareAudio.isPlaying)
            {
                handFlareAudio.clip = ProceduralSounds.FlareBurn;
                if (handFlareAudio.clip != null) handFlareAudio.Play();
            }
            handFlareAudio.volume = 0.45f * intensity;
        }

        private void StopHandFlare()
        {
            if (inventory != null) inventory.HeldFlareWorldPosition = Vector3.zero;
            if (handFlareLight != null) handFlareLight.enabled = false;
            if (handFlareGlow != null) handFlareGlow.SetActive(false);
            if (handFlareAudio != null && handFlareAudio.isPlaying) handFlareAudio.Stop();
            ToggleHandParticles(handFlareSparks, false);
            ToggleHandParticles(handFlareSmoke, false);
        }

        private static void ToggleHandParticles(ParticleSystem ps, bool on)
        {
            if (ps == null) return;
            var emission = ps.emission;
            if (emission.enabled != on) emission.enabled = on;
            if (on && !ps.isPlaying) ps.Play();
            else if (!on && ps.isPlaying) ps.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }

        private static ParticleSystem CreateHandParticles(Transform parent, string name, Material mat, Color color,
            float rate, float lifetime, float size, float speed, float gravity, int maxParticles)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = lifetime;
            main.startSpeed = speed;
            main.startSize = size;
            main.startColor = color;
            main.gravityModifier = gravity;
            main.maxParticles = maxParticles;

            var emission = ps.emission;
            emission.enabled = false;
            emission.rateOverTime = rate;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 26f;
            shape.radius = 0.008f;

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            if (renderer != null && mat != null)
            {
                renderer.sharedMaterial = mat;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
            }
            return ps;
        }

        private static Texture2D EnsureSoftParticleTexture()
        {
            if (cachedSoftParticleTex != null) return cachedSoftParticleTex;
            const int n = 32;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, mipChain: false)
            {
                name = "HandFlareParticleDot",
                hideFlags = HideFlags.HideAndDontSave,
                wrapMode = TextureWrapMode.Clamp,
            };
            var px = new Color[n * n];
            float half = (n - 1) * 0.5f;
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float dx = (x - half) / half, dy = (y - half) / half;
                    float a = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
                    px[y * n + x] = new Color(1f, 1f, 1f, a * a);
                }
            tex.SetPixels(px);
            tex.Apply();
            return cachedSoftParticleTex = tex;
        }

        private static Material EnsureHandSparkMaterial()
        {
            if (cachedHandSparkMat != null) return cachedHandSparkMat;
            var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null) return null;
            var mat = new Material(shader) { name = "HandFlareSpark_Runtime", hideFlags = HideFlags.HideAndDontSave };
            mat.SetTexture("_BaseMap", EnsureSoftParticleTexture());
            mat.SetColor("_BaseColor", new Color(3.2f, 1.5f, 0.55f, 1f));
            mat.SetFloat("_Surface", 1f);
            mat.SetFloat("_Blend", 2f);
            mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            mat.SetFloat("_DstBlend", (float)BlendMode.One);
            mat.SetFloat("_ZWrite", 0f);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = (int)RenderQueue.Transparent;
            return cachedHandSparkMat = mat;
        }

        private static Material EnsureHandSmokeMaterial()
        {
            if (cachedHandSmokeMat != null) return cachedHandSmokeMat;
            var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null) return null;
            var mat = new Material(shader) { name = "HandFlareSmoke_Runtime", hideFlags = HideFlags.HideAndDontSave };
            mat.SetTexture("_BaseMap", EnsureSoftParticleTexture());
            mat.SetColor("_BaseColor", new Color(0.82f, 0.74f, 0.74f, 0.42f));
            mat.SetFloat("_Surface", 1f);
            mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            mat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            mat.SetFloat("_ZWrite", 0f);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = (int)RenderQueue.Transparent;
            return cachedHandSmokeMat = mat;
        }

        private bool Carries(int id)
        {
            for (int i = 0; i < inventory.Capacity; i++) if (inventory.GetItem(i) == id) return true;
            return false;
        }

        private void Finish(ItemDefinition item)
        {
            bool aiming = item != null && item.CanAim && inventory.IsOwner && view != null && (AimForTests || ControlInput.Held("Aim"));
            aim = Mathf.MoveTowards(aim, aiming ? 1f : 0f, Time.deltaTime / AimSeconds);
            Zoom();
            bool arm = ShowsItem && inventory.IsOwner;
            if (firstPersonArm.activeSelf != arm) firstPersonArm.SetActive(arm);
            fill.enabled = arm;
        }

        private void OnDisable()
        {
            if (zoomed && view != null) view.fieldOfView = baseFov;
            zoomed = false;
            aim = 0f;
            StopHandFlare();
        }

        private void Zoom()
        {
            if (view == null) return;
            if (aim > 0f && !zoomed)
            {
                baseFov = view.fieldOfView;
                zoomed = true;
            }
            if (!zoomed) return;
            view.fieldOfView = baseFov * Mathf.Lerp(1f, AimZoom, Mathf.SmoothStep(0f, 1f, aim));
            if (aim <= 0f)
            {
                view.fieldOfView = baseFov;
                zoomed = false;
            }
        }

        /// <summary>
        /// Después de HandRig, que balancea la mano (lo llama <see cref="HeldItemAim"/>): gira y mueve la mano para que la mira
        /// quede en el centro de la vista, que es por donde sale el dardo. La próxima pose la vuelve a calcular desde cero.
        /// </summary>
        internal void AlignSight()
        {
            var cam = view;
            if (cam == null || aim <= 0f || !models.TryGetValue(shown, out var go) || go == null || !go.activeSelf) return;
            var item = Selected();
            if (item == null || !item.CanAim) return;
            float s = Mathf.SmoothStep(0f, 1f, aim);
            var model = go.transform;
            var eye = cam.transform;
            Quaternion now = Quaternion.LookRotation(model.TransformDirection(item.SightForward), model.TransformDirection(item.SightUp));
            Quaternion wanted = Quaternion.LookRotation(eye.forward, eye.up);
            palm.rotation = Quaternion.Slerp(Quaternion.identity, wanted * Quaternion.Inverse(now), s) * palm.rotation;
            Vector3 sight = model.TransformPoint(item.SightPoint);
            palm.position += (eye.position + eye.forward * AimDistance - sight) * s;
        }

        public void PlayUse()
        {
            if (ShowsItem && !IsUsing) used = 0f;
        }

        /// <summary>Mueve la mano entera, no el objeto dentro de ella: guante, brazo y objeto van siempre juntos.</summary>
        private void Pose(ItemDefinition item)
        {
            drawn = Mathf.MoveTowards(drawn, 1f, Time.deltaTime / DrawSeconds);
            used += Time.deltaTime;
            if (shown == InventoryModel.Empty)
            {
                palm.SetLocalPositionAndRotation(palmRest, palmTurn);
                return;
            }
            float away = 1f - Mathf.SmoothStep(0f, 1f, drawn), t = used / UseSeconds;
            float use = t < 1f ? Mathf.SmoothStep(0f, 1f, t / 0.3f) * (1f - Mathf.SmoothStep(0f, 1f, (t - 0.45f) / 0.55f)) : 0f;
            // Soltar: la mano se adelanta y baja, se abre girando la muñeca y vuelve vacía.
            float release = 0f;
            if (leaving >= 0f)
            {
                if (releasing) release = Mathf.Sin(Mathf.Clamp01(leaving / ReleaseSeconds) * Mathf.PI);
                else away = Mathf.SmoothStep(0f, 1f, leaving / StowSeconds); // guardar es sacar al revés
            }
            palm.localPosition = palmRest + item.HandPosition + UseReach * use + new Vector3(0f, -0.16f, -0.04f) * away + new Vector3(0.02f, -0.07f, 0.13f) * release;
            palm.localRotation = palmTurn * Quaternion.Euler(item.HandEuler) * Quaternion.Euler(item.UseEuler * use + new Vector3(22f, 0f, 0f) * away + new Vector3(28f, 0f, -35f) * release);
        }

        private GameObject ModelOf(ItemDefinition item)
        {
            if (models.TryGetValue(item.Id, out var made) && made != null) return made;
            GameObject go;
            if (item.Model != null) go = Instantiate(item.Model, palm, false);
            else
            {
                go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                go.transform.SetParent(palm, false);
            }
            go.name = "EnMano_" + item.DisplayName;
            go.transform.localPosition = item.HeldPosition;
            go.transform.localRotation = Quaternion.Euler(item.HeldEuler);
            go.transform.localScale = item.Model != null ? Vector3.one * item.HeldScale : Vector3.one * 0.08f;
            // Es un dibujo: no choca, no proyecta sombra y no se puede apuntar a él.
            foreach (var c in go.GetComponentsInChildren<Collider>(true)) { c.enabled = false; Destroy(c); }
            foreach (var r in go.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = ShadowCastingMode.Off;
            go.SetActive(false);
            return models[item.Id] = go;
        }
    }
}
