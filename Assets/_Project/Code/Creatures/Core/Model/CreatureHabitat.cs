using System;
using System.Collections.Generic;
using UnityEngine;

namespace SomethingWaits.Creatures.Core
{
    /// <summary>
    /// Lo que una criatura conoce de su territorio: por dónde ronda, dónde hay muebles en los que cabe alguien y
    /// qué rejillas comunican los conductos. Es el edificio, no los jugadores: no dice si hay nadie.
    /// </summary>
    public sealed class CreatureHabitat
    {
        public readonly IReadOnlyList<Vector3> Rounds, Hideouts, Ducts;

        public CreatureHabitat(IReadOnlyList<Vector3> rounds, IReadOnlyList<Vector3> hideouts = null, IReadOnlyList<Vector3> ducts = null)
        {
            Rounds = rounds ?? Array.Empty<Vector3>();
            Hideouts = hideouts ?? Array.Empty<Vector3>();
            Ducts = ducts ?? Array.Empty<Vector3>();
        }
    }
}
