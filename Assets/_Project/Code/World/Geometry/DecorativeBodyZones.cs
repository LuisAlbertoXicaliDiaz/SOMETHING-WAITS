using System;
using System.Collections.Generic;
using UnityEngine;

namespace SomethingWaits.World
{
    /// <summary>
    /// Registro de huellas reservadas de los cuerpos del decorado generados en el laboratorio.
    /// Solo lo consulta el constructor y las pruebas de EditMode; no crea objetos ni colisionadores en partida.
    /// </summary>
    public sealed class DecorativeBodyZones : ScriptableObject
    {
        [SerializeField] private ReservedFootprint[] bodies = Array.Empty<ReservedFootprint>();

        public IReadOnlyList<ReservedFootprint> Bodies => bodies;

        public void SetBodies(IReadOnlyList<ReservedFootprint> list)
        {
            if (list == null || list.Count == 0)
            {
                bodies = Array.Empty<ReservedFootprint>();
                return;
            }
            bodies = new ReservedFootprint[list.Count];
            for (int i = 0; i < list.Count; i++) bodies[i] = list[i];
        }
    }
}
