using System;
using System.Collections.Generic;
using UnityEngine;

namespace SomethingWaits.World
{
    /// <summary>
    /// Cosas del mapa que se cogen y no son objetos del inventario (piezas de la misión sorpresa, la cápsula) piden aquí el mismo contorno.
    /// Lo pone ItemOutline, que es quien tiene el material.
    /// </summary>
    public static class OutlineRequests
    {
        public readonly struct Request
        {
            public readonly GameObject Model;
            public readonly Func<bool> Wanted;
            public Request(GameObject model, Func<bool> wanted) => (Model, Wanted) = (model, wanted);
        }

        public static readonly List<Request> Pending = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Pending.Clear();

        /// <param name="wanted">Cuándo se puede encender; null, siempre que esté cerca.</param>
        public static void Ask(GameObject model, Func<bool> wanted = null)
        {
            if (model != null) Pending.Add(new Request(model, wanted));
        }
    }
}
