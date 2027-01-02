using System.Collections.Generic;
using UnityEngine;

namespace SomethingWaits.World
{
    /// <summary>
    /// Fuente activa de vapor registrable en <see cref="SteamCloudRegistry"/>.
    /// </summary>
    public interface ISteamCloudSource
    {
        bool TryGetActiveCloud(out SteamCloudVolume volume);
    }

    /// <summary>
    /// Registro global de nubes de vapor activas. Lo consultan los sentidos visuales de las criaturas
    /// (nunca el oído ni el olfato) y el velo visual del jugador.
    /// </summary>
    public static class SteamCloudRegistry
    {
        private static readonly List<ISteamCloudSource> Sources = new();

        public static IReadOnlyList<ISteamCloudSource> All => Sources;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset() => Sources.Clear();

        public static void Register(ISteamCloudSource source)
        {
            if (source != null && !Sources.Contains(source)) Sources.Add(source);
        }

        public static void Unregister(ISteamCloudSource source)
        {
            if (source != null) Sources.Remove(source);
        }

        public static bool BlocksLineOfSight(Vector3 from, Vector3 to)
        {
            for (int i = 0; i < Sources.Count; i++)
            {
                var source = Sources[i];
                if (source != null && source.TryGetActiveCloud(out var cloud) &&
                    SteamCloudGeometry.BlocksLineOfSight(from, to, in cloud))
                    return true;
            }
            return false;
        }

        /// <summary>Está dentro de una nube que ahora mismo sale.</summary>
        public static bool Covers(Vector3 point)
        {
            for (int i = 0; i < Sources.Count; i++)
            {
                var source = Sources[i];
                if (source != null && source.TryGetActiveCloud(out var cloud) && SteamCloudGeometry.Inside(point, cloud, 1f)) return true;
            }
            return false;
        }

        public static float PlayerObscurationAt(Vector3 eyePosition)
        {
            float best = 0f;
            for (int i = 0; i < Sources.Count; i++)
            {
                var source = Sources[i];
                if (source != null && source.TryGetActiveCloud(out var cloud))
                    best = Mathf.Max(best, SteamCloudGeometry.PlayerObscuration(eyePosition, in cloud));
            }
            return best;
        }
    }
}
