using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace SomethingWaits.Creatures.Hound
{
    /// <summary>
    /// Movimientos de Dogdi hechos en Blender (ArtSource/Creatures/Hound/hound_mover.py), tal como salen de allí: giro de cada hueso
    /// respecto a su padre y sitio de la cadera. Aquí no se inventa ninguna postura.
    /// </summary>
    public sealed class HoundMotions
    {
        public sealed class Motion
        {
            public string Name;
            public float Seconds;
            public bool Loop;
            /// <summary>Lo que avanza en una vuelta: con esto el paso va a la velocidad real y no patina.</summary>
            public float Metres;
            public Vector3[] Hips;
            public Quaternion[] Turns;
            private int count;

            internal void Read(BinaryReader r, int bones)
            {
                Name = Text(r);
                Seconds = r.ReadSingle();
                Loop = r.ReadInt32() != 0;
                Metres = r.ReadSingle();
                Hips = new Vector3[r.ReadInt32()];
                count = bones;
                Turns = new Quaternion[Hips.Length * bones];
                for (int f = 0; f < Hips.Length; f++)
                {
                    Hips[f] = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
                    for (int b = 0; b < bones; b++)
                        Turns[f * bones + b] = new Quaternion(r.ReadInt16() / 32767f, r.ReadInt16() / 32767f, r.ReadInt16() / 32767f, r.ReadInt16() / 32767f).normalized;
                }
            }

            public Vector3 Sample(float time, Quaternion[] into)
            {
                float at = Loop ? Mathf.Repeat(time / Seconds, 1f) * Hips.Length : Mathf.Clamp01(time / Seconds) * (Hips.Length - 1);
                int a = Mathf.Min((int)at, Hips.Length - 1), b = Loop ? (a + 1) % Hips.Length : Mathf.Min(a + 1, Hips.Length - 1);
                float k = at - a;
                for (int i = 0; i < count; i++) into[i] = Quaternion.Slerp(Turns[a * count + i], Turns[b * count + i], k);
                return Vector3.Lerp(Hips[a], Hips[b], k);
            }
        }

        private const int Version = 1;
        private static TextAsset lastFile;
        private static HoundMotions last;
        private readonly Dictionary<string, Motion> motions = new();

        public string[] Bones { get; private set; }
        public IReadOnlyCollection<Motion> All => motions.Values;
        public Motion this[string name] => motions[name];

        public static HoundMotions Load(TextAsset file)
        {
            if (last != null && lastFile == file) return last;
            lastFile = file;
            return last = new HoundMotions(file.bytes);
        }

        public HoundMotions(byte[] data)
        {
            using var r = new BinaryReader(new MemoryStream(data));
            if (Encoding.ASCII.GetString(r.ReadBytes(4)) != "SWHM" || r.ReadInt32() != Version) throw new InvalidDataException("Movimientos de Dogdi: archivo desconocido");
            Bones = new string[r.ReadInt32()];
            for (int i = 0; i < Bones.Length; i++)
            {
                Bones[i] = Text(r);
                r.ReadBytes(16); // padre y sitio en reposo: ya están en el esqueleto del prefab
            }
            for (int n = r.ReadInt32(); n > 0; n--)
            {
                var m = new Motion();
                m.Read(r, Bones.Length);
                motions.Add(m.Name, m);
            }
        }

        private static string Text(BinaryReader r) => Encoding.UTF8.GetString(r.ReadBytes(r.ReadInt32()));
    }
}
