using System.Collections.Generic;
using NUnit.Framework;
using SomethingWaits.World;
using UnityEngine;

namespace SomethingWaits.Tests.EditMode
{
    public sealed class EarsTests
    {
        private readonly List<GameObject> made = new();
        private readonly List<AudioListener> quiet = new();

        [TearDown]
        public void Clean()
        {
            foreach (var go in made) Object.DestroyImmediate(go);
            made.Clear();
            foreach (var ear in quiet) if (ear != null) ear.enabled = true;
            quiet.Clear();
        }

        private AudioListener Ear(bool on)
        {
            var go = new GameObject("oido");
            made.Add(go);
            var ear = go.AddComponent<AudioListener>();
            ear.enabled = on;
            return ear;
        }

        /// <summary>El de un compañero está apagado, pero existe: antes o después que el propio.</summary>
        [Test]
        public void OnlyTheEarThatIsOnCounts()
        {
            foreach (var other in Object.FindObjectsByType<AudioListener>()) if (other.enabled) { other.enabled = false; quiet.Add(other); } // el de la escena abierta
            var before = Ear(false);
            var mine = Ear(true);
            Ear(false);
            Assert.AreSame(mine, Ears.Current());
            Assert.AreSame(mine, Ears.Current(before), "El guardado se apagó: se busca otro");
            Assert.AreSame(mine, Ears.Current(mine));
            mine.enabled = false;
            Assert.IsNull(Ears.Current(mine), "Sin ninguno encendido no se inventa");
        }
    }
}
