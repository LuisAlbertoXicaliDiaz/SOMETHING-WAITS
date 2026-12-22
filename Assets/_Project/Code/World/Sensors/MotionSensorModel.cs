using UnityEngine;

namespace SomethingWaits.World
{
    public enum MotionSensorState : byte
    {
        Armed = 0,
        Alarm = 1,
        Cooldown = 2,
        Disabled = 3,
    }

    /// <summary>
    /// Muestra de un jugador evaluada por el host para decidir si dispara un sensor de movimiento.
    /// </summary>
    public readonly struct MotionSensorSample
    {
        public readonly bool InsideZone;
        public readonly float HorizontalSpeed;
        public readonly bool IsSneaking;
        public readonly bool IsDownedOrDead;
        public readonly bool IsHidden;

        public MotionSensorSample(bool insideZone, float horizontalSpeed, bool isSneaking, bool isDownedOrDead = false, bool isHidden = false)
        {
            InsideZone = insideZone;
            HorizontalSpeed = horizontalSpeed;
            IsSneaking = isSneaking;
            IsDownedOrDead = isDownedOrDead;
            IsHidden = isHidden;
        }
    }

    /// <summary>
    /// Lógica pura del sensor de movimiento viejo: estado, zona local, tiempos y reglas de disparo.
    /// </summary>
    public static class MotionSensorModel
    {
        public static MotionSensorState EvaluateState(bool isDisabled, double now, double alarmUntil, double cooldownUntil)
        {
            if (isDisabled) return MotionSensorState.Disabled;
            if (alarmUntil > 0d && now < alarmUntil) return MotionSensorState.Alarm;
            if (cooldownUntil > 0d && now < cooldownUntil) return MotionSensorState.Cooldown;
            return MotionSensorState.Armed;
        }

        public static bool IsInsideLocalBox(Vector3 localPoint, Vector3 center, Vector3 halfExtents)
        {
            Vector3 d = localPoint - center;
            return Mathf.Abs(d.x) <= halfExtents.x
                && Mathf.Abs(d.y) <= halfExtents.y
                && Mathf.Abs(d.z) <= halfExtents.z;
        }

        public static bool ShouldTrigger(
            in MotionSensorSample sample,
            bool isDisabled,
            double now,
            double alarmUntil,
            double cooldownUntil,
            float minTriggerSpeed)
        {
            if (EvaluateState(isDisabled, now, alarmUntil, cooldownUntil) != MotionSensorState.Armed) return false;
            if (!sample.InsideZone || sample.IsDownedOrDead || sample.IsHidden) return false;
            if (sample.IsSneaking) return false;
            return sample.HorizontalSpeed >= Mathf.Max(0.05f, minTriggerSpeed);
        }

        public static bool TryTrigger(
            in MotionSensorSample sample,
            bool isDisabled,
            double now,
            float minTriggerSpeed,
            float alarmDuration,
            float cooldownDuration,
            ref double alarmUntil,
            ref double cooldownUntil)
        {
            if (!ShouldTrigger(in sample, isDisabled, now, alarmUntil, cooldownUntil, minTriggerSpeed)) return false;
            float dur = Mathf.Max(0.2f, alarmDuration);
            float cd = Mathf.Max(0f, cooldownDuration);
            alarmUntil = now + dur;
            cooldownUntil = alarmUntil + cd;
            return true;
        }

        /// <summary>
        /// Calcula la velocidad horizontal observada en el host a partir de dos posiciones consecutivas.
        /// Descarta teletransportes que superen <paramref name="maxPlausibleSpeed"/>.
        /// </summary>
        public static float ComputeHorizontalSpeed(Vector3 previous, Vector3 current, float dt, float maxPlausibleSpeed)
        {
            if (dt <= 0f) return 0f;
            Vector3 delta = current - previous;
            delta.y = 0f;
            float speed = delta.magnitude / dt;
            return speed > maxPlausibleSpeed ? 0f : speed;
        }
    }
}
