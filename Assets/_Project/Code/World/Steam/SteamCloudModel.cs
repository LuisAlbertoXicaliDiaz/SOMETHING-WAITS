using System.Collections.Generic;
using UnityEngine;

namespace SomethingWaits.World
{
    public enum SteamValveState : byte
    {
        Ready = 0,
        Active = 1,
        Cooldown = 2,
    }

    /// <summary>
    /// Volumen esférico de una nube de vapor activa, en coordenadas de mundo.
    /// </summary>
    public readonly struct SteamCloudVolume
    {
        public readonly Vector3 Center;
        public readonly float Radius;
        public readonly float ClearSightDistance;
        public readonly float PlayerVeilMaxAlpha;

        public SteamCloudVolume(Vector3 center, float radius, float clearSightDistance, float playerVeilMaxAlpha = 0.48f)
        {
            Center = center;
            Radius = Mathf.Max(0f, radius);
            ClearSightDistance = Mathf.Max(0f, clearSightDistance);
            PlayerVeilMaxAlpha = Mathf.Clamp(playerVeilMaxAlpha, 0f, 0.7f);
        }
    }

    /// <summary>
    /// Reglas puras de tiempos de la válvula de vapor. Independiente de MonoBehaviour y de la red.
    /// </summary>
    public static class SteamValveClock
    {
        public static SteamValveState Evaluate(double now, double activeUntil, double cooldownUntil)
        {
            if (activeUntil > 0d && now < activeUntil) return SteamValveState.Active;
            if (cooldownUntil > 0d && now < cooldownUntil) return SteamValveState.Cooldown;
            return SteamValveState.Ready;
        }

        public static bool IsCloudActive(double now, double activeUntil) => activeUntil > 0d && now < activeUntil;

        public static bool CanActivate(double now, double activeUntil, double cooldownUntil) =>
            Evaluate(now, activeUntil, cooldownUntil) == SteamValveState.Ready;

        public static float RemainingCloud(double now, double activeUntil) =>
            activeUntil > now ? (float)(activeUntil - now) : 0f;

        public static float RemainingCooldown(double now, double cooldownUntil) =>
            cooldownUntil > now ? (float)(cooldownUntil - now) : 0f;

        public static bool TryActivate(double now, float cloudDuration, float cooldownDuration, ref double activeUntil, ref double cooldownUntil)
        {
            if (!CanActivate(now, activeUntil, cooldownUntil)) return false;
            float dur = Mathf.Max(0.1f, cloudDuration);
            float cd = Mathf.Max(0f, cooldownDuration);
            activeUntil = now + dur;
            cooldownUntil = activeUntil + cd;
            return true;
        }
    }

    /// <summary>
    /// Geometría pura de ocultación visual de una nube de vapor.
    /// Corta la vista en ambos sentidos (dentro o a través), salvo a muy corta distancia.
    /// </summary>
    public static class SteamCloudGeometry
    {
        public static bool BlocksLineOfSight(Vector3 from, Vector3 to, in SteamCloudVolume cloud)
        {
            if (cloud.Radius <= 0f) return false;
            Vector3 segment = to - from;
            float sqrLen = segment.sqrMagnitude;
            float clear = cloud.ClearSightDistance;
            if (sqrLen <= clear * clear) return false;

            float t = Mathf.Clamp01(Vector3.Dot(cloud.Center - from, segment) / sqrLen);
            Vector3 closest = from + segment * t;
            float sqrDist = (cloud.Center - closest).sqrMagnitude;
            return sqrDist <= cloud.Radius * cloud.Radius;
        }

        /// <summary>Un cuerpo de pie en <paramref name="feet"/> toca la nube (en horizontal, y en su misma planta).</summary>
        public static bool Inside(Vector3 feet, in SteamCloudVolume cloud, float share)
        {
            Vector3 d = feet - cloud.Center;
            float r = cloud.Radius * share;
            return d.y > -2.2f && d.y < 1.2f && d.x * d.x + d.z * d.z <= r * r;
        }

        public static bool BlocksAny(Vector3 from, Vector3 to, IReadOnlyList<SteamCloudVolume> clouds)
        {
            if (clouds == null) return false;
            for (int i = 0; i < clouds.Count; i++)
            {
                if (BlocksLineOfSight(from, to, clouds[i])) return true;
            }
            return false;
        }

        /// <summary>
        /// Densidad del velo visual para un jugador (0 fuera de la nube, hasta PlayerVeilMaxAlpha en el centro).
        /// </summary>
        public static float PlayerObscuration(Vector3 eyePosition, in SteamCloudVolume cloud)
        {
            if (cloud.Radius <= 0f || cloud.PlayerVeilMaxAlpha <= 0f) return 0f;
            float dist = Vector3.Distance(eyePosition, cloud.Center);
            if (dist >= cloud.Radius) return 0f;
            float t = 1f - dist / cloud.Radius;
            // Sube suave desde el borde y se estabiliza sin llegar a tapar del todo la pantalla.
            float shaped = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t * 1.35f));
            return shaped * cloud.PlayerVeilMaxAlpha;
        }
    }
}
