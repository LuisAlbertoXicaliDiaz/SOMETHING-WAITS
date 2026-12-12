using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

namespace SomethingWaits.Creatures.Core
{
    /// <summary>Tramo en curso. Con el reloj de red basta para reconstruir la posición: no se envía nada más.</summary>
    public struct ClimbSegment : INetworkSerializeByMemcpy, System.IEquatable<ClimbSegment>
    {
        public double StartTime;
        public float Speed;
        public short From, To;

        public bool Equals(ClimbSegment o) => StartTime == o.StartTime && Speed == o.Speed && From == o.From && To == o.To;
    }

    /// <summary>
    /// PRUEBA TÉCNICA de ADR-0008, no es una criatura: un cuerpo que recorre la Red de Escalada. El host elige el
    /// camino y replica solo el tramo (16 bytes al empezar cada uno); cada equipo calcula la posición con el reloj común.
    /// </summary>
    public sealed class ClimbAgent : NetworkBehaviour
    {
        [SerializeField] private ClimbNetwork network;
        [SerializeField, Min(0.1f)] private float speed = 1.7f;
        [SerializeField] private Vector2 pauseSeconds = new Vector2(0.6f, 2f);
        [SerializeField] private int seed = 5;

        private readonly NetworkVariable<ClimbSegment> segment = new(default, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        private System.Random random;
        private List<int> path;
        private int step, at;
        private float pause;
        private Quaternion smooth;
        private bool placed;

        /// <summary>Solo host: tramos enviados desde que apareció (medida del coste de red).</summary>
        public int SegmentsSent { get; private set; }
        public ClimbSegment Segment => segment.Value;
        public ClimbNetwork Network => network;

        public override void OnNetworkSpawn()
        {
            random = new System.Random(seed);
            if (IsServer) Send(0, 0);
        }

        /// <summary>Solo host: va al nodo indicado desde el final del tramo actual.</summary>
        public bool ServerGoTo(int node)
        {
            path = network.Graph.FindPath(at, node);
            step = 0;
            return path != null;
        }

        private void Send(int from, int to)
        {
            segment.Value = new ClimbSegment { From = (short)from, To = (short)to, Speed = speed, StartTime = NetworkManager.ServerTime.Time };
            SegmentsSent++;
        }

        /// <summary>Posición en un instante del reloj de red, a partir solo de lo replicado.</summary>
        public static Pose Evaluate(ClimbGraph graph, in ClimbSegment s, double time, out float progress)
        {
            ClimbNode a = graph[s.From], b = graph[s.To];
            progress = s.From == s.To ? 1f : Mathf.Clamp01((float)(time - s.StartTime) * s.Speed / Mathf.Max(0.01f, ClimbPath.Length(a, b)));
            return ClimbPath.Evaluate(a, b, progress);
        }

        private void Update()
        {
            if (!IsSpawned) return;
            var s = segment.Value;
            var pose = Evaluate(network.Graph, s, NetworkManager.ServerTime.Time, out float progress);
            // El giro se suaviza en cada equipo; la posición es exacta. Parado conserva la orientación.
            if (!placed) smooth = pose.rotation;
            else if (s.From != s.To) smooth = Quaternion.Slerp(smooth, pose.rotation, 1f - Mathf.Exp(-7f * Time.deltaTime));
            placed = true;
            transform.SetPositionAndRotation(pose.position, smooth);

            if (!IsServer || progress < 1f) return;
            at = s.To;
            if (path != null && step + 1 < path.Count)
            {
                Send(path[step], path[step + 1]);
                step++;
                pause = Mathf.Lerp(pauseSeconds.x, pauseSeconds.y, (float)random.NextDouble());
                return;
            }
            path = null;
            pause -= Time.deltaTime;
            if (pause <= 0f) ServerGoTo(random.Next(network.Graph.Count));
        }
    }
}
