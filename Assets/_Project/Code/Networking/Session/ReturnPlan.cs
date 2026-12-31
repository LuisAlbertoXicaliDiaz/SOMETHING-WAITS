using System;

namespace SomethingWaits.Net
{
    /// <summary>
    /// Invitado: los intentos de volver a la partida tras un corte (T-21). Lógica pura.
    /// Sin internet se insiste hasta que se acaba el tiempo; si el anfitrión ha cerrado o ya no lo admite, se para.
    /// </summary>
    public sealed class ReturnPlan
    {
        /// <summary>Segundos entre intentos, y lo que se espera a cada paso de un intento.</summary>
        public const double Pause = 2, Patience = 8;
        /// <summary>Veces que la sala no existe y además nadie contesta en su sitio, para dar por hecho que el anfitrión se fue sin despedirse.</summary>
        public const int GoneAtMost = 3;

        private readonly double until;
        private double next;
        private int gone;

        public string Code { get; }
        /// <summary>A quién hay que volver, aunque su sala ya no exista: un corte suyo la cierra y la partida sigue.</summary>
        public string Host { get; }
        public bool Trying { get; private set; }

        public ReturnPlan(string code, string host, double now)
        {
            Code = code;
            Host = host;
            until = now + ReturnBook.Window;
            next = now;
        }

        public int SecondsLeft(double now) => (int)Math.Ceiling(Math.Max(0, until - now));
        public bool IsOver(double now) => now >= until;
        public bool IsDue(double now) => !Trying && now >= next && !IsOver(now);
        public void Tried() => Trying = true;

        /// <summary>El intento no ha salido. Devuelve None si se sigue intentando, o por qué ya no.</summary>
        /// <param name="roomGone">La sala ya no existe.</param>
        public RoomError Failed(RoomError why, bool roomGone, double now)
        {
            Trying = false;
            next = now + Pause;
            switch (why)
            {
                case RoomError.InMatch: return RoomError.TooLate; // el anfitrión ya no lo espera
                case RoomError.NoService:
                case RoomError.Lost:
                case RoomError.Unknown:
                    gone = roomGone ? gone + 1 : 0;
                    return gone >= GoneAtMost ? RoomError.HostLeft : RoomError.None;
                default: return why;
            }
        }
    }
}
