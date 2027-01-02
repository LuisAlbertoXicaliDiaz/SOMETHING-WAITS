using UnityEngine;

namespace SomethingWaits.World
{
    /// <summary>Postura de un personaje en una cinemática: la cadera, los 17 huesos del juego respecto al reposo y lo cerrada que va cada mano.</summary>
    public sealed class FilmPose
    {
        public const int Bones = 17;
        internal static readonly int[] Parent = { -1, 0, 1, 2, 3, 2, 5, 6, 2, 8, 9, 0, 11, 12, 0, 14, 15 };
        private static readonly Quaternion[] local = new Quaternion[Bones];

        public Vector3 Hips;
        public readonly Quaternion[] Turn = new Quaternion[Bones];
        public float Left, Right;

        /// <summary>Mezcla articulación a articulación, como dobla un cuerpo. El destino puede ser una de las dos.</summary>
        public static void Mix(FilmPose a, FilmPose b, float k, FilmPose to)
        {
            to.Hips = Vector3.Lerp(a.Hips, b.Hips, k);
            for (int i = 0; i < Bones; i++)
            {
                int up = Parent[i];
                local[i] = up < 0 ? Quaternion.Slerp(a.Turn[i], b.Turn[i], k)
                    : Quaternion.Slerp(Quaternion.Inverse(a.Turn[up]) * a.Turn[i], Quaternion.Inverse(b.Turn[up]) * b.Turn[i], k);
            }
            for (int i = 0; i < Bones; i++) to.Turn[i] = Parent[i] < 0 ? local[i] : to.Turn[Parent[i]] * local[i];
            to.Left = Mathf.Lerp(a.Left, b.Left, k);
            to.Right = Mathf.Lerp(a.Right, b.Right, k);
        }
    }

    /// <summary>Un movimiento animado en Blender.</summary>
    public readonly struct FilmClip
    {
        public readonly float Seconds, Metres;
        public readonly bool Loop;
        public FilmClip(float seconds, bool loop, float metres) => (Seconds, Loop, Metres) = (seconds, loop, metres);
    }

    /// <summary>
    /// El cuerpo de un personaje visto desde las cinemáticas: sus movimientos de Blender (los del juego y los de
    /// Resources/Cine, que hace ArtSource/Characters/Comun/cine.py) y sus manos. Lo cumple CharacterSkeleton, en Players.
    /// </summary>
    public interface IFilmBody
    {
        /// <summary>Quién es, en el orden de PlayerLook.</summary>
        int Person { get; }
        /// <summary>Las 17 articulaciones en reposo, en metros desde los pies.</summary>
        Vector3[] Rest { get; }
        bool TryClip(string name, out FilmClip clip);
        /// <param name="at">Parte del movimiento, de 0 a 1; los bucles dan la vuelta.</param>
        void Sample(string name, float at, FilmPose to);
        /// <summary>Cierra los dedos de una mano sin mover el brazo.</summary>
        void Close(int side, float closed);
        /// <summary>Cuánto se dobla cada puntera, en grados.</summary>
        void Toes(float left, float right);
        /// <summary>Hacia dónde salen los dedos y mira la palma con la mano del esqueleto del juego girada así (mundo).</summary>
        void Palm(int side, Quaternion hand, out Vector3 fingers, out Vector3 palm);
        /// <summary>De la muñeca al centro de lo que se agarra: a lo largo de los dedos y hacia fuera de la palma.</summary>
        Vector2 Grasp { get; }
    }
}
