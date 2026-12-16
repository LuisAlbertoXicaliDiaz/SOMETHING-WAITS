using System;
using UnityEngine;
using static SomethingWaits.DebugTools.Editor.SdfSculpt;
using M = SomethingWaits.DebugTools.Editor.LabMaterials;

namespace SomethingWaits.DebugTools.Editor
{
    /// <summary>
    /// Mono de cuerda antiguo con platillos (pedido del usuario, 2026-12-15), esculpido desde cero: unos 25 cm, pelo pardo,
    /// cara y orejas claras, ojos saltones, sonrisa con dientes, chaleco amarillo, pantalón de rayas rojas y blancas, dos platillos
    /// dorados y llave de cuerda en la espalda. Algo inquietante, pero es un juguete, no una criatura.
    /// Espacio del modelo: pies en y = 0, mira hacia +Z. Brazos, cabeza y llave van aparte para poder animarlos.
    /// </summary>
    internal static class MonkeyFactory
    {
        public enum Part { Body, Head, ArmLeft, ArmRight, Key }

        // Articulaciones, en el espacio del modelo.
        public static readonly Vector3 Neck = new(0f, 0.168f, 0.002f);
        public static readonly Vector3 ShoulderLeft = new(-0.047f, 0.150f, 0.004f);
        public static readonly Vector3 ShoulderRight = new(0.047f, 0.150f, 0.004f);
        public static readonly Vector3 KeyRoot = new(0f, 0.128f, -0.034f);
        /// <summary>Grados que se abre cada brazo en el modelo quieto (suelo y mano).</summary>
        public const float RestOpen = 20f;

        private const float Cell = 0.0015f;

        /// <summary>Añade una parte. Brazos, cabeza y llave salen en su espacio local (origen en la articulación).</summary>
        public static void Build(PropMesh m, Part part, Matrix4x4 place)
        {
            var keep = m.Matrix;
            m.Matrix = place;
            switch (part)
            {
                case Part.Body: Body(m); break;
                case Part.Head: Head(m); break;
                case Part.ArmLeft: Arm(m, -1f); break;
                case Part.ArmRight: Arm(m, 1f); break;
                case Part.Key: Key(m); break;
            }
            m.Matrix = keep;
        }

        /// <summary>Todo en una pieza, con los brazos a medio abrir: para el suelo y la mano.</summary>
        public static void Whole(PropMesh m)
        {
            Build(m, Part.Body, Matrix4x4.identity);
            Build(m, Part.Head, Matrix4x4.Translate(Neck));
            Build(m, Part.ArmLeft, Matrix4x4.TRS(ShoulderLeft, Quaternion.Euler(0f, -RestOpen, 0f), Vector3.one));
            Build(m, Part.ArmRight, Matrix4x4.TRS(ShoulderRight, Quaternion.Euler(0f, RestOpen, 0f), Vector3.one));
            Build(m, Part.Key, Matrix4x4.Translate(KeyRoot));
        }

        // ---------------- Pelo ----------------

        /// <summary>Pelo corto: mechones pequeños e irregulares sobre la forma.</summary>
        private static Func<Vector3, float> Fur(Func<Vector3, float> shape, float amount) => p =>
        {
            float d = shape(p);
            if (d > 0.01f) return d;
            float tufts = Mathf.PerlinNoise(p.x * 260f + 11f, p.y * 230f + p.z * 140f) * 0.7f
                        + Mathf.PerlinNoise(p.z * 410f + 5f, p.y * 380f - p.x * 90f) * 0.3f;
            return d - (tufts - 0.5f) * amount;
        };

        // ---------------- Cuerpo ----------------

        private static void Body(PropMesh m)
        {
            // Zapatos y piernas cortas.
            for (int s = -1; s <= 1; s += 2)
            {
                m.Sculpt(M.ToyShoe, Union(0.006f,
                        Ellipsoid(new Vector3(0.030f * s, 0.012f, 0.010f), new Vector3(0.021f, 0.013f, 0.031f)),
                        Ellipsoid(new Vector3(0.030f * s, 0.020f, 0.000f), new Vector3(0.018f, 0.010f, 0.018f))),
                    Box(new Vector3(0.006f * s, -0.002f, -0.03f), new Vector3(0.056f * s, 0.035f, 0.045f)), Cell);
            }

            // Pantalón: blanco con rayas rojas en relieve.
            Func<Vector3, float> trousers = Union(0.012f,
                Limb(new Vector3(-0.030f, 0.024f, 0f), new Vector3(-0.026f, 0.082f, 0f), 0.021f, 0.026f),
                Limb(new Vector3(0.030f, 0.024f, 0f), new Vector3(0.026f, 0.082f, 0f), 0.021f, 0.026f),
                Ellipsoid(new Vector3(0f, 0.094f, 0f), new Vector3(0.050f, 0.030f, 0.038f)));
            var trouserBounds = Box(new Vector3(-0.06f, 0.015f, -0.045f), new Vector3(0.06f, 0.13f, 0.045f));
            m.Sculpt(M.ToyWhite, trousers, trouserBounds, Cell);
            m.Sculpt(M.ToyRed, p =>
            {
                float stripe = Mathf.Abs(Mathf.Repeat(p.y - 0.022f + 0.0055f, 0.016f) - 0.0055f) - 0.0042f;
                return Mathf.Max(trousers(p) - 0.0012f, Mathf.Max(stripe, p.y - 0.112f));
            }, trouserBounds, Cell);

            // Tronco con pelo; el chaleco lo cubre salvo el pecho.
            Func<Vector3, float> torso = Union(0.02f,
                Ellipsoid(new Vector3(0f, 0.128f, 0f), new Vector3(0.042f, 0.042f, 0.034f)),
                Ellipsoid(new Vector3(0f, 0.152f, 0f), new Vector3(0.048f, 0.018f, 0.030f)));
            m.Sculpt(M.ToyFur, Fur(torso, 0.0034f), Box(new Vector3(-0.06f, 0.09f, -0.045f), new Vector3(0.06f, 0.175f, 0.045f)), Cell);

            // Chaleco: una capa sobre el tronco, abierta en V por delante y sin mangas.
            m.Sculpt(M.ToyVest, p =>
            {
                float t = torso(p);
                float shell = Mathf.Max(t - 0.0045f, -(t + 0.0005f));
                float range = Mathf.Max(0.106f - p.y, p.y - 0.160f);
                float vee = Mathf.Max(0.010f - p.z, Mathf.Abs(p.x) - (0.006f + (p.y - 0.100f) * 0.42f)); // < 0 dentro de la V
                return Mathf.Max(shell, Mathf.Max(range, -vee));
            }, Box(new Vector3(-0.06f, 0.10f, -0.045f), new Vector3(0.06f, 0.165f, 0.045f)), Cell);
            // Botones dorados.
            for (int i = 0; i < 2; i++)
            {
                float y = 0.114f + i * 0.014f;
                m.Sphere(M.ToyBrass, new Vector3(0.017f + i * 0.004f, y, 0.037f - i * 0.002f), 0.0032f, 10);
                m.Sphere(M.ToyBrass, new Vector3(-0.017f - i * 0.004f, y, 0.037f - i * 0.002f), 0.0032f, 10);
            }

            // Cola enroscada.
            m.Sculpt(M.ToyFur, Fur(Cord(0.0065f, 0.004f,
                    new Vector3(0f, 0.092f, -0.034f), new Vector3(0.004f, 0.082f, -0.056f), new Vector3(0.018f, 0.090f, -0.072f),
                    new Vector3(0.026f, 0.112f, -0.066f), new Vector3(0.018f, 0.124f, -0.054f), new Vector3(0.008f, 0.118f, -0.050f)), 0.0014f),
                Box(new Vector3(-0.01f, 0.07f, -0.085f), new Vector3(0.04f, 0.135f, -0.025f)), Cell);
        }

        // ---------------- Cabeza (origen en el cuello) ----------------

        private static void Head(PropMesh m)
        {
            Vector3 c = new(0f, 0.030f, 0.002f); // centro del cráneo respecto al cuello

            // Calva gastada en lo alto, con una costura cosida: el pelo se ha caído de tanto manosearlo.
            Func<Vector3, float> bald = Turned(c + new Vector3(0.012f, 0.036f, -0.004f), new Vector3(0.020f, 0.014f, 0.024f), Quaternion.Euler(0f, 0f, -14f));
            Func<Vector3, float> skull = Union(0.010f,
                Ellipsoid(c, new Vector3(0.046f, 0.042f, 0.041f)),
                Ellipsoid(new Vector3(0f, -0.004f, 0f), new Vector3(0.020f, 0.012f, 0.018f)));         // cuello
            m.Sculpt(M.ToyFur, Cut(Fur(skull, 0.0034f), bald, 0.003f), Box(new Vector3(-0.06f, -0.02f, -0.05f), new Vector3(0.06f, 0.08f, 0.06f)), Cell);
            m.Sculpt(M.ToyBald, p => Mathf.Max(skull(p) + 0.0015f, bald(p) - 0.004f), Box(c + new Vector3(-0.02f, 0.015f, -0.035f), c + new Vector3(0.045f, 0.05f, 0.025f)), Cell * 0.8f);
            for (int i = 0; i < 7; i++)
            {
                float t = i / 6f;
                Vector3 along = c + new Vector3(-0.004f + 0.030f * t, 0.044f - 0.010f * t * t, -0.014f + 0.020f * t);
                Vector3 onSkin = Hit(skull, along + Vector3.up * 0.03f, Vector3.down, 0.06f);
                m.Box(M.ToyStitch, onSkin, new Vector3(0.0011f, 0.0012f, 0.0060f), 0.0003f, Quaternion.Euler(0f, 52f + 8f * (i % 2), 0f));
            }

            // Ceño fruncido: dos crestas de pelo que bajan hacia el centro.
            for (int s = -1; s <= 1; s += 2)
                m.Sculpt(M.ToyFur, Fur(Turned(c + new Vector3(0.017f * s, 0.024f, 0.036f), new Vector3(0.017f, 0.0055f, 0.010f), Quaternion.Euler(-8f, 0f, 24f * s)), 0.0016f),
                    Box(c + new Vector3(-0.004f * s, 0.010f, 0.022f), c + new Vector3(0.038f * s, 0.040f, 0.050f)), Cell * 0.8f);

            // Orejas grandes y despegadas; a la izquierda le falta un mordisco.
            for (int s = -1; s <= 1; s += 2)
            {
                var spin = Quaternion.Euler(0f, 24f * s, -14f * s);
                Func<Vector3, float> ear = Turned(c + new Vector3(0.054f * s, 0.008f, -0.004f), new Vector3(0.007f, 0.024f, 0.022f), spin);
                if (s < 0) ear = Cut(ear, Ellipsoid(c + new Vector3(-0.062f, 0.030f, 0.010f), new Vector3(0.012f, 0.008f, 0.008f)), 0.001f);
                m.Sculpt(M.ToyFur, Fur(ear, 0.0014f), Box(c + new Vector3(0.036f * s, -0.024f, -0.034f), c + new Vector3(0.072f * s, 0.036f, 0.026f)), Cell);
                m.Sculpt(M.ToyFace, p => Mathf.Max(Turned(c + new Vector3(0.0565f * s, 0.008f, 0.0f), new Vector3(0.0042f, 0.017f, 0.0155f), spin)(p), ear(p) + 0.0005f),
                    Box(c + new Vector3(0.040f * s, -0.020f, -0.024f), c + new Vector3(0.070f * s, 0.032f, 0.024f)), Cell);
            }

            // Cara sucia con un hocico salido y la boca abierta de oreja a oreja, enseñando las encías.
            Func<Vector3, float> face = Union(0.010f,
                Ellipsoid(c + new Vector3(0f, -0.004f, 0.026f), new Vector3(0.034f, 0.028f, 0.021f)),
                Ellipsoid(c + new Vector3(0f, -0.022f, 0.037f), new Vector3(0.030f, 0.021f, 0.022f)));
            Func<Vector3, float> mouth = Ellipsoid(c + new Vector3(0f, -0.026f, 0.058f), new Vector3(0.026f, 0.0115f, 0.012f));
            m.Sculpt(M.ToyFace, Cut(face, mouth, 0.0015f), Box(c + new Vector3(-0.04f, -0.05f, 0f), c + new Vector3(0.04f, 0.035f, 0.064f)), Cell);
            // Labios gruesos y oscuros alrededor de la boca, estirados hacia atrás.
            m.Sculpt(M.ToyLip, p =>
            {
                // Tubo a lo largo del borde de la boca: donde se cruzan la boca y la piel.
                return Mathf.Max(Mathf.Abs(mouth(p)) - 0.0021f, Mathf.Abs(face(p)) - 0.0021f);
            }, Box(c + new Vector3(-0.032f, -0.042f, 0.040f), c + new Vector3(0.032f, -0.010f, 0.066f)), Cell * 0.6f);
            // Garganta negra y encías rojas.
            m.Sculpt(M.ToyThroat, Ellipsoid(c + new Vector3(0f, -0.026f, 0.044f), new Vector3(0.024f, 0.011f, 0.009f)),
                Box(c + new Vector3(-0.028f, -0.04f, 0.03f), c + new Vector3(0.028f, -0.012f, 0.056f)), Cell * 0.7f);
            m.Sculpt(M.ToyGum, p =>
            {
                // Herradura detrás de cada fila de dientes, sin asomar por delante de ellos.
                Vector3 q = p - (c + new Vector3(0f, -0.026f, 0.0485f));
                float arch = new Vector2(q.x / 0.0205f, q.z / 0.0072f).magnitude - 1f;
                float band = Mathf.Abs(Mathf.Abs(q.y) - 0.0080f) - 0.0020f;
                return Mathf.Max(Mathf.Max(Mathf.Abs(arch) * 0.008f - 0.0016f, band), q.z - 0.0062f);
            }, Box(c + new Vector3(-0.028f, -0.040f, 0.036f), c + new Vector3(0.028f, -0.012f, 0.064f)), Cell * 0.6f);

            // Dientes grandes, amarillentos y torcidos, siguiendo el arco de la boca; dos colmillos.
            for (int row = 0; row < 2; row++)
            {
                int n = row == 0 ? 9 : 8;
                for (int i = 0; i < n; i++)
                {
                    float u = (i - (n - 1) * 0.5f) / ((n - 1) * 0.5f); // -1..1
                    float angle = u * 62f * Mathf.Deg2Rad;
                    Vector3 at = c + new Vector3(Mathf.Sin(angle) * 0.0215f, row == 0 ? -0.0195f : -0.0325f, 0.050f + Mathf.Cos(angle) * 0.0085f);
                    bool fang = row == 0 && (i == 1 || i == n - 2);
                    float h = fang ? 0.0095f : (row == 0 ? 0.0062f : 0.0052f) * (0.85f + 0.3f * Mathf.PerlinNoise(i * 1.7f, row * 3.1f));
                    var turn = Quaternion.Euler(row == 0 ? -6f : 6f, angle * Mathf.Rad2Deg, ((i * 7 + row * 3) % 5 - 2) * 4f);
                    at.y += row == 0 ? -h * 0.5f + 0.002f : h * 0.5f - 0.002f;
                    m.Box(M.ToyTooth, at, new Vector3(fang ? 0.0036f : 0.0047f, h, 0.0028f), 0.0009f, turn);
                }
            }

            // Ojos de cristal saltones y enrojecidos: iris ámbar, pupila diminuta que mira fija al frente, venas rojas.
            for (int s = -1; s <= 1; s += 2)
            {
                float size = s < 0 ? 0.0135f : 0.0125f; // uno algo mayor que el otro
                Vector3 eye = c + new Vector3(0.0170f * s, 0.008f, 0.040f);
                m.Sphere(M.ToyEye, eye, size, 20);
                Vector3 front = eye + Vector3.forward * (size - 0.0012f);
                m.Cylinder(M.ToyIris, front - Vector3.forward * 0.0004f, front + Vector3.forward * 0.0011f, size * 0.40f, 20, 0.0003f);
                m.Cylinder(M.ToyPupil, front + Vector3.forward * 0.0009f, front + Vector3.forward * 0.0016f, size * 0.15f, 14, 0.0002f);
                for (int v = 0; v < 7; v++)
                {
                    float a = (v * 51f + 20f * s) * Mathf.Deg2Rad;
                    Vector3 dir = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
                    Vector3 from = eye + (Vector3.forward * 0.55f + dir * 0.83f).normalized * size;
                    Vector3 to = eye + (Vector3.forward * 0.86f + dir * 0.50f + new Vector3(dir.y, -dir.x, 0f) * 0.12f).normalized * size;
                    m.Cylinder(M.ToyVein, from, to, 0.00035f, 5, 0f);
                }
                // Párpado de pelo caído por arriba: mirada torva.
                m.Sculpt(M.ToyFur, Turned(eye + new Vector3(0f, size * 0.62f, -0.002f), new Vector3(size * 1.12f, 0.0042f, size * 0.95f), Quaternion.Euler(-18f, 0f, 14f * s)),
                    Box(eye + new Vector3(-0.018f, 0.0f, -0.016f), eye + new Vector3(0.018f, 0.018f, 0.016f)), Cell * 0.7f);
            }
        }

        // ---------------- Brazos (origen en el hombro) ----------------

        private static void Arm(PropMesh m, float side)
        {
            // El brazo baja, el codo se abre un poco y la mano vuelve hacia el centro, delante del pecho.
            Vector3 elbow = new(0.010f * side, -0.028f, 0.016f);
            Vector3 hand = new(-0.035f * side, -0.032f, 0.054f);
            m.Sculpt(M.ToyFur, Fur(Union(0.006f,
                    Limb(Vector3.zero, elbow, 0.0115f, 0.0100f),
                    Limb(elbow, hand, 0.0100f, 0.0085f)), 0.0014f),
                Box(new Vector3(-0.05f, -0.05f, -0.02f), new Vector3(0.05f, 0.016f, 0.07f)), Cell);
            // Puño claro que sujeta el platillo.
            m.Sculpt(M.ToyFace, Ellipsoid(hand, new Vector3(0.0105f, 0.0095f, 0.0105f)), Box(hand - Vector3.one * 0.014f, hand + Vector3.one * 0.014f), Cell * 0.8f);

            // Platillo dorado: abombado, mirando hacia el otro platillo, con su asa.
            Vector3 axis = Vector3.left * side; // hacia el centro
            Vector3 disc = hand + axis * 0.006f;
            m.Lathe(M.ToyBrass, disc, axis, new[]
            {
                new Vector2(0f, 0.0062f), new Vector2(0.006f, 0.0058f), new Vector2(0.008f, 0.0036f), new Vector2(0.012f, 0.0026f),
                new Vector2(0.024f, 0.0010f), new Vector2(0.031f, 0f), new Vector2(0.0305f, -0.0012f), new Vector2(0.012f, 0.0012f),
                new Vector2(0.008f, 0.0024f), new Vector2(0.006f, 0.0046f), new Vector2(0f, 0.0050f),
            }, 32, smooth: true);
            m.Cylinder(M.ToyBrass, hand - axis * 0.002f, disc + axis * 0.002f, 0.0026f, 10, 0.0006f);
        }

        // ---------------- Llave de cuerda (origen donde entra en la espalda) ----------------

        private static void Key(PropMesh m)
        {
            m.Cylinder(M.ToyBrass, new Vector3(0f, 0f, 0.004f), new Vector3(0f, 0f, -0.020f), 0.0028f, 12, 0.0006f);
            m.Cylinder(M.ToyBrass, new Vector3(0f, 0f, -0.006f), new Vector3(0f, 0f, -0.009f), 0.0055f, 14, 0.0008f);
            // Dos alas con agujero, como las llaves de los juguetes de lata.
            m.Sculpt(M.ToyBrass, p =>
            {
                Vector3 q = p - new Vector3(0f, 0f, -0.024f);
                float wings = float.MaxValue;
                for (int s = -1; s <= 1; s += 2)
                {
                    Vector3 w = q - new Vector3(0.012f * s, 0f, 0f);
                    float ring = new Vector2(w.x / 1.25f, w.y).magnitude;
                    float lobe = Mathf.Max(ring - 0.010f, 0.0042f - ring);
                    wings = Mathf.Min(wings, Mathf.Max(lobe, Mathf.Abs(w.z) - 0.0016f));
                }
                float hub = Mathf.Max(new Vector2(q.x, q.y).magnitude - 0.0045f, Mathf.Abs(q.z) - 0.0020f);
                return Mathf.Min(wings, hub);
            }, Box(new Vector3(-0.03f, -0.014f, -0.030f), new Vector3(0.03f, 0.014f, -0.018f)), Cell * 0.6f);
        }
    }
}
