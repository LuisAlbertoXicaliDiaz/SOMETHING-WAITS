using System.Collections.Generic;
using UnityEngine;

namespace SomethingWaits.World
{
    /// <summary>Tramo de conducto de chapa: los pasos de quien va por dentro suenan a metal. Solo sonido, no es un estímulo.</summary>
    public sealed class MetalCrawlway : MonoBehaviour
    {
        private static readonly List<MetalCrawlway> Active = new();

        [SerializeField] private Bounds inside;

        private void OnEnable() => Active.Add(this);
        private void OnDisable() => Active.Remove(this);

        public static bool Covers(Vector3 feet)
        {
            foreach (var c in Active) if (c.inside.Contains(c.transform.InverseTransformPoint(feet + Vector3.up * 0.3f))) return true;
            return false;
        }
    }
}
