using System.Linq;
using UnityEngine;
using M = SomethingWaits.DebugTools.Editor.LabMaterials;

namespace SomethingWaits.DebugTools.Editor
{
    /// <summary>
    /// Caja fuerte antigua (usuario, 2026-12-23): esmalte verde con filete de latón, volante cromado, teclas redondas y forro de fieltro.
    /// El teclado en pantalla (Tools/generate-safe-keypad.py) es esta misma puerta vista de cerca.
    /// Mismas medidas y colisiones que la anterior. La hoja va de x = 0 (bisagra) a w y mira hacia +Z.
    /// </summary>
    public static partial class PrototypeAssetBuilder
    {
        private static void SafeBody(PropMesh m, float w, float h, float d, float t)
        {
            // Zócalo, cantoneras y un filete a cada lado.
            m.Box(M.MetalDark, V(0f, 0.022f, -0.02f), V(w + 0.03f, 0.044f, d + 0.002f), 0.008f);
            foreach (float s in new[] { -1f, 1f })
            {
                float x = s * (w * 0.5f + 0.001f);
                foreach (float y in new[] { 0.09f, h - 0.05f }) m.Box(M.ToyBrass, V(x, y, 0f), V(0.003f, 0.006f, d - 0.10f), 0f);
                foreach (float z in new[] { -d * 0.5f + 0.05f, d * 0.5f - 0.05f }) m.Box(M.ToyBrass, V(x, (h + 0.04f) * 0.5f, z), V(0.003f, h - 0.14f, 0.006f), 0f);
                foreach (float z in new[] { -1f, 1f }) m.Box(M.ToyBrass, V(s * (w * 0.5f - 0.022f), h - 0.020f, z * (d * 0.5f - 0.022f)), V(0.052f, 0.048f, 0.052f), 0.008f);
            }
            // Forro de fieltro granate.
            float iw = w - 2f * t, ih = h - 2f * t;
            m.Box(M.SafeFelt, V(0f, t + 0.0015f, 0f), V(iw, 0.003f, d - 2f * t), 0f);
            m.Box(M.SafeFelt, V(0f, h * 0.5f, -d * 0.5f + t + 0.007f), V(iw, ih, 0.004f), 0f);
            foreach (float s in new[] { -1f, 1f }) m.Box(M.SafeFelt, V(s * (iw * 0.5f - 0.0015f), h * 0.5f, 0.01f), V(0.003f, ih, d - 2f * t), 0f);
        }

        private static void SafeDoor(PropMesh m, float w, float h)
        {
            float cx = w * 0.5f, cy = h * 0.5f;
            m.Collider(V(cx, cy, 0f), V(w, h, 0.06f));
            m.Box(M.SafeEnamel, V(cx, cy, 0f), V(w - 0.004f, h - 0.004f, 0.06f), 0.012f);
            m.Box(M.SafeEnamel, V(cx, cy, 0.036f), V(w - 0.08f, h - 0.08f, 0.020f), 0.009f);

            // Filete doble de latón y remaches en las esquinas.
            void Frame(float inset, float wide)
            {
                float fw = w - inset * 2f, fh = h - inset * 2f;
                foreach (float s in new[] { -1f, 1f })
                {
                    m.Box(M.ToyBrass, V(cx, cy + s * fh * 0.5f, 0.0462f), V(fw + wide, wide, 0.003f), 0f);
                    m.Box(M.ToyBrass, V(cx + s * fw * 0.5f, cy, 0.0462f), V(wide, fh - wide, 0.003f), 0f);
                }
            }
            Frame(0.058f, 0.0055f);
            Frame(0.068f, 0.0018f);
            foreach (float x in new[] { 0.020f, w - 0.020f })
                foreach (float y in new[] { 0.020f, cy, h - 0.020f })
                    m.Sphere(M.ToyBrass, V(x, y, 0.028f), 0.0085f, 14);

            // Bisagras de barril, con sus remates.
            foreach (float y in new[] { 0.15f, h - 0.15f })
            {
                m.Cylinder(M.ToyBrass, V(-0.004f, y - 0.055f, 0.034f), V(-0.004f, y + 0.055f, 0.034f), 0.013f, 18, 0.003f);
                foreach (float s in new[] { -1f, 1f }) m.Sphere(M.ToyBrass, V(-0.004f, y + s * 0.058f, 0.034f), 0.0095f, 14);
                m.Box(M.ToyBrass, V(0.032f, y, 0.0315f), V(0.060f, 0.040f, 0.005f), 0.002f);
            }

            // Teclado: placa oscura con marco de latón, pantalla y doce teclas redondas.
            var pad = SafePad(w, h);
            m.Box(M.ToyBrass, pad + V(0f, 0f, 0.0485f), V(0.190f, 0.292f, 0.007f), 0.003f);
            m.Box(M.MetalDark, pad + V(0f, 0f, 0.0510f), V(0.178f, 0.280f, 0.007f), 0.002f);
            m.Box(M.ToyBrass, pad + V(0f, 0.099f, 0.0550f), V(0.158f, 0.054f, 0.005f), 0.002f);
            m.Box(M.SafeKey, pad + V(0f, 0.099f, 0.0570f), V(0.148f, 0.044f, 0.003f), 0f);
            for (int i = 0; i < 12; i++)
            {
                var at = pad + V((1 - i % 3) * 0.051f, 0.040f - i / 3 * 0.050f, 0.0540f);
                m.Cylinder(M.ToyBrass, at, at + V(0f, 0f, 0.007f), 0.0205f, 22, 0.002f);
                m.Cylinder(M.SafeKey, at, at + V(0f, 0f, 0.0085f), 0.0168f, 22, 0.002f);
                var face = at + V(0f, 0f, 0.0088f);
                if (i == 9) m.Box(M.SafeBone, face, V(0.012f, 0.0024f, 0.0008f), 0f); // borrar
                else if (i == 11) foreach (float a in new[] { 45f, -45f }) m.Box(M.SafeBone, face, V(0.013f, 0.0024f, 0.0008f), 0f, Quaternion.Euler(0f, 0f, a)); // salir
                else SafeDigit(m, M.SafeBone, face, i == 10 ? 0 : i + 1, 0.0088f, 0.0160f, 0.0022f);
            }

            // Roseta del volante, bocallave y chapa con el número de la instalación.
            var hub = V(w * 0.70f, h * 0.60f, 0.045f);
            m.Lathe(M.ToyBrass, hub, Vector3.forward, new[] { new Vector2(0f, 0f), new Vector2(0.056f, 0f), new Vector2(0.056f, 0.004f), new Vector2(0.050f, 0.007f), new Vector2(0.040f, 0.007f), new Vector2(0.034f, 0.012f), new Vector2(0f, 0.012f) }, 36);
            var plate = V(w * 0.70f, 0.150f, 0.0480f);
            m.Box(M.ToyBrass, plate, V(0.170f, 0.066f, 0.006f), 0.003f);
            m.Box(M.SafeKey, plate + V(0f, 0f, 0.0032f), V(0.152f, 0.048f, 0.0008f), 0f);
            m.Box(M.ToyBrass, plate + V(0f, 0f, 0.0036f), V(0.148f, 0.044f, 0.0010f), 0f);
            SafeDigit(m, M.SafeKey, plate + V(0.014f, 0f, 0.0044f), 0, 0.0150f, 0.0290f, 0.0040f);
            SafeDigit(m, M.SafeKey, plate + V(-0.014f, 0f, 0.0044f), 4, 0.0150f, 0.0290f, 0.0040f);

            // Por dentro: contrapuerta y pestillos, que se ven al abrir.
            m.Box(M.MetalDark, V(cx, cy, -0.036f), V(w - 0.12f, h - 0.12f, 0.016f), 0.004f);
            m.Box(M.SafeFelt, V(cx, cy, -0.0448f), V(w - 0.20f, h - 0.20f, 0.002f), 0f);
            foreach (float y in new[] { 0.16f, cy, h - 0.16f }) m.Cylinder(M.Chrome, V(w - 0.075f, y, -0.040f), V(w - 0.044f, y, -0.040f), 0.012f, 16, 0.002f);
        }

        private static Vector3 SafePad(float w, float h) => V(w * 0.285f, h * 0.51f, 0f);

        /// <summary>Cuatro rayas encendidas en la pantalla: ámbar cerrada, verde abierta.</summary>
        private static PropMesh SafeDisplay(Material glow, float w, float h)
        {
            var m = new PropMesh();
            for (int i = 0; i < 4; i++) m.Box(glow, SafePad(w, h) + V((i - 1.5f) * 0.033f, 0.099f, 0.0590f), V(0.019f, 0.0035f, 0.0008f), 0f);
            return m;
        }

        /// <summary>Volante de cinco radios, centrado en su eje para poder girarlo.</summary>
        private static PropMesh SafeHandwheel()
        {
            const float ring = 0.082f, thick = 0.0085f, z = 0.040f;
            var m = new PropMesh();
            m.Cylinder(M.Chrome, V(0f, 0f, 0.004f), V(0f, 0f, z), 0.013f, 20, 0f);
            var round = Enumerable.Range(0, 17).Select(i => i * Mathf.PI * 2f / 16f).Select(a => new Vector2(ring + Mathf.Cos(a) * thick, Mathf.Sin(a) * thick + thick)).ToArray();
            m.Lathe(M.Chrome, V(0f, 0f, z - thick), Vector3.forward, round, 48, smooth: true);
            for (int i = 0; i < 5; i++)
            {
                float a = (90f + i * 72f) * Mathf.Deg2Rad;
                var dir = V(Mathf.Cos(a), Mathf.Sin(a), 0f);
                m.Cylinder(M.Chrome, V(0f, 0f, z) + dir * 0.014f, V(0f, 0f, z) + dir * ring, 0.0052f, 14, 0f);
                m.Sphere(M.ToyBrass, V(0f, 0f, z) + dir * (ring + 0.013f), 0.0115f, 16);
            }
            m.Lathe(M.ToyBrass, V(0f, 0f, z - 0.010f), Vector3.forward, new[] { new Vector2(0f, 0f), new Vector2(0.024f, 0f), new Vector2(0.024f, 0.012f), new Vector2(0.018f, 0.020f), new Vector2(0.009f, 0.025f), new Vector2(0f, 0.026f) }, 28);
            return m;
        }

        /// <summary>Cifra de trazos rectos en relieve, mirando a +Z.</summary>
        private static void SafeDigit(PropMesh m, Material mat, Vector3 at, int digit, float wide, float tall, float line)
        {
            // Quien mira la puerta de frente tiene -X a su derecha.
            string on = new[] { "abcdef", "bc", "abged", "abgcd", "fgbc", "afgcd", "afgedc", "abc", "abcdefg", "abcfgd" }[digit];
            float x = -wide * 0.5f, y = tall * 0.5f;
            foreach (char s in on)
            {
                bool flat = s is 'a' or 'g' or 'd';
                var c = s switch { 'a' => V(0f, y, 0f), 'd' => V(0f, -y, 0f), 'g' => V(0f, 0f, 0f), 'b' => V(x, y * 0.5f, 0f), 'c' => V(x, -y * 0.5f, 0f), 'e' => V(-x, -y * 0.5f, 0f), _ => V(-x, y * 0.5f, 0f) };
                m.Box(mat, at + c, flat ? V(wide + line, line, 0.0008f) : V(line, y + line, 0.0008f), 0f);
            }
        }
    }
}
