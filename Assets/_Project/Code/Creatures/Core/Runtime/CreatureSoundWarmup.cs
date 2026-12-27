using System;
using System.Collections;
using System.Collections.Generic;
using SomethingWaits.World;

namespace SomethingWaits.Creatures.Core
{
    /// <summary>
    /// Los sonidos de las criaturas se sintetizan por código y cuesta: hacerlo todo al aparecer una criatura
    /// daba un tirón de 0,1–0,2 s (más en equipos modestos). Cada criatura registra aquí sus pasos y los genera
    /// <see cref="LoadWarmup"/> al cargar el mapa; nada se pierde si aparece antes de terminar (su Prewarm completa lo que falte).
    /// Solo presentación, en cada equipo.
    /// </summary>
    public static class CreatureSoundWarmup
    {
        private static readonly Dictionary<string, Func<IEnumerable<object>>> sources = new();

        /// <summary>Lo llama cada criatura al cargar su código: <paramref name="steps"/> genera un sonido por paso.</summary>
        public static void Register(string creature, Func<IEnumerable<object>> steps)
        {
            sources[creature] = steps;
            // El Carnicero solo vive en el bosque y Dogdi solo en el laboratorio.
            LoadWarmup.AddSounds(creature, steps, creature == "Swine" ? MatchMap.Bosque : creature == "Hound" ? MatchMap.Laboratorio : null);
        }

        public static int Registered => sources.Count;

        /// <summary>Lo arranca el generador de criaturas; del reparto por fotogramas se encarga ya <see cref="LoadWarmup"/>.</summary>
        public static IEnumerator Run()
        {
            yield break;
        }

        /// <summary>Todo de golpe (pruebas y herramientas).</summary>
        public static void RunNow()
        {
            foreach (var steps in sources.Values)
                foreach (var _ in steps()) { }
        }
    }
}
