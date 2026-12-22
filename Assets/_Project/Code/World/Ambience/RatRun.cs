using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace SomethingWaits.World
{
    /// <summary>
    /// Recorrido de la rata: sale de donde no se la ve, pasa por delante y solo se retira cuando vuelve a estar oculta.
    /// Va por el suelo transitable y se apoya en él en cada fotograma. Local de cada equipo, sin red.
    /// </summary>
    public sealed class RatRun
    {
        private const int Solid = ~((1 << 1) | (1 << 2));
        private const float FarAway = 16f, Step = 0.4f, HalfLength = 0.16f;
        private readonly List<Vector3> path = new();
        private NavMeshPath nav; // Unity no deja crearlo en el constructor
        private float length, along, speed, topSpeed, unseenFor, travelled, waitUntil, pauseAt;
        private Vector3 up = Vector3.up;
        private bool shown;

        public bool Running { get; private set; }
        /// <summary>La cámara la tiene a la vista ahora mismo.</summary>
        public bool Seen { get; private set; }
        public Vector3 Position { get; private set; }
        public Quaternion Rotation { get; private set; }

        public bool TryStart(Camera view, float baseSpeed)
        {
            if (Running || view == null) return false;
            // Los ojos asoman por encima del propio cuerpo: desde más abajo el rayo no choca con la cabeza.
            if (!Physics.Raycast(view.transform.position + Vector3.down * 0.3f, Vector3.down, out var feet, 3f, Solid, QueryTriggerInteraction.Ignore)) return false;
            for (int k = 0; k < 100; k++)
            {
                if (!Around(feet.point, 1.3f, 8f, 0.6f, out var from) || SeenBody(view, from)) continue;
                if (!Around(feet.point, 3f, 18f, 1.2f, out var to) || SeenBody(view, to)) continue;
                if (!Plan(from, to, 26f) || !CrossesTheView(view)) continue;
                travelled = unseenFor = speed = waitUntil = 0f;
                topSpeed = baseSpeed * Random.Range(0.9f, 1.15f);
                pauseAt = Random.value < 0.4f ? length * Random.Range(0.35f, 0.65f) : float.PositiveInfinity;
                up = Vector3.up;
                Position = Floor(from, out _);
                Rotation = Quaternion.LookRotation(Flat(At(0.25f) - path[0]));
                Running = true;
                Seen = shown = false;
                return true;
            }
            return false;
        }

        public void Stop() => Running = false;

        /// <summary>Avanza y devuelve los metros recorridos. Termina sola cuando ya nadie la ve.</summary>
        public float Tick(Camera view, float dt)
        {
            if (!Running || dt <= 0f) return 0f;
            Seen = view != null && SeenBody(view, Position);
            shown |= Seen;
            unseenFor = Seen ? 0f : unseenFor + dt;
            bool arrived = along >= length - 0.01f;
            if (!Seen && (arrived || (shown && travelled > 2.5f && unseenFor > 0.7f)))
            {
                Running = false;
                return 0f;
            }
            if (along >= pauseAt)
            {
                pauseAt = float.PositiveInfinity;
                waitUntil = Time.time + Random.Range(0.35f, 0.8f); // se para a olfatear
            }
            bool blocked = !arrived && Blocked(At(along), At(along + 0.3f)); // una puerta que se cierra, alguien en medio
            if ((arrived || blocked) && Time.time >= waitUntil && !Escape(view)) waitUntil = Time.time + 0.3f;
            bool still = Time.time < waitUntil || along >= length - 0.01f;
            speed = still ? 0f : Mathf.MoveTowards(speed, topSpeed, dt * 14f);

            float before = along;
            along = Mathf.Min(length, along + speed * dt);
            Vector3 heading = Flat(At(along + 0.22f) - At(along - 0.05f));
            Vector3 target = Floor(At(along), out var normal);
            Vector3 p = target;
            p.y = Mathf.MoveTowards(Position.y, target.y, dt * 2.5f); // escalón pequeño: sube, no salta
            Position = p;
            up = Vector3.Slerp(up, normal, dt * 12f);
            if (!still)
            {
                Vector3 forward = Vector3.ProjectOnPlane(heading, up);
                if (forward.sqrMagnitude > 1e-4f) Rotation = Quaternion.RotateTowards(Rotation, Quaternion.LookRotation(forward, up), dt * 620f);
            }
            travelled += along - before;
            return along - before;
        }

        /// <summary>Acorralada a la vista: busca otro sitio donde esconderse.</summary>
        private bool Escape(Camera view)
        {
            if (view == null) return false;
            for (int k = 0; k < 14; k++)
                if (Around(Position, 2f, 13f, 1.2f, out var to) && !SeenBody(view, to) && Plan(Position, to, 24f)) return true;
            return false;
        }

        private static bool Around(Vector3 center, float min, float max, float maxRise, out Vector3 point)
        {
            float a = Random.value * Mathf.PI * 2f, r = Random.Range(min, max);
            point = center + new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r);
            if (!NavMesh.SamplePosition(point, out var hit, 1f, NavMesh.AllAreas) || Mathf.Abs(hit.position.y - center.y) > maxRise) return false;
            point = hit.position;
            return true;
        }

        private bool Plan(Vector3 from, Vector3 to, float max)
        {
            nav ??= new NavMeshPath();
            if (!NavMesh.SamplePosition(from, out var start, 0.6f, NavMesh.AllAreas) ||
                !NavMesh.CalculatePath(start.position, to, NavMesh.AllAreas, nav) || nav.status != NavMeshPathStatus.PathComplete) return false;
            var corners = nav.corners;
            float total = 0f;
            for (int i = 1; i < corners.Length; i++) total += Vector3.Distance(corners[i - 1], corners[i]);
            if (corners.Length < 2 || total < 1.5f || total > max) return false;
            // Por debajo de una puerta cerrada sí cabe; a través de cualquier otra cosa, no.
            for (int i = 1; i < corners.Length; i++)
            {
                int n = Mathf.CeilToInt(Vector3.Distance(corners[i - 1], corners[i]) / 1f);
                for (int k = 0; k < n; k++)
                    if (Blocked(Vector3.Lerp(corners[i - 1], corners[i], k / (float)n), Vector3.Lerp(corners[i - 1], corners[i], (k + 1f) / n))) return false;
            }
            path.Clear();
            path.AddRange(corners);
            path[0] = new Vector3(from.x, start.position.y, from.z); // sin salto al cambiar de rumbo
            length = total - Vector3.Distance(corners[0], corners[1]) + Vector3.Distance(path[0], corners[1]);
            along = 0f;
            return true;
        }

        private static bool Blocked(Vector3 a, Vector3 b) =>
            Physics.Linecast(a + Vector3.up * 0.16f, b + Vector3.up * 0.16f, out var hit, Solid, QueryTriggerInteraction.Ignore)
            && hit.collider.GetComponentInParent<NetworkDoor>() == null;

        /// <summary>Pasa un buen trecho a la vista y parte de él por el centro, donde alumbra la linterna.</summary>
        private bool CrossesTheView(Camera view)
        {
            float seen = 0f, centred = 0f;
            for (float s = 0f; s < length; s += Step)
            {
                Vector3 p = At(s);
                if (Vector3.Distance(p, view.transform.position) > 7.5f || !SeenPoint(view, p, 0f)) continue;
                seen += Step;
                if (SeenPoint(view, p, -0.32f, -0.3f)) centred += Step;
            }
            return seen >= 1.5f && centred >= 0.7f;
        }

        private Vector3 At(float s)
        {
            s = Mathf.Clamp(s, 0f, length);
            for (int i = 1; i < path.Count; i++)
            {
                float d = Vector3.Distance(path[i - 1], path[i]);
                if (s <= d) return d < 1e-4f ? path[i] : Vector3.Lerp(path[i - 1], path[i], s / d);
                s -= d;
            }
            return path[^1];
        }

        /// <summary>Suelo real bajo el punto; la malla de navegación va unos centímetros por encima o por debajo.</summary>
        private static Vector3 Floor(Vector3 p, out Vector3 normal)
        {
            normal = Vector3.up;
            if (!Physics.Raycast(p + Vector3.up * 0.3f, Vector3.down, out var hit, 0.7f, Solid, QueryTriggerInteraction.Ignore)) return p;
            if (hit.normal.y > 0.6f) normal = hit.normal;
            return new Vector3(p.x, hit.point.y, p.z);
        }

        /// <summary>Con margen: cuenta el hocico y la cola, y lo que asoma por el borde de la pantalla.</summary>
        private static bool SeenBody(Camera view, Vector3 p)
        {
            Vector3 side = view.transform.right * HalfLength * 2f;
            return SeenPoint(view, p, 0.06f) || SeenPoint(view, p + side, 0.06f) || SeenPoint(view, p - side, 0.06f);
        }

        private static bool SeenPoint(Camera view, Vector3 p, float margin) => SeenPoint(view, p, margin, margin);

        private static bool SeenPoint(Camera view, Vector3 p, float marginX, float marginY)
        {
            Vector3 eye = view.transform.position;
            p.y += 0.07f;
            if ((p - eye).sqrMagnitude > FarAway * FarAway) return false;
            Vector3 v = view.WorldToViewportPoint(p);
            if (v.z < 0f || v.x < -marginX || v.x > 1f + marginX || v.y < -marginY || v.y > 1f + marginY) return false;
            return !Physics.Linecast(Vector3.MoveTowards(eye, p, 0.4f), p, Solid, QueryTriggerInteraction.Ignore);
        }

        private static Vector3 Flat(Vector3 v)
        {
            v.y = 0f;
            return v.sqrMagnitude < 1e-6f ? Vector3.forward : v.normalized;
        }
    }
}
