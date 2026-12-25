using Unity.Netcode;
using UnityEngine;

namespace SomethingWaits.World
{
    /// <summary>
    /// Chaparrones de vez en cuando en el bosque (usuario, 2026-12-24). Cuándo llueve sale del reloj de la partida, así que todo el equipo se moja a la vez
    /// sin mandar nada por la red. Solo imagen y sonido: no cambia lo que ven ni oyen las criaturas. Bajo techo no cae y se oye apagada.
    /// </summary>
    public sealed class ForestRain : MonoBehaviour
    {
        /// <summary>Cada tanda de este tiempo puede traer un chaparrón.</summary>
        public const float Spell = 330f;
        private const float Fade = 16f;
        private static readonly int AmountId = Shader.PropertyToID("_Amount");

        [Tooltip("Edificios (x0, z0, x1, z1): ahí no llueve.")]
        [SerializeField] private Vector4[] rooms = System.Array.Empty<Vector4>();
        [Tooltip("Caseta de la torre y altura de su suelo: arriba también hay techo.")]
        [SerializeField] private Vector4 cabin;
        [SerializeField] private float deck;
        [SerializeField] private float lowest = -1.4f;
        [SerializeField] private MeshRenderer drops;
        [SerializeField, Range(0f, 1f)] private float volume = 0.55f;

        private AudioSource sound;
        private AudioLowPassFilter muffle;
        private MaterialPropertyBlock block;
        private float covered;

        /// <summary>Pruebas y capturas: fuerza la lluvia (0…1); negativo, la que toque.</summary>
        public static float Forced = -1f;
        /// <summary>Lo que llueve ahora mismo (0…1).</summary>
        public float Now { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Forced = -1f;

        /// <summary>Cuánto llueve en ese segundo de la partida. El primer rato siempre trae uno; después, dos de cada tres.</summary>
        public static float Amount(double time)
        {
            if (time < 0) return 0f;
            int spell = (int)(time / Spell);
            float at = (float)(time - spell * (double)Spell);
            if (spell > 0 && Dice(spell, 1) > 0.66f) return 0f;
            float start = 70f + 90f * Dice(spell, 2), length = 80f + 60f * Dice(spell, 3), strong = 0.6f + 0.4f * Dice(spell, 4);
            float k = Mathf.Clamp01((at - start) / Fade) * Mathf.Clamp01((start + length - at) / Fade);
            return strong * Mathf.SmoothStep(0f, 1f, k);
        }

        private static float Dice(int spell, int which)
        {
            uint h = (uint)(spell * 73856093) ^ (uint)(which * 19349663);
            h = (h ^ (h >> 13)) * 1274126177u;
            h ^= h >> 16;
            return (h & 0xFFFF) / 65535f;
        }

        private void Awake()
        {
            block = new MaterialPropertyBlock();
            sound = gameObject.AddComponent<AudioSource>();
            sound.playOnAwake = false;
            sound.loop = true;
            sound.spatialBlend = 0f;
            sound.volume = 0f;
            muffle = gameObject.AddComponent<AudioLowPassFilter>();
            muffle.cutoffFrequency = 22000f;
            drops.enabled = false;
        }

        private void Update()
        {
            var nm = NetworkManager.Singleton;
            Now = Forced >= 0f ? Forced : nm != null && nm.IsListening ? Amount(nm.ServerTime.Time) : 0f;
            var cam = ActiveCameraCache.Get();
            bool raining = Now > 0.004f && cam != null;
            if (raining != sound.isPlaying)
            {
                if (raining)
                {
                    sound.clip = SoundFiles.Get("bosque_lluvia");
                    sound.Play();
                }
                else sound.Stop();
            }
            if (!raining) { drops.enabled = false; return; }

            Vector3 at = cam.transform.position;
            bool below = at.y <= lowest, inside = below;
            if (deck > 0f && at.y > deck) inside = at.x > cabin.x && at.z > cabin.y && at.x < cabin.z && at.z < cabin.w;
            else for (int i = 0; i < rooms.Length && !inside; i++)
                inside = at.x > rooms[i].x && at.z > rooms[i].y && at.x < rooms[i].z && at.z < rooms[i].w;
            covered = Mathf.MoveTowards(covered, below ? 1f : inside ? 0.62f : 0f, Time.deltaTime * 1.6f);
            sound.volume = volume * Now * (1f - covered * 0.72f);
            muffle.cutoffFrequency = Mathf.Lerp(15000f, 650f, Mathf.Sqrt(covered));

            drops.enabled = !below;
            // En equipos modestos caen menos gotas.
            block.SetFloat(AmountId, Now * Mathf.Max(0.45f, EffectsQuality.DustShare));
            drops.SetPropertyBlock(block);
        }
    }
}
