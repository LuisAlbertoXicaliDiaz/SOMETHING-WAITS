using UnityEngine;
using UnityEngine.AI;

namespace SomethingWaits.World
{
    /// <summary>
    /// Ondas y chapoteos en el agua del sótano (Parte 4):
    /// solo se disparan cuando se mueve un jugador o una criatura real dentro del agua, nunca solos.
    /// Permite oír venir a las criaturas por el agua y ver sus ondas. Solo presentación local.
    /// </summary>
    public sealed class WaterRippleZone : MonoBehaviour
    {
        [SerializeField] private FloodedWaterZone zone;
        [SerializeField] private Material rippleMaterial;
        [SerializeField, Min(0.1f)] private float checkInterval = 0.36f;

        private static readonly string[] SplashNames = { "pisada_agua_1", "pisada_agua_2", "pisada_agua_3", "pisada_agua_4" };
        private readonly System.Collections.Generic.Dictionary<Transform, Vector3> lastPos = new();
        private readonly System.Collections.Generic.List<(Transform ring, float age)> ripples = new();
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
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            for (int i = ripples.Count - 1; i >= 0; i--)
            {
                var (ring, age) = ripples[i];
                age += dt;
                if (age >= 0.85f || ring == null)
                {
                    if (ring != null) Destroy(ring.gameObject);
                    ripples.RemoveAt(i);
                    continue;
                }
                float s = Mathf.Lerp(0.25f, 1.45f, age / 0.85f);
                ring.localScale = new Vector3(s, 1f, s);
                ripples[i] = (ring, age);
            }

            if (zone == null || !zone.IsFlooded) return;
            float now = Time.time;
            if (now < nextCheck) return;
            nextCheck = now + checkInterval;

            foreach (var cc in FindObjectsByType<CharacterController>())
                TrackActor(cc.transform, isCreature: false);
            foreach (var agent in FindObjectsByType<NavMeshAgent>())
                TrackActor(agent.transform, isCreature: true);
        }

        private void TrackActor(Transform t, bool isCreature)
        {
            Vector3 p = t.position;
            if (!zone.ContainsWaterAt(p)) return;
            if (lastPos.TryGetValue(t, out var prev) && (p - prev).sqrMagnitude < 0.16f) return;
            lastPos[t] = p;
            SpawnRipple(new Vector3(p.x, p.y + 0.16f, p.z));
            PlaySplashAt(p, isCreature);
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
            if (ripples.Count >= 16 || rippleMaterial == null) return;
            var go = new GameObject("Onda_Agua");
            go.transform.SetParent(transform, false);
            go.transform.position = at;
            go.AddComponent<MeshFilter>().sharedMesh = ringMesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = rippleMaterial;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ripples.Add((go.transform, 0f));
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
