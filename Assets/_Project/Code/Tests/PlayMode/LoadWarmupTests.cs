using System.Collections;
using System.Linq;
using NUnit.Framework;
using SomethingWaits.World;
using UnityEngine;
using UnityEngine.TestTools;

namespace SomethingWaits.Tests.PlayMode
{
    /// <summary>La preparación al cargar termina, no deja nada en la escena y no suelta errores (los haría fallar el propio corredor).</summary>
    public class LoadWarmupTests : HostSceneFixture
    {
        protected override string SceneToLoad => LabCaptureTests.LabScene;

        [UnityTest, Timeout(180000)]
        public IEnumerator FinishesAndLeavesNothingBehind()
        {
            var covered = LoadWarmup.Covered;
            LoadWarmup.Covered = () => true; // las mallas solo se dibujan con la pantalla tapando
            LoadWarmup.Restart();
            for (float limit = Time.realtimeSinceStartup + 90f; LoadWarmup.Busy && Time.realtimeSinceStartup < limit;) yield return null;
            LoadWarmup.Covered = covered;
            Assert.IsFalse(LoadWarmup.Busy, "La preparación termina");
            Assert.AreEqual(0, LoadWarmup.LastErrors, "El hilo de síntesis no toca nada que no deba");
            Assert.IsTrue(LoadWarmup.LastFinished);
            Assert.GreaterOrEqual(LoadWarmup.LastSounds, WarmupSounds.For(MatchMap.Laboratorio).Count, "Están todos los grabados");
            if (!Application.isBatchMode) Assert.Greater(LoadWarmup.LastMeshes, 0, "Y las mallas de los prefabs de red");
            yield return null;
            var left = Resources.FindObjectsOfTypeAll<GameObject>().Where(g => g.name.StartsWith("Calentamiento")).Select(g => g.name).ToArray();
            CollectionAssert.IsEmpty(left, "No queda nada en la escena");
        }

        [Test]
        public void EveryListedSoundExists()
        {
            foreach (var map in new[] { MatchMap.Laboratorio, MatchMap.Bosque })
                foreach (var name in WarmupSounds.For(map))
                    Assert.IsNotNull(Resources.Load<AudioClip>("Audio/" + name), name);
        }
    }
}
