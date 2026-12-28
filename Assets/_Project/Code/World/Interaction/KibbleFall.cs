using System;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;

namespace SomethingWaits.World
{
    /// <summary>
    /// El pienso que cae del dispensador a la bandeja. La caída es una simulación hecha en Blender (ArtSource/Props/Comedor/comedor.py): aquí solo se reproduce.
    /// Una sola malla con todas las croquetas; se toca únicamente mientras alguna se mueve o se la comen.
    /// Cada equipo la reproduce al llegarle que suena la sirena, así que todos ven lo mismo.
    /// </summary>
    public sealed class KibbleFall : MonoBehaviour
    {
        [Tooltip("Caída grabada en Blender (ComederoCaida.bytes).")]
        [SerializeField] private TextAsset recording;
        [SerializeField] private MeshFilter kibbles;
        [Tooltip("Palanca: baja al tocar la sirena y vuelve sola.")]
        [SerializeField] private Transform lever;

        private const float Reach = 3.2f, AtlasRow = 0.009f, LeverDown = -68f, LeverSeconds = 1.6f;

        private Recording tape;
        private Mesh mesh;
        private Vector3[] vertices, normals;
        private int[] firstVertex, eatOrder;
        private bool[] served, eaten, moving;
        private Quaternion leverRest;
        private float servedAt = float.NegativeInfinity, eatenShare;
        private bool falling, dirty;

        public int Count => tape?.Pieces.Length ?? 0;
        /// <summary>Croquetas a la vista en la bandeja o cayendo.</summary>
        public int Shown { get; private set; }
        public bool IsFalling => falling;
        public float Seconds => tape?.Seconds ?? 0f;

        private void Awake()
        {
            if (lever != null) leverRest = lever.localRotation;
            if (recording == null || kibbles == null) return;
            tape = Recording.Read(recording.bytes);
            Build();
        }

        private void OnDestroy()
        {
            if (mesh != null) Destroy(mesh);
        }

        /// <summary>Empieza a caer una ración. Lo que quedara de la anterior se va sustituyendo.</summary>
        public void Serve()
        {
            servedAt = Time.time;
            falling = tape != null;
        }

        /// <summary>Alguien come: el montón baja desde arriba y se acaba en <paramref name="seconds"/>.</summary>
        public void Eat(float seconds)
        {
            if (tape == null || falling || Shown == 0) return;
            eatenShare = Mathf.Min(1f, eatenShare + Time.deltaTime / Mathf.Max(1f, seconds));
            for (int i = 0, gone = Mathf.FloorToInt(eatenShare * eatOrder.Length); i < gone; i++)
            {
                int k = eatOrder[i];
                if (!served[k] || eaten[k]) continue;
                eaten[k] = true;
                Hide(k);
            }
        }

        private void Update()
        {
            float since = Time.time - servedAt;
            if (lever != null && since < LeverSeconds + 0.2f)
            {
                float k = Mathf.Clamp01(since / LeverSeconds); // baja de golpe y vuelve despacio
                float down = k < 0.18f ? Mathf.SmoothStep(0f, 1f, k / 0.18f) : 1f - Mathf.SmoothStep(0f, 1f, (k - 0.35f) / 0.65f);
                lever.localRotation = leverRest * Quaternion.Euler(LeverDown * down, 0f, 0f);
            }
            if (falling) Play(since * tape.Fps);
            if (!dirty) return;
            dirty = false;
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
        }

        private void Play(float frame)
        {
            bool any = false;
            for (int i = 0; i < tape.Pieces.Length; i++)
            {
                ref var p = ref tape.Pieces[i];
                float at = frame - p.Start;
                if (at < 0f) { any = true; continue; } // aún no sale: sigue la de la ración anterior, si la hay
                bool rests = at >= p.Places.Length - 1;
                if (rests && !moving[i] && served[i] && !eaten[i]) continue;
                if (!served[i] || eaten[i]) Shown++;
                served[i] = true;
                eaten[i] = false;
                moving[i] = !rests;
                any |= !rests;
                Place(i, p, Mathf.Min(at, p.Places.Length - 1));
            }
            if (any) return;
            falling = false;
            eatenShare = 0f;
        }

        private void Place(int piece, in Piece p, float at)
        {
            int a = (int)at, b = Mathf.Min(a + 1, p.Places.Length - 1);
            float t = at - a;
            var place = Vector3.Lerp(p.Places[a], p.Places[b], t);
            var turn = Quaternion.Slerp(p.Turns[a], p.Turns[b], t);
            var shape = tape.Shapes[p.Shape];
            for (int v = 0, to = firstVertex[piece]; v < shape.Vertices.Length; v++, to++)
            {
                vertices[to] = place + turn * (shape.Vertices[v] * p.Scale);
                normals[to] = turn * shape.Normals[v];
            }
            dirty = true;
        }

        private void Hide(int piece)
        {
            int from = firstVertex[piece];
            var at = vertices[from];
            for (int v = 0; v < tape.Shapes[tape.Pieces[piece].Shape].Vertices.Length; v++) vertices[from + v] = at; // en un punto: no se dibuja
            Shown--;
            dirty = true;
        }

        private void Build()
        {
            int n = tape.Pieces.Length, total = 0, corners = 0;
            firstVertex = new int[n];
            eatOrder = new int[n];
            served = new bool[n];
            eaten = new bool[n];
            moving = new bool[n];
            for (int i = 0; i < n; i++)
            {
                firstVertex[i] = total;
                eatOrder[i] = i;
                total += tape.Shapes[tape.Pieces[i].Shape].Vertices.Length;
                corners += tape.Shapes[tape.Pieces[i].Shape].Triangles.Length;
            }
            Array.Sort(eatOrder, (a, b) => tape.Pieces[b].Places[^1].y.CompareTo(tape.Pieces[a].Places[^1].y));
            vertices = new Vector3[total];
            normals = new Vector3[total];
            var uv = new Vector2[total];
            var tangents = new Vector4[total];
            var triangles = new int[corners];
            for (int i = 0, c = 0; i < n; i++)
            {
                var shape = tape.Shapes[tape.Pieces[i].Shape];
                for (int v = 0; v < shape.Vertices.Length; v++)
                {
                    vertices[firstVertex[i] + v] = tape.Pieces[i].Places[0];
                    normals[firstVertex[i] + v] = Vector3.up;
                    tangents[firstVertex[i] + v] = new Vector4(1f, 0f, 0f, 1f);
                    uv[firstVertex[i] + v] = new Vector2((tape.Pieces[i].Tone + shape.Shade[v]) / 4f, AtlasRow);
                }
                foreach (int corner in shape.Triangles) triangles[c++] = firstVertex[i] + corner;
            }
            mesh = new Mesh { name = "Pienso_cayendo", hideFlags = HideFlags.DontSave, indexFormat = total > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            mesh.MarkDynamic();
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetTangents(tangents);
            mesh.SetUVs(0, uv);
            mesh.SetTriangles(triangles, 0, calculateBounds: false);
            mesh.bounds = new Bounds(new Vector3(0f, 0.6f, -0.47f), new Vector3(1.1f, 1.2f, 0.8f));
            kibbles.sharedMesh = mesh;
        }

        internal struct Piece
        {
            public int Shape, Tone, Start;
            public float Scale;
            public Vector3[] Places;
            public Quaternion[] Turns;
        }

        internal sealed class Shape
        {
            public Vector3[] Vertices, Normals;
            public float[] Shade;
            public int[] Triangles;
        }

        /// <summary>El archivo que escribe comedor.py, ya con los ejes de Unity.</summary>
        internal sealed class Recording
        {
            public Shape[] Shapes;
            public Piece[] Pieces;
            public float Fps;
            public float Seconds { get; private set; }

            public static Recording Read(byte[] bytes)
            {
                using var r = new BinaryReader(new MemoryStream(bytes));
                Vector3[] Many(int n)
                {
                    var all = new Vector3[n];
                    for (int i = 0; i < n; i++) all[i] = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
                    return all;
                }
                var made = new Recording { Shapes = new Shape[r.ReadInt32()], Pieces = new Piece[r.ReadInt32()], Fps = r.ReadSingle() };
                for (int s = 0; s < made.Shapes.Length; s++)
                {
                    int v = r.ReadInt32(), t = r.ReadInt32();
                    var shape = made.Shapes[s] = new Shape { Vertices = Many(v), Normals = Many(v), Shade = new float[v], Triangles = new int[t * 3] };
                    for (int i = 0; i < v; i++) shape.Shade[i] = r.ReadSingle();
                    for (int i = 0; i < shape.Triangles.Length; i++) shape.Triangles[i] = r.ReadInt32();
                }
                for (int k = 0; k < made.Pieces.Length; k++)
                {
                    var p = new Piece { Shape = r.ReadByte(), Tone = r.ReadByte(), Scale = r.ReadSingle(), Start = r.ReadInt32() };
                    int n = r.ReadInt32();
                    p.Places = new Vector3[n];
                    p.Turns = new Quaternion[n];
                    float Part() => r.ReadInt16() / 32767f;
                    for (int i = 0; i < n; i++)
                    {
                        p.Places[i] = new Vector3(Part(), Part(), Part()) * Reach;
                        p.Turns[i] = new Quaternion(Part(), Part(), Part(), Part()).normalized;
                    }
                    made.Seconds = Mathf.Max(made.Seconds, (p.Start + n) / made.Fps);
                    made.Pieces[k] = p;
                }
                return made;
            }
        }
    }
}
