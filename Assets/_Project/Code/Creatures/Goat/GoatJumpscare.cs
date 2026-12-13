using SomethingWaits.Creatures.Core;
using UnityEngine;

namespace SomethingWaits.Creatures.Goat
{
    /// <summary>Los cuernos llegan primero, con la cabeza gacha; la levanta y bala con la boca abierta de más.</summary>
    public sealed class GoatJumpscare : CreatureJumpscare
    {
        [SerializeField] private GoatAnimator animator;

        protected override AudioClip Roar => GoatSounds.Roar;
        protected override AudioClip Scream => GoatSounds.Scream;
        protected override Color Glare => new Color(1.25f, 0.98f, 0.80f);
        protected override Vector3 GlareAt => new(0.05f, -0.24f, -0.06f);

        /// <summary>El hocico es largo: con menos, el cuerpo quedaría cortado a trozos.</summary>
        protected override float Depth => 1.12f;

        protected override void ShowFace(Transform eye, float rush, float press, float t)
        {
            Vector3 jitter = Jitter(t, press);
            Transform hips = animator.Bone(GoatBone.Hips), head = animator.Bone(GoatBone.Head);
            float bow = Mathf.Lerp(58f, -10f, Mathf.SmoothStep(0f, 1f, (t - 0.10f) / 0.18f));
            Quaternion facing = Quaternion.LookRotation(-eye.forward, eye.up) * Quaternion.Euler(bow + jitter.x * 130f, 5f + jitter.z * 130f, 8f + jitter.y * 130f);
            Quaternion by = facing * Quaternion.Inverse(head.rotation);
            hips.SetPositionAndRotation(head.position + by * (hips.position - head.position), by * hips.rotation);
            Vector3 face = head.position + head.rotation * new Vector3(0f, -0.02f, 0.21f);
            hips.position += eye.position + eye.forward * Mathf.Lerp(Mathf.Lerp(1.5f, 0.52f, rush), 0.40f, press) + eye.rotation * jitter - face;
            animator.OpenJaw(Mathf.Clamp01((t - 0.20f) / 0.12f) * (1f + 0.12f * Mathf.Sin(t * 61f)));
        }
    }
}
