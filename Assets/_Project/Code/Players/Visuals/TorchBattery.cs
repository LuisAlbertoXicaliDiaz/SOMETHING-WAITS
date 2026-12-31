using System.Collections;
using UnityEngine;

namespace SomethingWaits.Players
{
    /// <summary>
    /// La pila dentro de la linterna: la tapa con bisagra, la gastada que cae y la nueva que entra (usuario, 2026-12-31: «la pila parece flotar o teletransportarse»).
    /// La nueva solo puede estar en dos sitios: en la mano que la trae o dentro del tubo. Solo se dibuja; la carga la lleva PlayerFlashlight.
    /// Los tiempos son los del gesto «Bateria» de mover.py: si cambia uno, cambiar los dos.
    /// </summary>
    public sealed class TorchBattery : MonoBehaviour
    {
        [SerializeField] private Transform lid;
        [Tooltip("La pila, con la base en su origen y el polo positivo hacia su +Y.")]
        [SerializeField] private Transform cell;
        [SerializeField] private Renderer charge;

        /// <summary>Largo de la pila (m) y dónde queda su centro dentro del mango y al asomar por la boca, a lo largo de la linterna.</summary>
        public const float Length = 0.082f, Inside = -0.072f, AtMouth = -0.160f;
        /// <summary>Segundos del cambio: se abre, resbala la gastada, cae, la nueva sale del bolsillo, entra y se cierra.</summary>
        public const float Opens = 0.46f, Slides = 0.56f, Falls = 0.70f, Taken = 1.12f, Enters = 1.80f, Seated = 2.06f, Closes = 2.20f;
        private const float OpenAngle = 130f;

        private Pose seen, outside;
        private bool dropped;

        /// <summary>Segundos desde que empezó el cambio; 0 si no hay ninguno.</summary>
        public float Clock { get; private set; }
        /// <summary>La nueva va ahora en la mano, o a medio entrar.</summary>
        public bool Carrying => Clock >= Taken && Clock < Seated;
        /// <summary>La pila que se ve, para las pruebas.</summary>
        public Transform Cell => cell;
        public bool ShowsCell => cell.gameObject.activeSelf;

        private void Awake() => Step(0f, false);

        /// <summary>Un fotograma del cambio. <paramref name="fromOutside"/>: quien mira ve la linterna donde la lleva el cuerpo.</summary>
        public void Step(float clock, bool fromOutside)
        {
            Clock = clock;
            float open = Mathf.SmoothStep(0f, 1f, (clock - Opens) / 0.16f) * (1f - Mathf.SmoothStep(0f, 1f, (clock - Closes) / 0.14f));
            lid.localRotation = Quaternion.Euler(OpenAngle * (clock > 0f ? open : 0f), 0f, 0f);
            bool old = clock >= Slides && clock < Falls, fresh = clock >= Taken && clock < Closes + 0.2f;
            if (cell.gameObject.activeSelf != (old || fresh)) cell.gameObject.SetActive(old || fresh);
            if (old || fresh) charge.enabled = fresh;
            if (clock < Slides) dropped = false; // ver Release
            // La gastada resbala sola: la boca mira hacia abajo.
            float slid = Mathf.Clamp01((clock - Slides) / (Falls - Slides));
            seen = outside = old ? Along(Mathf.Lerp(Inside, AtMouth, slid * slid)) : Along(Inside);
            Show(fromOutside);
        }

        /// <summary>Suelta la gastada, una vez, desde donde se está viendo la linterna.</summary>
        public void Release()
        {
            if (Clock < Falls || dropped) return;
            dropped = true;
            if (Clock < Taken) Drop();
        }

        /// <summary>
        /// Dónde tienen que estar las yemas de la mano del cuerpo, en el eje de la linterna: en la tapa al abrirla y cerrarla, y en la boca al meter la pila.
        /// Cada personaje tiene los brazos de un largo; esto quita los centímetros que le falten.
        /// </summary>
        public float FingersAt(out Vector3 point)
        {
            static float Ramp(float t, float a, float b) => Mathf.SmoothStep(0f, 1f, (t - a) / (b - a));
            float t = Clock, opening = Ramp(t, 0.26f, 0.44f) * (1f - Ramp(t, 0.50f, 0.64f)), closing = Ramp(t, 2.12f, 2.30f) * (1f - Ramp(t, 2.42f, 2.62f));
            float entering = Ramp(t, 1.42f, 1.74f) * (1f - Ramp(t, 2.04f, 2.20f));
            float total = opening + entering + closing, z = Mathf.Lerp(AtMouth, -0.135f, Ramp(t, Enters, Seated));
            point = new Vector3(0f, 0f, total > 0f ? (opening * -0.145f + entering * z + closing * -0.150f) / total : AtMouth);
            return Mathf.Clamp01(total);
        }

        /// <summary>La pila centrada en el eje de la linterna, con el polo hacia el cristal.</summary>
        private static Pose Along(float z) => new(new Vector3(0f, 0f, z - Length * 0.5f), Quaternion.FromToRotation(Vector3.up, Vector3.forward));

        /// <summary>
        /// La mano la lleva así (en los ejes de la linterna: centro y eje). Al llegar a la boca se endereza y, desde <see cref="Enters"/>, resbala por el tubo.
        /// </summary>
        public void Carry(Vector3 center, Vector3 axis, bool body)
        {
            if (!Carrying) return;
            float lined = Mathf.SmoothStep(0f, 1f, (Clock - (Enters - 0.24f)) / 0.22f), goes = Mathf.SmoothStep(0f, 1f, (Clock - Enters) / (Seated - Enters));
            var on = new Vector3(0f, 0f, Mathf.Min(center.z, AtMouth));
            center = Vector3.Lerp(Vector3.Lerp(center, on, lined), new Vector3(0f, 0f, Inside), goes);
            Quaternion turn = Quaternion.Slerp(Quaternion.FromToRotation(Vector3.up, axis), Quaternion.FromToRotation(Vector3.up, Vector3.forward), lined);
            var pose = new Pose(center - turn * Vector3.up * (Length * 0.5f), turn);
            if (body) outside = pose;
            else
            {
                seen = pose;
                Show(false);
            }
        }

        /// <summary>La mano propia y la del cuerpo la llevan en sitios distintos: el espejo y la vista propia comparten la misma pila.</summary>
        public void Show(bool fromOutside)
        {
            Pose p = fromOutside ? outside : seen;
            cell.SetLocalPositionAndRotation(p.position, p.rotation);
        }

        /// <summary>La gastada cae de verdad, rebota, rueda un poco y se queda en el suelo hasta que nadie la mira.</summary>
        private void Drop()
        {
            var old = Instantiate(cell.gameObject, cell.position, cell.rotation).transform;
            old.name = "PilaGastada";
            old.gameObject.SetActive(true); // la de la linterna ya se ha apagado
            old.localScale = cell.lossyScale;
            foreach (var r in old.GetComponentsInChildren<Renderer>()) if (r.name == charge.name) r.enabled = false;
            old.gameObject.AddComponent<SpentCell>().Fall(transform.forward * -0.35f, transform.root);
        }
    }

    /// <summary>Una pila gastada en el suelo. Es un dibujo: no se coge, no choca con nadie y no viaja por la red.</summary>
    public sealed class SpentCell : MonoBehaviour
    {
        private const float Radius = 0.013f, Stays = 25f;

        public void Fall(Vector3 speed, Transform owner) => StartCoroutine(Falling(speed, owner));

        private IEnumerator Falling(Vector3 speed, Transform owner)
        {
            // El centro manda: la base de la pila es su origen.
            Vector3 half = Vector3.up * (TorchBattery.Length * 0.5f), at = transform.TransformPoint(half);
            float floor = Floor(at, owner);
            Vector3 axis = transform.up, lying = Vector3.ProjectOnPlane(axis, Vector3.up);
            lying = (lying.sqrMagnitude < 0.01f ? transform.forward : lying).normalized;
            Vector3 tip = Vector3.Cross(axis, lying).normalized * 260f; // grados por segundo
            int bounces = 0;
            while (bounces < 3)
            {
                yield return null;
                float dt = Mathf.Min(Time.deltaTime, 1f / 30f);
                speed += Physics.gravity * dt;
                at += speed * dt;
                transform.rotation = Quaternion.AngleAxis(tip.magnitude * dt, tip) * transform.rotation;
                float reach = Mathf.Lerp(Radius, TorchBattery.Length * 0.5f, Mathf.Abs(transform.up.y));
                if (at.y < floor + reach && speed.y < 0f)
                {
                    at.y = floor + reach;
                    speed = new Vector3(speed.x * 0.6f, -speed.y * 0.28f, speed.z * 0.6f);
                    tip *= 0.45f;
                    bounces++;
                }
                transform.position = at - transform.rotation * half;
            }
            // Se tumba y rueda hasta parar.
            axis = transform.up;
            lying = Vector3.ProjectOnPlane(axis, Vector3.up);
            lying = (lying.sqrMagnitude < 0.01f ? transform.forward : lying).normalized;
            Quaternion from = transform.rotation, to = Quaternion.FromToRotation(axis, lying) * from;
            Vector3 roll = Vector3.Cross(Vector3.up, lying) * 0.10f;
            float high = at.y;
            for (float t = 0f; t < 0.7f; t += Time.deltaTime)
            {
                float down = Mathf.Clamp01(t / 0.16f);
                at += roll * ((1f - t / 0.7f) * Time.deltaTime);
                at.y = Mathf.Lerp(high, floor + Radius, down * down);
                transform.rotation = Quaternion.Slerp(from, to, down * down);
                transform.position = at - transform.rotation * half;
                yield return null;
            }
            yield return new WaitForSeconds(Stays);
            var seen = GetComponentInChildren<Renderer>();
            while (seen != null && seen.isVisible) yield return new WaitForSeconds(1f);
            Destroy(gameObject);
        }

        /// <summary>El suelo que tiene debajo, sin contar a quien la suelta ni a sus compañeros.</summary>
        private static float Floor(Vector3 from, Transform owner)
        {
            float best = owner.position.y;
            float near = float.MaxValue;
            foreach (var hit in Physics.RaycastAll(from, Vector3.down, 6f, ~0, QueryTriggerInteraction.Ignore))
            {
                if (hit.distance >= near || hit.transform.GetComponentInParent<HandRig>() != null) continue;
                near = hit.distance;
                best = hit.point.y;
            }
            return best;
        }
    }
}
