using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace SomethingWaits.Creatures.Core
{
    /// <summary>
    /// Los sonidos de las criaturas se sintetizan por código y cuesta: hacerlo todo al aparecer una criatura
    /// daba un tirón de 0,1–0,2 s (más en equipos modestos). Aquí se generan antes, poco a poco, al cargar la partida.
    /// Cada criatura registra sus pasos; nada se pierde si aparece antes de terminar (su Prewarm completa lo que falte).
    /// Solo presentación, en cada equipo.
    /// </summary>
    public static class CreatureSoundWarmup
    {
        private const float FrameBudgetSeconds = 0.008f;
        private static readonly Dictionary<string, Func<IEnumerable<object>>> sources = new();

        /// <summary>Lo llama cada criatura al cargar su código: <paramref name="steps"/> genera un sonido por paso.</summary>
        public static void Register(string creature, Func<IEnumerable<object>> steps) => sources[creature] = steps;

        public static int Registered => sources.Count;

        /// <summary>Genera todos los sonidos registrados repartidos en varios fotogramas: unos 8 ms por fotograma como mucho.</summary>
        public static IEnumerator Run()
        {
            yield return null; // que la escena termine de cargar primero
            var clock = System.Diagnostics.Stopwatch.StartNew();
            foreach (var steps in new List<Func<IEnumerable<object>>>(sources.Values))
            {
                foreach (var _ in steps())
                {
                    if (clock.Elapsed.TotalSeconds < FrameBudgetSeconds) continue;
                    yield return null;
                    clock.Restart();
                }
            }
        }

        /// <summary>Todo de golpe (pruebas y herramientas).</summary>
        public static void RunNow()
        {
            foreach (var steps in sources.Values)
                foreach (var _ in steps()) { }
        }
    }
}
