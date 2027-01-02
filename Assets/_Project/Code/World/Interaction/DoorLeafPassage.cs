using Unity.Netcode;
using UnityEngine;

namespace SomethingWaits.World
{
    /// <summary>
    /// Una hoja que gira contra quien está detrás no lo empuja ni lo deja emparedado (usuario, 2027-01-01): mientras lo toca, lo atraviesa, y en cuanto
    /// se separan vuelve a ser sólida. Cada equipo lo hace solo con su propio cuerpo, que es el único que choca.
    /// </summary>
    internal sealed class DoorLeafPassage
    {
        private const float Touch = 0.06f, Clear = 0.04f;

        private readonly Transform hinge;
        private readonly Collider[] leaf;
        private readonly Bounds shape; // la hoja, en el espacio de la bisagra
        private CharacterController inside;

        public DoorLeafPassage(Transform hinge)
        {
            this.hinge = hinge;
            leaf = hinge.GetComponentsInChildren<Collider>();
            bool first = true;
            foreach (var c in leaf)
            {
                // Con la puerta aún cerrada: las cajas del mundo giran con ella, así que se miden sus esquinas.
                var b = c.bounds;
                for (int i = 0; i < 8; i++)
                {
                    Vector3 corner = hinge.InverseTransformPoint(b.center + Vector3.Scale(b.extents, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i >> 1 & 2) - 1)));
                    if (first) { shape = new Bounds(corner, Vector3.zero); first = false; }
                    else shape.Encapsulate(corner);
                }
            }
        }

        public bool Passing => inside != null;

        /// <param name="moving">La hoja está girando ahora mismo.</param>
        public void Tick(bool moving)
        {
            if (leaf.Length == 0) return;
            if (inside == null)
            {
                if (!moving) return;
                var body = LocalBody();
                if (body != null && body.enabled && Gap(body) < Touch) Let(body, true);
                return;
            }
            if (!moving && Gap(inside) > Clear) Let(inside, false);
        }

        private void Let(CharacterController body, bool through)
        {
            foreach (var c in leaf) if (c != null) Physics.IgnoreCollision(body, c, through);
            inside = through ? body : null;
        }

        /// <summary>Hueco entre el cuerpo y la hoja, en horizontal (m).</summary>
        private float Gap(CharacterController body)
        {
            Vector3 p = hinge.InverseTransformPoint(body.transform.TransformPoint(body.center));
            if (p.y - body.height * 0.5f > shape.max.y || p.y + body.height * 0.5f < shape.min.y) return float.PositiveInfinity;
            float x = Mathf.Max(0f, shape.min.x - p.x, p.x - shape.max.x), z = Mathf.Max(0f, shape.min.z - p.z, p.z - shape.max.z);
            return Mathf.Sqrt(x * x + z * z) - body.radius - body.skinWidth;
        }

        private static CharacterController LocalBody()
        {
            var nm = NetworkManager.Singleton;
            var player = nm != null && nm.LocalClient != null ? nm.LocalClient.PlayerObject : null;
            return player != null ? player.GetComponent<CharacterController>() : null;
        }
    }
}
