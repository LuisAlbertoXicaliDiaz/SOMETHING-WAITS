using System.Collections.Generic;
using UnityEngine;

namespace SomethingWaits.World
{
    /// <summary>Charco o ducha química: quien lo pisa deja de dejar rastro un tiempo.</summary>
    public sealed class ScentBreaker : MonoBehaviour
    {
        private static readonly List<ScentBreaker> Active = new();

        [Tooltip("Radios en el suelo (x, z).")]
        [SerializeField] private Vector2 radii = new Vector2(1.2f, 1.2f);

        private void OnEnable() => Active.Add(this);
        private void OnDisable() => Active.Remove(this);

        public static bool Covers(Vector3 point)
        {
            foreach (var b in Active)
            {
                Vector3 p = b.transform.InverseTransformPoint(point);
                if (Mathf.Abs(p.y) < 1f && p.x * p.x / (b.radii.x * b.radii.x) + p.z * p.z / (b.radii.y * b.radii.y) <= 1f) return true;
            }
            return false;
        }
    }
}
