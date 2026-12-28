using System.Text;

namespace SomethingWaits.UI
{
    /// <summary>Escribir un nombre con el mando: cambiar la letra, moverse y borrar. Mayúscula al empezar cada palabra.</summary>
    internal sealed class NameEntry
    {
        private const string Letters = "abcdefghijklmnñopqrstuvwxyzáéíóúü0123456789 ";
        private readonly StringBuilder text = new();
        private int most;

        public int At { get; private set; }
        /// <summary>Lo escrito, con el hueco en el que se está.</summary>
        public string Raw => text.ToString();
        public string Text => text.ToString().Trim();

        public void Begin(string name, int longest)
        {
            most = longest;
            text.Clear().Append(name ?? string.Empty);
            if (text.Length > most) text.Length = most;
            At = text.Length - 1;
            if (text.Length < most) { text.Append(' '); At = text.Length - 1; }
        }

        public void Turn(int by)
        {
            int now = Letters.IndexOf(char.ToLowerInvariant(text[At]));
            if (now < 0) now = 0;
            char next = Letters[((now + by) % Letters.Length + Letters.Length) % Letters.Length];
            text[At] = At == 0 || text[At - 1] == ' ' ? char.ToUpperInvariant(next) : next;
        }

        /// <summary>A la derecha del todo abre una letra nueva, si cabe y la última no está vacía.</summary>
        public void Move(int by)
        {
            if (by < 0) { if (At > 0) At--; return; }
            if (At < text.Length - 1) At++;
            else if (text.Length < most && text[At] != ' ') { text.Append(' '); At++; }
        }

        /// <summary>Quita la letra; en un hueco, la anterior.</summary>
        public void Erase()
        {
            if (text[At] == ' ' && At > 0) At--;
            if (text.Length > 1) text.Remove(At, 1);
            else text[0] = ' ';
            if (At >= text.Length) { text.Append(' '); At = text.Length - 1; }
        }
    }
}
