using System;
using System.Collections.Generic;
using UnityEngine;

namespace SomethingWaits.Inventory
{
    /// <summary>
    /// Sitios donde pueden aparecer los objetos. En cada partida el host sortea uno para cada objeto:
    /// saberse el mapa de memoria no basta. Los sitios los calcula el constructor de la escena (superficies reales y alcanzables).
    /// </summary>
    public sealed class ItemScatter : MonoBehaviour
    {
        [Serializable]
        public struct Spot
        {
            public Vector3 Position;
            public string Zone;
            public bool Locked;
            public bool NearGenerator;
        }

        [SerializeField] private NetworkPickup[] items = Array.Empty<NetworkPickup>();
        [SerializeField] private Spot[] spots = Array.Empty<Spot>();

        private readonly Dictionary<NetworkPickup, Vector3> plan = new();
        private bool planned;

        /// <summary>Las pruebas que necesitan los objetos en un sitio conocido lo desactivan.</summary>
        public static bool Enabled { get; set; } = true;
        /// <summary>Solo pruebas: semilla fija (null = al azar).</summary>
        public static int? SeedOverride { get; set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void ResetOverrides()
        {
            Enabled = true;
            SeedOverride = null;
        }

        public IReadOnlyList<Spot> Spots => spots;
        public IReadOnlyList<NetworkPickup> Items => items;

        /// <summary>Solo host: sitio que le toca a este objeto en esta partida.</summary>
        public bool TryPlace(NetworkPickup item, out Vector3 position)
        {
            position = default;
            if (!Enabled) return false;
            if (!planned)
            {
                planned = true;
                int seed = SeedOverride ?? UnityEngine.Random.Range(int.MinValue, int.MaxValue);
                var kinds = Array.ConvertAll(items, i => i.InitialKind);
                var places = Array.ConvertAll(spots, s => new ScatterPlan.Place(s.Zone, s.Locked, s.NearGenerator));
                var chosen = ScatterPlan.Assign(kinds, places, seed);
                for (int i = 0; i < items.Length; i++) if (chosen[i] >= 0) plan[items[i]] = spots[chosen[i]].Position;
            }
            return plan.TryGetValue(item, out position);
        }
    }
}
