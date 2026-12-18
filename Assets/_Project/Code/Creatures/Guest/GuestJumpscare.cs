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
            // A mitad del ladeo la cabeza da un chasquido hacia el otro lado, como si se le rompiera el cuello.
            float roll = Mathf.Lerp(Mathf.Lerp(8f, 38f, Mathf.SmoothStep(0f, 1f, press)), -24f, Snap(t, 0.62f, 0.05f)) + 9f * Twitch(t, 1.28f, 0.10f) + jitter.y * 130f;
            float nod = 14f * Twitch(t, 0.38f, 0.14f) - 10f * Twitch(t, 1.12f, 0.16f);
            Quaternion facing = Quaternion.LookRotation(-eye.forward, eye.up) * Quaternion.Euler(4f + nod + jitter.x * 120f, jitter.z * 120f, roll);
            Quaternion turn = facing * Quaternion.Inverse(head.rotation);
            hips.SetPositionAndRotation(hips.position, turn * hips.rotation);
            // El centro de la cara queda en el eje de la vista.
            Vector3 face = head.position + head.rotation * new Vector3(0f, 0.13f, 0.10f);
            Vector3 place = eye.position + eye.forward * Mathf.Lerp(Mathf.Lerp(1.4f, 0.33f, rush), 0.24f, press) + eye.rotation * jitter;
            hips.position += place - face;
            // La mandíbula se descuelga y, cuando parece que ya no puede más, cae otro trozo.
            float drop = Mathf.Lerp(12f, 52f, Mathf.Clamp01((t - 0.18f) / 0.16f)) + 16f * Snap(t, 1.05f, 0.07f);
            jaw.rotation = head.rotation * Quaternion.Euler(drop + 5f * Mathf.Sin(t * 70f) + 3f * Mathf.Sin(t * 113f), 4f * Mathf.Sin(t * 9f), 0f);
        }
    }
}
