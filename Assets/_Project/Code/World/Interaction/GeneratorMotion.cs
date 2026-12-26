using UnityEngine;

namespace SomethingWaits.World
{
    /// <summary>
    /// Lo que se ve y se oye de un generador al arrancar: la palanca baja, el ventilador coge vueltas, la máquina tiembla y echa humo.
    /// Recién arrancado suena más; luego se asienta. Solo presentación, en cada equipo, a partir del estado de <see cref="NetworkGenerator"/>.
    /// </summary>
    [RequireComponent(typeof(NetworkGenerator))]
    public sealed class GeneratorMotion : MonoBehaviour
    {
        [SerializeField] private Transform body, fan, lever;
        [SerializeField] private ParticleSystem smoke;
        [SerializeField] private AudioSource hum;
        [SerializeField] private float fanDegreesPerSecond = 1500f;
        [SerializeField] private float leverAngle = 62f;
        [SerializeField, Min(0f)] private float shake = 0.0035f;
        [SerializeField, Range(0f, 1f)] private float settledVolume = 0.5f;

        private NetworkGenerator generator;
        private Quaternion fanRest, leverRest;
        private Vector3 bodyRest;
        private float speed, thrown, turned, fullVolume;
        private float smokeRate;

        private void Awake()
        {
            generator = GetComponent<NetworkGenerator>();
            fanRest = fan.localRotation;
            leverRest = lever.localRotation;
            bodyRest = body.localPosition;
            if (hum != null) fullVolume = hum.volume;
            if (smoke == null) return;
            smokeRate = smoke.emission.rateOverTimeMultiplier;
            SetSmoke(0f);
        }

        private void Update()
        {
            var state = generator.State;
            bool on = generator.IsCandidateActive && state != GeneratorState.Off, loud = generator.IsLoud;
            float goal = !on ? 0f : state == GeneratorState.Starting ? 0.35f : 1f, dt = Time.deltaTime;
            thrown = Mathf.MoveTowards(thrown, on ? 1f : 0f, dt * 4f);
            speed = Mathf.MoveTowards(speed, goal, dt * (on ? 0.45f : 0.3f));
            lever.localRotation = leverRest * Quaternion.Euler(-leverAngle * Mathf.SmoothStep(0f, 1f, thrown), 0f, 0f);
            if (hum != null) hum.volume = Mathf.MoveTowards(hum.volume, fullVolume * (loud ? 1f : settledVolume), dt * 0.12f);
            SetSmoke(on ? loud ? 1f : 0.45f : 0f);
            if (speed <= 0.001f)
            {
                body.localPosition = bodyRest;
                return;
            }
            turned = Mathf.Repeat(turned + fanDegreesPerSecond * speed * dt, 360f);
            fan.localRotation = fanRest * Quaternion.Euler(turned, 0f, 0f);
            float k = shake * speed * (state == GeneratorState.Starting ? 2.2f : 1f) * AccessibilityPreferences.MotionScale, t = Time.time;
            body.localPosition = bodyRest + new Vector3(Mathf.Sin(t * 71f) * k * 0.5f, Mathf.Abs(Mathf.Sin(t * 53f)) * k, Mathf.Sin(t * 61f + 1f) * k);
        }

        private void SetSmoke(float k)
        {
            if (smoke == null) return;
            var emission = smoke.emission;
            emission.rateOverTimeMultiplier = smokeRate * k;
        }
    }
}
