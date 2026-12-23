using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using UnityEngine;

namespace SomethingWaits.Creatures.Resident
{
    /// <summary>
    /// Trozo de pared que se deforma: el mismo material y las mismas coordenadas que la pared de debajo,
    /// así que solo se nota el relieve. Debajo se adivinan una cabeza, los hombros y una mano que se agarra para avanzar.
    /// </summary>
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public sealed class WallBulge : MonoBehaviour
    {
        private const int Columns = 104, Rows = 92;
        private const float Half = 1.1f, Bottom = 0.25f, Top = 2.3f;

        private struct Blob { public Vector2 A, B; public float Radius, Depth; }

        private NativeArray<Blob> blobs;
        private int count;
        private Mesh mesh;
        private NativeArray<Vector3> vertices;
        private NativeArray<Vector2> uvs;
        private NativeArray<Vector4> tangents;
        private NativeArray<float> peaks;

        /// <summary>Lo que sobresale el punto más alto (pruebas).</summary>
        public float Peak { get; private set; }

        private void Build()
        {
            mesh = new Mesh { name = "Bulto", hideFlags = HideFlags.HideAndDontSave };
            mesh.MarkDynamic();
            int n = (Columns + 1) * (Rows + 1);
            blobs = new NativeArray<Blob>(24, Allocator.Persistent);
            vertices = new NativeArray<Vector3>(n, Allocator.Persistent);
            uvs = new NativeArray<Vector2>(n, Allocator.Persistent);
            tangents = new NativeArray<Vector4>(n, Allocator.Persistent);
            peaks = new NativeArray<float>(Rows + 1, Allocator.Persistent);
            var triangles = new int[Columns * Rows * 6];
            for (int y = 0, t = 0; y < Rows; y++)
                for (int x = 0; x < Columns; x++)
                {
                    int i = y * (Columns + 1) + x, up = i + Columns + 1;
                    triangles[t++] = i; triangles[t++] = i + 1; triangles[t++] = up;
                    triangles[t++] = i + 1; triangles[t++] = up + 1; triangles[t++] = up;
                }
            mesh.SetVertices(vertices);
            mesh.triangles = triangles;
            GetComponent<MeshFilter>().sharedMesh = mesh;
        }

        private void OnDestroy()
        {
            if (mesh == null) return;
            DestroyImmediate(mesh);
            blobs.Dispose();
            vertices.Dispose();
            uvs.Dispose();
            tangents.Dispose();
            peaks.Dispose();
        }

        private void Add(Vector2 a, Vector2 b, float radius, float depth) => blobs[count++] = new Blob { A = a, B = b, Radius = radius, Depth = depth };

        /// <param name="amount">0 = pared lisa, 1 = bulto normal.</param>
        /// <param name="push">0..1: empuja para salir.</param>
        /// <param name="way">-1..1: hacia dónde avanza.</param>
        /// <param name="crawl">Fase de la brazada.</param>
        public void Shape(in WallPatches.Patch wall, float shift, Material material, float amount, float push, float way, float crawl, float time)
        {
            if (mesh == null) Build();
            var body = GetComponent<MeshRenderer>();
            body.enabled = amount > 0.01f;
            if (body.sharedMaterial != material) body.sharedMaterial = material;
            Peak = 0f;
            if (amount <= 0.01f) return;

            float dir = way >= 0f ? 1f : -1f, lean = Mathf.Abs(way), shake = push * 0.012f;
            float reach = Mathf.Sin(crawl * Mathf.PI * 2f), breath = Mathf.Sin(time * 1.7f);
            Vector2 tremble = new(Mathf.Sin(time * 47f) * shake, Mathf.Sin(time * 39f) * shake);
            Vector2 head = new Vector2(0.15f * way + 0.03f * Mathf.Sin(time * 0.6f), 1.70f - 0.06f * lean) + tremble;
            count = 0;
            float d = 1f + 0.9f * push;
            Add(head + new Vector2(0f, 0.07f), head + new Vector2(0f, -0.07f), 0.155f, 0.135f * d);
            Add(head + new Vector2(0f, 0.02f), head + new Vector2(0f, -0.045f), 0.035f, 0.165f * d);
            Add(head + new Vector2(-0.07f, 0.055f), head + new Vector2(0.07f, 0.055f), 0.035f, 0.150f * d);
            Add(new Vector2(-0.36f, 1.36f), new Vector2(0.36f, 1.36f + 0.05f * way), 0.17f, (0.085f + 0.008f * breath) * d);
            Add(new Vector2(0f, 1.25f), new Vector2(-0.10f * way, 0.75f), 0.23f, (0.055f + 0.010f * breath) * d);
            Arm(dir, new Vector2(dir * Mathf.Lerp(0.42f, 0.62f + 0.16f * reach, lean), Mathf.Lerp(1.12f, 1.42f + 0.10f * reach, lean)), push, d, tremble);
            Arm(-dir, new Vector2(-dir * Mathf.Lerp(0.40f, 0.55f - 0.15f * reach, lean), Mathf.Lerp(1.05f, 0.98f - 0.08f * reach, lean)), push, d * 0.85f, -tremble);

            Vector2 eyeA = head + new Vector2(-0.06f, 0.015f), eyeB = head + new Vector2(0.06f, 0.015f), mouth = head + new Vector2(0f, -0.105f - 0.02f * push);
            float gape = 0.03f + 0.05f * push;
            Vector3 along = wall.Along, tangent = wall.UvAlong.x >= 0f ? along : -along;
            float hand = Mathf.Sign(Vector3.Dot(Vector3.Cross(wall.Out, tangent), Vector3.up) * (wall.UvUp.y >= 0f ? 1f : -1f));
            new Relief
            {
                Blobs = blobs, Count = count, EyeA = eyeA, EyeB = eyeB, Mouth = mouth, Gape = gape, D = d, Amount = amount, Shift = shift,
                Point = wall.Point, Along = along, Out = wall.Out, Uv = wall.Uv, UvAlong = wall.UvAlong, UvUp = wall.UvUp,
                Tangent = new Vector4(tangent.x, tangent.y, tangent.z, hand), Vertices = vertices, Uvs = uvs, Tangents = tangents, Peaks = peaks,
            }.Schedule(Rows + 1, 8).Complete();
            foreach (float top in peaks) if (top > Peak) Peak = top;
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uvs);
            mesh.RecalculateNormals();
            mesh.SetTangents(tangents);
            mesh.RecalculateBounds();
        }

        /// <summary>
        /// Una fila de la pared por trabajo. Son casi 10.000 puntos por 21 formas en cada fotograma:
        /// en el hilo principal costaba 14 ms y dejaba la partida a 40 FPS mientras el Residente se movía.
        /// </summary>
        [BurstCompile(FloatMode = FloatMode.Fast)]
        private struct Relief : IJobParallelFor
        {
            [ReadOnly] public NativeArray<Blob> Blobs;
            public int Count;
            public Vector2 EyeA, EyeB, Mouth, Uv, UvAlong, UvUp;
            public Vector3 Point, Along, Out;
            public Vector4 Tangent;
            public float Gape, D, Amount, Shift;
            [NativeDisableParallelForRestriction, WriteOnly] public NativeArray<Vector3> Vertices;
            [NativeDisableParallelForRestriction, WriteOnly] public NativeArray<Vector2> Uvs;
            [NativeDisableParallelForRestriction, WriteOnly] public NativeArray<Vector4> Tangents;
            [WriteOnly] public NativeArray<float> Peaks;

            public void Execute(int y)
            {
                float v = Mathf.Lerp(Bottom, Top, y / (float)Rows), peak = 0f;
                for (int x = 0, i = y * (Columns + 1); x <= Columns; x++, i++)
                {
                    float u = Mathf.Lerp(-Half, Half, x / (float)Columns);
                    var p = new Vector2(u, v);
                    float h = 0f;
                    for (int b = 0; b < Count; b++)
                    {
                        Blob blob = Blobs[b];
                        Vector2 ab = blob.B - blob.A, ap = p - blob.A;
                        float t = Mathf.Clamp01(Vector2.Dot(ap, ab) / Mathf.Max(1e-5f, ab.sqrMagnitude)), q = (ap - ab * t).sqrMagnitude / (blob.Radius * blob.Radius);
                        if (q > 6f) continue;
                        // Bulto redondo y, alrededor, la pared tensada como una tela.
                        float bump = Mathf.Max(q < 1f ? blob.Depth * Mathf.Sqrt(1f - q) : 0f, blob.Depth * 0.42f * Mathf.Exp(-q * 0.75f));
                        float k = Mathf.Max(0.035f - Mathf.Abs(h - bump), 0f);
                        h = Mathf.Max(h, bump) + k * k * 7f;
                    }
                    float hole = 0.045f * D * (Mathf.Exp(-(p - EyeA).sqrMagnitude * 1100f) + Mathf.Exp(-(p - EyeB).sqrMagnitude * 1100f));
                    Vector2 m = p - Mouth;
                    hole += 0.075f * D * Mathf.Exp(-(m.x * m.x * 900f + m.y * m.y / (Gape * Gape)));
                    h = Mathf.Max(0f, h - hole);
                    float edge = Mathf.SmoothStep(0f, 1f, (Half - Mathf.Abs(u)) / 0.2f)
                        * Mathf.SmoothStep(0f, 1f, Mathf.Min(v - Bottom, Top - v) / 0.2f);
                    h *= edge * Amount;
                    if (h > peak) peak = h;
                    Vertices[i] = Point + Along * (Shift + u) + Vector3.up * v + Out * (h + 0.003f);
                    Uvs[i] = Uv + UvAlong * (Shift + u) + UvUp * v;
                    Tangents[i] = Tangent;
                }
                Peaks[y] = peak;
            }
        }

        private void Arm(float side, Vector2 hand, float push, float d, Vector2 tremble)
        {
            hand = Vector2.Lerp(hand, new Vector2(side * 0.36f, 1.58f), push) + tremble;
            Vector2 shoulder = new(side * 0.34f, 1.37f), elbow = Vector2.Lerp(shoulder, hand, 0.5f) + new Vector2(side * 0.10f * push, -0.15f);
            Add(shoulder, elbow, 0.085f, 0.085f * d);
            Add(elbow, hand, 0.065f, 0.095f * d);
            Add(hand, hand + new Vector2(side * 0.03f, 0.03f), 0.075f, 0.105f * d);
            Vector2 forward = Vector2.Lerp(new Vector2(side, 0.25f).normalized, new Vector2(side * 0.25f, 1f).normalized, push), across = new(-forward.y, forward.x);
            for (int f = 0; f < 4; f++)
            {
                float spread = (f - 1.5f) * 0.045f;
                Vector2 root = hand + forward * 0.05f + across * spread;
                Add(root, root + forward * (0.17f - Mathf.Abs(f - 1.3f) * 0.02f) + across * spread * 0.9f, 0.021f, 0.10f * d);
            }
        }
    }
}
