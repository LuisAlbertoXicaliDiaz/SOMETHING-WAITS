using SomethingWaits.Creatures.Core;
using UnityEngine;

namespace SomethingWaits.Creatures.Climber
{
    /// <summary>
    /// Sube el cuerpo al techo. La navegación y la red trabajan con el punto del suelo que tiene debajo; si está colgado o no
    /// se deduce del estado, que ya se replica, y la altura del techo la mide cada equipo. No se envía nada más.
    /// Al pasar una puerta baja por la pared, cruza bajo el dintel y vuelve a subir.
    /// </summary>
    [DefaultExecutionOrder(90)] // antes que el animador
    public sealed class ClimberBody : MonoBehaviour
    {
        private const float Reach = 5f, Skin = 0.02f;

        [SerializeField] private CreatureAgent agent;
        [Tooltip("Modelo, colisión y sentidos: lo que sube.")]
        [SerializeField] private Transform lift;

        private float height = 3f, side, sideFlat, pitch;
        private Vector3 last;
        private bool fell;

        /// <summary>0 en el suelo, 1 colgado.</summary>
        public float Hanging { get; private set; }
        /// <summary>Altura del cuerpo sobre el suelo.</summary>
        public float Height => lift.localPosition.y;
        public Transform Lift => lift;
        /// <summary>Capturas y pruebas: estado sin criatura en red.</summary>
        public CreatureState? Shown { get; set; }
        public bool Falling => fell;

        private CreatureState State => Shown ?? agent.State;

        private void Awake()
        {
            last = transform.position;
            agent.Acted += OnActed;
        }

        private void OnDestroy() => agent.Acted -= OnActed;

        /// <summary>Público para capturas.</summary>
        public void OnActed(CreatureAction action)
        {
            if (action == CreatureAction.Leap) fell = true;
        }

        private static bool Hangs(CreatureState state) => state is not (CreatureState.Recover or CreatureState.Chase or CreatureState.Attack or CreatureState.Feed);
        private bool CanHang(CreatureState state) => Hangs(state) && (agent == null || !agent.IsCrawling);

        /// <summary>Colocación inmediata (al aparecer, al salir de un conducto, capturas).</summary>
        public void Snap()
        {
            float above = Headroom.Around(transform.position, 0.4f, Reach, transform);
            side = CanHang(State) && !float.IsInfinity(above) ? 1f : 0f;
            if (!float.IsInfinity(above)) height = above;
            last = transform.position;
            Apply();
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            Vector3 moved = transform.position - last;
            last = transform.position;
            if (moved.magnitude > 2f)
            {
                Snap();
                return;
            }
            var state = State;
            if (state != CreatureState.Pounce) fell = false;
            Vector3 flat = new(moved.x, 0f, moved.z);
            float speed = flat.magnitude / dt;
            // Mira un poco por delante: tiene que haber bajado antes de llegar al dintel.
            float above = Mathf.Min(Headroom.Around(transform.position, 0.45f, Reach, transform), speed > 0.2f ? Headroom.Above(transform.position + flat.normalized * 0.85f, Reach, transform) : float.PositiveInfinity);
            bool hang = CanHang(state) && !fell && !float.IsInfinity(above);
            side = Mathf.MoveTowards(side, hang ? 1f : 0f, dt / (hang ? 0.65f : 0.34f));
            float before = height;
            if (!float.IsInfinity(above)) height = Mathf.MoveTowards(height, above, dt * (above < height ? 1.6f + speed * 1.6f : 1.2f + speed * 0.9f));
            float slope = side > 0.9f && speed > 0.2f ? Mathf.Atan2(height - before, flat.magnitude) * Mathf.Rad2Deg : 0f;
            if (side > 0.5f && !agent.IsInDuct) World.Dread.Cover(lift.position);
            pitch = Mathf.Lerp(pitch, Mathf.Clamp(slope, -65f, 65f), 1f - Mathf.Exp(-9f * dt));
            Apply();
        }

        private void Apply()
        {
            // Al caer acelera; al subir, salta y se agarra.
            Hanging = fell || !CanHang(State) ? 1f - (1f - side) * (1f - side) : Mathf.SmoothStep(0f, 1f, side);
            lift.localPosition = new Vector3(0f, Mathf.Max(0f, height - Skin) * Hanging, 0f);
            lift.localRotation = Quaternion.Euler(-pitch * Hanging, 0f, 180f * Mathf.SmoothStep(0f, 1f, side));
        }
    }
}
