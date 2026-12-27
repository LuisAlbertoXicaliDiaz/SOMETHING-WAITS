using System;
using System.Collections.Generic;

namespace SomethingWaits.Net
{
    /// <summary>Parte mensajes grandes en paquetes y los une. Exige un canal fiable y ordenado, y un Joiner por jugador.</summary>
    public static class Fragments
    {
        private const byte More = 0, Last = 1;

        public static IEnumerable<ArraySegment<byte>> Split(ArraySegment<byte> message, int maxPacket)
        {
            int room = maxPacket - 1, sent = 0;
            do
            {
                int n = Math.Min(room, message.Count - sent);
                var packet = new byte[n + 1];
                packet[0] = sent + n == message.Count ? Last : More;
                if (n > 0) Buffer.BlockCopy(message.Array, message.Offset + sent, packet, 1, n);
                sent += n;
                yield return new ArraySegment<byte>(packet);
            } while (sent < message.Count);
        }

        public sealed class Joiner
        {
            private byte[] buffer = new byte[4096];
            private int count;

            /// <summary>Devuelve true cuando el mensaje ya está entero.</summary>
            public bool Add(byte[] packet, int length, out ArraySegment<byte> message)
            {
                message = default;
                if (length < 1) return false;
                int n = length - 1;
                if (count + n > buffer.Length) Array.Resize(ref buffer, Math.Max(buffer.Length * 2, count + n));
                Buffer.BlockCopy(packet, 1, buffer, count, n);
                count += n;
                if (packet[0] != Last) return false;
                var whole = new byte[count];
                Buffer.BlockCopy(buffer, 0, whole, 0, count);
                count = 0;
                message = new ArraySegment<byte>(whole);
                return true;
            }
        }
    }
}
