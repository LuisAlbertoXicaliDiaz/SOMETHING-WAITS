using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using SomethingWaits.World;
using UnityEngine.SceneManagement;

namespace SomethingWaits.Tests.EditMode
{
    /// <summary>El guion de las cuatro cinemáticas, con cualquier reparto: nadie se pisa, da tiempo a leer y habla alguien que está.</summary>
    public class FilmScriptTests
    {
        private const float FastestReading = 21f; // letras por segundo

        private static void Pretend(MatchMap map)
        {
            const BindingFlags hidden = BindingFlags.Static | BindingFlags.NonPublic;
            typeof(MatchMaps).GetField("cached", hidden).SetValue(null, map);
            typeof(MatchMaps).GetField("cachedHandle", hidden).SetValue(null, SceneManager.GetActiveScene().GetHashCode());
            typeof(MatchMaps).GetField("known", hidden).SetValue(null, true);
        }

        [TearDown]
        public void Forget() => typeof(MatchMaps).GetField("known", BindingFlags.Static | BindingFlags.NonPublic).SetValue(null, false);

        private static IEnumerable<List<int>> Casts()
        {
            for (int n = 1; n <= 6; n++)
                for (int first = 0; first < 8; first++) yield return Enumerable.Range(0, n).Select(i => (first + i) % 8).ToList();
        }

        private static void Check(IReadOnlyList<FilmLine> script, List<int> cast, float end, string what)
        {
            what += " con " + string.Join(",", cast);
            Assert.IsNotEmpty(script, what);
            float before = 0f;
            foreach (var line in script)
            {
                string about = $"{what}: «{line.Text}» ({line.At:0.0}–{line.Until:0.0})";
                Assert.IsNotEmpty(line.Text, about);
                Assert.GreaterOrEqual(line.At, before, "Se pisa con la anterior. " + about);
                Assert.LessOrEqual(line.Until, end, "Se corta al acabar. " + about);
                Assert.LessOrEqual(line.Text.Length / (line.Until - line.At), FastestReading, "No da tiempo a leerla. " + about);
                Assert.IsTrue(line.Who is FilmScript.Central or FilmScript.Report or FilmScript.Nina or FilmScript.Andres or FilmScript.Vanesa || cast.Contains(line.Who), "Habla quien no está. " + about);
                before = line.Until;
            }
        }

        [TestCase(MatchMap.Laboratorio)]
        [TestCase(MatchMap.Bosque)]
        public void TheIntroCanBeRead(MatchMap map)
        {
            Pretend(map);
            var radios = Enum.GetValues(typeof(SurpriseKind)).Cast<SurpriseKind>().Select(SurpriseRules.RadioOf).Append(string.Empty).Distinct().ToArray();
            foreach (var cast in Casts())
                foreach (string radio in radios) Check(FilmScript.Intro(map == MatchMap.Bosque, cast, radio), cast, IntroCamera.Shots[^1].End, $"Inicial de {map}");
        }

        [TestCase(MatchMap.Laboratorio)]
        [TestCase(MatchMap.Bosque)]
        public void TheEndingCanBeRead(MatchMap map)
        {
            Pretend(map);
            bool forest = map == MatchMap.Bosque;
            foreach (var cast in Casts())
                for (int total = cast.Count; total <= 6; total++)
                    Check(FilmScript.Ending(forest, cast, total), cast, forest ? ForestEscapeFilm.EndAt : EscapeCamera.EndAt, $"Final de {map}, {cast.Count} de {total}");
        }
    }
}
