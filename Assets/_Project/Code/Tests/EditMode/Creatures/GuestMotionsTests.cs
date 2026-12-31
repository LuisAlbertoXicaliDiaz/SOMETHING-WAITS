using System.Linq;
using NUnit.Framework;
using SomethingWaits.Creatures.Core;
using SomethingWaits.Creatures.Guest;
using UnityEditor;
using UnityEngine;

namespace SomethingWaits.Tests.EditMode
{
    /// <summary>Los movimientos del Huésped llegan enteros de Blender, cierran bien y encajan con su esqueleto.</summary>
    public class GuestMotionsTests
    {
        private const string File = "Assets/_Project/Art/Creatures/Guest/Movimientos_Guest.bytes";
        private static CreatureMotions motions;
        private static CreatureMotions Motions => motions ??= new(AssetDatabase.LoadAssetAtPath<TextAsset>(File).bytes);

        [Test]
        public void EveryMotionIsThere()
        {
            CollectionAssert.AreEquivalent(new[] { "Quieto", "Anda", "Busca", "Persigue", "Escucha", "Mira", "Elige", "Agarra", "Recobra", "Registra", "Araña", "Aporrea" }, Motions.All.Select(m => m.Name));
            foreach (var m in Motions.All) Assert.AreEqual(m.Name is "Anda" or "Busca" or "Persigue", m.Metres > 0f, m.Name + ": solo avanzan los de andar");
        }

        [Test]
        public void LoopsCloseAndNothingJumps()
        {
            foreach (var m in Motions.All)
            {
                int bones = Motions.Bones.Length;
                Quaternion[] a = new Quaternion[bones], b = new Quaternion[bones];
                int steps = Mathf.CeilToInt(m.Seconds * 120f);
                for (int i = 0; i < steps; i++)
                {
                    Vector3 p = m.Sample(i * m.Seconds / steps, a), q = m.Sample((i + 1) * m.Seconds / steps, b);
                    Assert.Less(Vector3.Distance(p, q), 0.05f, $"{m.Name} {i}");
                    if (m.Loop || i + 1 < steps) for (int k = 0; k < bones; k++) if (Quaternion.Angle(a[k], b[k]) >= 32f) Assert.Fail($"{m.Name} {i} {Motions.Bones[k]} {Quaternion.Angle(a[k], b[k])}");
                }
            }
        }

        [Test]
        public void TheGrabLandsWhenTheHostDecides()
        {
            var definition = AssetDatabase.LoadAssetAtPath<GuestDefinition>("Assets/_Project/Data/Creatures/Guest.asset");
            Assert.AreEqual(0.45f, definition.WindUpSeconds, 0.06f, "«Agarra» saca los brazos a los 0,46 s: si cambia el aviso, cambiar huesped_mover.py");
            Assert.Less(Motions["Elige"].Seconds, definition.WarnSeconds + 0.2f);
        }

        [Test]
        public void ThePrefabUsesThem()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Creatures/Guest.prefab");
            CollectionAssert.IsSubsetOf(Motions.Bones, prefab.GetComponentsInChildren<Transform>(true).Select(t => t.name).ToArray());
            Assert.AreEqual(File, AssetDatabase.GetAssetPath(new SerializedObject(prefab.GetComponent<GuestAnimator>()).FindProperty("motions").objectReferenceValue));
        }
    }
}
