using System.Collections.Generic;
using UnityEngine;

namespace SomethingWaits.World
{
    public enum DebrisKind : byte
    {
        Glass = 0,
        Cans = 1,
    }

    /// <summary>
    /// Cristales o latas por el suelo: pisarlos hace más ruido que un paso normal, y casi nada si se va agachado.
    /// Aquí solo está el sitio. El host emite el estímulo (PlayerNoiseEmitter) y cada equipo pone el sonido del paso.
    /// </summary>
    public sealed class NoisyGround : MonoBehaviour
    {
        private static readonly List<NoisyGround> Active = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Active.Clear();

        [SerializeField] private DebrisKind kind;
        [Tooltip("Radios en el suelo (x, z).")]
        [SerializeField] private Vector2 radii = new Vector2(1f, 1f);

        public static IReadOnlyList<NoisyGround> All => Active;
        public DebrisKind Kind => kind;
        public StimulusType Stimulus => kind == DebrisKind.Glass ? StimulusType.BrokenGlass : StimulusType.LooseCans;

        private void OnEnable() { if (!Active.Contains(this)) Active.Add(this); }
        private void OnDisable() => Active.Remove(this);

        /// <summary>Lo que se pisa en ese punto, o null.</summary>
        public static NoisyGround At(Vector3 feet)
        {
            for (int i = Active.Count - 1; i >= 0; i--)
            {
                var g = Active[i];
                if (g == null) { Active.RemoveAt(i); continue; }
                Vector3 p = g.transform.InverseTransformPoint(feet);
                if (Mathf.Abs(p.y) < 0.5f && p.x * p.x / (g.radii.x * g.radii.x) + p.z * p.z / (g.radii.y * g.radii.y) <= 1f) return g;
            }
            return null;
        }
    }
}
