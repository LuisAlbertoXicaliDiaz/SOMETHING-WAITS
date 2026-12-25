using UnityEngine;

namespace SomethingWaits.World
{
    /// <summary>
    /// Los bancos de niebla del bosque acompañan a la cámara de cada equipo. Solo imagen: no tapan nada a las criaturas.
    /// Dentro de las cabañas y del búnker no entran, y la niebla del fondo afloja: si no, las habitaciones quedan lechosas.
    /// </summary>
    public sealed class FogBanks : MonoBehaviour
    {
        private const int MaxRooms = 16;
        private static readonly int Rooms = Shader.PropertyToID("_FogRooms"), Count = Shader.PropertyToID("_FogRoomCount");

        [Tooltip("Edificios (x0, z0, x1, z1): ahí no entra.")]
        [SerializeField] private Vector4[] rooms = System.Array.Empty<Vector4>();
        [Tooltip("Por debajo de esta altura (el búnker) no se dibuja.")]
        [SerializeField] private float lowest = -1.4f;

        [SerializeField, Range(0f, 1f)] private float indoors = 0.55f;

        private ParticleSystem system;
        private ParticleSystemRenderer shown;
        private float fullRate, outside, mine;
        private int fullMax;

        private void Awake()
        {
            system = GetComponent<ParticleSystem>();
            shown = GetComponent<ParticleSystemRenderer>();
            fullRate = system.emission.rateOverTimeMultiplier;
            fullMax = system.main.maxParticles;
            outside = mine = RenderSettings.fogDensity;
            var all = new Vector4[MaxRooms];
            int n = Mathf.Min(rooms.Length, MaxRooms);
            System.Array.Copy(rooms, all, n);
            Shader.SetGlobalVectorArray(Rooms, all);
            Shader.SetGlobalFloat(Count, n);
            EffectsQuality.Changed += ApplyQuality;
            ApplyQuality();
        }

        private void OnDestroy() => EffectsQuality.Changed -= ApplyQuality;

        /// <summary>En equipos modestos, menos bancos; la niebla del fondo es la misma para todos.</summary>
        private void ApplyQuality()
        {
            float share = Mathf.Max(0.35f, EffectsQuality.DustShare);
            var emission = system.emission;
            emission.rateOverTimeMultiplier = fullRate * share;
            var main = system.main;
            main.maxParticles = Mathf.Max(8, Mathf.RoundToInt(fullMax * share));
        }

        private void LateUpdate()
        {
            var cam = ActiveCameraCache.Get();
            if (cam == null) return;
            Vector3 at = cam.transform.position;
            shown.enabled = at.y > lowest;
            transform.position = new Vector3(at.x, Mathf.Min(at.y, 4f), at.z);
            // La cinemática y el menú ponen su propia niebla: mientras no sea la nuestra, no se toca.
            if (!Mathf.Approximately(RenderSettings.fogDensity, mine)) return;
            bool inside = at.y <= lowest;
            for (int i = 0; i < rooms.Length && !inside; i++)
                inside = at.x > rooms[i].x && at.z > rooms[i].y && at.x < rooms[i].z && at.z < rooms[i].w;
            RenderSettings.fogDensity = mine = Mathf.MoveTowards(mine, inside ? outside * indoors : outside, outside * 0.8f * Time.deltaTime);
        }
    }
}
