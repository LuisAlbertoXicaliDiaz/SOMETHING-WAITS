using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor.PackageManager;

namespace SomethingWaits.Tests.EditMode
{
    /// <summary>
    /// Verifica que los paquetes clave están resueltos en las versiones fijadas en Docs/decisions/ADR-0001.
    /// Si se cambia una versión, actualizar el ADR y este test a la vez.
    /// </summary>
    public class PackageVersionTests
    {
        private static readonly Dictionary<string, string> Pinned = new Dictionary<string, string>
        {
            { "com.unity.render-pipelines.universal", "17.6.0" },
            { "com.unity.netcode.gameobjects", "2.13.2" },
            { "com.unity.transport", "6.6.0" },
            { "com.unity.inputsystem", "1.20.0" },
            { "com.unity.ai.navigation", "2.0.14" },
            { "com.unity.multiplayer.playmode", "3.0.0" },
            { "com.unity.multiplayer.tools", "2.2.11" },
            { "com.unity.test-framework", "1.8.0" },
        };

        [Test]
        public void PinnedPackagesAreResolvedAtExpectedVersion()
        {
            var installed = PackageInfo.GetAllRegisteredPackages().ToDictionary(p => p.name, p => p.version);
            foreach (var kv in Pinned)
            {
                Assert.IsTrue(installed.ContainsKey(kv.Key), $"Paquete no instalado: {kv.Key}");
                Assert.AreEqual(kv.Value, installed[kv.Key], $"Versión inesperada de {kv.Key}");
            }
        }
    }
}
