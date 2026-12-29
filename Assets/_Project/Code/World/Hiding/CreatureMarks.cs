using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace SomethingWaits.World
{
    /// <summary>
    /// Lo que se ve de lo que las criaturas han aprendido: arañazos en los escondites que conocen y huellas camino de una emboscada.
    /// Solo presentación, igual en todos los equipos. No dice dónde está la criatura ahora.
    /// </summary>
    public static class CreatureMarks
    {
        private static Material claws;
        private static Mesh quad;

        /// <summary>Una criatura deja una huella: sitio, rumbo en grados y su número en <see cref="MatchSetup.Creatures"/>.</summary>
        public static event Action<Vector3, float, byte> PrintLeft;
        public static void LeavePrint(Vector3 at, float yaw, byte kind) => PrintLeft?.Invoke(at, yaw, kind);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            claws = null;
            quad = null;
            PrintLeft = null;
        }

        /// <summary>Calcomanía transparente que coge la luz de la linterna. En Resources para que su variante entre en el .exe.</summary>
        public static Material Claws => claws != null ? claws : claws = Resources.Load<Material>("Marcas/M_Aranazos");

        /// <summary>Cuadrado de 1 × 1 que mira hacia -Z.</summary>
        public static Mesh Quad
        {
            get
            {
                if (quad != null) return quad;
                quad = new Mesh { name = "Marca", hideFlags = HideFlags.HideAndDontSave };
                quad.SetVertices(new List<Vector3> { new(-0.5f, -0.5f), new(-0.5f, 0.5f), new(0.5f, 0.5f), new(0.5f, -0.5f) });
                quad.SetUVs(0, new List<Vector2> { new(0f, 0f), new(0f, 1f), new(1f, 1f), new(1f, 0f) });
                quad.SetTriangles(new[] { 0, 1, 2, 0, 2, 3 }, 0);
                quad.RecalculateNormals();
                quad.RecalculateTangents();
                quad.RecalculateBounds();
                return quad;
            }
        }

        public static GameObject AddScratch(Transform parent, Vector3 localPosition, Quaternion localRotation, float size)
        {
            var mark = Draw("Aranazo", Quad, Claws);
            mark.transform.SetParent(parent, false);
            mark.transform.SetLocalPositionAndRotation(localPosition, localRotation);
            mark.transform.localScale = new Vector3(size, size, 1f);
            return mark;
        }

        public static GameObject Draw(string name, Mesh mesh, Material material)
        {
            var go = new GameObject(name);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.lightProbeUsage = LightProbeUsage.BlendProbes;
            return go;
        }
    }
}
