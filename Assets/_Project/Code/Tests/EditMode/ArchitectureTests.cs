using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor.Compilation;

namespace SomethingWaits.Tests.EditMode
{
    /// <summary>
    /// Verifica las reglas de dependencias entre módulos descritas en Docs/TECHNICAL_DESIGN.md §3.
    /// Lee los ensamblados que Unity compila a partir de los .asmdef del proyecto.
    /// </summary>
    public class ArchitectureTests
    {
        private const string Prefix = "SomethingWaits.";
        private const string TestsPrefix = "SomethingWaits.Tests.";

        private static readonly string[] ExpectedRuntimeAssemblies =
        {
            "SomethingWaits.Core",
            "SomethingWaits.Net",
            "SomethingWaits.World",
            "SomethingWaits.Players",
            "SomethingWaits.Inventory",
            "SomethingWaits.Missions",
            "SomethingWaits.Roles",
            "SomethingWaits.Creatures.Core",
            "SomethingWaits.Director",
            "SomethingWaits.MatchSetup",
            "SomethingWaits.Audio",
            "SomethingWaits.UI",
            "SomethingWaits.DebugTools",
        };

        private static Dictionary<string, string[]> ProjectAssemblies()
        {
            return CompilationPipeline.GetAssemblies(AssembliesType.Editor)
                .Where(a => a.name.StartsWith(Prefix))
                .ToDictionary(
                    a => a.name,
                    a => a.assemblyReferences
                        .Select(r => r.name)
                        .Where(n => n.StartsWith(Prefix))
                        .ToArray());
        }

        private static IEnumerable<KeyValuePair<string, string[]>> RuntimeAssemblies()
        {
            return ProjectAssemblies().Where(kv => !kv.Key.StartsWith(TestsPrefix));
        }

        [Test]
        public void AllExpectedModulesExist()
        {
            var names = ProjectAssemblies().Keys.ToList();
            foreach (var expected in ExpectedRuntimeAssemblies)
            {
                CollectionAssert.Contains(names, expected, $"Falta el módulo {expected}");
            }
        }

        [Test]
        public void CoreHasNoProjectDependencies()
        {
            var refs = ProjectAssemblies()["SomethingWaits.Core"];
            CollectionAssert.IsEmpty(refs, "SomethingWaits.Core no debe depender de otros módulos del proyecto");
        }

        [Test]
        public void NoModuleDependsOnUiOrDebugTools()
        {
            foreach (var kv in RuntimeAssemblies())
            {
                // UI y las herramientas de depuración (incluido su ensamblado de editor) son la capa superior.
                if (kv.Key == "SomethingWaits.UI" || kv.Key.StartsWith("SomethingWaits.DebugTools")) continue;
                CollectionAssert.DoesNotContain(kv.Value, "SomethingWaits.UI", $"{kv.Key} no debe depender de UI");
                Assert.IsFalse(kv.Value.Any(r => r.StartsWith("SomethingWaits.DebugTools")),
                    $"{kv.Key} no debe depender de DebugTools");
            }
        }

        [Test]
        public void CreatureCoreNeverReferencesSpecificCreatures()
        {
            var refs = ProjectAssemblies()["SomethingWaits.Creatures.Core"];
            var specific = refs.Where(r => r.StartsWith("SomethingWaits.Creatures.") && r != "SomethingWaits.Creatures.Core");
            CollectionAssert.IsEmpty(specific, "El núcleo de criaturas no puede referenciar criaturas concretas");
        }

        [Test]
        public void SpecificCreaturesDoNotReferenceEachOther()
        {
            foreach (var kv in RuntimeAssemblies().Where(kv =>
                         kv.Key.StartsWith("SomethingWaits.Creatures.") && kv.Key != "SomethingWaits.Creatures.Core"))
            {
                var others = kv.Value.Where(r => r.StartsWith("SomethingWaits.Creatures.")
                                                 && r != "SomethingWaits.Creatures.Core");
                CollectionAssert.IsEmpty(others, $"{kv.Key} no debe depender de otra criatura");
            }
        }

        [Test]
        public void RuntimeModulesNeverReferenceTests()
        {
            foreach (var kv in RuntimeAssemblies())
            {
                Assert.IsFalse(kv.Value.Any(r => r.StartsWith(TestsPrefix)), $"{kv.Key} no debe depender de tests");
            }
        }

        [Test]
        public void GameplayModulesDoNotReferenceCreaturesOrDirector()
        {
            // Jugadores, inventario, misiones, roles y mundo no conocen a las criaturas ni al director:
            // la información fluye hacia las criaturas solo a través de estímulos del mundo.
            string[] gameplay =
            {
                "SomethingWaits.World", "SomethingWaits.Players", "SomethingWaits.Inventory",
                "SomethingWaits.Missions", "SomethingWaits.Roles", "SomethingWaits.Net",
            };
            var all = ProjectAssemblies();
            foreach (var name in gameplay)
            {
                var refs = all[name];
                Assert.IsFalse(refs.Any(r => r.StartsWith("SomethingWaits.Creatures.")),
                    $"{name} no debe depender de criaturas");
                CollectionAssert.DoesNotContain(refs, "SomethingWaits.Director", $"{name} no debe depender del director");
            }
        }
    }
}
