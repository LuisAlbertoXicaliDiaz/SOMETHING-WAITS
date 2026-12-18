using SomethingWaits.Creatures.Core;
using UnityEngine;

namespace SomethingWaits.Creatures.Tracker
{
    /// <summary>El Rastreador se echa a la cara con la boca abierta, sacudiendo la cabeza.</summary>
    public sealed class TrackerJumpscare : CreatureJumpscare
    {
        private const float FaceDistance = 0.54f; // del ojo a la base del cráneo: el hocico sobresale

        [SerializeField] private TrackerAnimator animator;

        protected override AudioClip Roar => TrackerSounds.Roar;
        protected override AudioClip Scream => TrackerSounds.Scare;

        protected override void ShowFace(Transform eye, float rush, float press, float t)
        {
            Vector3 jitter = Jitter(t, press);
            // La cabeza se planta delante de los ojos; el resto del cuerpo la acompaña.
            Transform hips = animator.Bone(TrackerBone.Hips), head = animator.Bone(TrackerBone.Head), jaw = animator.Bone(TrackerBone.Jaw);
            // Sacude la cabeza como un perro con una presa, cada vez menos, y muerde el aire antes de abrir del todo.
            float shake = 24f * Mathf.Sin(t * 26f) * Mathf.Clamp01((t - 0.30f) / 0.10f) * Mathf.Exp(-Mathf.Max(0f, t - 0.30f) * 1.4f);
            Quaternion facing = Quaternion.LookRotation(-eye.forward, eye.up) * Quaternion.Euler(-6f - 10f * Twitch(t, 1.25f, 0.18f) + jitter.y * 160f, shake + jitter.x * 150f, 9f * Mathf.Sin(t * 21f) + 0.3f * shake);
            Vector3 place = eye.position + eye.forward * (Mathf.Lerp(1.4f, FaceDistance, rush) - 0.10f * press) + eye.up * 0.03f + eye.rotation * jitter;
            Quaternion turn = facing * Quaternion.Inverse(head.rotation);
            hips.SetPositionAndRotation(place + turn * (hips.position - head.position), turn * hips.rotation);
            float wide = Mathf.Lerp(10f, 48f, Mathf.Clamp01((t - 0.08f) / 0.12f)) + 10f * Snap(t, 1.25f, 0.08f);
            float bite = 38f * Bites(t, 0.30f, 4.5f) * (1f - Snap(t, 1.20f, 0.08f));
            jaw.rotation = head.rotation * Quaternion.Euler(wide - bite + 6f * Mathf.Sin(t * 58f), 0f, 0f);
        }
    }
}
