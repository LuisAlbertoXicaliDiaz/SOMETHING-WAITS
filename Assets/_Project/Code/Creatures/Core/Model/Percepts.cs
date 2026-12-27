using UnityEngine;

namespace SomethingWaits.Creatures.Core
{
    /// <summary>
    /// Todo lo que una criatura sabe en un instante, y nada más: lo que ve, oye y huele, y sobre su propio cuerpo.
    /// La toma de decisiones solo recibe esto; nunca consulta jugadores, inventario, misión ni interfaz.
    /// </summary>
    public struct Percepts
    {
        public Vector3 Self;
        public bool Arrived;

        /// <summary>Corre en línea recta y tiene una pared o un hueco justo delante.</summary>
        public bool Blocked;
        /// <summary>No sabe abrir puertas y tiene una cerrada en su camino.</summary>
        public bool DoorInWay;
        /// <summary>Ve a la presa, pero hay un mueble, un hueco o una puerta cerrada entre las dos: en línea recta no llega.</summary>
        public bool LaneBlocked;
        /// <summary>Ve a la presa a través de una puerta cerrada: por la reja o el cristal.</summary>
        public bool PreyBehindDoor;
        /// <summary>Hay corriente en el edificio: la nota en las paredes.</summary>
        public bool Powered;
        /// <summary>Vive dentro de la pared (D-22): está ciego y solo nota lo que hace ruido.</summary>
        public bool InWalls;
        /// <summary>Desde la pared en la que está llegaría con el brazo a la presa que nota.</summary>
        public bool WallReach;
        /// <summary>Suelo delante de la pared por la que podría salir entera, o volver a entrar.</summary>
        public Vector3? WallDoor;

        // Vista: solo si ahora mismo hay línea de visión.
        public bool SeesPrey;
        /// <summary>Ha reunido atención suficiente para estar segura.</summary>
        public bool Certain;
        public ulong PreyId;
        public Vector3 PreyPosition;
        public float PreyDistance;
        /// <summary>No la ve: la vio meterse en un escondite y sabe que sigue ahí. <see cref="PreyPosition"/> es el sitio delante.</summary>
        public bool PreyInHideout;
        /// <summary>La presa que ve está leyendo una nota: lo dice el host, que es quien se la abrió.</summary>
        public bool PreyReading;
        /// <summary>Hay otra persona cerca de la que ve.</summary>
        public bool OtherPreyNear;
        /// <summary>La presa que ve no lleva ninguna luz encendida.</summary>
        public bool PreyInDark;
        /// <summary>Una linterna la está alumbrando: sabe que la han visto.</summary>
        public bool InLight;
        /// <summary>De dónde viene esa luz. No dice quién la lleva.</summary>
        public Vector3? LightFrom;
        /// <summary>Alguien la tiene a la vista. Solo lo notan las criaturas a las que les importa.</summary>
        public bool Observed;
        public float ObserverDistance;
        /// <summary>De dónde viene la mirada. Vacío si quien mira está escondido o caído: eso no lo delata.</summary>
        public Vector3? ObserverPosition;

        // Oído: el ruido más fuerte desde el último instante.
        public bool Heard;
        public Vector3 NoisePosition;
        public float NoiseLoudness;

        // Olfato: siguiente marca del rastro.
        public bool SmellsTrail;
        public Vector3 TrailPosition;
        public double TrailTime;
        public ulong TrailScent;

        /// <summary>Sangre fresca: dónde ha caído alguien hace poco. No dice si sigue ahí.</summary>
        public bool SmellsBlood;
        public Vector3 BloodPosition;

        // Escondites: solo lo que nota plantada justo delante.
        /// <summary>Hay alguien dentro del escondite que tiene delante (olor cercano).</summary>
        public bool SmellsHidden;
        public ulong HiddenId;
        /// <summary>Además se le escapa luz por la rendija.</summary>
        public bool HiddenShowsLight;
    }
}
