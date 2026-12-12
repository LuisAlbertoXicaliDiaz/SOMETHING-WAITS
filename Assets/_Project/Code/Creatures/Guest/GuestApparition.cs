using System.Collections.Generic;
using SomethingWaits.World;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.AI;

namespace SomethingWaits.Creatures.Guest
{
    /// <summary>
    /// El Huésped: lo que los pacientes llamaban «mi amigo». Solo lo ve quien lo ve: cada equipo decide el suyo, no se
    /// replica y no hace daño ni ruido en el juego. No caza (D-06: una sola criatura activa) ni sabe nada de la partida.
    /// Se planta donde nadie mira, ladea la cabeza, se acerca cuando apartas la vista y desaparece si te aproximas.
    /// </summary>
    public sealed class GuestApparition : MonoBehaviour
    {
        [SerializeField] private GuestAnimator guest;
        [SerializeField] private AudioSource voice;
        [SerializeField] private GuestPost[] posts;

        [Header("Ritmo (provisional)")]
        [SerializeField, Min(0f)] private float firstDelay = 75f;
        [SerializeField] private Vector2 pause = new Vector2(40f, 95f);
        [SerializeField] private Vector2 distance = new Vector2(6.5f, 19f);
        [Tooltip("Más cerca que esto, desaparece.")]
        [SerializeField, Min(0f)] private float shyDistance = 3.8f;
        [SerializeField] private Vector2 stareSeconds = new Vector2(1.8f, 4.5f);

        private static readonly RaycastHit[] Hits = new RaycastHit[24];
        private readonly List<GuestPost> candidates = new();
        private GuestPost post;
        private Transform body;
        private Camera view;
        private float next, stare, seenFor, unseenFor, aliveFor, leaving = -1f;
        private int approaches;
        private bool wasSeen;

        /// <summary>Las pruebas de otros sistemas lo desactivan.</summary>
        public static bool Enabled { get; set; } = true;
        public bool IsShowing => body.gameObject.activeSelf;
        public GuestAnimator Guest => guest;
        public IReadOnlyList<GuestPost> Posts => posts;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetEnabled() => Enabled = true;

        private void Awake()
        {
            body = guest.transform;
            body.gameObject.SetActive(false);
            next = -1f;
        }

        private void Update()
        {
            if (!FindView())
            {
                if (IsShowing) body.gameObject.SetActive(false);
                next = -1f;
                return;
            }
            if (IsShowing)
            {
                Watch(Time.deltaTime);
                return;
            }
            if (next < 0f) next = Time.time + firstDelay;
            if (!Enabled || Time.time < next) return;
            next = Time.time + 4f;
            if (ThreatSense.Level < 0.2f && !ThreatSense.IsScaring) TryAppear();
        }

        private bool FindView()
        {
            var nm = NetworkManager.Singleton;
            var local = nm != null && nm.IsListening ? nm.LocalClient?.PlayerObject : null;
            if (local == null) view = null;
            else if (view == null) view = local.GetComponentInChildren<Camera>();
            return view != null;
        }

        private void TryAppear()
        {
            candidates.Clear();
            foreach (var p in posts)
            {
                Vector3 to = p.transform.position - view.transform.position;
                float d = new Vector2(to.x, to.z).magnitude;
                if (p.IsUsable && Mathf.Abs(to.y + 1.6f) < 1.5f && d > distance.x && d < distance.y && !CanSee(Face(p.transform.position))) candidates.Add(p);
            }
            if (candidates.Count > 0) Appear(candidates[Random.Range(0, candidates.Count)]);
        }

        /// <summary>Público para pruebas y capturas.</summary>
        public void Appear(GuestPost where)
        {
            if (view == null && !FindView()) return;
            post = where;
            Vector3 to = view.transform.position - where.transform.position;
            to.y = 0f;
            body.SetPositionAndRotation(where.transform.position, where.Side == 0 ? Quaternion.LookRotation(to) : where.transform.rotation);
            stare = Random.Range(stareSeconds.x, stareSeconds.y);
            seenFor = unseenFor = aliveFor = 0f;
            leaving = -1f;
            approaches = 0;
            wasSeen = false;
            body.gameObject.SetActive(true);
            guest.Side = where.Side;
            guest.PeekTarget = where.Side == 0 ? 0f : 1f;
            guest.TiltTarget = guest.SmileTarget = 0f;
            guest.LookAt = view.transform.position;
            guest.Snap();
            if (Random.value < 0.6f) voice.PlayOneShot(GuestSounds.Lullaby, 0.16f);
        }

        private void Watch(float dt)
        {
            aliveFor += dt;
            Vector3 eye = view.transform.position;
            guest.LookAt = eye;
            if (leaving >= 0f)
            {
                leaving -= dt;
                if (leaving < 0f) Vanish();
                return;
            }
            bool seen = CanSee(guest.Bone(GuestBone.Head).position + Vector3.up * 0.1f);
            float apart = Vector3.Distance(eye, guest.Bone(GuestBone.Head).position);
            if (seen)
            {
                if (seenFor == 0f) voice.PlayOneShot(GuestSounds.Noticed, 0.30f);
                seenFor += dt;
                unseenFor = 0f;
                wasSeen = true;
                guest.TiltTarget = Mathf.Clamp01(seenFor / 1.5f);
                guest.SmileTarget = Mathf.InverseLerp(0.8f, stare, seenFor);
                if (apart < shyDistance || seenFor > stare) Leave();
                return;
            }
            unseenFor += dt;
            if (apart < shyDistance * 0.6f || aliveFor > 45f || ThreatSense.Level > 0.35f)
            {
                Vanish();
                return;
            }
            // Apartas la vista y, cuando vuelves a mirar, está más cerca.
            if (wasSeen && unseenFor > 0.7f && approaches < 2 && post.Side == 0)
            {
                approaches++;
                unseenFor = 0f;
                if (!Approach(eye)) approaches = 2;
            }
            else if (wasSeen && unseenFor > 6f) Vanish();
        }

        private bool Approach(Vector3 eye)
        {
            var path = new NavMeshPath();
            if (!NavMesh.SamplePosition(body.position, out var from, 1f, NavMesh.AllAreas) || !NavMesh.SamplePosition(eye + Vector3.down * 1.6f, out var to, 2f, NavMesh.AllAreas)
                || !NavMesh.CalculatePath(from.position, to.position, NavMesh.AllAreas, path) || path.status != NavMeshPathStatus.PathComplete) return false;
            float left = 2.6f;
            Vector3 at = from.position;
            for (int i = 1; i < path.corners.Length && left > 0f; i++)
            {
                Vector3 step = path.corners[i] - at;
                float take = Mathf.Min(left, step.magnitude);
                at += step.normalized * take;
                left -= take;
            }
            if (Vector3.Distance(at, eye) < shyDistance + 1.4f || CanSee(Face(at))) return false;
            Vector3 facing = eye - at;
            facing.y = 0f;
            body.SetPositionAndRotation(at, Quaternion.LookRotation(facing));
            guest.Snap();
            return true;
        }

        private void Leave()
        {
            if (post.Side != 0)
            {
                guest.PeekTarget = 0f; // se recoge tras el marco
                leaving = 0.42f;
                return;
            }
            // De pie no se mueve: cede la luz un instante y, cuando vuelve, no hay nadie.
            if (!Dread.IsSmothering) Dread.Smother(body.position, 9f, 1.9f);
            leaving = 0.75f;
        }

        private void Vanish()
        {
            if (wasSeen) AudioSource.PlayClipAtPoint(GuestSounds.Gone, body.position + Vector3.up * 1.6f, 0.22f);
            body.gameObject.SetActive(false);
            next = Time.time + (wasSeen ? Random.Range(pause.x, pause.y) : 8f);
        }

        private static Vector3 Face(Vector3 feet) => feet + Vector3.up * 1.75f;

        private bool CanSee(Vector3 point)
        {
            Vector3 eye = view.transform.position, to = point - eye;
            Vector3 screen = view.WorldToViewportPoint(point);
            if (screen.z < 0.1f || screen.x < -0.04f || screen.x > 1.04f || screen.y < -0.04f || screen.y > 1.04f) return false;
            int n = Physics.RaycastNonAlloc(eye, to.normalized, Hits, to.magnitude - 0.15f, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
                if (!Hits[i].collider.transform.IsChildOf(view.transform.root)) return false;
            return true;
        }
    }
}
