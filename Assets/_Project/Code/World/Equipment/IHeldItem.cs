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
        /// <summary>Cambiando la pila de la linterna, en el equipo de quien la cambia: la pila que lleva la mano (base en el origen, polo hacia +Y). Si no, null.</summary>
        Transform Pack { get; }
        /// <summary>Lo que lleva se lee: la mano no baja al guardar la linterna.</summary>
        bool ReadsItem { get; }
        /// <summary>Está apuntando con el arma. Lo saben todos los equipos.</summary>
        bool IsAiming { get; }
        /// <summary>
        /// Dónde tiene que ir lo que cuelga de la mano (el padre de <see cref="ItemGrip"/>) para que la mira quede en
        /// <paramref name="sight"/> y el cañón mire hacia <paramref name="look"/>. Falso si no lleva un arma.
        /// </summary>
        bool AimPose(Vector3 sight, Quaternion look, out Pose hand);
        /// <summary>Retroceso del último disparo, de 0 a 1.</summary>
        float Recoil => 0f;
        /// <summary>Segundos que lleva recargando un arma (<see cref="ShotgunReload"/>), o negativo.</summary>
        float ReloadClock => -1f;
        /// <summary>
        /// Arma larga: dónde la sujeta la otra mano. <paramref name="reach"/>: 0 en el guardamanos, 1 en la recámara; <paramref name="pocket"/>: 1 cogiendo cartuchos del bolsillo.
        /// </summary>
        bool TryGetSupport(out Vector3 onGun, out float pocket) { onGun = default; pocket = 0f; return false; }
        /// <summary>El centro del guardamanos de un arma larga y su giro (Z hacia la boca).</summary>
        bool TryGetFore(out Vector3 at, out Quaternion turn) { at = default; turn = Quaternion.identity; return false; }
        /// <summary>Copia del modelo de un objeto, colocada como va en la palma. Null si no existe.</summary>
        Transform PreviewOf(string item) => null;
        /// <summary>Boca de la recámara abierta y hacia dónde entran los cartuchos.</summary>
        bool TryGetChamber(out Vector3 at, out Vector3 way) { at = way = default; return false; }
    }
}
