namespace SomethingWaits.World
{
    /// <summary>
    /// Componente opcional junto a un <see cref="NetworkInteractable"/> que el host consulta tras validar
    /// distancia y enfriamiento, y antes de comprobar cerradura y energía. Permite que otros módulos
    /// (p. ej. Inventario con las llaves) amplíen la interacción sin que World dependa de ellos.
    /// </summary>
    public interface IServerInteractionHook
    {
        /// <summary>Solo host. Devolver algo distinto de Ok cancela la interacción con ese motivo.</summary>
        InteractionResult ServerBeforeInteract(NetworkInteractable target, ulong clientId);
    }

    /// <summary>
    /// Permite a una cerradura (p. ej. <c>KeyLock</c> en Inventory) describir qué objeto necesita una puerta
    /// sin que el módulo World dependa de Inventory.
    /// </summary>
    public interface ILockPromptProvider
    {
        string GetLockedPrompt();
    }
}
