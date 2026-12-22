using System;
using UnityEngine;

namespace SomethingWaits.Creatures.Resident
{
    /// <summary>Trozos de pared lisa y despejada por los que puede moverse el Residente. Los calcula el constructor, no se editan a mano.</summary>
    public sealed class WallPatches : ScriptableObject
    {
        [Serializable]
        public struct Patch
        {
            [Tooltip("Al pie de la pared, a la altura del suelo.")]
            public Vector3 Point;
            public Vector3 Out;
            public int Material;
            [Tooltip("Coordenadas de textura en Point y cuánto cambian por metro a lo largo y hacia arriba.")]
            public Vector2 Uv, UvAlong, UvUp;
            public Vector3 Along => Vector3.Cross(Vector3.up, Out);
        }

        public string Scene;
        public Material[] Materials = Array.Empty<Material>();
        public Patch[] All = Array.Empty<Patch>();
    }
}
