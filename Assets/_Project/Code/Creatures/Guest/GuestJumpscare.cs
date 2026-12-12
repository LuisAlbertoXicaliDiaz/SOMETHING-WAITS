using SomethingWaits.Creatures.Core;
using UnityEngine;

namespace SomethingWaits.Creatures.Guest
{
    /// <summary>El Huésped aparece muy cerca, quieto y ladeado, sonriendo; y entonces se le descuelga la mandíbula.</summary>
    public sealed class GuestJumpscare : CreatureJumpscare
    {
        [SerializeField] private GuestAnimator animator;

        protected override AudioClip Roar => GuestSounds.Roar;
        protected override AudioClip Scream => GuestSounds.Scream;
        protected override Color Glare => new Color(0.92f, 0.95f, 1f);

        protected override void ShowFace(Transform eye, float rush, float press, float t)
        {
            Vector3 jitter = Jitter(t, press) * 0.7f;
            Transform hips = animator.Bone(GuestBone.Hips), head = animator.Bone(GuestBone.Head), jaw = animator.Bone(GuestBone.Jaw);
            // Se va acercando sin parar y la cabeza gira hasta quedar casi de lado.
            float roll = Mathf.Lerp(8f, 38f, Mathf.SmoothStep(0f, 1f, press)) + jitter.y * 130f;
            Quaternion facing = Quaternion.LookRotation(-eye.forward, eye.up) * Quaternion.Euler(4f + jitter.x * 120f, jitter.z * 120f, roll);
            Quaternion turn = facing * Quaternion.Inverse(head.rotation);
            hips.SetPositionAndRotation(hips.position, turn * hips.rotation);
            // El centro de la cara queda en el eje de la vista.
            Vector3 face = head.position + head.rotation * new Vector3(0f, 0.13f, 0.10f);
            Vector3 place = eye.position + eye.forward * Mathf.Lerp(Mathf.Lerp(1.6f, 0.40f, rush), 0.31f, press) + eye.rotation * jitter;
            hips.position += place - face;
            jaw.rotation = head.rotation * Quaternion.Euler(Mathf.Lerp(12f, 52f, Mathf.Clamp01((t - 0.18f) / 0.16f)) + 5f * Mathf.Sin(t * 70f), 0f, 0f);
        }
    }
}
