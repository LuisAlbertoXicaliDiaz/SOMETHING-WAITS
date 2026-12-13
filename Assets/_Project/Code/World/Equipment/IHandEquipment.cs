namespace SomethingWaits.World
{
    public enum EquipmentUseResult : byte
    {
        Ok = 0,
        Empty = 1,
        NotEquipped = 2,
        Busy = 3,
    }

    /// <summary>
    /// Equipo que solo funciona si el jugador lleva su objeto en el inventario (p. ej. la linterna).
    /// Inventario avisa cuando el objeto entra o sale; el equipo no conoce el inventario.
    /// </summary>
    public interface IHandEquipment
    {
        /// <summary>Lleva el objeto (replicado).</summary>
        bool IsEquipped { get; }
        /// <summary>Solo host: lo llama Inventario al cambiar el contenido.</summary>
        void ServerSetEquipped(bool equipped);
        /// <summary>Solo host: usar el equipo (encender/apagar).</summary>
        EquipmentUseResult ServerUse();
    }

    public static class EquipmentText
    {
        public static string Describe(EquipmentUseResult result) => Describe(result, ControlInput.LastDevice);

        public static string Describe(EquipmentUseResult result, ControlInput.DeviceKind device) => result switch
        {
            EquipmentUseResult.Empty => $"Sin batería: pulsa {ControlInput.PromptFor("Battery", device)} para cambiarla",
            EquipmentUseResult.NotEquipped => "No llevas la linterna",
            EquipmentUseResult.Busy => "Cambiando la batería...",
            _ => null,
        };
    }
}
