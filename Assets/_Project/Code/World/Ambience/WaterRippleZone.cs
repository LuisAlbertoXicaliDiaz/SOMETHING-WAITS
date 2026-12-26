using System.Collections.Generic;
using UnityEngine;

namespace SomethingWaits.World
{
    /// <summary>
    /// Ondas y chapoteos en el agua del sótano (Parte 4):
    /// solo se disparan cuando se mueve un jugador o una criatura real dentro del agua, nunca solos.
    /// Permite oír venir a las criaturas por el agua y ver sus ondas. Solo presentación local.
    /// Reutiliza un pool fijo de anillos y consulta PreyRegistry / CreaturePresenceRegistry (sin FindObjectsByType ni GC).
    /// </summary>
    public sealed class WaterRippleZone : MonoBehaviour
    {
        private const int MaxRipples = 16;
        private const float RippleLifetime = 0.85f;

        [SerializeField] private FloodedWaterZone zone;
        [SerializeField] private Material rippleMaterial;
        [SerializeField, Min(0.1f)] private float checkInterval = 0.36f;
        [Tooltip("Agua honda: las ondas salen a la altura de este objeto y no junto a los pies.")]
        [SerializeField] private bool onSurface;
        [Tooltip("Suena el chapoteo de los jugadores. Se quita donde ya lo ponen sus propios pasos.")]
        [SerializeField] private bool playerSplashes = true;

        private static readonly string[] SplashNames = { "pisada_agua_1", "pisada_agua_2", "pisada_agua_3", "pisada_agua_4" };
        private readonly Dictionary<Transform, Vector3> lastPos = new();
        private readonly List<Transform> staleKeys = new();
        private Transform[] ringPool;
        private float[] ringAges;
        private int activeRipples;
        private AudioClip[] splashClips;
        private AudioSource[] splashPool;
        private int poolIndex;
        private Mesh ringMesh;
        private float nextCheck;

        private void Awake()
        {
            ringMesh = BuildRingMesh();
            splashClips = new AudioClip[SplashNames.Length];
            for (int i = 0; i < SplashNames.Length; i++)
                splashClips[i] = SoundFiles.Get(SplashNames[i]);
            splashPool = new AudioSource[4];
            for (int i = 0; i < splashPool.Length; i++)
            {
                var go = new GameObject($"Chapoteo_{i}");
                go.transform.SetParent(transform, false);
                var src = go.AddComponent<AudioSource>();
                src.spatialBlend = 1f;
                src.rolloffMode = AudioRolloffMode.Logarithmic;
                src.minDistance = 1.5f;
                src.maxDistance = 18f;
                src.playOnAwake = false;
                splashPool[i] = src;
            }
            ringPool = new Transform[MaxRipples];
            ringAges = new float[MaxRipples];
            for (int i = 0; i < MaxRipples; i++) ringAges[i] = -1f;
        }

        private void Update()
        {
            if (activeRipples > 0)
            {
                float dt = Time.deltaTime;
                for (int i = 0; i < MaxRipples; i++)
                {
                    if (ringAges[i] < 0f) continue;
                    float age = ringAges[i] + dt;
                    var ring = ringPool[i];
                    if (age >= RippleLifetime || ring == null)
                    {
                        ringAges[i] = -1f;
                        activeRipples--;
                        if (ring != null) ring.gameObject.SetActive(false);
                        continue;
                    }
                    float s = Mathf.Lerp(0.25f, 1.45f, age / RippleLifetime);
                    ring.localScale = new Vector3(s, 1f, s);
                    ringAges[i] = age;
                }
            }

            if (zone == null || !zone.IsFlooded) return;
            float now = Time.time;
            if (now < nextCheck) return;
            nextCheck = now + checkInterval;

            var preys = PreyRegistry.All;
            for (int i = 0; i < preys.Count; i++)
            {
                var prey = preys[i];
                if (prey != null && prey.Root != null) TrackActor(prey.Root, isCreature: false);
            }
            var agents = CreaturePresenceRegistry.All;
            for (int i = 0; i < agents.Count; i++)
            {
                var agent = agents[i];
                if (agent != null) TrackActor(agent, isCreature: true);
            }

            // Limpia entradas de objetos destruidos de forma ocasional sin asignar durante el barrido normal.
            if (lastPos.Count > preys.Count + agents.Count + 4)
            {
                staleKeys.Clear();
                foreach (var kv in lastPos) if (kv.Key == null) staleKeys.Add(kv.Key);
                for (int i = 0; i < staleKeys.Count; i++) lastPos.Remove(staleKeys[i]);
            }
        }

        private void TrackActor(Transform t, bool isCreature)
        {
            Vector3 p = t.position;
            if (!zone.ContainsWaterAt(p)) return;
            if (lastPos.TryGetValue(t, out var prev) && (p - prev).sqrMagnitude < 0.16f) return;
            lastPos[t] = p;
            SpawnRipple(new Vector3(p.x, onSurface ? transform.position.y + 0.015f : p.y + 0.16f, p.z));
            if (isCreature || playerSplashes) PlaySplashAt(p, isCreature);
        }

        private void PlaySplashAt(Vector3 p, bool isCreature)
        {
            AudioClip clip = null;
            if (splashClips != null && splashClips.Length > 0)
                clip = splashClips[Random.Range(0, splashClips.Length)];
            if (clip == null) clip = ProceduralSounds.Splash;
            if (clip == null || splashPool == null || splashPool.Length == 0) return;

            var src = splashPool[poolIndex++ % splashPool.Length];
            src.transform.position = p;
            src.pitch = isCreature ? Random.Range(0.72f, 0.88f) : Random.Range(0.90f, 1.10f);
            src.PlayOneShot(clip, isCreature ? 0.90f : 0.72f);
        }

        private void SpawnRipple(Vector3 at)
        {
            if (activeRipples >= MaxRipples || rippleMaterial == null) return;
            int slot = -1;
            for (int i = 0; i < MaxRipples; i++)
            {
                if (ringAges[i] < 0f) { slot = i; break; }
            }
            if (slot < 0) return;

            var ring = ringPool[slot];
            if (ring == null)
            {
                var go = new GameObject($"Onda_Agua_{slot}");
                go.transform.SetParent(transform, false);
                go.AddComponent<MeshFilter>().sharedMesh = ringMesh;
                var r = go.AddComponent<MeshRenderer>();
                r.sharedMaterial = rippleMaterial;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                ring = go.transform;
                ringPool[slot] = ring;
            }
            ring.position = at;
            ring.localScale = new Vector3(0.25f, 1f, 0.25f);
            ring.gameObject.SetActive(true);
            ringAges[slot] = 0f;
            activeRipples++;
        }

        private static Mesh BuildRingMesh()
        {
            const int segs = 24;
            var verts = new Vector3[segs * 2];
            var tris = new int[segs * 6];
            for (int i = 0; i < segs; i++)
            {
                float a = i * Mathf.PI * 2f / segs;
                float c = Mathf.Cos(a), s = Mathf.Sin(a);
                verts[i * 2] = new Vector3(c * 0.82f, 0f, s * 0.82f);
                verts[i * 2 + 1] = new Vector3(c, 0f, s);
                int n = (i + 1) % segs;
                int q = i * 6;
                tris[q] = i * 2; tris[q + 1] = i * 2 + 1; tris[q + 2] = n * 2;
                tris[q + 3] = n * 2; tris[q + 4] = i * 2 + 1; tris[q + 5] = n * 2 + 1;
            }
            var m = new Mesh { name = "WaterRippleRing", hideFlags = HideFlags.HideAndDontSave, vertices = verts, triangles = tris };
            m.RecalculateNormals();
            return m;
        }
    }
}
