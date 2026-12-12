using SomethingWaits.Creatures.Core;
using UnityEngine;

namespace SomethingWaits.Creatures.Tracker
{
    /// <summary>El Rastreador se echa a la cara con la boca abierta, sacudiendo la cabeza.</summary>
    public sealed class TrackerJumpscare : CreatureJumpscare
    {
        private const float FaceDistance = 0.62f; // del ojo a la base del cráneo: el hocico sobresale

        [SerializeField] private TrackerAnimator animator;

        protected override AudioClip Roar => TrackerSounds.Growl;
        protected override AudioClip Scream => TrackerSounds.Scare;

        protected override void ShowFace(Transform eye, float rush, float press, float t)
        {
            Vector3 jitter = Jitter(t, press);
            // La cabeza se planta delante de los ojos; el resto del cuerpo la acompaña.
            Transform hips = animator.Bone(TrackerBone.Hips), head = animator.Bone(TrackerBone.Head), jaw = animator.Bone(TrackerBone.Jaw);
            Quaternion facing = Quaternion.LookRotation(-eye.forward, eye.up) * Quaternion.Euler(-6f + jitter.y * 160f, jitter.x * 150f, 9f * Mathf.Sin(t * 21f));
            Vector3 place = eye.position + eye.forward * (Mathf.Lerp(2.2f, FaceDistance, rush) - 0.10f * press) + eye.up * 0.03f + eye.rotation * jitter;
            Quaternion turn = facing * Quaternion.Inverse(head.rotation);
            hips.SetPositionAndRotation(place + turn * (hips.position - head.position), turn * hips.rotation);
            jaw.rotation = head.rotation * Quaternion.Euler(44f + 12f * Mathf.Sin(t * 58f), 0f, 0f);
        }
    }
}
