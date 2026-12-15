using System;
using System.Collections.Generic;
using UnityEngine;

namespace SomethingWaits.Creatures.Core
{
    /// <summary>
    /// Lo que una criatura conoce de su territorio: por dónde ronda, dónde hay muebles en los que cabe alguien y
    /// qué rejillas comunican los conductos y por dónde salen los conductos agachados. Es el edificio, no los jugadores: no dice si hay nadie.
    /// </summary>
    public sealed class CreatureHabitat
    {
        public readonly IReadOnlyList<Vector3> Rounds, Hideouts, Ducts;
        /// <summary>Conductos agachados por los que pasan los jugadores: sus dos bocas.</summary>
        public readonly IReadOnlyList<(Vector3 a, Vector3 b)> Crawlways;

        public CreatureHabitat(IReadOnlyList<Vector3> rounds, IReadOnlyList<Vector3> hideouts = null, IReadOnlyList<Vector3> ducts = null,
            IReadOnlyList<(Vector3 a, Vector3 b)> crawlways = null)
        {
            Crawlways = crawlways ?? Array.Empty<(Vector3, Vector3)>();
            Rounds = rounds ?? Array.Empty<Vector3>();
            Hideouts = hideouts ?? Array.Empty<Vector3>();
            Ducts = ducts ?? Array.Empty<Vector3>();
        }
    }
}
