using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace SomethingWaits.Players
{
    /// <summary>
    /// Movimientos de un personaje animados en Blender (ArtSource/Characters/Comun/mover.py los crea y los exporta).
    /// Cada fotograma guarda la cadera y el giro de los 17 huesos respecto al reposo, en el espacio del jugador.
    /// </summary>
    public sealed class MotionSet
    {
        public const int Bones = 17;
        public const int Extras = 5; // peso de la mano y de cada ancla: cabeza, pecho, cadera y linterna
        private static readonly Dictionary<TextAsset, MotionSet> Loaded = new Dictionary<TextAsset, MotionSet>();
        // Hueso padre de cada uno, en el orden de CharacterBone.
        internal static readonly int[] Parent = { -1, 0, 1, 2, 3, 2, 5, 6, 2, 8, 9, 0, 11, 12, 0, 14, 15 };
        private static readonly int[] Mirrored = { 0, 1, 2, 3, 4, 8, 9, 10, 5, 6, 7, 14, 15, 16, 11, 12, 13 };

        public Vector3[] Rest { get; private set; }
        private readonly Dictionary<string, MotionClip> clips = new Dictionary<string, MotionClip>();
        public IEnumerable<MotionClip> Clips => clips.Values;

        public MotionClip this[string name] => clips.TryGetValue(name, out var c) ? c : throw new KeyNotFoundException("Falta el movimiento " + name);

        /// <summary>Lee el archivo una vez y lo comparte entre todos los que llevan ese personaje.</summary>
        public static MotionSet Of(TextAsset asset, Vector3[] rest)
        {
            if (asset == null) return null;
            if (!Loaded.TryGetValue(asset, out var set)) Loaded[asset] = set = new MotionSet(asset.bytes, rest);
            return set;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Clear() => Loaded.Clear();

        /// <param name="rest">Pose de reposo del cuerpo en el juego: sus brazos no caen igual que en Blender y hay que descontarlo.</param>
        public MotionSet(byte[] data, Vector3[] rest)
        {
            using var r = new BinaryReader(new MemoryStream(data));
            if (Encoding.ASCII.GetString(r.ReadBytes(4)) != "SWMV" || r.ReadInt32() != 1) throw new InvalidDataException("No es un archivo de movimientos");
            int count = r.ReadInt32();
            Rest = new Vector3[Bones];
            for (int i = 0; i < Bones; i++) Rest[i] = Read(r);
            var fix = new Quaternion[Bones];
            for (int i = 0; i < Bones; i++) fix[i] = Quaternion.identity;
            foreach (int u in new[] { (int)CharacterBone.LeftUpperArm, (int)CharacterBone.RightUpperArm })
            {
                var turn = Quaternion.identity;
                for (int i = u; i < u + 2; i++) { turn = Quaternion.FromToRotation(turn * (Rest[i + 1] - Rest[i]), rest[i + 1] - rest[i]) * turn; fix[i] = Quaternion.Inverse(turn); }
                fix[u + 2] = fix[u + 1];
            }
            Rest = (Vector3[])rest.Clone();
            for (int n = 0; n < count; n++)
            {
                string name = Encoding.UTF8.GetString(r.ReadBytes(r.ReadInt32()));
                var c = new MotionClip { Name = name, Seconds = r.ReadSingle(), Loop = r.ReadInt32() != 0, Metres = r.ReadSingle() };
                r.ReadInt32();
                int frames = r.ReadInt32();
                c.Planted = r.ReadSingle();
                c.Frames = new MotionPose[frames];
                for (int f = 0; f < frames; f++)
                {
                    var p = c.Frames[f] = new MotionPose { Hips = Read(r) };
                    for (int b = 0; b < Bones; b++)
                    {
                        var q = new Quaternion(r.ReadInt16(), r.ReadInt16(), r.ReadInt16(), r.ReadInt16());
                        p.Turn[b] = Quaternion.Normalize(q) * fix[b];
                    }
                    for (int e = 0; e < Extras; e++) p.Extra[e] = r.ReadSingle();
                    p.FindAnkles(Rest);
                }
                clips[name] = c;
            }
            clips["LateralIzq"] = Mirror(this["Lateral"]);
        }

        private static Vector3 Read(BinaryReader r) => new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());

        /// <summary>El mismo movimiento visto en un espejo, medio ciclo después: así el pie izquierdo pisa cerca del comienzo en los dos.</summary>
        private MotionClip Mirror(MotionClip from)
        {
            int n = from.Frames.Length - 1;
            var c = new MotionClip { Name = from.Name + "Izq", Seconds = from.Seconds, Loop = true, Metres = from.Metres, Planted = from.Planted, Frames = new MotionPose[n + 1] };
            for (int f = 0; f <= n; f++)
            {
                var a = from.Frames[(f + n / 2) % n];
                var p = c.Frames[f] = new MotionPose { Hips = Vector3.Scale(a.Hips, new Vector3(-1f, 1f, 1f)) };
                for (int b = 0; b < Bones; b++)
                {
                    var q = a.Turn[Mirrored[b]];
                    p.Turn[b] = new Quaternion(q.x, -q.y, -q.z, q.w);
                }
                p.FindAnkles(Rest);
            }
            return c;
        }

        /// <summary>Dónde queda un hueso en una postura.</summary>
        public static Vector3 At(MotionPose p, Vector3[] rest, int bone)
        {
            int up = Parent[bone];
            return up < 0 ? rest[0] + p.Hips : At(p, rest, up) + p.Turn[up] * (rest[bone] - rest[up]);
        }
    }

    public sealed class MotionClip
    {
        public string Name;
        public float Seconds, Metres, Planted;
        public bool Loop;
        public MotionPose[] Frames;

        /// <summary>Postura en un momento del movimiento (0..1); los bucles dan la vuelta.</summary>
        public void Sample(float at, MotionPose to)
        {
            int n = Frames.Length - 1;
            float x = (Loop ? Mathf.Repeat(at, 1f) : Mathf.Clamp01(at)) * n;
            int i = Mathf.Min((int)x, n - 1);
            MotionPose.Mix(Frames[i], Frames[i + 1], x - i, to);
        }
    }

    /// <summary>Una postura completa.</summary>
    public sealed class MotionPose
    {
        public Vector3 Hips;
        public readonly Quaternion[] Turn = new Quaternion[MotionSet.Bones];
        public readonly float[] Extra = new float[MotionSet.Extras];
        public readonly Vector3[] Ankle = new Vector3[2];

        private static readonly Quaternion[] Local = new Quaternion[MotionSet.Bones];

        internal void FindAnkles(Vector3[] rest)
        {
            Ankle[0] = MotionSet.At(this, rest, (int)CharacterBone.LeftFoot);
            Ankle[1] = MotionSet.At(this, rest, (int)CharacterBone.RightFoot);
        }

        /// <summary>Mezcla dos posturas; el destino puede ser una de ellas.</summary>
        public static void Mix(MotionPose a, MotionPose b, float k, MotionPose to)
        {
            to.Hips = Vector3.LerpUnclamped(a.Hips, b.Hips, k);
            // Articulación a articulación, como dobla un cuerpo: entre dos posturas muy distintas, un hueso suelto iría por el lado largo.
            for (int i = 0; i < MotionSet.Bones; i++)
            {
                int up = MotionSet.Parent[i];
                Local[i] = up < 0 ? Quaternion.Slerp(a.Turn[i], b.Turn[i], k)
                    : Quaternion.Slerp(Quaternion.Inverse(a.Turn[up]) * a.Turn[i], Quaternion.Inverse(b.Turn[up]) * b.Turn[i], k);
            }
            for (int i = 0; i < MotionSet.Bones; i++) to.Turn[i] = MotionSet.Parent[i] < 0 ? Local[i] : to.Turn[MotionSet.Parent[i]] * Local[i];
            for (int i = 0; i < MotionSet.Extras; i++) to.Extra[i] = Mathf.LerpUnclamped(a.Extra[i], b.Extra[i], k);
            to.Ankle[0] = Vector3.LerpUnclamped(a.Ankle[0], b.Ankle[0], k);
            to.Ankle[1] = Vector3.LerpUnclamped(a.Ankle[1], b.Ankle[1], k);
        }
    }
}
