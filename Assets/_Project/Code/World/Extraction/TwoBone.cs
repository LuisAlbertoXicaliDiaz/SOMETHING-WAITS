using UnityEngine;

namespace SomethingWaits.World
{
    /// <summary>Cinemática inversa de dos tramos en el mundo, partiendo de la postura que ya tengan los huesos.</summary>
    public static class TwoBone
    {
        public static void Solve(Transform upper, Transform lower, Transform tip, Vector3 target, Vector3 pole, float weight = 1f)
        {
            if (upper == null || lower == null || tip == null || weight <= 0.001f) return;
            if (weight < 1f) target = Vector3.Lerp(tip.position, target, weight);
            Vector3 origin = upper.position, to = target - origin;
            float a = Vector3.Distance(origin, lower.position), b = Vector3.Distance(lower.position, tip.position);
            float d = Mathf.Clamp(to.magnitude, Mathf.Abs(a - b) + 0.01f, (a + b) * 0.995f);
            Vector3 dir = to.sqrMagnitude > 1e-6f ? to.normalized : Vector3.down, bend = Vector3.ProjectOnPlane(pole, dir).normalized;
            float cos = Mathf.Clamp((a * a + d * d - b * b) / (2f * a * d), -1f, 1f);
            Vector3 mid = origin + dir * (a * cos) + bend * (a * Mathf.Sqrt(1f - cos * cos));
            upper.rotation = Quaternion.FromToRotation(lower.position - origin, mid - origin) * upper.rotation;
            lower.rotation = Quaternion.FromToRotation(tip.position - lower.position, origin + dir * d - lower.position) * lower.rotation;
        }
    }
}
