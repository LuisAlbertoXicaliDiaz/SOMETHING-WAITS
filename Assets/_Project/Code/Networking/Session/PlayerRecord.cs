using System;
using System.Collections.Generic;
using UnityEngine;

namespace SomethingWaits.Net
{
    /// <summary>
    /// Lo que el host recuerda de un jugador que se ha caído (T-21). Cada componente guarda su parte sin que Red los conozca.
    /// Nunca sale del host: quien vuelve no aporta nada de esto.
    /// </summary>
    public sealed class PlayerRecord
    {
        private readonly Dictionary<Type, object> parts = new Dictionary<Type, object>();

        public int Slot = -1;
        public bool HasPlace { get; private set; }
        public Vector3 Position { get; private set; }
        public Quaternion Rotation { get; private set; } = Quaternion.identity;

        public void SetPlace(Vector3 position, float yaw)
        {
            HasPlace = true;
            Position = position;
            Rotation = Quaternion.Euler(0f, yaw, 0f);
        }

        public void Put<T>(T part) where T : struct => parts[typeof(T)] = part;

        public bool TryGet<T>(out T part) where T : struct
        {
            bool found = parts.TryGetValue(typeof(T), out object kept);
            part = found ? (T)kept : default;
            return found;
        }
    }

    /// <summary>Un componente del jugador con estado que sobrevive a una reconexión. Solo se llama en el host.</summary>
    public interface IRemembered
    {
        /// <summary>Justo antes de que el personaje desaparezca, con todo todavía en su sitio.</summary>
        void ServerRemember(PlayerRecord record);
        /// <summary>El personaje acaba de aparecer con sus valores de siempre; los demás aún no lo han recibido.</summary>
        void ServerRestore(PlayerRecord record);
    }
}
