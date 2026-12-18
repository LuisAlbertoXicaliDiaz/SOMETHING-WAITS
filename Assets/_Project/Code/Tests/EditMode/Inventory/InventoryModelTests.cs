using NUnit.Framework;
using SomethingWaits.Inventory;
using UnityEngine;

namespace SomethingWaits.Tests.EditMode.Inventory
{
    public class InventoryModelTests
    {
        [Test]
        public void DefaultsToFourEmptySlots()
        {
            var m = new InventoryModel();
            Assert.AreEqual(4, m.Capacity);
            Assert.AreEqual(0, m.Count);
            Assert.IsFalse(m.IsFull);
        }

        [Test]
        public void FillsFirstFreeSlotAndRejectsWhenFull()
        {
            var m = new InventoryModel();
            Assert.AreEqual(0, m.TryAdd(7));
            Assert.AreEqual(1, m.TryAdd(7));
            Assert.AreEqual(2, m.TryAdd(3));
            Assert.AreEqual(3, m.TryAdd(9));
            Assert.IsTrue(m.IsFull);
            Assert.AreEqual(-1, m.TryAdd(5));
            Assert.AreEqual(4, m.Count);
        }

        [Test]
        public void RemovingFreesSlotForReuse()
        {
            var m = new InventoryModel();
            m.TryAdd(1); m.TryAdd(2); m.TryAdd(3);
            Assert.AreEqual(2, m.TryRemoveAt(1));
            Assert.AreEqual(InventoryModel.Empty, m[1]);
            Assert.AreEqual(1, m.TryAdd(8), "Se reutiliza el primer hueco libre");
        }

        [Test]
        public void RemovingEmptyOrInvalidSlotReturnsEmpty()
        {
            var m = new InventoryModel();
            Assert.AreEqual(InventoryModel.Empty, m.TryRemoveAt(0));
            Assert.AreEqual(InventoryModel.Empty, m.TryRemoveAt(-1));
            Assert.AreEqual(InventoryModel.Empty, m.TryRemoveAt(4));
        }

        [Test]
        public void ConsumeRemovesOneUnit()
        {
            var m = new InventoryModel();
            m.TryAdd(5); m.TryAdd(5);
            Assert.IsTrue(m.TryConsume(5));
            Assert.IsTrue(m.Contains(5));
            Assert.IsTrue(m.TryConsume(5));
            Assert.IsFalse(m.TryConsume(5));
        }

        [Test]
        public void EmptyIdIsNeverStored()
        {
            var m = new InventoryModel();
            Assert.AreEqual(-1, m.TryAdd(InventoryModel.Empty));
            Assert.IsFalse(m.Contains(InventoryModel.Empty));
        }

        [Test]
        public void CapacityIsConfigurable()
        {
            var m = new InventoryModel(3); // p. ej. un rol con menos inventario
            m.TryAdd(1); m.TryAdd(1); m.TryAdd(1);
            Assert.IsTrue(m.IsFull);
            Assert.Throws<System.ArgumentOutOfRangeException>(() => new InventoryModel(0));
        }
    }

    public class ItemCatalogTests
    {
        [Test]
        public void IdsAreOneBasedPositions()
        {
            var a = ScriptableObject.CreateInstance<ItemDefinition>();
            var b = ScriptableObject.CreateInstance<ItemDefinition>();
            var catalog = ScriptableObject.CreateInstance<ItemCatalog>();
            try
            {
                catalog.SetItems(new[] { a, b });
                Assert.AreEqual(1, catalog.IdOf(a));
                Assert.AreEqual(2, catalog.IdOf(b));
                Assert.AreSame(b, catalog.Get(2));
                Assert.IsNull(catalog.Get(0), "0 significa hueco vacío");
                Assert.IsNull(catalog.Get(3));
            }
            finally
            {
                Object.DestroyImmediate(a);
                Object.DestroyImmediate(b);
                Object.DestroyImmediate(catalog);
            }
        }

        [Test]
        public void PrototypeCatalogMatchesHandoffTestItems()
        {
            // Conserva IDs 1–4 (Linterna, Batería, Tarjeta roja, Fusible), 5–8 para la misión variable 9 el lanzadardos (2026-12-14) 10 el mono de cuerda (2026-12-15) y 11–17 los objetos de D-20 (2026-12-17).
            var catalog = UnityEditor.AssetDatabase.LoadAssetAtPath<ItemCatalog>("Assets/_Project/Data/Items/ItemCatalog.asset");
            Assert.IsNotNull(catalog);
            Assert.AreEqual(17, catalog.Count);
            Assert.AreEqual(("Linterna", ItemKind.Flashlight), (catalog.Get(1).DisplayName, catalog.Get(1).Kind));
            Assert.AreEqual(("Batería", ItemKind.Battery), (catalog.Get(2).DisplayName, catalog.Get(2).Kind));
            Assert.AreEqual(("Tarjeta roja", ItemKind.Key), (catalog.Get(3).DisplayName, catalog.Get(3).Kind));
            Assert.AreEqual(("Fusible", ItemKind.Objective), (catalog.Get(4).DisplayName, catalog.Get(4).Kind));
            Assert.AreEqual(("Desarmador", ItemKind.Tool), (catalog.Get(5).DisplayName, catalog.Get(5).Kind));
            Assert.AreEqual(("Palanca", ItemKind.Tool), (catalog.Get(6).DisplayName, catalog.Get(6).Kind));
            Assert.AreEqual(("Tarjeta negra", ItemKind.Key), (catalog.Get(7).DisplayName, catalog.Get(7).Kind));
            Assert.AreEqual(("Credencial", ItemKind.Credential), (catalog.Get(8).DisplayName, catalog.Get(8).Kind));
            Assert.AreEqual(("Lanzadardos", ItemKind.DartGun), (catalog.Get(9).DisplayName, catalog.Get(9).Kind));
            Assert.AreEqual(("Mono de cuerda", ItemKind.Decoy), (catalog.Get(10).DisplayName, catalog.Get(10).Kind));
            Assert.AreEqual(("Tarjeta azul", ItemKind.Key), (catalog.Get(11).DisplayName, catalog.Get(11).Kind));
            Assert.AreEqual(("Tarjeta verde", ItemKind.Key), (catalog.Get(12).DisplayName, catalog.Get(12).Kind));
            Assert.AreEqual(("Tarjeta amarilla", ItemKind.Key), (catalog.Get(13).DisplayName, catalog.Get(13).Kind));
            Assert.AreEqual(("Cizalla", ItemKind.Tool), (catalog.Get(14).DisplayName, catalog.Get(14).Kind));
            Assert.AreEqual(("Vial de muestra", ItemKind.Generic), (catalog.Get(15).DisplayName, catalog.Get(15).Kind));
            Assert.AreEqual(("Manivela", ItemKind.Tool), (catalog.Get(16).DisplayName, catalog.Get(16).Kind));
            Assert.AreEqual(("Nota con un código", ItemKind.Generic), (catalog.Get(17).DisplayName, catalog.Get(17).Kind));
        }
    }
}
