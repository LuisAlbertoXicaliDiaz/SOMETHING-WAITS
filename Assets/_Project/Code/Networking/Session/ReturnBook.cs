using System.Collections.Generic;

namespace SomethingWaits.Net
{
    /// <summary>
    /// Host: quién estaba en la partida y quién se ha caído hace menos de 60 s (T-21, ADR-0005). Lógica pura.
    /// A cada persona se la reconoce por la identidad que comprueba el servicio de salas, no por nada que diga ella.
    /// </summary>
    public sealed class ReturnBook
    {
        /// <summary>Segundos para volver (decisión T-21).</summary>
        public const double Window = 60;

        private sealed class Absence { public PlayerRecord Record; public double Until; }

        private readonly Dictionary<ulong, string> present = new Dictionary<ulong, string>();
        private readonly Dictionary<ulong, PlayerRecord> kept = new Dictionary<ulong, PlayerRecord>();
        private readonly Dictionary<string, Absence> absent = new Dictionary<string, Absence>();
        private bool closed;

        /// <summary>Ha entrado. Sin identidad (conexión directa) no podrá volver.</summary>
        public void Enter(ulong client, string user)
        {
            if (string.IsNullOrEmpty(user)) return;
            present[client] = user;
            absent.Remove(user);
        }

        /// <summary>Su personaje va a desaparecer: esto es lo que llevaba.</summary>
        public void Remember(ulong client, PlayerRecord record)
        {
            if (!closed && present.ContainsKey(client)) kept[client] = record;
        }

        /// <summary>Se ha ido: empieza a contar el tiempo.</summary>
        public void Leave(ulong client, int slot, double now)
        {
            bool known = present.TryGetValue(client, out string user);
            present.Remove(client);
            kept.TryGetValue(client, out var record);
            kept.Remove(client);
            if (!known || closed) return;
            record ??= new PlayerRecord();
            record.Slot = slot;
            absent[user] = new Absence { Record = record, Until = now + Window };
        }

        /// <summary>La conexión que el host todavía da por buena para esta persona.</summary>
        public bool TryFindPresent(string user, out ulong client)
        {
            client = 0;
            if (string.IsNullOrEmpty(user)) return false;
            foreach (var pair in present)
                if (pair.Value == user) { client = pair.Key; return true; }
            return false;
        }

        /// <summary>Se cayó hace poco: lo que llevaba. No lo gasta; eso lo hace <see cref="Enter"/>.</summary>
        public bool TryFindAbsent(string user, double now, out PlayerRecord record)
        {
            record = null;
            if (string.IsNullOrEmpty(user) || !absent.TryGetValue(user, out var absence)) return false;
            if (now > absence.Until) { absent.Remove(user); return false; }
            record = absence.Record;
            return true;
        }

        /// <summary>La partida ha terminado: ya no hay adónde volver.</summary>
        public void Close()
        {
            closed = true;
            absent.Clear();
            kept.Clear();
        }

        public void Clear()
        {
            closed = false;
            present.Clear();
            kept.Clear();
            absent.Clear();
        }
    }
}
