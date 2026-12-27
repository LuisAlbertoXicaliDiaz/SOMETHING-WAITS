using System.Security.Cryptography;
using System.Text;

namespace SomethingWaits.Net
{
    /// <summary>Código de sala: seis signos sin los que se confunden al leerlos (0/O, 1/I/L).</summary>
    public static class RoomCode
    {
        public const int Length = 6;
        public const string Alphabet = "ABCDEFGHJKMNPQRSTUVWXYZ23456789";

        public static string New()
        {
            var bytes = new byte[1];
            var code = new StringBuilder(Length);
            using var random = RandomNumberGenerator.Create();
            while (code.Length < Length)
            {
                random.GetBytes(bytes);
                if (bytes[0] < 256 / Alphabet.Length * Alphabet.Length) code.Append(Alphabet[bytes[0] % Alphabet.Length]); // sin sesgo
            }
            return code.ToString();
        }

        /// <summary>Acepta minúsculas, espacios y guiones. Devuelve null si no puede ser un código.</summary>
        public static string Clean(string typed)
        {
            if (typed == null) return null;
            var code = new StringBuilder(Length);
            foreach (char c in typed.ToUpperInvariant())
            {
                if (char.IsWhiteSpace(c) || c == '-') continue;
                if (Alphabet.IndexOf(c) < 0 || code.Length == Length) return null;
                code.Append(c);
            }
            return code.Length == Length ? code.ToString() : null;
        }

        /// <summary>El código que haya en un texto pegado: el texto entero o la única palabra que puede serlo.</summary>
        public static string Find(string text)
        {
            if (string.IsNullOrEmpty(text) || text.Length > 500) return null;
            string whole = Clean(text);
            if (whole != null) return whole;
            string found = null;
            foreach (string word in text.Split(' ', '\n', '\r', '\t', ':', ',', '.', '«', '»', '"', '(', ')'))
            {
                // Una palabra corriente de seis letras no es un código: ha de llevar algún número o ir en mayúsculas.
                string code = Clean(word);
                if (code == null || word != word.ToUpperInvariant() && word.IndexOfAny("23456789".ToCharArray()) < 0) continue;
                if (found != null && found != code) return null;
                found = code;
            }
            return found;
        }
    }
}
