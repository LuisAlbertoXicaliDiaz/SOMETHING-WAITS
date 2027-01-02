using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

namespace SomethingWaits.World
{
    /// <summary>El reparto: de los jugadores de la partida a los actores de la película, en el mismo orden en todos los equipos.</summary>
    public static class FilmCast
    {
        /// <summary>Solo pruebas y capturas: quiénes salen (nombres de PlayerLook), aunque haya un solo jugador.</summary>
        public static string[] Preview { get; set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Preview = null;

        /// <summary>Los jugadores, por su número de red.</summary>
        public static List<Transform> Players()
        {
            var found = new List<NetworkObject>();
            var nm = NetworkManager.Singleton;
            if (nm != null && nm.SpawnManager != null)
                foreach (var o in nm.SpawnManager.SpawnedObjectsList) if (o != null && o.IsPlayerObject) found.Add(o);
            found.Sort((a, b) => a.OwnerClientId.CompareTo(b.OwnerClientId));
            return Fill(found.ConvertAll(o => o.transform));
        }

        /// <summary>En las pruebas con reparto fijado, tantos como se pidan.</summary>
        public static List<Transform> Fill(List<Transform> players)
        {
            if (Preview == null || players.Count == 0) return players;
            while (players.Count > Preview.Length) players.RemoveAt(players.Count - 1);
            while (players.Count < Preview.Length) players.Add(players[0]);
            return players;
        }

        /// <summary>A quién interpreta el número <paramref name="i"/>; null, el personaje que lleva.</summary>
        public static string LookOf(int i) => Preview != null && i < Preview.Length ? Preview[i] : null;

        /// <summary>Con su linterna. Las dos primeras dan sombra, y solo con la calidad para ello.</summary>
        public static EscapeActor Hire(Transform player, Transform slot, int order, string look = null)
        {
            var actor = EscapeActor.Create(player, slot, order, look ?? LookOf(order));
            var carried = player.GetComponent<ICarriedInFilm>();
            if (actor != null && carried != null) actor.GiveTorch(carried.Torch, order < 2 && EffectsQuality.Level >= 2);
            return actor;
        }
    }
}
