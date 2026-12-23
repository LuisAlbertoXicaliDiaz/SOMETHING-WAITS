using UnityEngine;

namespace SomethingWaits.World
{
    /// <summary>
    /// Qué lleva en las manos según el hueco elegido. La linterna va en la derecha; cualquier otro objeto, en la izquierda.
    /// El módulo Players lo usa para colocar los brazos sin conocer el inventario.
    /// </summary>
    public interface IHeldItem
    {
        /// <summary>Gesto de usar lo que lleva en la mano. Solo se ve: no cambia nada.</summary>
        void PlayUse();
        /// <summary>El hueco elegido es el de la linterna.</summary>
        bool EquipmentSelected { get; }
        /// <summary>Se está viendo un objeto en la mano izquierda.</summary>
        bool ShowsItem { get; }
        /// <summary>Nombre del objeto que se ve en la mano, o null.</summary>
        string ShownName { get; }
        /// <summary>Muñeca de la mano que lo sujeta.</summary>
        Transform ItemGrip { get; }
    }
}
