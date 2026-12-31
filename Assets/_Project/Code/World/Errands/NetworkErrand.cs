using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

namespace SomethingWaits.World
{
    /// <summary>
    /// Encargo opcional (usuario, 2026-12-24): varios puntos repartidos por el mapa que el equipo completa entre todos.
    /// El host lleva qué puntos están hechos; al acabar suelta el cierre de su recompensa. Nunca hace falta para escapar.
    /// </summary>
    [RequireComponent(typeof(NetworkObject))]
    public sealed class NetworkErrand : NetworkBehaviour
    {
        [SerializeField] private string title = string.Empty;
        [Tooltip("Aviso para todo el equipo al completarlo.")]
        [SerializeField] private string finished = string.Empty;
        [Tooltip("Los puntos solo valen en su orden: uno a destiempo lo deshace todo.")]
        [SerializeField] private bool inOrder;
        [Tooltip("Aviso al equivocarse de orden.")]
        [SerializeField] private string undone = string.Empty;
        [SerializeField] private ErrandPoint[] points = System.Array.Empty<ErrandPoint>();
        [Tooltip("Se abre al acabar. Opcional.")]
        [SerializeField] private NetworkContainer reward;
        [Tooltip("Aparece al acabar. Opcional.")]
        [SerializeField] private GameObject[] whenDone = System.Array.Empty<GameObject>();

        private readonly NetworkVariable<byte> mask = new(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private static readonly List<NetworkErrand> all = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => all.Clear();

        /// <summary>Los del mapa cargado, siempre en el mismo orden.</summary>
        public static IReadOnlyList<NetworkErrand> All => all;
        public string Title => title;
        public bool InOrder => inOrder;
        public string Undone => undone;
        public ErrandPoint[] Points => points;
        public NetworkContainer Reward => reward;
        public int Total => points.Length;
        public int Done { get { int n = 0; for (int m = mask.Value; m != 0; m &= m - 1) n++; return n; } }
        public bool IsComplete => IsSpawned && Total > 0 && Done >= Total;
        /// <summary>Hora (sin escala) a la que este equipo lo vio completarse; -infinito si no.</summary>
        public float CompletedAt { get; private set; } = float.NegativeInfinity;

        public bool Has(int index) => (mask.Value & 1 << index) != 0;

        public override void OnNetworkSpawn()
        {
            all.Add(this);
            all.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
            mask.OnValueChanged += OnMask;
            Show();
        }

        public override void OnNetworkDespawn()
        {
            all.Remove(this);
            mask.OnValueChanged -= OnMask;
        }

        /// <summary>Solo host: alguien ha hecho este punto. Falso si iba a destiempo.</summary>
        public bool ServerDo(int index)
        {
            if (!IsServer || Has(index)) return false;
            if (inOrder && index != Done)
            {
                if (mask.Value != 0) mask.Value = 0;
                return false;
            }
            mask.Value |= (byte)(1 << index);
            if (Done >= Total && reward != null) reward.ServerSetLocked(false);
            return true;
        }

        private void OnMask(byte before, byte now)
        {
            Show();
            if (now == 0) return; // lo cuenta el punto que ha saltado
            if (IsComplete)
            {
                CompletedAt = Time.unscaledTime;
                PlayerFeedback.ShowInfo(finished, NoticeTopic.Errand);
            }
            else PlayerFeedback.ShowInfo($"{title}: {Done} de {Total}", NoticeTopic.Errand);
        }

        private void Show()
        {
            foreach (var go in whenDone) if (go != null) go.SetActive(IsComplete);
        }
    }
}
