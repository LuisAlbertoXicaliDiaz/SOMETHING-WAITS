using System;

namespace SomethingWaits.Net
{
    /// <summary>Las seis casillas donde se escribe el código: avanzan solas, aceptan pegar entero y con mando se cambia el signo sin teclado.</summary>
    public sealed class CodeEntry
    {
        private readonly char[] signs = new char[RoomCode.Length]; // '\0': vacía

        /// <summary>Casilla en la que se escribe.</summary>
        public int At { get; private set; }
        public char this[int i] => signs[i];
        public int Missing
        {
            get
            {
                int n = 0;
                foreach (char c in signs) if (c == '\0') n++;
                return n;
            }
        }
        /// <summary>El código entero, o null si falta algo.</summary>
        public string Code => Missing == 0 ? new string(signs) : null;

        /// <summary>Escribe un signo y pasa a la siguiente. Devuelve false si ese signo no existe en los códigos.</summary>
        public bool Type(char c)
        {
            c = char.ToUpperInvariant(c);
            if (RoomCode.Alphabet.IndexOf(c) < 0) return false;
            signs[At] = c;
            At = Math.Min(At + 1, RoomCode.Length - 1);
            return true;
        }

        /// <summary>Borra la casilla actual; si ya estaba vacía, la anterior.</summary>
        public void Erase()
        {
            if (signs[At] == '\0' && At > 0) At--;
            signs[At] = '\0';
        }

        public void Clear()
        {
            Array.Clear(signs, 0, signs.Length);
            At = 0;
        }

        public void Move(int by) => At = Math.Max(0, Math.Min(RoomCode.Length - 1, At + by));
        public void MoveTo(int box) { At = 0; Move(box); }

        /// <summary>Con mando: signo siguiente o anterior en la casilla actual, dando la vuelta.</summary>
        public void Turn(int by)
        {
            int n = RoomCode.Alphabet.Length, now = signs[At] == '\0' ? by > 0 ? -1 : n : RoomCode.Alphabet.IndexOf(signs[At]);
            signs[At] = RoomCode.Alphabet[((now + by) % n + n) % n];
        }

        /// <summary>Pega el código aunque venga dentro de una frase. Si no hay ninguno, no cambia nada.</summary>
        public bool Paste(string text)
        {
            string code = RoomCode.Find(text);
            if (code == null) return false;
            code.CopyTo(0, signs, 0, code.Length);
            At = RoomCode.Length - 1;
            return true;
        }
    }
}
