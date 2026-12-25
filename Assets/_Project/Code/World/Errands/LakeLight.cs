using UnityEngine;

namespace SomethingWaits.World
{
    /// <summary>
    /// La luz del lago: da vueltas despacio bajo el agua y se hunde si alguien se acerca a mirarla. Solo presentación;
    /// cada equipo ve la suya con el mismo reloj.
    /// </summary>
    public sealed class LakeLight : MonoBehaviour
    {
        [SerializeField] private Light glow;
        [SerializeField] private Transform body;
        [SerializeField] private Vector2 radii = new(6f, 5f);
        [SerializeField, Min(5f)] private float lap = 70f;
        [SerializeField, Min(0f)] private float shyDistance = 9f;

        private float intensity, depth;
        private Vector3 size;

        private void Awake()
        {
            if (glow != null) intensity = glow.intensity;
            if (body != null) size = body.localScale;
        }

        private void Update()
        {
            float a = Time.time / lap * Mathf.PI * 2f, wander = Mathf.Sin(a * 2.7f) * 0.25f;
            var at = new Vector3(Mathf.Cos(a) * radii.x * (0.8f + wander), 0f, Mathf.Sin(a) * radii.y * (0.8f - wander));
            var cam = ActiveCameraCache.Get();
            Vector3 world = transform.TransformPoint(at);
            bool shy = cam != null && (cam.transform.position - world).sqrMagnitude < shyDistance * shyDistance;
            depth = Mathf.MoveTowards(depth, shy ? 1f : 0f, Time.deltaTime * (shy ? 0.8f : 0.15f));
            float pulse = (0.78f + 0.22f * Mathf.Sin(Time.time * 1.1f)) * (1f - depth);
            if (glow != null)
            {
                glow.transform.localPosition = at + Vector3.up * 0.35f;
                glow.intensity = intensity * pulse;
            }
            if (body == null) return;
            body.localPosition = at + Vector3.down * depth * 1.5f;
            if (cam != null)
            {
                Vector3 to = world - cam.transform.position;
                to.y = 0f;
                if (to.sqrMagnitude > 0.01f) body.rotation = Quaternion.LookRotation(to);
            }
            body.localScale = size * Mathf.Max(0.001f, pulse);
        }
    }
}
