using UnityEngine;

namespace SomethingWaits.Players
{
    /// <summary>Cambiar la pila: por dónde va la mano izquierda en la vista propia y quién lleva la pila en cada momento.</summary>
    public sealed partial class HandRig
    {
        [Tooltip("Tapa, boca y pila de la linterna.")]
        [SerializeField] private TorchBattery battery;

        public TorchBattery Battery => battery;
        /// <summary>Segundos que lleva el cambio de batería; 0 si no hay ninguno. En todos los equipos.</summary>
        public float Changing => changing;

        /// <summary>Fuera de la vista, por debajo: ahí se guarda la mano y ahí coge la pila nueva.</summary>
        private static readonly Vector3 Below = new(-0.15f, -0.48f, -0.10f);
        /// <summary>
        /// Recorrido de la mano (del centro del puño), en segundos: x hacia fuera de la vista (0–1); y, a lo largo de la linterna; z, apartada hacia la izquierda.
        /// Abre la tapa, se aparta para que caiga la gastada, baja al bolsillo, trae la nueva, la mete y cierra.
        /// </summary>
        /// <summary>La coge por la base: asoma media pila por encima del puño, la parte ámbar y el polo, y se ve entrar.</summary>
        private const float Shows = 0.038f, AtMouthHand = TorchBattery.AtMouth - Shows;
        private static readonly (float at, Vector3 to)[] Path =
        {
            (0.18f, new(1f, -0.20f, 0f)), (0.44f, new(0f, -0.150f, 0f)), (0.50f, new(0f, -0.152f, 0f)), (0.64f, new(0.06f, -0.185f, 0.075f)), (0.72f, new(0.12f, -0.19f, 0.085f)),
            (1.04f, new(1f, -0.24f, 0f)), (1.18f, new(1f, -0.24f, 0f)), (1.66f, new(0f, -0.212f, 0f)), (1.80f, new(0f, AtMouthHand, 0f)), (1.98f, new(0f, -0.168f, 0f)),
            (2.10f, new(0f, -0.190f, 0.012f)), (2.20f, new(0f, -0.180f, 0.006f)), (2.34f, new(0f, -0.156f, 0f)), (2.44f, new(0f, -0.156f, 0f)), (2.74f, new(1f, -0.24f, 0f)),
        };

        /// <summary>
        /// Lleva la mano izquierda de la vista propia por su recorrido, con la pila siempre paralela a la linterna: así, al llegar a la boca, entra recta.
        /// </summary>
        private void MoveChangingHand()
        {
            if (battery == null) return;
            var pack = held?.Pack;
            if (item == null || pack == null) return;
            Vector3 way = Path[^1].to;
            if (changing <= Path[0].at) way = Path[0].to;
            else
                for (int i = 1; i < Path.Length; i++)
                    if (changing <= Path[i].at)
                    {
                        way = Vector3.Lerp(Path[i - 1].to, Path[i].to, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(Path[i - 1].at, Path[i].at, changing)));
                        break;
                    }
            Transform tube = battery.transform;
            Vector3 along = tube.forward, side = Vector3.ProjectOnPlane(-pivot.right, along).normalized;
            Vector3 center = tube.position + along * way.y + side * way.z + pivot.rotation * Below * way.x;
            item.rotation = Quaternion.FromToRotation(pack.up, along) * item.rotation;
            item.position += center - (pack.position + pack.up * (TorchBattery.Length * 0.5f));
            battery.Carry(tube.InverseTransformPoint(center + along * Shows), tube.InverseTransformDirection(pack.up), false);
        }

        /// <summary>La mano izquierda del cuerpo lleva la pila entre los dedos. Lo llama CharacterSkeleton cuando ya la ha colocado.</summary>
        public void CarryInBody(Vector3 center, Vector3 axis)
        {
            if (battery == null || !battery.Carrying) return;
            Quaternion back = Quaternion.Inverse(Body.rotation);
            battery.Carry(back * (center - Body.position), back * axis, true);
            if (outside) battery.Show(true);
        }
    }
}
