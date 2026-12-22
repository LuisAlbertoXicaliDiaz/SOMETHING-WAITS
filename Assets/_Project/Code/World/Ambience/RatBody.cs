using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace SomethingWaits.World
{
    /// <summary>
    /// Cuerpo de la rata de los sustos, hecho por código: lomo, cabeza, cuatro patas y una cola por tramos.
    /// Galopa según lo que avanza de verdad (parada, solo olfatea), así las patas no patinan. Mira hacia +Z y pisa en y = 0.
    /// </summary>
    public sealed class RatBody
    {
        private const float Stride = 0.36f, TailPiece = 0.042f;
        private static readonly float[] TailDrop = { 20f, 14f, 8f, 3f, 0f, 0f, 0f };
        private readonly Transform spine, head;
        private readonly Transform[] legs = new Transform[4];
        private readonly Transform[] tail = new Transform[TailDrop.Length];
        private readonly List<Object> owned = new();
        private float phase, moving;
        private int beat;

        /// <summary>Verdadero en el fotograma en que apoya un par de patas.</summary>
        public bool Stepped { get; private set; }

        public RatBody(Transform root, Material source)
        {
            Material fur = Tint(source, new Color(0.10f, 0.08f, 0.068f), 0.28f);
            Material skin = Tint(source, new Color(0.34f, 0.20f, 0.18f), 0.35f);
            Material eye = Tint(source, new Color(0.01f, 0.008f, 0.008f), 0.92f);

            spine = Pivot("Lomo", root, new Vector3(0f, 0.05f, 0f));
            // z, altura, medio ancho, medio alto (relativo al lomo): grupa ancha y arqueada, hombros estrechos.
            Part("Cuerpo", spine, fur, Loft(14, new Vector4(-0.118f, -0.006f, 0.006f, 0.006f), new Vector4(-0.108f, -0.002f, 0.026f, 0.025f),
                new Vector4(-0.08f, 0.004f, 0.042f, 0.041f), new Vector4(-0.045f, 0.008f, 0.046f, 0.045f), new Vector4(-0.005f, 0.005f, 0.041f, 0.04f),
                new Vector4(0.035f, 0.001f, 0.034f, 0.034f), new Vector4(0.068f, 0.002f, 0.027f, 0.028f), new Vector4(0.09f, 0.004f, 0.012f, 0.014f)));

            head = Pivot("Cabeza", spine, new Vector3(0f, 0.006f, 0.07f));
            Part("Craneo", head, fur, Loft(12, new Vector4(-0.016f, 0f, 0.014f, 0.016f), new Vector4(0f, 0.002f, 0.026f, 0.026f), new Vector4(0.02f, 0.002f, 0.026f, 0.025f),
                new Vector4(0.042f, -0.004f, 0.018f, 0.018f), new Vector4(0.062f, -0.009f, 0.011f, 0.011f), new Vector4(0.074f, -0.011f, 0.006f, 0.006f)));
            Part("Hocico", head, skin, Loft(8, new Vector4(0.071f, -0.009f, 0.003f, 0.003f), new Vector4(0.076f, -0.009f, 0.0055f, 0.005f), new Vector4(0.081f, -0.01f, 0.002f, 0.002f)));
            foreach (float s in new[] { -1f, 1f })
            {
                var ear = Part("Oreja", head, skin, Loft(10, new Vector4(-0.003f, 0f, 0.008f, 0.009f), new Vector4(0f, 0f, 0.0125f, 0.014f), new Vector4(0.003f, 0f, 0.009f, 0.010f)));
                ear.localPosition = new Vector3(s * 0.019f, 0.029f, 0.004f);
                ear.localRotation = Quaternion.Euler(-12f, s * 28f, s * -18f);
                var bead = Part("Ojo", head, eye, Loft(8, new Vector4(-0.004f, 0f, 0.002f, 0.002f), new Vector4(0f, 0f, 0.0045f, 0.0045f), new Vector4(0.004f, 0f, 0.002f, 0.002f)));
                bead.localPosition = new Vector3(s * 0.0195f, 0.009f, 0.034f);
            }

            for (int i = 0; i < 4; i++)
            {
                bool front = i < 2;
                float s = i % 2 == 0 ? -1f : 1f, hip = front ? 0.038f : 0.044f;
                legs[i] = Pivot(front ? "PataDelantera" : "PataTrasera", root, new Vector3(s * (front ? 0.024f : 0.034f), hip, front ? 0.052f : -0.062f));
                // Vertical: el tramo va de la cadera (z = 0) al suelo y se gira para que cuelgue.
                float thick = front ? 0.010f : 0.018f;
                var limb = Part("Pata", legs[i], fur, Loft(8, new Vector4(-0.008f, 0f, thick * 0.6f, thick * 0.7f), new Vector4(0.006f, 0f, thick, thick * 1.3f),
                    new Vector4(hip * 0.6f, 0f, 0.007f, 0.008f), new Vector4(hip - 0.004f, 0f, 0.0045f, 0.005f)));
                limb.localRotation = Quaternion.Euler(90f, 0f, 0f);
                var paw = Part("Pie", legs[i], skin, Loft(8, new Vector4(-0.008f, 0f, 0.003f, 0.002f), new Vector4(0f, 0f, 0.006f, 0.004f), new Vector4(front ? 0.012f : 0.022f, -0.001f, 0.006f, 0.003f), new Vector4(front ? 0.017f : 0.03f, -0.002f, 0.002f, 0.0015f)));
                paw.localPosition = new Vector3(0f, 0.004f - hip, 0f);
            }

            Transform parent = root;
            for (int i = 0; i < tail.Length; i++)
            {
                tail[i] = Pivot("Cola", parent, i == 0 ? new Vector3(0f, 0.043f, -0.108f) : new Vector3(0f, 0f, -TailPiece));
                float a = Mathf.Lerp(0.0065f, 0.0014f, i / (float)tail.Length), b = Mathf.Lerp(0.0065f, 0.0014f, (i + 1f) / tail.Length);
                Part("Tramo", tail[i], skin, Loft(8, new Vector4(-TailPiece - 0.002f, 0f, b * 0.8f, b * 0.8f), new Vector4(-TailPiece, 0f, b, b), new Vector4(0f, 0f, a, a), new Vector4(0.003f, 0f, a * 0.7f, a * 0.7f)));
                parent = tail[i];
            }
            Animate(0f, 0f);
        }

        /// <param name="travelled">Metros avanzados en este fotograma.</param>
        public void Animate(float travelled, float dt)
        {
            float speed = dt > 1e-5f ? travelled / dt : 0f;
            moving = Mathf.MoveTowards(moving, Mathf.Clamp01(speed / 1.2f), dt * 9f);
            phase += travelled / Stride;
            int now = Mathf.FloorToInt(phase * 2f);
            Stepped = now != beat && travelled > 0f;
            beat = now;

            float cycle = phase * Mathf.PI * 2f, time = Time.time;
            for (int i = 0; i < 4; i++)
            {
                // Medio galope: el par trasero empuja medio ciclo después del delantero.
                float offset = (i < 2 ? 0f : Mathf.PI) + (i % 2) * 0.55f;
                legs[i].localRotation = Quaternion.Euler(-Mathf.Sin(cycle + offset) * 40f * moving, 0f, 0f);
            }
            float breath = Mathf.Sin(time * 17f) * (1f - moving);
            spine.localPosition = new Vector3(0f, 0.05f + Mathf.Abs(Mathf.Sin(cycle)) * 0.007f * moving, 0f);
            spine.localRotation = Quaternion.Euler(Mathf.Sin(cycle + 0.6f) * 6f * moving, 0f, 0f);
            spine.localScale = new Vector3(1f + breath * 0.012f, 1f + breath * 0.012f, 1f + Mathf.Cos(cycle) * 0.07f * moving);
            head.localRotation = Quaternion.Euler(-Mathf.Sin(cycle + 0.6f) * 5f * moving + (1f - moving) * (-10f + Mathf.Sin(time * 26f) * 4f),
                (1f - moving) * Mathf.Sin(time * 3.1f) * 22f, 0f);
            for (int i = 0; i < tail.Length; i++)
            {
                float before = i == 0 ? 0f : TailDrop[i - 1];
                float wave = Mathf.Sin(cycle * 0.5f - i * 0.75f) * 9f * moving + Mathf.Sin(time * 1.7f - i * 0.6f) * 5f * (1f - moving);
                tail[i].localRotation = Quaternion.Euler(before - TailDrop[i], wave, 0f);
            }
        }

        public void Dispose()
        {
            foreach (var o in owned) if (o != null) Object.Destroy(o);
            owned.Clear();
        }

        private Material Tint(Material source, Color color, float smoothness)
        {
            var m = new Material(source) { hideFlags = HideFlags.HideAndDontSave };
            m.SetTexture("_BaseMap", null);
            m.SetTexture("_BumpMap", null);
            m.DisableKeyword("_NORMALMAP");
            m.SetColor("_BaseColor", color);
            m.SetFloat("_Smoothness", smoothness);
            m.SetFloat("_Metallic", 0f);
            owned.Add(m);
            return m;
        }

        private static Transform Pivot(string name, Transform parent, Vector3 at)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = at;
            return t;
        }

        private Transform Part(string name, Transform parent, Material material, Mesh mesh)
        {
            var t = Pivot(name, parent, Vector3.zero);
            t.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = t.gameObject.AddComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = ShadowCastingMode.On; // sin su sombra parece que flota
            owned.Add(mesh);
            return t;
        }

        /// <summary>Tubo cerrado a lo largo de Z. Cada anillo: z, altura, medio ancho, medio alto; en orden creciente de z.</summary>
        private static Mesh Loft(int sides, params Vector4[] rings)
        {
            var v = new List<Vector3>();
            var tris = new List<int>();
            foreach (var r in rings)
                for (int i = 0; i < sides; i++)
                {
                    float a = i * Mathf.PI * 2f / sides;
                    v.Add(new Vector3(Mathf.Cos(a) * r.z, r.y + Mathf.Sin(a) * r.w, r.x));
                }
            for (int k = 0; k + 1 < rings.Length; k++)
                for (int i = 0; i < sides; i++)
                {
                    int a = k * sides + i, b = k * sides + (i + 1) % sides, c = a + sides, d = b + sides;
                    tris.AddRange(new[] { a, b, c, b, d, c });
                }
            int back = v.Count, front = back + 1, last = (rings.Length - 1) * sides;
            v.Add(new Vector3(0f, rings[0].y, rings[0].x));
            v.Add(new Vector3(0f, rings[^1].y, rings[^1].x));
            for (int i = 0; i < sides; i++)
            {
                int j = (i + 1) % sides;
                tris.AddRange(new[] { back, j, i, front, last + i, last + j });
            }
            var mesh = new Mesh { name = "rata", hideFlags = HideFlags.HideAndDontSave };
            mesh.SetVertices(v);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
