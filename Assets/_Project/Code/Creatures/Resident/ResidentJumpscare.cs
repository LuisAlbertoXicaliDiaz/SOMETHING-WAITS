using SomethingWaits.Creatures.Core;
using UnityEngine;

namespace SomethingWaits.Creatures.Resident
{
    /// <summary>Asoma por un lado con la mitad de corteza, se vuelve y te brama en la cara.</summary>
    public sealed class ResidentJumpscare : CreatureJumpscare
    {
        [SerializeField] private ResidentAnimator animator;

        /// <summary>El de la pared (D-22) enseña el lado del ojo.</summary>
        private bool InWall => TryGetComponent(out ResidentWallBody wall) && wall.Active;

        protected override AudioClip Roar => ResidentSounds.Roar;
        protected override AudioClip Scream => ResidentSounds.Scream;
        protected override Color Glare => new Color(0.95f, 0.82f, 0.66f);

        /// <summary>Su pecho llega hasta la cámara: la luz va más atrás que en las demás.</summary>
        protected override Vector3 GlareAt => new(0.12f, -0.20f, -0.10f);

        protected override void ShowFace(Transform eye, float rush, float press, float t)
        {
            Vector3 jitter = Jitter(t, press) * 0.9f;
            Transform hips = animator.Bone(ResidentBone.Hips), head = animator.Bone(ResidentBone.Head);
            float turn = Mathf.Lerp(-52f, InWall ? -17f : 7f, Mathf.SmoothStep(0f, 1f, (t - 0.12f) / 0.20f));
            // Se te queda mirando, ladea la cabeza de un tic y luego brama sacudiéndola.
            float tic = 20f * Twitch(t, 0.42f, 0.16f) - 14f * Twitch(t, 0.98f, 0.12f);
            float shake = 7f * Mathf.Sin(t * 31f) * Mathf.Clamp01((t - 0.62f) / 0.10f) * (1f - 0.5f * press);
            float rear = -8f * Twitch(t, 0.52f, 0.22f) - 6f * Twitch(t, 1.07f, 0.20f);
            Quaternion facing = Quaternion.LookRotation(-eye.forward, eye.up) * Quaternion.Euler(-9f + rear + jitter.x * 120f, turn + shake + jitter.z * 110f, -11f + tic + jitter.y * 100f);
            Quaternion by = facing * Quaternion.Inverse(head.rotation);
            hips.SetPositionAndRotation(head.position + by * (hips.position - head.position), by * hips.rotation);
            Vector3 face = head.position + head.rotation * new Vector3(0f, 0.035f, 0.17f);
            float lunge = 0.05f * (Twitch(t, 0.55f, 0.18f) + Twitch(t, 1.10f, 0.18f)) + 0.012f * Breath(t);
            hips.position += eye.position + eye.forward * (Mathf.Lerp(Mathf.Lerp(1.5f, 0.44f, rush), 0.31f, press) - lunge) + eye.rotation * jitter - face;
            float open = Mathf.Clamp01((t - 0.26f) / 0.14f) * (1f + 0.10f * Mathf.Sin(t * 57f));
            animator.OpenJaw(open * (1f - 0.75f * Bites(t, 0.70f, 3.2f)));
        }
    }
}
