using System;

namespace SomethingWaits.Net
{
    public enum RoomState { Idle, Creating, Searching, Entering, Open, Failed }

    /// <summary>
    /// Los pasos para crear una sala o entrar en ella, sin nada de pantalla ni de Epic. Un solo intento a la vez:
    /// lo que responda un intento cancelado se descarta, y si llegó a abrir una sala, se cierra.
    /// </summary>
    public sealed class RoomFlow
    {
        private readonly IRooms rooms;
        private readonly Func<bool, bool> start; // arranca la red: anfitrión o invitado
        private int attempt;
        private double limit;

        /// <summary>Segundos que se espera a Epic, y al anfitrión después, antes de darlo por perdido.</summary>
        public const double Patience = 20;
        private readonly Func<double> clock;

        public RoomState State { get; private set; }
        public RoomError Error { get; private set; }
        public string Code => State == RoomState.Open || State == RoomState.Entering ? rooms.Code : null;
        /// <summary>La voz de la sala abierta, o null.</summary>
        public IVoiceLine Voice => Code != null ? rooms.Voice : null;
        public bool IsBusy => State == RoomState.Creating || State == RoomState.Searching || State == RoomState.Entering;

        public RoomFlow(IRooms rooms, Func<bool, bool> start, Func<double> clock)
        {
            this.clock = clock;
            this.rooms = rooms;
            this.start = start;
        }

        /// <summary>Crea la sala y abre la partida. Devuelve false si ya hay algo en marcha.</summary>
        public bool Create()
        {
            if (IsBusy || State == RoomState.Open) return false;
            int mine = Begin(RoomState.Creating);
            rooms.SignIn(signed =>
            {
                if (mine != attempt) return;
                if (signed != RoomError.None) { Fail(signed); return; }
                rooms.Create(created =>
                {
                    if (mine != attempt) { if (created == RoomError.None) rooms.Leave(); return; }
                    if (created != RoomError.None) { Fail(created); return; }
                    if (start(true)) State = RoomState.Open;
                    else Fail(RoomError.NoService);
                });
            });
            return true;
        }

        /// <summary>Busca la sala y entra. <paramref name="typed"/> puede llevar minúsculas, espacios o guiones.</summary>
        public bool Join(string typed)
        {
            string code = RoomCode.Clean(typed);
            if (code == null || IsBusy || State == RoomState.Open) return false;
            int mine = Begin(RoomState.Searching);
            rooms.SignIn(signed =>
            {
                if (mine != attempt) return;
                if (signed != RoomError.None) { Fail(signed); return; }
                rooms.Join(code, joined =>
                {
                    if (mine != attempt) { if (joined == RoomError.None) rooms.Leave(); return; }
                    if (joined != RoomError.None) { Fail(joined); return; }
                    State = RoomState.Entering; // falta que el anfitrión nos acepte
                    limit = clock() + Patience;
                    if (!start(false)) Fail(RoomError.NoService);
                });
            });
            return true;
        }

        /// <summary>Vuelve a la partida de la que se cayó. Devuelve false si ya hay algo en marcha.</summary>
        public bool Return(string code, string host, double patience)
        {
            if (IsBusy || State == RoomState.Open) return false;
            int mine = Begin(RoomState.Searching);
            limit = clock() + patience;
            rooms.SignIn(signed =>
            {
                if (mine != attempt) return;
                if (signed != RoomError.None) { Fail(signed); return; }
                rooms.Return(code, host, joined =>
                {
                    // Llega tarde: si otro intento está en marcha va a la misma sala, y dejarla se la quitaría.
                    if (mine != attempt) { if (joined == RoomError.None && !IsBusy && State != RoomState.Open) rooms.Leave(); return; }
                    if (joined != RoomError.None) { Fail(joined); return; }
                    State = RoomState.Entering;
                    limit = clock() + patience;
                    if (!start(false)) Fail(RoomError.NoService);
                });
            });
            return true;
        }

        /// <summary>Una vez por fotograma: si nadie responde, se deja de esperar.</summary>
        public void Tick()
        {
            if (IsBusy && clock() > limit) Fail(RoomError.NoService);
        }

        /// <summary>El anfitrión nos ha aceptado.</summary>
        public void Entered()
        {
            if (State == RoomState.Entering) State = RoomState.Open;
        }

        /// <summary>La red se ha parado. Sin motivo es que hemos salido nosotros.</summary>
        public void Stopped(RoomError why)
        {
            if (State == RoomState.Idle || State == RoomState.Failed) return;
            if (why == RoomError.None) Cancel();
            else Fail(why);
        }

        /// <summary>Deja de buscar, o cierra la sala en la que se está. Después se puede crear otra sin reiniciar.</summary>
        public void Cancel()
        {
            attempt++;
            State = RoomState.Idle;
            Error = RoomError.None;
            rooms.Leave();
        }

        private int Begin(RoomState state)
        {
            State = state;
            Error = RoomError.None;
            limit = clock() + Patience;
            return ++attempt;
        }

        private void Fail(RoomError why)
        {
            attempt++;
            State = RoomState.Failed;
            Error = why;
            rooms.Leave();
        }

        /// <summary>Qué ha pasado y qué puede hacer el jugador, en dos líneas.</summary>
        public static (string What, string Fix) Explain(RoomError error) => error switch
        {
            RoomError.NotFound => ("Esa sala no existe o ya se cerró.", "Revisa el código con tu equipo."),
            RoomError.Full => ("La sala está llena: ya son seis.", "Pide que alguien te haga sitio o crea otra."),
            RoomError.InMatch => ("La partida ya ha empezado.", "Espera a que terminen y vuelve a entrar."),
            RoomError.OtherVersion => ("Esa sala usa otra versión del juego.", "Para jugar juntos, todos necesitan la misma."),
            RoomError.NoService => ("No hay conexión con las salas.", "Comprueba tu internet y vuelve a intentarlo."),
            RoomError.NoKeys => ("A esta copia le faltan los archivos de las salas.", "Puedes jugar solo o pedir una copia completa."),
            RoomError.NoLibrary => ("Este equipo no puede abrir las salas.", "Instala Visual C++ (viene junto al juego) y ábrelo de nuevo."),
            RoomError.Lost => ("Se ha perdido la conexión con la partida.", "Comprueba tu internet y vuelve a entrar con el código."),
            RoomError.TooLate => ("Ya no se puede volver a esa partida.", "Terminó, o pasaron los 60 segundos para volver."),
            RoomError.HostLeft => ("Quien creó la sala se ha ido.", "Pídele un código nuevo o crea tú la sala."),
            RoomError.None => (string.Empty, string.Empty),
            _ => ("No se ha podido entrar en la sala.", "Vuelve a intentarlo en unos segundos."),
        };
    }
}
