using System;
using System.Collections.Generic;
using UnityEngine;

namespace SomethingWaits.Creatures.Core
{
    /// <summary>
    /// Red de Escalada colocada en la escena: nodos (el eje Y apunta hacia fuera de la superficie) y tramos.
    /// Dibuja la red en el Editor y avisa de nodos sin conexión con el suelo.
    /// </summary>
    public sealed class ClimbNetwork : MonoBehaviour
    {
        [Serializable]
        public struct Edge
        {
            public int A, B;
        }

        [SerializeField] private Transform[] nodes = new Transform[0];
        [SerializeField] private bool[] groundAnchors = new bool[0];
        [SerializeField] private Edge[] edges = new Edge[0];

        private ClimbGraph graph;
        public ClimbGraph Graph => graph ??= Build();

        public void Configure(Transform[] points, bool[] anchors, Edge[] links)
        {
            nodes = points;
            groundAnchors = anchors;
            edges = links;
            graph = null;
        }

        private ClimbGraph Build()
        {
            var list = new List<ClimbNode>();
            for (int i = 0; i < nodes.Length; i++) list.Add(new ClimbNode(nodes[i].position, nodes[i].up, groundAnchors[i]));
            return new ClimbGraph(list, Array.ConvertAll(edges, e => (e.A, e.B)));
        }

        private void Awake()
        {
            foreach (string problem in Graph.Validate()) Debug.LogError($"[Red de Escalada] {problem}", this);
        }

        private void OnDrawGizmos()
        {
            if (nodes.Length == 0 || groundAnchors.Length != nodes.Length) return;
            foreach (var n in nodes) if (n == null) return;
            var g = Application.isPlaying ? Graph : Build();
            for (int i = 0; i < g.Count; i++)
            {
                Gizmos.color = g[i].IsGroundAnchor ? Color.green : Color.cyan;
                Gizmos.DrawSphere(g[i].Position, 0.08f);
                Gizmos.DrawRay(g[i].Position, g[i].Normal * 0.4f);
            }
            Gizmos.color = new Color(1f, 0.7f, 0.2f);
            foreach (var e in edges)
                for (int k = 0; k < 8; k++)
                    Gizmos.DrawLine(ClimbPath.Evaluate(g[e.A], g[e.B], k / 8f).position, ClimbPath.Evaluate(g[e.A], g[e.B], (k + 1) / 8f).position);
        }
    }
}
