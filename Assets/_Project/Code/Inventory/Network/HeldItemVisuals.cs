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
    public sealed partial class HeldItemVisuals : MonoBehaviour, IHeldItem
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
        private IRechargeable torch;
        private int shown = InventoryModel.Empty;
        private Light handFlareLight;
        private AudioSource handFlareAudio;
        private GameObject handFlareGlow;
        private Material handFlareGlowMat;
        private ParticleSystem handFlareSparks;
        private ParticleSystem handFlareSmoke;
        private GameObject handVialRig;
        private Transform handVialLiquid;
        private Material handVialLiquidMat;
        private Light handVialLight;
        private readonly Transform[] handVialBubbles = new Transform[8];
        private Material handVialBubbleMat;
        private AudioSource handVialAudio;
        private float handVialSmoothLevel;
        private float handVialRise;
        private float handVialNextClinkAt;
        private Vector3 handVialBasePos;
        private Quaternion handVialBaseRot;
        private static Material cachedHandSparkMat;
        private static Material cachedHandSmokeMat;
        private static Material cachedVialLabelMat;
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
        private const float AimSeconds = 0.16f, LongAimSeconds = 0.26f, AimDistance = 0.26f, AimZoom = 0.82f;
        private float aim, baseFov;
        private bool zoomed;

        /// <summary>Apuntando con el arma, visto desde cualquier equipo.</summary>
        public bool IsAiming { get; private set; }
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
        public string ShownName => ShowsItem && inventory.Catalog != null && inventory.Catalog.Get(shown) is { } d ? d.DisplayName : null;
        public Transform ItemGrip => grip;
        public bool ReadsItem => ShowsItem && inventory.Catalog != null && inventory.Catalog.Get(shown) is { ReadInHand: true };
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

        /// <summary>
        /// Lo elegido. Y los demás ven además, en su mano libre, la llave, tarjeta o credencial que lleva encima: antes iba pegada al pecho, enorme, atravesada
        /// por la ropa y siempre roja (usuario, 2026-12-31). Cambiando la batería necesita las dos manos.
        /// </summary>
        private ItemDefinition Seen()
        {
            if (inventory.IsSpawned && TransferMission.IsCarrying(inventory.OwnerClientId)) return null; // las dos manos, en la cápsula
            var item = Selected();
            // Cambiar la pila ocupa las dos manos: guarda lo que llevaba. En la vista propia, la izquierda hace el cambio (HandRig.Battery).
            changing = torch != null && torch.IsRecharging ? changing + Time.deltaTime : 0f;
            packing = inventory.IsOwner && changing > PackOut && changing < PackIn && Spare() != null;
            if (changing > 0f) return packing ? Spare() : null;
            if (inventory.IsOwner || inventory.Catalog == null || item != null && item.Kind != ItemKind.Flashlight) return item;
            ItemDefinition key = null;
            for (int i = 0; i < inventory.Capacity; i++)
                if (inventory.Catalog.Get(inventory.GetItem(i)) is { Kind: ItemKind.Key or ItemKind.Credential } one && (key == null || one.Id == shown)) key = one; // la que ya enseñaba, si la conserva
            return key != null ? key : item;
        }

        private ItemDefinition Spare()
        {
            for (int i = 1; pack == null && inventory.Catalog != null && i <= inventory.Catalog.Count; i++)
                if (inventory.Catalog.Get(i) is { Kind: ItemKind.Battery } one) pack = one;
            return pack;
        }

        private ItemDefinition pack;
        private float changing;
        private bool packing, packed; // la izquierda está cambiando la pila: ahora y en el fotograma anterior
        private const float PackOut = 0.18f, PackIn = 2.74f; // segundos del cambio: sube la mano, ya sin lo que llevaba, y vuelve a estar fuera de la vista
        public Transform Pack => packing && ShowsItem && models.TryGetValue(shown, out var spare) && spare != null ? spare.transform : null;

        private void Awake()
        {
            inventory = GetComponent<PlayerInventory>();
            vitals = GetComponent<IVitals>();
            torch = GetComponent<IRechargeable>();
            palmRest = palm.localPosition;
            palmTurn = palm.localRotation;
            gameObject.AddComponent<HeldItemAim>();
            inventory.ShotgunShown += OnShotgun;
            firstPersonArm.SetActive(false);
            fill.enabled = false;
        }

        private void LateUpdate()
        {
            bool fallen = vitals != null && vitals.IsDowned;
            var item = inventory.IsSpawned && !fallen ? Seen() : null;
            if (item == null) packing &= changing > PackOut && !fallen;
            int wanted = item != null && item.Kind != ItemKind.Flashlight ? item.Id : InventoryModel.Empty;
            // La mano que cambia la pila entra y sale por debajo de la vista: no hay nada que guardar ni que sacar. La pila la dibuja la linterna (TorchBattery).
            if (packing != packed)
            {
                if (models.TryGetValue(shown, out var before) && before != null) Draw(before, true);
                packed = packing;
                if (models.TryGetValue(shown, out before) && before != null) before.SetActive(false);
                shown = InventoryModel.Empty;
                leaving = -1f;
            }
            // Primero se guarda (o se suelta) lo que hay en la mano y solo después sale lo nuevo. Derribado, se cae al momento.
            if (wanted != shown && shown != InventoryModel.Empty && !fallen && inventory.IsSpawned)
            {
                if (leaving < 0f)
                {
                    leaving = 0f;
                    releasing = !Carries(shown) && changing <= 0f; // la pila que gasta no la suelta: la mete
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
                        StopHandVial();
                        return;
                    }
                }
            }
            leaving = -1f;
            if (wanted != shown)
            {
                if (models.TryGetValue(shown, out var old) && old != null) old.SetActive(false);
                shown = wanted;
                if (wanted != InventoryModel.Empty)
                {
                    var model = ModelOf(item);
                    model.SetActive(true);
                    Draw(model, !packing);
                }
                drawn = 0f;
                used = 9f;
            }
            Pose(item);
            Finish(item);
            UpdateHandFlare(item);
            UpdateHandVial(item);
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

        /// <summary>
        /// Reacción viva del vial en mano (lejos / media / cerca) a partir del nivel replicado por el host.
        /// No emite estímulos ni da dirección ni identidad; el brillo y el tintineo son solo presentación local.
        /// </summary>
        private void UpdateHandVial(ItemDefinition item)
        {
            GameObject go = null;
            bool holding = item != null && item.EffectiveRole == MissionItemRole.Vial
                && models.TryGetValue(shown, out go) && go != null && go.activeSelf;
            if (!holding)
            {
                StopHandVial();
                return;
            }

            Transform meshRoot = go.transform.childCount > 0 ? go.transform.GetChild(0) : go.transform;
            if (handVialRig == null)
            {
                handVialRig = new GameObject("VialMano_Reaccion");
                handVialRig.transform.SetParent(meshRoot, false);

                var core = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                core.name = "LiquidoVivo";
                if (core.TryGetComponent(out Collider c)) Destroy(c);
                core.transform.SetParent(handVialRig.transform, false);
                core.transform.localPosition = new Vector3(0f, 0.046f, 0f);
                core.transform.localScale = new Vector3(0.0225f, 0.028f, 0.0225f);
                var shader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color");
                if (shader != null)
                {
                    handVialLiquidMat = new Material(shader) { name = "HandVialLiquid_Runtime", hideFlags = HideFlags.HideAndDontSave };
                    handVialLiquidMat.color = new Color(0.14f, 0.38f, 0.22f, 1f);
                    core.GetComponent<Renderer>().sharedMaterial = handVialLiquidMat;
                }
                core.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
                handVialLiquid = core.transform;

                handVialLight = handVialRig.AddComponent<Light>();
                handVialLight.type = LightType.Point;
                handVialLight.shadows = LightShadows.None;
                handVialLight.range = 0.85f;
                handVialLight.intensity = 0.08f;
                handVialLight.color = new Color(0.25f, 0.85f, 0.42f);

                handVialAudio = handVialRig.AddComponent<AudioSource>();
                handVialAudio.playOnAwake = false;
                handVialAudio.spatialBlend = 1f;
                handVialAudio.rolloffMode = AudioRolloffMode.Linear;
                handVialAudio.minDistance = 0.5f;
                handVialAudio.maxDistance = inventory.VialConfig.ClinkAudibleRange;
                handVialAudio.loop = false;

                CreateVialBubbles(handVialRig.transform);
                CreateVialLabelWrap(handVialRig.transform, EnsureVialLabelMaterial(ClearVialGlass(meshRoot)));
                handVialBasePos = go.transform.localPosition;
                handVialBaseRot = go.transform.localRotation;
            }
            else if (handVialRig.transform.parent != meshRoot)
            {
                handVialRig.transform.SetParent(meshRoot, false);
                handVialRig.transform.localPosition = Vector3.zero;
                handVialRig.transform.localRotation = Quaternion.identity;
            }

            if (!handVialRig.activeSelf) handVialRig.SetActive(true);

            var level = inventory.VialLevel;
            bool calmMotion = AccessibilityPreferences.ReduceFlicker;
            float target = (int)level;
            float smoothRate = calmMotion ? 1.0f : 4.5f;
            handVialSmoothLevel = Mathf.MoveTowards(handVialSmoothLevel, target, Time.deltaTime * smoothRate);

            float t = Time.time;
            float pulse = calmMotion
                ? 0.92f + 0.08f * Mathf.Sin(t * 1.1f)
                : level == VialReactionLevel.Agitated
                    ? 0.72f + 0.28f * Mathf.Sin(t * 9.5f)
                    : 0.85f + 0.15f * Mathf.Sin(t * 2.8f);

            // Lejos (0): verde apagado quieto · Media (1): verde más luminoso con burbujas · Cerca (2): oscuro y agitado.
            Color calmCol = new Color(0.17f, 0.46f, 0.25f, 1f);
            Color medCol = new Color(0.28f, 0.92f, 0.48f, 1f);
            Color nearCol = new Color(0.012f, 0.035f, 0.018f, 1f);
            Color liquidColor = handVialSmoothLevel <= 1f
                ? Color.Lerp(calmCol, medCol, handVialSmoothLevel)
                : Color.Lerp(medCol, nearCol, handVialSmoothLevel - 1f);
            if (handVialLiquidMat != null)
            {
                float mult = handVialSmoothLevel <= 1f
                    ? Mathf.Lerp(0.75f, 1.35f, handVialSmoothLevel) * pulse
                    : Mathf.Lerp(1.35f, 0.65f, handVialSmoothLevel - 1f) * pulse;
                handVialLiquidMat.color = new Color(liquidColor.r * mult, liquidColor.g * mult, liquidColor.b * mult, 1f);
            }

            if (handVialLight != null)
            {
                handVialLight.enabled = true;
                float baseIntensity = handVialSmoothLevel <= 1f
                    ? Mathf.Lerp(0.05f, 0.32f, handVialSmoothLevel)
                    : Mathf.Lerp(0.32f, 0.14f, handVialSmoothLevel - 1f);
                handVialLight.intensity = baseIntensity * pulse;
                handVialLight.color = handVialSmoothLevel <= 1f
                    ? new Color(0.28f, 0.95f, 0.46f)
                    : Color.Lerp(new Color(0.28f, 0.95f, 0.46f), new Color(0.12f, 0.42f, 0.18f), handVialSmoothLevel - 1f);
            }

            if (handVialLiquid != null)
            {
                float slosh = level == VialReactionLevel.Agitated ? (calmMotion ? 0.0008f : 0.0018f)
                    : level == VialReactionLevel.Stirring ? (calmMotion ? 0.0005f : 0.0012f) : 0f;
                float freq = level == VialReactionLevel.Agitated ? (calmMotion ? 4f : 22f) : 4.5f;
                handVialLiquid.localPosition = new Vector3(Mathf.Sin(t * freq) * slosh, 0.046f + Mathf.Cos(t * freq * 0.8f) * slosh * 0.6f, Mathf.Cos(t * freq * 1.15f) * slosh);
                float stretch = 1f + Mathf.Sin(t * freq * 1.3f) * (level == VialReactionLevel.Agitated ? 0.09f : level == VialReactionLevel.Stirring ? 0.03f : 0f);
                handVialLiquid.localScale = new Vector3(0.0225f, 0.028f * stretch, 0.0225f);
            }

            // Ligero temblor del propio vial en mano al agitarse (cerca).
            if (level == VialReactionLevel.Agitated)
            {
                float amp = calmMotion ? 0.0006f : 0.0026f;
                float w = calmMotion ? 5f : 26f;
                go.transform.localPosition = handVialBasePos + new Vector3(Mathf.Sin(t * w) * amp, Mathf.Cos(t * w * 1.17f) * amp * 0.6f, 0f);
                go.transform.localRotation = handVialBaseRot * Quaternion.Euler(Mathf.Sin(t * w * 0.9f) * (calmMotion ? 1f : 4.5f), 0f, Mathf.Cos(t * w * 1.1f) * (calmMotion ? 1f : 5.5f));
            }
            else
            {
                go.transform.localPosition = Vector3.Lerp(go.transform.localPosition, handVialBasePos, Time.deltaTime * 12f);
                go.transform.localRotation = Quaternion.Slerp(go.transform.localRotation, handVialBaseRot, Time.deltaTime * 12f);
            }

            // Burbujas pegadas al cristal que suben a lo largo del tubo: pocas y lentas en «media», muchas y rápidas en «cerca».
            int bubbles = level == VialReactionLevel.Agitated ? handVialBubbles.Length : level == VialReactionLevel.Stirring ? 4 : 0;
            float rise = level == VialReactionLevel.Agitated && !calmMotion ? 1.5f : 0.45f;
            handVialRise += Time.deltaTime * rise;
            if (handVialBubbleMat != null)
                handVialBubbleMat.color = level == VialReactionLevel.Agitated ? new Color(0.35f, 0.75f, 0.30f) : new Color(0.80f, 1.6f, 0.95f);
            for (int i = 0; i < handVialBubbles.Length; i++)
            {
                var bubble = handVialBubbles[i];
                if (bubble == null) continue;
                bool on = i < bubbles;
                if (bubble.gameObject.activeSelf != on) bubble.gameObject.SetActive(on);
                if (!on) continue;
                float turn = i * 2.4f, along = Mathf.Repeat(handVialRise * (0.8f + 0.09f * i) + i * 0.37f, 1f);
                bubble.localPosition = new Vector3(Mathf.Sin(turn) * 0.0120f, Mathf.Lerp(0.018f, 0.070f, along), Mathf.Cos(turn) * 0.0120f);
                bubble.localScale = Vector3.one * (0.0030f + 0.0006f * (i % 3));
            }

            // Tintineo contra el cristal en nivel 2 (no emite estímulos; subtítulo solo para vivos al alcance).
            if (level == VialReactionLevel.Agitated && handVialAudio != null)
            {
                float range = inventory.VialConfig.ClinkAudibleRange;
                handVialAudio.maxDistance = range;
                if (t >= handVialNextClinkAt)
                {
                    handVialNextClinkAt = t + (calmMotion ? 1.45f : Random.Range(0.92f, 1.35f));
                    var clip = ProceduralSounds.VialClink;
                    if (clip != null)
                    {
                        handVialAudio.pitch = Random.Range(0.94f, 1.07f);
                        handVialAudio.PlayOneShot(clip, 0.58f);
                    }
                    if (LocalPlayerCanReceiveVialSubtitle())
                        SoundSubtitles.ReportSpatial("Tintineo de cristal", handVialRig.transform.position, range);
                }
            }
            else if (handVialNextClinkAt > t + 0.2f)
            {
                handVialNextClinkAt = t;
            }
        }

        /// <summary>
        /// El verde fijo del modelo taparía al líquido que reacciona: en la mano se vuelve invisible.
        /// Devuelve el material del vial, para la etiqueta.
        /// </summary>
        private static Material ClearVialGlass(Transform meshRoot)
        {
            foreach (var part in meshRoot.GetComponentsInChildren<Renderer>(true))
                if (part.sharedMaterial != null && part.sharedMaterial.name is ("GlassGreen" or "GlowGreen")) part.gameObject.SetActive(false);
            return meshRoot.TryGetComponent(out Renderer body) ? body.sharedMaterial : null;
        }

        private static bool LocalPlayerCanReceiveVialSubtitle()
        {
            var nm = Unity.Netcode.NetworkManager.Singleton;
            var local = nm != null && nm.LocalClient != null ? nm.LocalClient.PlayerObject : null;
            if (local == null) return false;
            return !(local.TryGetComponent(out IVitals v) && v.IsDead);
        }

        private void StopHandVial()
        {
            if (handVialRig != null && handVialRig.activeSelf) handVialRig.SetActive(false);
            if (handVialLight != null) handVialLight.enabled = false;
            if (handVialAudio != null && handVialAudio.isPlaying) handVialAudio.Stop();
            handVialSmoothLevel = 0f;
        }

        private void CreateVialBubbles(Transform parent)
        {
            handVialBubbleMat = handVialLiquidMat != null ? new Material(handVialLiquidMat) { name = "HandVialBubble", hideFlags = HideFlags.HideAndDontSave } : null;
            for (int i = 0; i < handVialBubbles.Length; i++)
            {
                var ball = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                ball.name = "Burbuja";
                if (ball.TryGetComponent(out Collider c)) Destroy(c);
                ball.transform.SetParent(parent, false);
                var r = ball.GetComponent<Renderer>();
                if (handVialBubbleMat != null) r.sharedMaterial = handVialBubbleMat;
                r.shadowCastingMode = ShadowCastingMode.Off;
                ball.SetActive(false);
                handVialBubbles[i] = ball.transform;
            }
        }

        private void OnDestroy()
        {
            if (inventory != null) inventory.ShotgunShown -= OnShotgun;
            if (flash != null) Destroy(flash.gameObject);
            if (handVialLiquidMat != null) Destroy(handVialLiquidMat);
            if (handVialBubbleMat != null) Destroy(handVialBubbleMat);
        }

        /// <summary>
        /// Etiqueta legible al tener el vial en la mano (Parte 3): «MUESTRA 07 · NO AGITAR» y, a mano, «no está muerta».
        /// Envuelve el cilindro en 2 caras para leerse claramente en primera persona sin cambiar la malla base del pickup.
        /// </summary>
        private static void CreateVialLabelWrap(Transform parent, Material mat)
        {
            if (mat == null) return;
            const int segs = 24, repeats = 3; // tres copias alrededor: siempre hay una de cara al jugador
            const float radius = 0.0172f, y0 = 0.081f, y1 = 0.116f; // en la parte vacía del tubo: no tapa el líquido
            var verts = new Vector3[(segs + 1) * 2];
            var uvs = new Vector2[(segs + 1) * 2];
            var tris = new int[segs * 6];
            for (int i = 0; i <= segs; i++)
            {
                float turn = i / (float)segs, a = turn * Mathf.PI * 2f;
                float x = Mathf.Sin(a) * radius, z = Mathf.Cos(a) * radius;
                verts[i * 2] = new Vector3(x, y0, z);
                verts[i * 2 + 1] = new Vector3(x, y1, z);
                // El tubo va tumbado en la mano con el tapón a la izquierda: el texto corre del tapón al fondo.
                uvs[i * 2] = new Vector2(1f, -turn * repeats);
                uvs[i * 2 + 1] = new Vector2(0f, -turn * repeats);
            }
            for (int i = 0; i < segs; i++)
            {
                int b = i * 2, q = i * 6;
                tris[q] = b; tris[q + 1] = b + 2; tris[q + 2] = b + 1;
                tris[q + 3] = b + 2; tris[q + 4] = b + 3; tris[q + 5] = b + 1;
            }
            var mesh = new Mesh { name = "VialLabelWrap", hideFlags = HideFlags.HideAndDontSave, vertices = verts, uv = uvs, triangles = tris };
            mesh.RecalculateNormals();

            var labelGo = new GameObject("EtiquetaMuestra07");
            labelGo.transform.SetParent(parent, false);
            labelGo.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = labelGo.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
        }

        private static Material EnsureVialLabelMaterial(Material paper)
        {
            if (cachedVialLabelMat != null) return cachedVialLabelMat;
            if (paper == null) return null;
            const int size = 192;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, mipChain: true)
            {
                name = "VialLabel07_Runtime",
                hideFlags = HideFlags.HideAndDontSave,
                filterMode = FilterMode.Trilinear,
                wrapMode = TextureWrapMode.Repeat,
                anisoLevel = 4,
            };
            var px = new Color32[size * size];
            var cream = new Color32(226, 219, 198, 255);
            var stripe = new Color32(205, 160, 38, 255);
            var ink = new Color32(22, 22, 26, 255);
            var handInk = new Color32(138, 22, 20, 255);
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++) px[y * size + x] = y >= size - 14 ? stripe : cream;
            PixelFont.DrawText(px, size, size, "MUESTRA 07", 12, 148, 3, ink);
            PixelFont.DrawText(px, size, size, "NO AGITAR", 12, 112, 2, ink);
            PixelFont.DrawText(px, size, size, "no está muerta", 10, 64, 2, handInk, italic: true);
            tex.SetPixels32(px);
            tex.Apply(updateMipmaps: true);

            // Copia del papel del propio vial: recibe la luz de la sala y no brilla a oscuras.
            var mat = new Material(paper) { name = "VialLabel07Mat_Runtime", hideFlags = HideFlags.HideAndDontSave };
            mat.SetTexture("_BaseMap", tex);
            mat.SetTextureScale("_BaseMap", Vector2.one);
            mat.SetColor("_BaseColor", Color.white);
            foreach (string baked in new[] { "_BumpMap", "_MetallicGlossMap", "_OcclusionMap" }) mat.SetTexture(baked, null); // son de las otras piezas del vial
            foreach (string k in new[] { "_NORMALMAP", "_METALLICSPECGLOSSMAP", "_OCCLUSIONMAP" }) mat.DisableKeyword(k);
            mat.SetFloat("_Metallic", 0f);
            mat.SetFloat("_Smoothness", 0.25f);
            return cachedVialLabelMat = mat;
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

        private static void Draw(GameObject model, bool on)
        {
            foreach (var r in model.GetComponentsInChildren<Renderer>(true)) r.enabled = on;
        }

        private void Finish(ItemDefinition item)
        {
            UpdateGun();
            bool weapon = item != null && item.CanAim, own = inventory.IsOwner;
            IsAiming = weapon && ReloadClock < 0f && (AimForTests || (own ? view != null && ControlInput.Held("Aim") : inventory.IsAiming));
            if (own) inventory.ShowAiming(IsAiming);
            // Llevar la mira al centro de la vista es solo para quien la mira; el cuerpo que ven los demás lo levanta HandRig.
            aim = Mathf.MoveTowards(aim, IsAiming && own && view != null ? 1f : 0f, Time.deltaTime / (Gun != null ? LongAimSeconds : AimSeconds));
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
            IsAiming = false;
            StopHandFlare();
            StopHandVial();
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
            // Un arma larga sube en arco, con la boca algo caída, y se asienta en el hombro.
            if (Gun != null && s < 1f) palm.SetPositionAndRotation(palm.position - eye.up * (0.030f * Mathf.Sin(s * Mathf.PI)), Quaternion.AngleAxis(5f * Mathf.Sin(s * Mathf.PI), eye.right) * palm.rotation);
        }

        /// <summary>El arma y la mano son rígidas entre sí: se gira y se mueve la mano hasta que la mira queda donde se pide.</summary>
        public bool AimPose(Vector3 sight, Quaternion look, out Pose hand)
        {
            hand = default;
            var item = inventory.Catalog != null && ShowsItem ? inventory.Catalog.Get(shown) : null;
            if (item == null || !item.CanAim || !models.TryGetValue(shown, out var go) || go == null) return false;
            var model = go.transform;
            Quaternion now = Quaternion.LookRotation(model.TransformDirection(item.SightForward), model.TransformDirection(item.SightUp));
            Quaternion turn = look * Quaternion.Inverse(now);
            hand = new Pose(sight - turn * (model.TransformPoint(item.SightPoint) - palm.position), turn * palm.rotation);
            return true;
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
            float flat = Mathf.Clamp01(Mathf.Cos(item.HandEuler.x * Mathf.Deg2Rad)); // lo que va derecho se suelta empujando, sin volcar la muñeca
            palm.localPosition = palmRest + item.HandPosition + UseReach * use + new Vector3(0f, -0.16f, -0.04f) * away + new Vector3(0.02f, -0.07f, 0.13f + 0.05f * (1f - flat)) * release;
            palm.localRotation = palmTurn * Quaternion.Euler(item.HandEuler) * Quaternion.Euler(item.UseEuler * use + new Vector3(22f, 0f, 0f) * away + new Vector3(28f, 0f, -35f) * (release * flat));
            PoseGun();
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
