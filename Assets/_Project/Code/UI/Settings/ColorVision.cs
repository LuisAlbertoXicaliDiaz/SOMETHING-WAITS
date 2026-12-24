using UnityEngine;

namespace SomethingWaits.UI
{
    /// <summary>
    /// Matriz de color de Opciones → Gráficos: intensidad del color y ayuda para daltonismo, que pasa a los canales
    /// que sí se distinguen la diferencia que se pierde. Pura: ni el blanco ni los grises cambian nunca.
    /// </summary>
    internal static class ColorVision
    {
        public static readonly string[] Names = { "No", "Rojo débil", "Verde débil", "Azul débil" };

        // Cómo se ve cada color con protanopia, deuteranopia y tritanopia, por filas.
        private static readonly Vector3[][] Seen =
        {
            new[] { new Vector3(0.567f, 0.433f, 0f), new Vector3(0.558f, 0.442f, 0f), new Vector3(0f, 0.242f, 0.758f) },
            new[] { new Vector3(0.625f, 0.375f, 0f), new Vector3(0.700f, 0.300f, 0f), new Vector3(0f, 0.300f, 0.700f) },
            new[] { new Vector3(0.950f, 0.050f, 0f), new Vector3(0f, 0.433f, 0.567f), new Vector3(0f, 0.475f, 0.525f) },
        };

        /// <summary>Filas: cuánto rojo, verde y azul de entrada lleva cada canal de salida.</summary>
        public static Vector3[] Matrix(int filter, float intensity)
        {
            var help = new[] { Vector3.right, Vector3.up, Vector3.forward };
            if (filter > 0)
            {
                var seen = Seen[Mathf.Clamp(filter, 1, Seen.Length) - 1];
                var lost = new[] { Vector3.right - seen[0], Vector3.up - seen[1], Vector3.forward - seen[2] };
                if (filter == 3) { help[0] += lost[2] * 0.7f; help[1] += lost[2] * 0.7f; }
                else { help[1] += lost[0] * 0.7f; help[2] += lost[0] * 0.7f; }
            }
            var grey = new Vector3(0.2126f, 0.7152f, 0.0722f);
            Vector3 dim = help[0] * grey.x + help[1] * grey.y + help[2] * grey.z;
            var rows = new Vector3[3];
            for (int i = 0; i < 3; i++) rows[i] = Vector3.LerpUnclamped(dim, help[i], intensity);
            return rows;
        }

        public static Color Apply(Vector3[] rows, Color c)
        {
            var v = new Vector3(c.r, c.g, c.b);
            return new Color(Mathf.Clamp01(Vector3.Dot(rows[0], v)), Mathf.Clamp01(Vector3.Dot(rows[1], v)), Mathf.Clamp01(Vector3.Dot(rows[2], v)), c.a);
        }
    }
}
