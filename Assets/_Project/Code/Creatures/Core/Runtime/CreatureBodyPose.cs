using System.Collections.Generic;
using UnityEngine;

namespace SomethingWaits.Creatures.Core
{
    /// <summary>
    /// Posturas que se ponen encima de la animación de cada criatura (después de su animador, orden 100), en todos los equipos
    /// y solo con lo que ya se replica:
    /// · Reptar dentro de un conducto agachado (<see cref="CreatureAgent.IsCrawling"/>): tumbada hacia delante y pegada al suelo.
    /// · Aturdida por un dardo (<see cref="CreatureAgent.TryGetStun"/>): respingo, se tambalea, se viene abajo a su manera
    ///   (el Cabrío de rodillas, el Trepador caído del techo y temblando en el suelo, el Rastreador de costado con espasmos…),
    ///   respira con fuerza, con el dardo clavado, y al rehacerse sacude la cabeza.
    /// · Comer del comedero del Bioterio: dobla la espalda y el cuello hasta meter la cabeza dentro, sin mover los pies.
    /// Trabaja con los huesos de sus mallas, así que sirve para las seis. Es solo dibujo y sonido.
    /// </summary>
    [DefaultExecutionOrder(110)]
    [DisallowMultipleComponent]
    public sealed class CreatureBodyPose : MonoBehaviour
    {
        /// <summary>Altura máxima del cuerpo reptando: el conducto mide 1,25 m por dentro.</summary>
        public const float MaxCrawlHeight = 1.0f;
        private const float CrawlBlend = 0.35f;
        private const float StunIn = 0.45f, StunOut = 1.1f;

        /// <summary>Cómo se viene abajo cada una.</summary>
        private readonly struct Collapse
        {
            public readonly float Tilt, Roll, Drop, Sway, Spasm, Pitch;
            public Collapse(float tilt, float roll, float drop, float sway, float spasm, float pitch)
            { Tilt = tilt; Roll = roll; Drop = drop; Sway = sway; Spasm = spasm; Pitch = pitch; }
        }

        private static Collapse For(CreatureDefinition d) => d == null ? new Collapse(20f, 0f, 0.15f, 6f, 0f, 1f) : d.GetType().Name switch
        {
            "GoatDefinition" => new Collapse(30f, 5f, 0.42f, 4f, 0.2f, 0.78f),      // de rodillas, cuernos al suelo
            "SwineDefinition" => new Collapse(0f, 7f, 0f, 2.5f, 0.5f, 0.72f),       // se le doblan las patas (lo hace su animador) y tiembla en el suelo
            "ClimberDefinition" => new Collapse(3f, 5f, 0f, 2.5f, 1f, 1.25f),     // cae del techo (lo hace su cuerpo) y se queda temblando en el suelo
            "TrackerDefinition" => new Collapse(10f, 34f, 0.4f, 4f, 1f, 0.9f),      // ya va a cuatro patas: se derrumba de costado, con espasmos
            "HoundDefinition" => new Collapse(6f, 40f, 0.22f, 4f, 1f, 0.95f),       // cae de costado, pataleando
            "ResidentDefinition" => new Collapse(26f, 8f, 0.16f, 7f, 0f, 0.7f),     // encorvado, brazos colgando
            "GuestDefinition" => new Collapse(24f, 11f, 0.12f, 9f, 0.15f, 1f),       // se apoya, se balancea
            "ObserverDefinition" => new Collapse(16f, 7f, 0.05f, 10f, 0f, 1.12f),    // se mece, sin caer
            _ => new Collapse(20f, 0f, 0.15f, 6f, 0f, 1f),
        };

        private CreatureAgent agent;
        private Collapse collapse;
        private bool grazes; // el Cabrío
        private Transform[] tops = System.Array.Empty<Transform>();
        private Transform[] all = System.Array.Empty<Transform>();
        private Vector3[] savedPosition = System.Array.Empty<Vector3>();
        private Quaternion[] savedRotation = System.Array.Empty<Quaternion>();
        // Lo que se dobla para comer, de la espalda a la cabeza.
        private Transform[] neck = System.Array.Empty<Transform>();
        private Quaternion[] savedNeck = System.Array.Empty<Quaternion>();
        private float[] bent = System.Array.Empty<float>();
        private Transform[] arms = System.Array.Empty<Transform>(); // vacío en las que se apoyan en ellos
        private Quaternion[] savedArms = System.Array.Empty<Quaternion>();
        private readonly Quaternion[] hang = new Quaternion[2];
        private float reach = 0.72f;
        private bool grazed;
        private bool applied, wasStunned;
        private float crawl, stun, meal;
        private int seed;

        private Transform dart;
        private AudioSource voice, breath;

        /// <summary>0 = de pie, 1 = reptando del todo.</summary>
        public float Amount => crawl;
        /// <summary>0 = normal, 1 = aturdida del todo.</summary>
        public float StunAmount => stun;
        /// <summary>El dardo se ve clavado.</summary>
        public bool DartShown => dart != null && dart.gameObject.activeSelf;
        /// <summary>Altura del punto más alto del cuerpo sobre los pies, tras aplicar la postura (pruebas).</summary>
        public float LastHeight { get; private set; }
        /// <summary>Cuánto ha bajado la postura lo más alto del cuerpo respecto a su animación, en el mismo fotograma (pruebas).</summary>
        public float LastLowered { get; private set; }
        /// <summary>Capturas: aturdida a mano, sin red (segundos desde el dardo; negativo = no).</summary>
        public float ShownStun { get; set; } = -1f;

        private void Awake()
        {
            agent = GetComponent<CreatureAgent>();
            collapse = For(agent != null ? agent.Definition : null);
            grazes = agent != null && agent.Definition != null && agent.Definition.GetType().Name == "GoatDefinition";
            var set = new HashSet<Transform>();
            foreach (var skin in GetComponentsInChildren<SkinnedMeshRenderer>(true))
                foreach (var b in skin.bones)
                    if (b != null && !b.name.StartsWith(CreatureDangle.Prefix)) set.Add(b); // la baba no cuenta para la altura ni para el suelo
            all = new Transform[set.Count];
            set.CopyTo(all);
            var top = new List<Transform>();
            foreach (var b in all)
                if (b.parent == null || !set.Contains(b.parent)) top.Add(b);
            tops = top.ToArray();
            savedPosition = new Vector3[tops.Length];
            savedRotation = new Quaternion[tops.Length];
            seed = Random.Range(0, 97);

            // Las que van a cuatro patas solo doblan el cuello: con la espalda se llevarían las manos por debajo del suelo.
            string kind = agent != null && agent.Definition != null ? agent.Definition.GetType().Name : "";
            bool onAllFours = kind is "TrackerDefinition" or "ClimberDefinition" or "SwineDefinition" or "HoundDefinition";
            string[] names = onAllFours ? new[] { "Neck", "Neck2", "Head" } : new[] { "Spine", "Chest", "Neck", "Neck2", "Head" };
            var bones = new List<Transform>();
            foreach (var n in names)
                foreach (var b in all)
                    if (b.name == n) { bones.Add(b); break; }
            if (bones.Count < 2 || bones[^1].name != "Head") return;
            neck = bones.ToArray();
            savedNeck = new Quaternion[neck.Length];
            bent = new float[neck.Length];
            if (onAllFours)
            {
                reach = 0.98f;
                return;
            }
            var hanging = new List<Transform>();
            foreach (var b in all) if (b.name is "LeftUpperArm" or "RightUpperArm") hanging.Add(b);
            arms = hanging.ToArray();
            savedArms = new Quaternion[arms.Length];
        }

        /// <summary>Antes de animar: actualiza la mezcla de gateo y deja los huesos como los dejó su animación.</summary>
        private void Update()
        {
            float dt = Time.deltaTime;
            bool crawling = agent != null && agent.IsCrawling && !agent.IsInDuct;
            crawl = Mathf.MoveTowards(crawl, crawling ? 1f : 0f, dt / CrawlBlend);
            if (grazed)
            {
                for (int i = 0; i < neck.Length; i++) neck[i].localRotation = savedNeck[i];
                for (int i = 0; i < arms.Length; i++) arms[i].localRotation = savedArms[i];
            }
            grazed = false;
            if (!applied) return;
            for (int i = 0; i < tops.Length; i++) tops[i].SetLocalPositionAndRotation(savedPosition[i], savedRotation[i]);
            applied = false;
        }

        private bool Stunned(out float elapsed, out float left, out Vector3 from)
        {
            if (ShownStun >= 0f)
            {
                elapsed = ShownStun;
                left = 10f - ShownStun;
                from = transform.forward;
                return left > 0f;
            }
            if (agent != null && agent.TryGetStun(out elapsed, out left, out from)) return true;
            elapsed = left = 0f;
            from = transform.forward;
            return false;
        }

        private void LateUpdate()
        {
            float dt = Time.deltaTime;
            bool stunned = Stunned(out float elapsed, out float left, out Vector3 from);
            stun = stunned ? Mathf.Min(Mathf.Clamp01(elapsed / StunIn), Mathf.Clamp01(left / StunOut)) : Mathf.MoveTowards(stun, 0f, dt / StunOut);
            if (stunned != wasStunned)
            {
                wasStunned = stunned;
                if (stunned) BeginStun(from);
                else EndStun();
            }
            if (breath != null) breath.volume = 0.55f * stun;
            if (all.Length == 0) return;

            float floor = transform.position.y;
            float raw = float.MinValue;
            foreach (var b in all) raw = Mathf.Max(raw, b.position.y);
            LastHeight = raw - floor;
            LastLowered = 0f;

            // El gateo ya lo hace el animador de cada criatura leyendo Amount; aquí solo se aplica el aturdimiento.
            // Comer agachada: el Cabrío ya tiene su propia animación.
            meal = Mathf.MoveTowards(meal, agent != null && agent.State == CreatureState.Feed && !grazes ? 1f : 0f, dt / 0.8f);
            if (meal > 0f && neck.Length > 0) Graze(Mathf.SmoothStep(0f, 1f, meal) * (1f - Mathf.SmoothStep(0f, 1f, stun)));
            if (stun <= 0f || tops.Length == 0) return;
            for (int i = 0; i < tops.Length; i++)
            {
                savedPosition[i] = tops[i].localPosition;
                savedRotation[i] = tops[i].localRotation;
            }
            applied = true;

            Vector3 pivot = Vector3.zero;
            foreach (var t in tops) pivot += t.position;
            pivot /= tops.Length;

            float ws = Mathf.SmoothStep(0f, 1f, stun);
            float tNow = elapsed + seed;
            // Respingo: echa el cuerpo atrás de golpe antes de venirse abajo.
            float flinch = stunned && elapsed < 0.35f ? Mathf.Sin(elapsed / 0.35f * Mathf.PI) * 14f : 0f;
            float sway = Mathf.Sin(tNow * 1.3f) * collapse.Sway + Mathf.Sin(tNow * 0.47f) * collapse.Sway * 0.4f;
            float breathe = Mathf.Sin(tNow * 2.6f) * 2.2f;
            float spasm = stunned && collapse.Spasm > 0f && Mathf.Repeat(tNow * 0.9f, 2.3f) < 0.16f ? Mathf.Sin(tNow * 70f) * 6f * collapse.Spasm : 0f;
            // Al rehacerse sacude la cabeza (el cuerpo entero, de lado a lado).
            float shake = left < StunOut && left > 0f ? Mathf.Sin(left * 30f) * 9f * (left / StunOut) : 0f;
            var turn = Quaternion.AngleAxis(sway * 0.35f * ws + shake, transform.up)
                * Quaternion.AngleAxis((collapse.Roll + sway) * ws + spasm, transform.forward)
                * Quaternion.AngleAxis((collapse.Tilt + breathe) * ws - flinch, transform.right);
            float drop = collapse.Drop * ws + Mathf.Sin(tNow * 2.6f) * 0.015f * ws;

            // Aturdida se desploma sobre el suelo que pisa, no sobre su centro: así baja aunque tenga los pies en el suelo.
            pivot.y = Mathf.Lerp(pivot.y, floor, ws);
            foreach (var t in tops) t.SetPositionAndRotation(pivot + turn * (t.position - pivot), turn * t.rotation);

            // Abajo, sin hundirse en el suelo.
            float high = float.MinValue, low = float.MaxValue;
            foreach (var b in all)
            {
                high = Mathf.Max(high, b.position.y);
                low = Mathf.Min(low, b.position.y);
            }
            float sunk = floor + 0.02f - low;
            if (sunk > 0f)
            {
                foreach (var t in tops) t.position += Vector3.up * sunk;
                high += sunk;
                low += sunk;
            }
            float room = Mathf.Max(0f, low - floor - 0.04f);
            float down = Mathf.Min(drop, room);
            foreach (var t in tops) t.position += Vector3.down * down;
            LastHeight = high - down - floor;
            LastLowered = raw - floor - LastHeight;
        }

        /// <summary>Lleva la cabeza al comedero que tiene delante, doblando cada hueso un poco y solo hacia delante o hacia atrás.</summary>
        private void Graze(float weight)
        {
            for (int i = 0; i < neck.Length; i++)
            {
                savedNeck[i] = neck[i].localRotation;
                bent[i] = 0f;
            }
            // Los brazos no siguen a la espalda: cuelgan como estaban, un poco hacia delante.
            for (int i = 0; i < arms.Length; i++)
            {
                savedArms[i] = arms[i].localRotation;
                hang[i] = arms[i].rotation;
            }
            grazed = true;
            float time = Time.time + seed;
            var head = neck[^1];
            Vector3 side = transform.right;
            Vector3 trough = transform.position + transform.forward * reach + Vector3.up * (0.62f + Mathf.Sin(time * 2.1f) * 0.05f);
            for (int turn = 0; turn < 5; turn++)
                for (int i = neck.Length - 2; i >= 0; i--)
                {
                    Vector3 now = Vector3.ProjectOnPlane(head.position - neck[i].position, side), want = Vector3.ProjectOnPlane(trough - neck[i].position, side);
                    if (now.sqrMagnitude < 1e-5f || want.sqrMagnitude < 1e-5f) continue;
                    float next = Mathf.Clamp(bent[i] + Mathf.Clamp(Vector3.SignedAngle(now, want, side), -18f, 18f), -10f, 62f);
                    neck[i].rotation = Quaternion.AngleAxis(next - bent[i], side) * neck[i].rotation;
                    bent[i] = next;
                }
            // El hocico abajo, arrancando a tirones.
            head.rotation = Quaternion.AngleAxis(Mathf.Sin(time * 9f) * 5f + Mathf.Sin(time * 3.3f) * 6f, side) * head.rotation;
            for (int i = 0; i < neck.Length; i++) neck[i].localRotation = Quaternion.Slerp(savedNeck[i], neck[i].localRotation, weight);
            for (int i = 0; i < arms.Length; i++) arms[i].rotation = Quaternion.AngleAxis(-22f * weight, side) * hang[i];
        }

        // ---------------- Dardo y sonido ----------------

        private void BeginStun(Vector3 from)
        {
            StickDart(from);
            var groan = Clip(Random.value < 0.5f ? "aturdido_quejido_1" : "aturdido_quejido_2");
            if (groan != null)
            {
                Source(ref voice, false);
                voice.pitch = collapse.Pitch * Random.Range(0.94f, 1.06f);
                voice.PlayOneShot(groan, 1f);
            }
            var breathing = Clip("aturdido_respiracion");
            if (breathing != null)
            {
                Source(ref breath, true);
                breath.clip = breathing;
                breath.pitch = collapse.Pitch;
                breath.volume = 0f;
                breath.time = Random.Range(0f, breathing.length * 0.9f);
                breath.Play();
            }
        }

        private void EndStun()
        {
            if (dart != null) dart.gameObject.SetActive(false);
            if (breath != null) breath.Stop();
        }

        private static readonly Dictionary<string, AudioClip> Clips = new();

        /// <summary>Opcional: si falta el archivo, sin sonido (y sin error).</summary>
        private static AudioClip Clip(string name)
        {
            if (!Clips.TryGetValue(name, out var clip)) Clips[name] = clip = Resources.Load<AudioClip>("Audio/" + name);
            return clip;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetClips() => Clips.Clear();

        private void Source(ref AudioSource source, bool loop)
        {
            if (source != null) return;
            source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = loop;
            source.spatialBlend = 1f;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.minDistance = 1.5f;
            source.maxDistance = 18f;
            source.dopplerLevel = 0f;
        }

        /// <summary>Clava el dardo en el hueso más cercano al pecho, por el lado del que vino; se mueve con el cuerpo.</summary>
        private void StickDart(Vector3 from)
        {
            if (all.Length == 0) return;
            if (dart == null) dart = BuildDart();
            float high = float.MinValue;
            foreach (var b in all) high = Mathf.Max(high, b.position.y);
            from.y = 0f;
            from = from.sqrMagnitude > 0.01f ? from.normalized : transform.forward;
            Vector3 chest = new Vector3(transform.position.x, Mathf.Lerp(transform.position.y, high, 0.62f), transform.position.z);
            Transform bone = all[0];
            float near = float.PositiveInfinity;
            foreach (var b in all)
            {
                // El tronco: cerca del eje del cuerpo, a la altura del pecho (no una mano ni una pierna).
                Vector3 off = b.position - chest;
                float k = (off.x * off.x + off.z * off.z) * 4f + off.y * off.y;
                if (k >= near) continue;
                near = k;
                bone = b;
            }
            // La punta, dentro del tronco junto al hueso; el penacho asoma por fuera.
            dart.SetParent(bone, false);
            var tilt = Quaternion.Euler(Random.Range(-18f, 12f), Random.Range(-20f, 20f), 0f);
            dart.SetPositionAndRotation(bone.position + from * 0.07f, Quaternion.LookRotation(-from) * tilt);
            dart.gameObject.SetActive(true);
        }

        private Transform BuildDart()
        {
            var root = new GameObject("Dardo_Clavado").transform;
            var source = GetComponentInChildren<SkinnedMeshRenderer>(true);
            var shaft = Part(root, PrimitiveType.Cylinder, new Vector3(0f, 0f, -0.05f), new Vector3(0.012f, 0.05f, 0.012f), new Color(0.62f, 0.64f, 0.66f), source, 0.8f);
            shaft.localRotation = Quaternion.Euler(90f, 0f, 0f);
            Part(root, PrimitiveType.Cube, new Vector3(0f, 0f, -0.115f), new Vector3(0.03f, 0.004f, 0.05f), new Color(0.75f, 0.08f, 0.06f), source, 0.1f);
            Part(root, PrimitiveType.Cube, new Vector3(0f, 0f, -0.115f), new Vector3(0.004f, 0.03f, 0.05f), new Color(0.75f, 0.08f, 0.06f), source, 0.1f);
            root.gameObject.SetActive(false);
            return root;
        }

        private static Transform Part(Transform parent, PrimitiveType shape, Vector3 at, Vector3 size, Color color, Renderer like, float metal)
        {
            var go = GameObject.CreatePrimitive(shape);
            Object.Destroy(go.GetComponent<Collider>());
            go.name = "Dardo";
            var t = go.transform;
            t.SetParent(parent, false);
            t.localPosition = at;
            t.localScale = size;
            var r = go.GetComponent<MeshRenderer>();
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            if (like != null && like.sharedMaterial != null)
            {
                var m = new Material(like.sharedMaterial);
                if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
                if (m.HasProperty("_Color")) m.SetColor("_Color", color);
                if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", null);
                if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metal);
                if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", Color.black);
                r.sharedMaterial = m;
            }
            return t;
        }
    }
}
