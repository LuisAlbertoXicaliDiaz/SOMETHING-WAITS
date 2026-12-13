using SomethingWaits.Creatures.Core;
using UnityEngine;

namespace SomethingWaits.Creatures.Resident
{
    /// <summary>Asoma por un lado con la mitad de corteza, se vuelve y te brama en la cara.</summary>
    public sealed class ResidentJumpscare : CreatureJumpscare
    {
        [SerializeField] private ResidentAnimator animator;

        protected override AudioClip Roar => ResidentSounds.Roar;
        protected override AudioClip Scream => ResidentSounds.Scream;
        protected override Color Glare => new Color(0.95f, 0.82f, 0.66f);

        /// <summary>Su pecho llega hasta la cámara: la luz va más atrás que en las demás.</summary>
        protected override Vector3 GlareAt => new(0.12f, -0.20f, -0.10f);

        protected override void ShowFace(Transform eye, float rush, float press, float t)
        {
            Vector3 jitter = Jitter(t, press) * 0.9f;
            Transform hips = animator.Bone(ResidentBone.Hips), head = animator.Bone(ResidentBone.Head);
            float turn = Mathf.Lerp(-52f, 7f, Mathf.SmoothStep(0f, 1f, (t - 0.12f) / 0.20f));
            Quaternion facing = Quaternion.LookRotation(-eye.forward, eye.up) * Quaternion.Euler(-9f + jitter.x * 120f, turn + jitter.z * 110f, -11f + jitter.y * 100f);
            Quaternion by = facing * Quaternion.Inverse(head.rotation);
            hips.SetPositionAndRotation(head.position + by * (hips.position - head.position), by * hips.rotation);
            Vector3 face = head.position + head.rotation * new Vector3(0f, 0.035f, 0.17f);
            hips.position += eye.position + eye.forward * Mathf.Lerp(Mathf.Lerp(1.5f, 0.44f, rush), 0.31f, press) + eye.rotation * jitter - face;
            animator.OpenJaw(Mathf.Clamp01((t - 0.26f) / 0.14f) * (1f + 0.10f * Mathf.Sin(t * 57f)));
        }
    }
}
