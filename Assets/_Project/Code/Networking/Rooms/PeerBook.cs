using System.Collections.Generic;

namespace SomethingWaits.Net
{
    /// <summary>
    /// Host: quién hay al otro lado de cada conexión. Lógica pura, aparte de Epic.
    /// Una persona que vuelve mientras la conexión vieja aún parece viva entra con un número nuevo, y la vieja se da por cortada.
    /// </summary>
    public sealed class PeerBook<TUser>
    {
        public sealed class Peer
        {
            public ulong Id;
            public TUser User;
            public readonly Fragments.Joiner Joiner = new Fragments.Joiner();
            public float CloseAt;
            internal bool Opened;
            internal long Greeting; // 0: aún no ha saludado
        }

        private readonly Dictionary<ulong, Peer> byId = new Dictionary<ulong, Peer>();
        private readonly Dictionary<TUser, Peer> byUser = new Dictionary<TUser, Peer>();
        private readonly Dictionary<TUser, long> early = new Dictionary<TUser, long>(); // saludos de quien aún no consta
        private ulong nextId = 1;

        public ICollection<Peer> All => byId.Values;
        public bool TryGet(ulong id, out Peer peer) => byId.TryGetValue(id, out peer);
        public bool TryGet(TUser user, out Peer peer) => byUser.TryGetValue(user, out peer);

        public Peer Add(TUser user, ulong id)
        {
            var peer = new Peer { Id = id, User = user };
            if (early.TryGetValue(user, out long greeting)) { peer.Greeting = greeting; early.Remove(user); }
            byId[id] = peer;
            byUser[user] = peer;
            return peer;
        }

        /// <summary>Epic avisa de una conexión nueva. <paramref name="old"/>: la que sustituye, si la había.</summary>
        /// <returns>El recién llegado, o null si ya constaba por su saludo.</returns>
        public Peer Opened(TUser user, out Peer old)
        {
            if (byUser.TryGetValue(user, out old) && !old.Opened)
            {
                old.Opened = true;
                old = null;
                return null;
            }
            return Renew(user, old, opened: true);
        }

        /// <summary>
        /// El primer paquete de cada partida lleva un número al azar. Si cambia, es la misma persona empezando de nuevo,
        /// aunque Epic no haya avisado de que la conexión anterior murió.
        /// </summary>
        public Peer Greeted(TUser user, long greeting, out Peer old)
        {
            if (!byUser.TryGetValue(user, out old)) { early[user] = greeting; return null; }
            if (old.Greeting == 0 || old.Greeting == greeting)
            {
                old.Greeting = greeting;
                old = null;
                return null;
            }
            var peer = Renew(user, old, opened: false);
            peer.Greeting = greeting;
            return peer;
        }

        private Peer Renew(TUser user, Peer old, bool opened)
        {
            if (old != null) Remove(old);
            var peer = Add(user, nextId++);
            peer.Opened = opened;
            return peer;
        }

        public void Remove(Peer peer)
        {
            byId.Remove(peer.Id);
            if (byUser.TryGetValue(peer.User, out var current) && current == peer) byUser.Remove(peer.User);
        }

        public void Clear()
        {
            byId.Clear();
            byUser.Clear();
            early.Clear();
            nextId = 1;
        }
    }
}
