using System.Collections.Generic;
using UnityEngine;

namespace SomethingWaits.Players
{
    /// <summary>
    /// Las frases rápidas (C-07): para quien no tiene micrófono o no puede hablar. Solo texto: ni voz (C-03) ni ruido para las criaturas.
    /// Aquí está lo que se ha dicho hace un momento; lo reparte <see cref="PlayerIdentity"/> y lo dibuja la interfaz.
    /// </summary>
    public static class Phrases
    {
        /// <summary>En el orden de la rueda, desde arriba y hacia la derecha. Las aprobadas en el GDD.</summary>
        public static readonly string[] All = { "Ven aquí", "Encontré algo", "Reagrupémonos", "Necesito ayuda", "Estoy perdido", "No hagas ruido" };

        /// <summary>Segundos que se lee, y los que hay que esperar entre una y otra.</summary>
        public const float Shown = 5f, Wait = 1.5f;
        private const int Most = 4;

        public readonly struct Said
        {
            public readonly PlayerIdentity Who;
            public readonly int Phrase;
            public readonly float At;
            public Said(PlayerIdentity who, int phrase, float at) { Who = who; Phrase = phrase; At = at; }
            public string Text => All[Phrase];
        }

        private static readonly List<Said> recent = new();
        /// <summary>De la más antigua a la más nueva; puede incluir alguna ya caducada.</summary>
        public static IReadOnlyList<Said> Recent => recent;

        public static bool Exists(int phrase) => phrase >= 0 && phrase < All.Length;

        /// <summary>Una por persona: la nueva sustituye a la anterior.</summary>
        internal static void Hear(PlayerIdentity who, int phrase, float now)
        {
            if (who == null || !Exists(phrase)) return;
            recent.RemoveAll(s => s.Who == null || s.Who == who || now - s.At > Shown);
            if (recent.Count >= Most) recent.RemoveAt(0);
            recent.Add(new Said(who, phrase, now));
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void Clear() => recent.Clear();
    }
}
