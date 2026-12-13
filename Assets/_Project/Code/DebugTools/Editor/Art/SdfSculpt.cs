using System;
using System.Collections.Generic;
using UnityEngine;

namespace SomethingWaits.DebugTools.Editor
{
    /// <summary>
    /// Escultura por funciones de distancia: se suman formas simples con uniones suaves y se extrae una malla
    /// continua (surface nets). Da volúmenes orgánicos (cuerpo, casco, guantes) sin programa de modelado.
    /// </summary>
    internal static class SdfSculpt
    {
        public static Func<Vector3, float> Ellipsoid(Vector3 center, Vector3 radii) => p =>
        {
            Vector3 q = p - center;
            float k0 = new Vector3(q.x / radii.x, q.y / radii.y, q.z / radii.z).magnitude;
            float k1 = new Vector3(q.x / (radii.x * radii.x), q.y / (radii.y * radii.y), q.z / (radii.z * radii.z)).magnitude;
            return k1 < 1e-6f ? -Mathf.Min(radii.x, Mathf.Min(radii.y, radii.z)) : k0 * (k0 - 1f) / k1;
        };

        /// <summary>Cápsula con radio distinto en cada extremo.</summary>
        public static Func<Vector3, float> Limb(Vector3 a, Vector3 b, float ra, float rb) => p =>
        {
            Vector3 ab = b - a;
            float t = Mathf.Clamp01(Vector3.Dot(p - a, ab) / ab.sqrMagnitude);
            return (p - a - ab * t).magnitude - Mathf.Lerp(ra, rb, t);
        };

        /// <summary>Músculo: cápsula más gruesa hacia el centro (bulge) que en los extremos.</summary>
        public static Func<Vector3, float> Muscle(Vector3 a, Vector3 b, float ra, float rb, float bulge) => p =>
        {
            Vector3 ab = b - a;
            float t = Mathf.Clamp01(Vector3.Dot(p - a, ab) / ab.sqrMagnitude);
            return (p - a - ab * t).magnitude - Mathf.Lerp(ra, rb, t) - bulge * Mathf.Sin(t * Mathf.PI);
        };

        /// <summary>Tira de cápsulas por varios puntos, de un grosor a otro (tendones, costillas, cables).</summary>
        public static Func<Vector3, float> Cord(float ra, float rb, params Vector3[] path)
        {
            var parts = new Func<Vector3, float>[path.Length - 1];
            for (int i = 0; i < parts.Length; i++) parts[i] = Limb(path[i], path[i + 1], Mathf.Lerp(ra, rb, i / (float)parts.Length), Mathf.Lerp(ra, rb, (i + 1f) / parts.Length));
            return parts.Length == 1 ? parts[0] : Union(0f, parts);
        }

        /// <summary>Elipsoide girado.</summary>
        public static Func<Vector3, float> Turned(Vector3 center, Vector3 radii, Quaternion rotation)
        {
            var inverse = Quaternion.Inverse(rotation);
            var shape = Ellipsoid(Vector3.zero, radii);
            return p => shape(inverse * (p - center));
        }

        /// <summary>Solo calcula la forma cerca de su caja; lejos basta con saber que está lejos. Imprescindible para cuerpos con muchas piezas.</summary>
        public static Func<Vector3, float> Near(Vector3 min, Vector3 max, Func<Vector3, float> shape) => p =>
        {
            Vector3 q = Vector3.Max(Vector3.zero, Vector3.Max(min - p, p - max));
            float away = q.magnitude;
            return away > 0.05f ? away : shape(p);
        };

        /// <summary>Primer punto de la forma viniendo desde fuera en una dirección. Sirve para apoyar dientes y pelo sobre la piel.</summary>
        public static Vector3 Hit(Func<Vector3, float> shape, Vector3 from, Vector3 direction, float reach = 0.6f)
        {
            direction.Normalize();
            for (float t = 0f; t < reach; t += 0.001f) if (shape(from + direction * t) < 0f) return from + direction * t;
            return from + direction * reach;
        }

        public static Bounds Box(Vector3 min, Vector3 max)
        {
            var b = new Bounds();
            b.SetMinMax(Vector3.Min(min, max), Vector3.Max(min, max));
            return b;
        }

        /// <summary>Bultos irregulares, entre -1 y 1.</summary>
        public static float Lumps(Vector3 p, float scale) =>
            Mathf.PerlinNoise(p.x * scale + 31f, p.y * scale + p.z * scale * 0.7f + 17f) + Mathf.PerlinNoise(p.z * scale + 71f, p.y * scale * 1.3f + 53f) - 1f;

        public static float Smooth(float a, float b, float x)
        {
            float t = Mathf.Clamp01((x - a) / (b - a));
            return t * t * (3f - 2f * t);
        }

        public static Func<Vector3, float> RoundBox(Vector3 center, Vector3 size, float radius) => p =>
        {
            Vector3 q = p - center, h = size * 0.5f - Vector3.one * radius;
            q = new Vector3(Mathf.Abs(q.x) - h.x, Mathf.Abs(q.y) - h.y, Mathf.Abs(q.z) - h.z);
            return Vector3.Max(q, Vector3.zero).magnitude + Mathf.Min(Mathf.Max(q.x, Mathf.Max(q.y, q.z)), 0f) - radius;
        };

        /// <summary>Anillo: la parte de una forma comprendida entre dos planos, algo engrosada (cinturones, bandas).</summary>
        public static Func<Vector3, float> Band(Func<Vector3, float> shape, Vector3 center, Vector3 axis, float halfWidth, float thickness)
        {
            axis.Normalize();
            return p => SmoothMax(shape(p) - thickness, Mathf.Abs(Vector3.Dot(p - center, axis)) - halfWidth, 0.006f);
        }

        public static Func<Vector3, float> Union(float k, params Func<Vector3, float>[] shapes) => p =>
        {
            float d = shapes[0](p);
            for (int i = 1; i < shapes.Length; i++) d = SmoothMin(d, shapes[i](p), k);
            return d;
        };

        public static Func<Vector3, float> Cut(Func<Vector3, float> shape, Func<Vector3, float> hole, float k = 0.01f) => p => SmoothMax(shape(p), -hole(p), k);

        /// <summary>Arrugas de tela: pliegues irregulares, más marcados donde lo pide la función de peso.</summary>
        public static Func<Vector3, float> Wrinkled(Func<Vector3, float> shape, float amount, Func<Vector3, float> weight) => p =>
        {
            float w = weight(p);
            if (w <= 0f) return shape(p);
            float warp = Mathf.PerlinNoise(p.x * 9f + 40f, p.y * 7f + p.z * 5f + 40f) * 6f;
            float fold = Mathf.Sin(p.y * 62f + warp * 2f + p.x * 18f) * 0.6f + Mathf.Sin(p.y * 27f - p.z * 22f + warp) * 0.4f;
            return shape(p) - fold * amount * w;
        };

        private static float SmoothMin(float a, float b, float k)
        {
            if (k <= 0f) return Mathf.Min(a, b);
            float h = Mathf.Max(k - Mathf.Abs(a - b), 0f) / k;
            return Mathf.Min(a, b) - h * h * k * 0.25f;
        }

        private static float SmoothMax(float a, float b, float k) => -SmoothMin(-a, -b, k);

        /// <summary>Extrae la superficie dentro de los límites dados. Vértices compartidos y normales del gradiente.</summary>
        public static void Extract(Func<Vector3, float> f, Bounds bounds, float cell, List<Vector3> positions, List<Vector3> normals, List<int> triangles)
        {
            int nx = Mathf.CeilToInt(bounds.size.x / cell) + 2, ny = Mathf.CeilToInt(bounds.size.y / cell) + 2, nz = Mathf.CeilToInt(bounds.size.z / cell) + 2;
            Vector3 o = bounds.min - Vector3.one * (cell * 0.5f);
            var d = new float[nx * ny * nz];
            int Id(int x, int y, int z) => x + nx * (y + ny * z);
            System.Threading.Tasks.Parallel.For(0, nz, z =>
            {
                for (int y = 0; y < ny; y++)
                    for (int x = 0; x < nx; x++)
                        d[Id(x, y, z)] = f(o + new Vector3(x, y, z) * cell);
            });

            var vertex = new int[d.Length];
            Array.Fill(vertex, -1);
            for (int z = 0; z < nz - 1; z++)
            for (int y = 0; y < ny - 1; y++)
            for (int x = 0; x < nx - 1; x++)
            {
                Vector3 sum = Vector3.zero;
                int count = 0;
                for (int c = 0; c < 8; c++)
                {
                    int ax = c & 1, ay = (c >> 1) & 1, az = (c >> 2) & 1;
                    float da = d[Id(x + ax, y + ay, z + az)];
                    for (int axis = 0; axis < 3; axis++)
                    {
                        if ((c & (1 << axis)) != 0) continue;
                        int bx = ax + (axis == 0 ? 1 : 0), by = ay + (axis == 1 ? 1 : 0), bz = az + (axis == 2 ? 1 : 0);
                        float db = d[Id(x + bx, y + by, z + bz)];
                        if (da < 0f == db < 0f) continue;
                        float t = da / (da - db);
                        sum += Vector3.Lerp(new Vector3(ax, ay, az), new Vector3(bx, by, bz), t);
                        count++;
                    }
                }
                if (count == 0) continue;
                Vector3 p = o + (new Vector3(x, y, z) + sum / count) * cell;
                vertex[Id(x, y, z)] = positions.Count;
                float e = cell * 0.5f;
                Vector3 Gradient(Vector3 q) => new Vector3(
                    f(q + Vector3.right * e) - f(q - Vector3.right * e),
                    f(q + Vector3.up * e) - f(q - Vector3.up * e),
                    f(q + Vector3.forward * e) - f(q - Vector3.forward * e)) / (2f * e);
                // Se asienta cada vértice sobre la superficie real: sin esto la rejilla deja escalones a la vista.
                for (int pass = 0; pass < 2; pass++)
                {
                    Vector3 g = Gradient(p);
                    p -= Vector3.ClampMagnitude(g * (f(p) / Mathf.Max(0.25f, g.sqrMagnitude)), cell * 0.35f);
                }
                positions.Add(p);
                normals.Add(Gradient(p).normalized);
            }

            for (int z = 1; z < nz - 1; z++)
            for (int y = 1; y < ny - 1; y++)
            for (int x = 1; x < nx - 1; x++)
            {
                float a = d[Id(x, y, z)];
                if (a < 0f != d[Id(x + 1, y, z)] < 0f)
                    Face(vertex[Id(x, y - 1, z - 1)], vertex[Id(x, y, z - 1)], vertex[Id(x, y, z)], vertex[Id(x, y - 1, z)]);
                if (a < 0f != d[Id(x, y + 1, z)] < 0f)
                    Face(vertex[Id(x - 1, y, z - 1)], vertex[Id(x, y, z - 1)], vertex[Id(x, y, z)], vertex[Id(x - 1, y, z)]);
                if (a < 0f != d[Id(x, y, z + 1)] < 0f)
                    Face(vertex[Id(x - 1, y - 1, z)], vertex[Id(x, y - 1, z)], vertex[Id(x, y, z)], vertex[Id(x - 1, y, z)]);
            }

            void Face(int a, int b, int c, int e)
            {
                if (a < 0 || b < 0 || c < 0 || e < 0) return;
                Add(a, b, c);
                Add(a, c, e);
            }

            void Add(int a, int b, int c)
            {
                Vector3 n = Vector3.Cross(positions[b] - positions[a], positions[c] - positions[a]);
                bool flip = Vector3.Dot(n, normals[a] + normals[b] + normals[c]) < 0f;
                triangles.Add(a);
                triangles.Add(flip ? c : b);
                triangles.Add(flip ? b : c);
            }
        }
    }
}
