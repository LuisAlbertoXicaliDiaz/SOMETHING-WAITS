using NUnit.Framework;
using SomethingWaits.Inventory;
using SomethingWaits.World;

namespace SomethingWaits.Tests.EditMode.Inventory
{
    public class KeyLockMessageTests
    {
        [Test]
        public void SingleMissingItemShowsExactMissingName()
        {
            var required = new[] { (1, "Desarmador") };
            Assert.AreEqual("Te falta: Desarmador", KeyLock.DescribeMissing(_ => false, required));

            var pliers = new[] { (2, "Pinzas") };
            Assert.AreEqual("Te falta: Pinzas", KeyLock.DescribeMissing(_ => false, pliers));
        }

        [Test]
        public void CompositeLockListsOnlyMissingItems()
        {
            var required = new[] { (1, "Tarjeta negra"), (2, "Credencial") };

            Assert.AreEqual("Te falta: Tarjeta negra y Credencial", KeyLock.DescribeMissing(_ => false, required));
            Assert.AreEqual("Te falta: Credencial", KeyLock.DescribeMissing(id => id == 1, required));
            Assert.AreEqual("Te falta: Tarjeta negra", KeyLock.DescribeMissing(id => id == 2, required));
            Assert.IsNull(KeyLock.DescribeMissing(id => id == 1 || id == 2, required));
        }

        [Test]
        public void DefaultLockedDescriptionRemainsCerradaConLlaveWithoutKeyLock()
        {
            Assert.AreEqual("Cerrada con llave", InteractionText.Describe(InteractionResult.Locked));
        }
    }
}
