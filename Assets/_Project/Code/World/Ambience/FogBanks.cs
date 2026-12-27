using UnityEngine;

namespace SomethingWaits.World
{
    /// <summary>
    /// El aire del bosque visto por la cámara de cada equipo. Solo imagen: no tapa nada a las criaturas.
    /// Fuera, bancos de niebla que la acompañan. Dentro de un edificio la niebla afloja y llega muy poca luz de la noche: hace
    /// falta la linterna (usuario, 2026-12-24). En lo alto de la torre la niebla queda debajo, como un mar que esconde el suelo.
    /// </summary>
    public sealed class FogBanks : MonoBehaviour
    {
        private const int MaxRooms = 16;
        private static readonly int Rooms = Shader.PropertyToID("_FogRooms"), Count = Shader.PropertyToID("_FogRoomCount"), SkyDim = Shader.PropertyToID("_SkyDim");

        [Tooltip("Edificios (x0, z0, x1, z1): ahí no entra.")]
        [SerializeField] private Vector4[] rooms = System.Array.Empty<Vector4>();
        [Tooltip("Por debajo de esta altura (el búnker) no se dibuja.")]
        [SerializeField] private float lowest = -1.4f;

        [SerializeField, Range(0f, 1f)] private float indoors = 0.55f;
        [Tooltip("Luz de la noche que entra en un edificio. 0,14 deja los cuartos como los del laboratorio.")]
        [SerializeField, Range(0f, 1f)] private float roomLight = 0.14f;
        [Tooltip("Lo que aclara la niebla dentro: con toda, los cuartos quedan lechosos.")]
        [SerializeField, Range(0f, 1f)] private float roomHaze = 0.26f;

        [Header("Torre de vigilancia")]
        [Tooltip("Caseta de arriba (x0, z0, x1, z1) y altura de su suelo. 0: no hay torre.")]
        [SerializeField] private Vector4 cabin;
        [SerializeField] private float deck;
        [SerializeField, Range(0f, 1f)] private float cabinLight = 0.38f;
        [Tooltip("El mar de niebla que se ve desde arriba.")]
        [SerializeField] private MeshRenderer sea;
        [SerializeField] private float seaLevel = 6.3f;
        [Tooltip("Por encima del mar, el aire está más limpio.")]
        [SerializeField, Range(0f, 1f)] private float above = 0.36f;

        private const float RoomRange = 25f;
        private const string LowFog = "SW_FOG_LOW";

        private static float thinUntil;

        private readonly Vector4[] all = new Vector4[MaxRooms], near = new Vector4[MaxRooms];
        private int total;
        private float nextRooms;

        private ParticleSystem system;
        private ParticleSystemRenderer shown;
        private Color haze;
        private float fullRate, outside, mine, light = 1f, veil = 1f, thin = 1f;
        private int fullMax;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => thinUntil = 0f;

        /// <summary>La niebla se abre unos segundos (el aviso de la vigía).</summary>
        public static void Thin(float seconds) => thinUntil = Time.time + seconds;

        private void Awake()
        {
            system = GetComponent<ParticleSystem>();
            shown = GetComponent<ParticleSystemRenderer>();
            fullRate = system.emission.rateOverTimeMultiplier;
            fullMax = system.main.maxParticles;
            outside = mine = RenderSettings.fogDensity;
            haze = RenderSettings.fogColor;
            int n = Mathf.Min(rooms.Length, MaxRooms);
            System.Array.Copy(rooms, all, n);
            if (deck > 0f && n < MaxRooms) all[n++] = cabin;
            total = n;
            Shader.SetGlobalVectorArray(Rooms, all);
            Shader.SetGlobalFloat(Count, n);
            Shader.SetGlobalFloat(SkyDim, 0f);
            if (sea != null) sea.enabled = false;
            EffectsQuality.Changed += ApplyQuality;
            ApplyQuality();
            gameObject.AddComponent<ForestSight>(); // la escena no se regenera
        }

        private void OnDestroy()
        {
            EffectsQuality.Changed -= ApplyQuality;
            PoweredAmbient.Reaching = 1f;
            Shader.DisableKeyword(LowFog);
            Shader.SetGlobalFloat(SkyDim, 0f);
        }

        /// <summary>En equipos modestos, menos bancos; la niebla del fondo es la misma para todos.</summary>
        private void ApplyQuality()
        {
            float share = Mathf.Max(0.35f, EffectsQuality.DustShare);
            var emission = system.emission;
            emission.rateOverTimeMultiplier = fullRate * share;
            var main = system.main;
            main.maxParticles = Mathf.Max(8, Mathf.RoundToInt(fullMax * share));
            if (EffectsQuality.Level == 0) Shader.EnableKeyword(LowFog);
            else Shader.DisableKeyword(LowFog);
        }

        /// <summary>Al sombreador solo le llegan los edificios cercanos: los recorre en cada píxel.</summary>
        private void SendNearRooms(Vector3 at)
        {
            int n = 0;
            for (int i = 0; i < total; i++)
            {
                var r = all[i];
                float dx = Mathf.Max(r.x - at.x, 0f, at.x - r.z), dz = Mathf.Max(r.y - at.z, 0f, at.z - r.w);
                if (dx * dx + dz * dz < RoomRange * RoomRange) near[n++] = r;
            }
            Shader.SetGlobalVectorArray(Rooms, near);
            Shader.SetGlobalFloat(Count, n);
        }

        private static bool Within(Vector4 r, Vector3 at) => at.x > r.x && at.z > r.y && at.x < r.z && at.z < r.w;

        private void LateUpdate()
        {
            var cam = ActiveCameraCache.Get();
            if (cam == null) return;
            Vector3 at = cam.transform.position;
            if (Time.unscaledTime >= nextRooms)
            {
                nextRooms = Time.unscaledTime + 0.25f;
                SendNearRooms(at);
            }
            float high = deck > 0f ? Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(seaLevel - 1.2f, seaLevel + 2.4f, at.y)) : 0f;
            shown.enabled = at.y > lowest;
            transform.position = new Vector3(at.x, Mathf.Min(at.y, 4f) - high * 2.2f, at.z);
            if (sea != null && sea.enabled != high > 0f) sea.enabled = high > 0f;
            // La cinemática y el menú ponen su propia niebla: mientras no sea la nuestra, no se toca.
            if (!Mathf.Approximately(RenderSettings.fogDensity, mine)) return;

            bool cabinet = deck > 0f && at.y > deck && Within(cabin, at), inside = at.y <= lowest;
            if (at.y < 5f) for (int i = 0; i < rooms.Length && !inside; i++) inside = Within(rooms[i], at);
            float dt = Time.deltaTime;
            light = Mathf.MoveTowards(light, inside ? roomLight : cabinet ? cabinLight : 1f, dt * 1.5f);
            veil = Mathf.MoveTowards(veil, inside ? roomHaze : 1f, dt * 1.5f);
            thin = Mathf.MoveTowards(thin, Time.time < thinUntil ? 0.5f : 1f, dt * 0.7f);
            PoweredAmbient.Reaching = light;
            RenderSettings.fogColor = haze * veil;
            Shader.SetGlobalFloat(SkyDim, 1f - Mathf.Lerp(0.35f, 1f, Mathf.InverseLerp(roomHaze, 1f, veil)));
            float goal = (inside ? outside * indoors : outside * Mathf.Lerp(1f, above, high)) * thin;
            RenderSettings.fogDensity = mine = Mathf.MoveTowards(mine, goal, outside * 0.8f * dt);
        }
    }
}
