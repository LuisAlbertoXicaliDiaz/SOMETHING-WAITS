using SomethingWaits.World;
using UnityEngine;

namespace SomethingWaits.Inventory
{
    /// <summary>
    /// Las piezas de la escopeta que se mueven (ArtSource/Props/Mano/escopeta.py): los cañones giran en su bisagra, la palanca abre y los cartuchos salen y entran.
    /// Solo dibuja lo que le dicen; suelta en el suelo está cerrada y quieta.
    /// </summary>
    public sealed class ShotgunModel : MonoBehaviour
    {
        [SerializeField] private Transform body, barrels, lever;
        [Tooltip("Cartuchos dentro de los cañones: abajo y arriba.")]
        [SerializeField] private Transform[] shells;

        private const float OpenAngle = 44f, LeverAngle = 30f;
        private readonly Vector3[] seats = new Vector3[2];
        private bool ejected;

        public Transform Body => body;
        /// <summary>Hacia dónde apuntan los cañones ahora.</summary>
        public Vector3 Way => barrels.forward;
        public Vector3 Muzzle(int barrel) => barrels.TransformPoint(new Vector3(0f, barrel == 0 ? 0.016f : 0.041f, 0.40f));
        /// <summary>Entrada de las recámaras, entre los dos cañones.</summary>
        public Vector3 Chamber => barrels.TransformPoint(new Vector3(0f, 0.0285f, -0.058f));
        /// <summary>Debajo del guardamanos, donde apoya la otra mano.</summary>
        public Vector3 Fore => barrels.TransformPoint(new Vector3(0f, 0.004f, 0.055f));
        /// <summary>El centro del guardamanos, donde cierra la mano en la vista propia (Agarre «Escopeta_Apoyo»).</summary>
        public static readonly Vector3 ForeCentre = new Vector3(0f, 0.0055f, 0.055f);
        public Transform Barrels => barrels;
        /// <summary>Cuánto está abierta, de 0 a 1 (pruebas).</summary>
        public float Opened { get; private set; }

        private void Awake()
        {
            for (int i = 0; i < 2; i++) seats[i] = shells[i].localPosition;
            Show(-1f, 9f);
        }

        /// <param name="clock">Segundos de recarga (<see cref="ShotgunReload"/>), o negativo.</param>
        public void Show(float clock, float sinceShot)
        {
            Opened = ShotgunReload.Opened(clock);
            barrels.localRotation = Quaternion.Euler(OpenAngle * Opened, 0f, 0f);
            float push = clock < 0f ? 0f : ShotgunReload.Ease(clock, ShotgunReload.Opens - 0.14f, ShotgunReload.Opens) * (1f - ShotgunReload.Ease(clock, ShotgunReload.Closed, ShotgunReload.Closed + 0.06f));
            lever.localRotation = Quaternion.Euler(0f, LeverAngle * push, 0f);

            // Las gastadas saltan al acabar de abrir; las nuevas resbalan desde la mano.
            bool open = Opened > 0.02f, fresh = clock >= ShotgunReload.AtChamber - 0.02f, spent = open && clock < ShotgunReload.Ejects;
            for (int i = 0; i < 2; i++)
            {
                if (shells[i].gameObject.activeSelf != (open && (spent || fresh))) shells[i].gameObject.SetActive(open && (spent || fresh));
                float back = fresh ? 1f - ShotgunReload.Ease(clock, ShotgunReload.AtChamber, ShotgunReload.Seated) : 0f;
                shells[i].localPosition = seats[i] - Vector3.forward * (0.055f * back);
            }
            if (clock < ShotgunReload.Ejects) ejected = false;
            else if (!ejected && clock < ShotgunReload.AtChamber)
            {
                ejected = true;
                for (int i = 0; i < 2; i++) Eject(i);
            }
        }

        private void Eject(int i)
        {
            var old = Instantiate(shells[i].gameObject, shells[i].position, shells[i].rotation);
            old.name = "VainaGastada";
            old.transform.localScale = shells[i].lossyScale;
            old.SetActive(true);
            Vector3 speed = -barrels.forward * Random.Range(1.5f, 1.9f) + transform.root.right * Random.Range(0.35f, 0.8f) + Vector3.up * Random.Range(0.5f, 0.9f);
            old.AddComponent<SpentShell>().Fly(speed, transform.root);
        }
    }

    /// <summary>Vaina gastada: salta, rebota, rueda y se queda un rato. Es un dibujo: no choca con nadie ni viaja por la red.</summary>
    public sealed class SpentShell : MonoBehaviour
    {
        private const float Radius = 0.011f, Stays = 25f;
        private Vector3 speed, spin;
        private float floor, age;
        private int bounces;

        public void Fly(Vector3 from, Transform owner)
        {
            speed = from;
            spin = Random.onUnitSphere * 900f;
            floor = owner.position.y;
            float near = float.MaxValue;
            foreach (var hit in Physics.RaycastAll(transform.position, Vector3.down, 6f, ~0, QueryTriggerInteraction.Ignore))
            {
                if (hit.distance >= near || hit.transform.IsChildOf(owner) || hit.collider is CharacterController) continue;
                near = hit.distance;
                floor = hit.point.y;
            }
            Destroy(gameObject, Stays);
        }

        private void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 1f / 30f);
            age += dt;
            if (bounces >= 4) return;
            speed += Physics.gravity * dt;
            Vector3 step = speed * dt;
            // Contra una pared, cae a plomo.
            if (Physics.Raycast(transform.position, step.normalized, step.magnitude + Radius, ~0, QueryTriggerInteraction.Ignore) && age > 0.08f) { speed.x = speed.z = 0f; step = Vector3.up * (speed.y * dt); }
            transform.position += step;
            transform.rotation = Quaternion.AngleAxis(spin.magnitude * dt, spin) * transform.rotation;
            if (transform.position.y > floor + Radius || speed.y > 0f) return;
            transform.position = new Vector3(transform.position.x, floor + Radius, transform.position.z);
            if (bounces == 0 && SoundFiles.Get("escopeta_vaina") is { } clip) AudioSource.PlayClipAtPoint(clip, transform.position, 0.55f);
            bounces++;
            speed = new Vector3(speed.x * 0.55f, -speed.y * 0.32f, speed.z * 0.55f);
            spin *= 0.45f;
            if (bounces < 4) return;
            Vector3 lying = Vector3.ProjectOnPlane(transform.up, Vector3.up);
            transform.rotation = Quaternion.FromToRotation(transform.up, lying.sqrMagnitude > 0.01f ? lying.normalized : Vector3.forward) * transform.rotation;
        }
    }

    /// <summary>Polvo donde pega cada perdigón. Cada equipo lo calcula con el mismo dibujo de disparo: no hace falta enviarlo.</summary>
    internal static class ShotgunDust
    {
        public delegate bool Hit(Vector3 origin, Vector3 way, float range, out RaycastHit hit);
        private static ParticleSystem dust;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset() => dust = null;

        public static void Burst(Vector3 origin, Vector3 direction, ShotgunSettings s, Hit first)
        {
            if (dust == null) dust = HeldItemVisuals.BuildDust();
            if (dust == null) return;
            for (int i = 0; i < ShotgunSettings.Pellets; i++)
            {
                if (!first(origin, ShotgunSettings.Pellet(i, direction, s.Spread), s.Range + 6f, out var hit)) continue;
                for (int k = 0; k < 3; k++)
                    dust.Emit(new ParticleSystem.EmitParams
                    {
                        position = hit.point + hit.normal * 0.02f, velocity = hit.normal * Random.Range(0.3f, 1.1f) + Random.insideUnitSphere * 0.4f,
                        startSize = Random.Range(0.05f, 0.16f), startLifetime = Random.Range(0.4f, 1.0f),
                    }, 1);
            }
        }
    }
}
