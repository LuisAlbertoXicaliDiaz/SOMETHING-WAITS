using Unity.Netcode;
using UnityEngine;

namespace SomethingWaits.World
{
    /// <summary>Rastros de la partida. Solo el host los guarda; los clientes no los reciben.</summary>
    public sealed class TrailService : MonoBehaviour
    {
        [SerializeField] private TrailSettings settings;

        public static TrailService Instance { get; private set; }
        public TrailSettings Settings => settings;
        public TrailField Field { get; private set; }

        private void Awake()
        {
            Instance = this;
            Field = new TrailField(settings.Capacity);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }
    }
}
