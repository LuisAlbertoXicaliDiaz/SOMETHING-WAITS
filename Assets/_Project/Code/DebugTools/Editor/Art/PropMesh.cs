using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace SomethingWaits.DebugTools.Editor
{
    /// <summary>
    /// Constructor de modelos por código: cajas biseladas, piezas de revolución, tubos y carteles, agrupados por material
    /// en una sola malla. Las UV van en metros (el material decide cuántos metros ocupa su textura).
    /// </summary>
    internal sealed class PropMesh
    {
        private sealed class Part
        {
            public readonly List<Vector3> Positions = new();
            public readonly List<Vector3> Normals = new();
            public readonly List<Vector2> Uvs = new();
            public readonly List<int> Triangles = new();
        }

        private readonly Dictionary<Material, Part> parts = new();
        private readonly List<Material> order = new();
        private readonly List<(Vector3 center, Vector3 size, Quaternion rotation)> colliders = new();
        private readonly List<(Vector3 center, Vector3 size, Quaternion rotation)> panes = new();

        /// <summary>Transformación aplicada a lo que se añada a continuación.</summary>
        public Matrix4x4 Matrix = Matrix4x4.identity;

        public PropMesh At(Vector3 position, float yaw = 0f)
        {
            Matrix = Matrix4x4.TRS(position, Quaternion.Euler(0f, yaw, 0f), Vector3.one);
            return this;
        }

        private Part For(Material material)
        {
            if (parts.TryGetValue(material, out var p)) return p;
            parts[material] = p = new Part();
            order.Add(material);
            return p;
        }

        // ---------------- Primitivas ----------------

        public PropMesh Box(Material mat, Vector3 center, Vector3 size, float bevel = 0.012f, Quaternion? rotation = null)
        {
            var p = For(mat);
            var rot = rotation ?? Quaternion.identity;
            Vector3 h = size * 0.5f;
            float b = Mathf.Min(bevel, Mathf.Min(h.x, Mathf.Min(h.y, h.z)) * 0.9f);
            var m = Matrix * Matrix4x4.TRS(center, rot, Vector3.one);

            // Tres vértices por esquina, uno por eje, con la normal de su cara: el bisel se suaviza solo.
            var index = new int[8, 3];
            for (int c = 0; c < 8; c++)
            {
                var s = new Vector3((c & 1) == 0 ? -1 : 1, (c & 2) == 0 ? -1 : 1, (c & 4) == 0 ? -1 : 1);
                for (int a = 0; a < 3; a++)
                {
                    var pos = Vector3.Scale(s, h - Vector3.one * b);
                    pos[a] = s[a] * h[a];
                    var n = Vector3.zero;
                    n[a] = s[a];
                    index[c, a] = Add(p, m, pos, n);
                }
            }
            for (int a = 0; a < 3; a++)
            {
                int u = 1 << ((a + 1) % 3), v = 1 << ((a + 2) % 3), w = 1 << a;
                for (int side = 0; side < 2; side++)
                {
                    int o = side * w;
                    Quad(p, index[o, a], index[o | u, a], index[o | u | v, a], index[o | v, a]);
                }
                if (b <= 0f) continue;
                // Aristas paralelas al eje a, entre las caras de los otros dos ejes.
                int a1 = (a + 1) % 3, a2 = (a + 2) % 3;
                for (int k = 0; k < 4; k++)
                {
                    int o = ((k & 1) != 0 ? u : 0) | ((k & 2) != 0 ? v : 0);
                    Quad(p, index[o, a1], index[o | w, a1], index[o | w, a2], index[o, a2]);
                }
            }
            if (b > 0f) for (int c = 0; c < 8; c++) Tri(p, index[c, 0], index[c, 1], index[c, 2]);
            return this;
        }

        /// <summary>Caja con colisión.</summary>
        public PropMesh Solid(Material mat, Vector3 center, Vector3 size, float bevel = 0.012f, Quaternion? rotation = null)
        {
            Box(mat, center, size, bevel, rotation);
            return Collider(center, size, rotation);
        }

        public PropMesh Collider(Vector3 center, Vector3 size, Quaternion? rotation = null)
        {
            colliders.Add((Matrix.MultiplyPoint3x4(center), size, Matrix.rotation * (rotation ?? Quaternion.identity)));
            return this;
        }

        /// <summary>Colisión de un cristal: para el cuerpo, pero se ve a través (capa TransparentFX).</summary>
        public PropMesh GlassCollider(Vector3 center, Vector3 size)
        {
            panes.Add((Matrix.MultiplyPoint3x4(center), size, Matrix.rotation));
            return this;
        }

        public PropMesh Cylinder(Material mat, Vector3 from, Vector3 to, float radius, int segments = 20, float bevel = 0.006f)
        {
            float length = Vector3.Distance(from, to);
            float b = Mathf.Min(bevel, Mathf.Min(radius, length * 0.5f) * 0.8f);
            return Lathe(mat, from, to - from, new[]
            {
                new Vector2(0f, 0f), new Vector2(radius - b, 0f), new Vector2(radius, b),
                new Vector2(radius, length - b), new Vector2(radius - b, length), new Vector2(0f, length),
            }, segments);
        }

        /// <summary>Superficie de revolución. Perfil: x = radio, y = distancia sobre el eje. Aristas marcadas.</summary>
        public PropMesh Lathe(Material mat, Vector3 origin, Vector3 axis, Vector2[] profile, int segments = 24, bool smooth = false)
        {
            var p = For(mat);
            var m = Matrix * Matrix4x4.TRS(origin, Quaternion.FromToRotation(Vector3.up, axis.normalized), Vector3.one);
            float run = 0f;
            for (int i = 0; i < profile.Length - 1; i++)
            {
                Vector2 a = profile[i], b = profile[i + 1];
                Vector2 d = b - a;
                if (d.sqrMagnitude < 1e-10f) continue;
                Vector2 n0 = Side(d), n1 = n0;
                if (smooth)
                {
                    if (i > 0) n0 = (n0 + Side(a - profile[i - 1])).normalized;
                    if (i < profile.Length - 2) n1 = (n1 + Side(profile[i + 2] - b)).normalized;
                }
                int start = p.Positions.Count;
                for (int s = 0; s <= segments; s++)
                {
                    float t = (float)s / segments * Mathf.PI * 2f, c = Mathf.Cos(t), z = Mathf.Sin(t);
                    float u = (float)s / segments * Mathf.PI * 2f * Mathf.Max(Mathf.Max(a.x, b.x), 0.02f);
                    AddRaw(p, m, new Vector3(a.x * c, a.y, a.x * z), new Vector3(n0.x * c, n0.y, n0.x * z), new Vector2(u, run));
                    AddRaw(p, m, new Vector3(b.x * c, b.y, b.x * z), new Vector3(n1.x * c, n1.y, n1.x * z), new Vector2(u, run + d.magnitude));
                }
                for (int s = 0; s < segments; s++)
                {
                    int v = start + s * 2;
                    if (a.x > 1e-5f) Tri(p, v, v + 1, v + 2);
                    if (b.x > 1e-5f) Tri(p, v + 2, v + 1, v + 3);
                }
                run += d.magnitude;
            }
            return this;

            static Vector2 Side(Vector2 d) => new Vector2(d.y, -d.x).normalized;
        }

        public PropMesh Sphere(Material mat, Vector3 center, float radius, int segments = 18)
        {
            int rings = segments / 2;
            var profile = new Vector2[rings + 1];
            for (int i = 0; i <= rings; i++)
            {
                float t = Mathf.PI * i / rings;
                profile[i] = new Vector2(Mathf.Sin(t) * radius, radius - Mathf.Cos(t) * radius);
            }
            return Lathe(mat, center - Vector3.up * radius, Vector3.up, profile, segments, smooth: true);
        }

        /// <summary>Tubería por varios puntos, con codos esféricos y bridas.</summary>
        public PropMesh Pipe(Material mat, float radius, params Vector3[] points)
        {
            for (int i = 0; i < points.Length - 1; i++)
            {
                Cylinder(mat, points[i], points[i + 1], radius, 14, 0f);
                if (i > 0) Sphere(mat, points[i], radius * 1.12f, 12);
                Vector3 dir = (points[i + 1] - points[i]).normalized;
                float len = Vector3.Distance(points[i], points[i + 1]);
                for (float d = 1.2f; d < len - 0.4f; d += 2.4f)
                    Cylinder(mat, points[i] + dir * (d - 0.03f), points[i] + dir * (d + 0.03f), radius * 1.35f, 14);
            }
            return this;
        }

        /// <summary>Plano con la imagen completa (carteles, pantallas). Mira hacia <paramref name="normal"/>.</summary>
        public PropMesh Panel(Material mat, Vector3 center, Vector3 normal, Vector2 size)
        {
            var p = For(mat);
            Vector3 up = Mathf.Abs(normal.y) > 0.9f ? Vector3.forward : Vector3.up;
            Vector3 right = Vector3.Cross(normal, up).normalized; // a la derecha de quien lo mira de frente
            up = Vector3.Cross(right, normal).normalized;
            Vector3 r = right * size.x * 0.5f, u = up * size.y * 0.5f;
            int a = AddRaw(p, Matrix, center - r - u, normal, new Vector2(0, 0));
            int b = AddRaw(p, Matrix, center - r + u, normal, new Vector2(0, 1));
            int c = AddRaw(p, Matrix, center + r + u, normal, new Vector2(1, 1));
            int d = AddRaw(p, Matrix, center + r - u, normal, new Vector2(1, 0));
            Quad(p, a, b, c, d);
            return this;
        }

        /// <summary>Pieza esculpida (SdfSculpt) dentro de la misma malla.</summary>
        public PropMesh Sculpt(Material mat, System.Func<Vector3, float> shape, Bounds bounds, float cell)
        {
            var pos = new List<Vector3>();
            var nor = new List<Vector3>();
            var tri = new List<int>();
            SdfSculpt.Extract(shape, bounds, cell, pos, nor, tri);
            if (tri.Count == 0) Debug.LogError($"[PropMesh] Pieza vacía: {mat.name}");
            var p = For(mat);
            var map = new Dictionary<(int, int), int>();
            for (int t = 0; t < tri.Count; t += 3)
            {
                Vector3 n = nor[tri[t]] + nor[tri[t + 1]] + nor[tri[t + 2]];
                float ax = Mathf.Abs(n.x), ay = Mathf.Abs(n.y), az = Mathf.Abs(n.z);
                int axis = ax >= ay && ax >= az ? 0 : ay >= az ? 1 : 2;
                for (int k = 0; k < 3; k++)
                {
                    int src = tri[t + k];
                    if (!map.TryGetValue((src, axis), out int dst))
                    {
                        Vector3 q = pos[src];
                        map[(src, axis)] = dst = AddRaw(p, Matrix, q, nor[src], axis == 0 ? new Vector2(q.z, q.y) : axis == 1 ? new Vector2(q.x, q.z) : new Vector2(q.x, q.y));
                    }
                    p.Triangles.Add(dst);
                }
            }
            return this;
        }

        // ---------------- Salida ----------------

        public Mesh ToMesh(string name, out Material[] materials)
        {
            var mesh = new Mesh { name = name, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            var pos = new List<Vector3>();
            var nor = new List<Vector3>();
            var uv = new List<Vector2>();
            foreach (var mat in order)
            {
                pos.AddRange(parts[mat].Positions);
                nor.AddRange(parts[mat].Normals);
                uv.AddRange(parts[mat].Uvs);
            }
            mesh.SetVertices(pos);
            mesh.SetNormals(nor);
            mesh.SetUVs(0, uv);
            mesh.subMeshCount = order.Count;
            int offset = 0;
            for (int i = 0; i < order.Count; i++)
            {
                mesh.SetTriangles(parts[order[i]].Triangles, i, true, offset);
                offset += parts[order[i]].Positions.Count;
            }
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            materials = order.ToArray();
            return mesh;
        }

        /// <summary>Crea el objeto y guarda su malla dentro del asset contenedor.</summary>
        public GameObject Build(string name, Transform parent, Object container, Vector3 position = default, float yaw = 0f, bool isStatic = true)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            Fill(go, container);
            go.isStatic = isStatic;
            return go;
        }

        public void Fill(GameObject go, Object container)
        {
            if (order.Count > 0)
            {
                var mesh = ToMesh(go.name, out var materials);
                AssetDatabase.AddObjectToAsset(mesh, container);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                go.AddComponent<MeshRenderer>().sharedMaterials = materials;
            }
            foreach (var (center, size, rotation) in panes)
            {
                var pane = new GameObject("Cristal") { layer = 1 };
                pane.transform.SetParent(go.transform, false);
                pane.transform.localPosition = center;
                pane.transform.localRotation = rotation;
                pane.AddComponent<BoxCollider>().size = size;
            }
            foreach (var (center, size, rotation) in colliders)
            {
                if (Quaternion.Angle(rotation, Quaternion.identity) < 0.1f)
                {
                    var box = go.AddComponent<BoxCollider>();
                    box.center = center;
                    box.size = size;
                    continue;
                }
                var child = new GameObject("Collider");
                child.transform.SetParent(go.transform, false);
                child.transform.localPosition = center;
                child.transform.localRotation = rotation;
                child.AddComponent<BoxCollider>().size = size;
            }
        }

        private static int Add(Part p, Matrix4x4 m, Vector3 position, Vector3 normal)
        {
            Vector3 w = m.MultiplyPoint3x4(position), n = m.MultiplyVector(normal).normalized;
            float ax = Mathf.Abs(n.x), ay = Mathf.Abs(n.y), az = Mathf.Abs(n.z);
            Vector2 uv = ay > ax && ay > az ? new Vector2(w.x, w.z) : ax > az ? new Vector2(w.z, w.y) : new Vector2(w.x, w.y);
            p.Positions.Add(w);
            p.Normals.Add(n);
            p.Uvs.Add(uv);
            return p.Positions.Count - 1;
        }

        private static int AddRaw(Part p, Matrix4x4 m, Vector3 position, Vector3 normal, Vector2 uv)
        {
            p.Positions.Add(m.MultiplyPoint3x4(position));
            p.Normals.Add(m.MultiplyVector(normal).normalized);
            p.Uvs.Add(uv);
            return p.Positions.Count - 1;
        }

        private static void Quad(Part p, int a, int b, int c, int d)
        {
            Tri(p, a, b, c);
            Tri(p, a, c, d);
        }

        /// <summary>Añade el triángulo con el sentido que mira hacia fuera según sus normales.</summary>
        private static void Tri(Part p, int a, int b, int c)
        {
            Vector3 face = Vector3.Cross(p.Positions[b] - p.Positions[a], p.Positions[c] - p.Positions[a]);
            bool flip = Vector3.Dot(face, p.Normals[a] + p.Normals[b] + p.Normals[c]) < 0f;
            p.Triangles.Add(a);
            p.Triangles.Add(flip ? c : b);
            p.Triangles.Add(flip ? b : c);
        }
    }
}
